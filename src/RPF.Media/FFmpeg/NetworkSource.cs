// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace RPF.Media.FFmpeg;

/// <summary>Serves an http or https source to FFmpeg through custom I/O: a managed download with range-request seeking, cancellation and progress.</summary>
/// <remarks>
/// FFmpeg calls the I/O callbacks synchronously on the decode worker thread, so the download uses the synchronous HttpClient and stream calls.
/// A watchdog timer observes the blocked operation and aborts it when the owning decoder is interrupted or its deadline passes.
/// </remarks>
internal sealed partial class NetworkSource : IDisposable
{
    /// <summary>The size of FFmpeg's I/O buffer and of the managed read buffer.</summary>
    private const int BufferSize = 65_536;

    /// <summary>How often the watchdog checks the blocked operation, in milliseconds.</summary>
    private const int PollMilliseconds = 100;

    /// <summary>How long an operation may wait before playback counts as buffering, in milliseconds.</summary>
    private const long StallMilliseconds = 250;

    /// <summary>The smallest progress change that is reported.</summary>
    private const double ProgressStep = 0.01;

    /// <summary>The seconds a connection attempt may take.</summary>
    private const int ConnectSeconds = 15;

    /// <summary>The redirects a request follows.</summary>
    private const int MaximumRedirects = 5;

    /// <summary>The prefix of plain-text sources.</summary>
    private const string HttpPrefix = "http://";

    /// <summary>The prefix of secure sources.</summary>
    private const string HttpsPrefix = "https://";

    /// <summary>The range unit servers announce when they accept range requests.</summary>
    private const string BytesUnit = "bytes";

    /// <summary>The one client every source shares; it sends no default credentials and never times out by itself.</summary>
    private static readonly HttpClient Client = CreateClient();

    /// <summary>The address of the source.</summary>
    private readonly Uri _uri;

    /// <summary>The cancellation state of the owning decoder.</summary>
    private readonly InterruptState _interrupt;

    /// <summary>The receiver of progress changes, if any.</summary>
    private readonly NetworkProgressHandler? _progress;

    /// <summary>The managed buffer reads go through.</summary>
    private readonly byte[] _scratch = new byte[BufferSize];

    /// <summary>Guards the buffering state shared with the watchdog.</summary>
    private readonly MediaAdapterLock _gate = new();

    /// <summary>The I/O context, which owns the I/O buffer.</summary>
    private readonly NetworkIoHandle _io = new();

    /// <summary>The watchdog that aborts blocked operations.</summary>
    private Timer? _watchdog;

    /// <summary>The pinned handle the unmanaged callbacks use to find this object.</summary>
    private GCHandle _handle;

    /// <summary>Cancels the connection attempt in flight.</summary>
    private CancellationTokenSource _cancellation = new();

    /// <summary>The current response, or null while none is open.</summary>
    private HttpResponseMessage? _response;

    /// <summary>The body of the current response, or null while none is open.</summary>
    private Stream? _body;

    /// <summary>The offset of the next byte to read.</summary>
    private long _position;

    /// <summary>The furthest offset received.</summary>
    private long _highWater;

    /// <summary>The length of the source, or -1 when unknown.</summary>
    private long _length = -1;

    /// <summary>The last progress that was reported, or -1.</summary>
    private double _reported = -1;

    /// <summary>The tick count when the blocked operation began, or zero while none runs.</summary>
    private long _operationStart;

    /// <summary>Whether the current wait is counted as buffering.</summary>
    private bool _buffering;

    /// <summary>Whether the source was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="NetworkSource"/> class.</summary>
    /// <param name="uri">The address.</param>
    /// <param name="interrupt">The cancellation state.</param>
    /// <param name="progress">The progress receiver.</param>
    private NetworkSource(Uri uri, InterruptState interrupt, NetworkProgressHandler? progress)
    {
        _uri = uri;
        _interrupt = interrupt;
        _progress = progress;
    }

    /// <summary>Gets the FFmpeg I/O context to install before opening the input.</summary>
    internal nint Io => _io.Context;

    /// <summary>Gets the furthest byte received as a fraction of the length.</summary>
    private double? CurrentProgress => _length > 0 ? Math.Min(1.0, (double)_highWater / _length) : null;

    /// <summary>Gets or sets a value indicating whether the server accepts range requests, so the source can seek.</summary>
    private bool Seekable { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }

        _watchdog?.Dispose();
        _cancellation.Cancel();
        DropResponse();
        _cancellation.Dispose();
        _io.Dispose();

        if (!_handle.IsAllocated)
        {
            return;
        }

        _handle.Free();
    }

    /// <summary>Tells whether a source string names a network source.</summary>
    /// <param name="source">The path or address.</param>
    /// <returns>Whether it starts with http:// or https://.</returns>
    internal static bool IsNetwork(string source) =>
        source.StartsWith(HttpPrefix, StringComparison.OrdinalIgnoreCase) || source.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>Connects to a source and prepares the I/O context.</summary>
    /// <param name="source">The absolute http or https address.</param>
    /// <param name="interrupt">The cancellation state.</param>
    /// <param name="progress">The progress receiver.</param>
    /// <returns>The connected source.</returns>
    /// <exception cref="InvalidOperationException">The server cannot be reached or refuses the request.</exception>
    internal static NetworkSource Open(string source, InterruptState interrupt, NetworkProgressHandler? progress)
    {
        var network = new NetworkSource(new(source, UriKind.Absolute), interrupt, progress);
        try
        {
            network.Start();
            return network;
        }
        catch (Exception error) when (IsTransportFailure(error))
        {
            network.Dispose();
            throw new InvalidOperationException(interrupt.Interrupted ? "Media open cancelled" : $"Cannot open network media: {error.Message}", error);
        }
        catch
        {
            network.Dispose();
            throw;
        }
    }

    /// <summary>Creates the shared client.</summary>
    /// <returns>The client.</returns>
    private static HttpClient CreateClient() => new(new SocketsHttpHandler
    {
        UseCookies = false,
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = MaximumRedirects,
        ConnectTimeout = TimeSpan.FromSeconds(ConnectSeconds),
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    /// <summary>Tells whether an exception is an expected failure of the connection or of an aborted request.</summary>
    /// <param name="error">The exception.</param>
    /// <returns>Whether it is a transport failure.</returns>
    private static bool IsTransportFailure(Exception error) =>
        error is HttpRequestException or IOException or OperationCanceledException or ObjectDisposedException or InvalidOperationException;

    /// <summary>Opens the first response and allocates the I/O context.</summary>
    private void Start()
    {
        _handle = GCHandle.Alloc(this);
        _watchdog = new(static state => ((NetworkSource)state!).Watch(), this, PollMilliseconds, PollMilliseconds);
        BeginOperation();
        try
        {
            _ = Connect(0);
        }
        finally
        {
            EndOperation();
        }

        var buffer = UnsafeNativeMethods.Allocate(BufferSize);
        if (buffer == 0)
        {
            throw new InvalidOperationException("Cannot allocate the network buffer");
        }

        var io = UnsafeNativeMethods.AllocateIo(buffer, BufferSize, 0, GCHandle.ToIntPtr(_handle), ReadAddress, 0, Seekable ? SeekAddress : 0);
        if (io != 0)
        {
            _io.Attach(io);
            return;
        }

        UnsafeNativeMethods.Free(buffer);
        throw new InvalidOperationException("Cannot allocate the network I/O context");
    }

    /// <summary>Requests the source from an offset and keeps its body.</summary>
    /// <param name="start">The first byte wanted.</param>
    /// <returns>The body, or null when the offset lies at or beyond the end.</returns>
    private Stream? Connect(long start)
    {
        if (_cancellation.IsCancellationRequested)
        {
            _cancellation.Dispose();
            _cancellation = new();
        }

        HttpRequestMessage request = new(HttpMethod.Get, _uri);
        request.Headers.Range = new(start, null);
        HttpResponseMessage response;
        try
        {
            response = Client.Send(request, HttpCompletionOption.ResponseHeadersRead, _cancellation.Token);
        }
        finally
        {
            request.Dispose();
        }

        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            response.Dispose();
            return null;
        }

        Stream body;
        try
        {
            Accept(response, start);
            body = response.Content.ReadAsStream(_cancellation.Token);
        }
        catch
        {
            response.Dispose();
            throw;
        }

        Volatile.Write(ref _response, response);
        _body = body;
        return body;
    }

    /// <summary>Checks a response and learns the length and seekability from the first one.</summary>
    /// <param name="response">The response.</param>
    /// <param name="start">The offset that was requested.</param>
    private void Accept(HttpResponseMessage response, long start)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"The server answered {(int)response.StatusCode}");
        }

        if (response.StatusCode == HttpStatusCode.PartialContent)
        {
            if (start == 0)
            {
                _length = response.Content.Headers.ContentRange?.Length ?? -1;
                Seekable = true;
            }

            return;
        }

        if (start != 0)
        {
            throw new InvalidOperationException("The server stopped honoring range requests");
        }

        _length = response.Content.Headers.ContentLength ?? -1;
        Seekable = _length >= 0 && response.Headers.AcceptRanges.Contains(BytesUnit);
    }

    /// <summary>Marks the start of an operation the watchdog observes.</summary>
    private void BeginOperation() => Volatile.Write(ref _operationStart, Environment.TickCount64);

    /// <summary>Marks the end of the observed operation and ends a buffering period.</summary>
    private void EndOperation()
    {
        lock (_gate)
        {
            Volatile.Write(ref _operationStart, 0);
            if (!_buffering)
            {
                return;
            }

            _buffering = false;
            Report();
        }
    }

    /// <summary>Runs on the watchdog thread: aborts an interrupted operation and counts a long wait as buffering.</summary>
    private void Watch()
    {
        var started = Volatile.Read(ref _operationStart);
        if (started == 0)
        {
            return;
        }

        try
        {
            if (_interrupt.Expired)
            {
                Abort();
                return;
            }

            NoteStall(started);
        }
        catch (ObjectDisposedException)
        {
            // The source was disposed while the watchdog ran.
        }
    }

    /// <summary>Counts a long wait as buffering.</summary>
    /// <param name="started">When the observed operation began.</param>
    private void NoteStall(long started)
    {
        lock (_gate)
        {
            if (_disposed || _buffering || Volatile.Read(ref _operationStart) != started || Environment.TickCount64 - started < StallMilliseconds)
            {
                return;
            }

            _buffering = true;
            Report();
        }
    }

    /// <summary>Reports a progress change that is large enough, or the completed download.</summary>
    private void NoteProgress()
    {
        _highWater = Math.Max(_highWater, _position);
        var progress = CurrentProgress;
        if (progress is not { } value || (value < 1 && value - _reported < ProgressStep))
        {
            return;
        }

        lock (_gate)
        {
            Report();
        }
    }

    /// <summary>Passes the current state to the receiver. Call under the gate.</summary>
    private void Report()
    {
        var progress = CurrentProgress;
        _reported = progress ?? -1;
        _progress?.Invoke(progress, _buffering);
    }

    /// <summary>Aborts the operation in flight from the watchdog thread: cancels the connection attempt and closes the response.</summary>
    private void Abort()
    {
        _cancellation.Cancel();
        Volatile.Read(ref _response)?.Dispose();
    }

    /// <summary>Closes the current response so the next read requests the source again.</summary>
    private void DropResponse()
    {
        _body?.Dispose();
        _body = null;
        Interlocked.Exchange(ref _response, null)?.Dispose();
    }
}
