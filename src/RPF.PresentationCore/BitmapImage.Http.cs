// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;
using System.Net.Http;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Media.Imaging;

/// <summary>Downloads HTTP bitmap sources and reads streams that cannot seek without blocking the dispatcher.</summary>
public sealed partial class BitmapImage
{
    /// <summary>The active download shared with clones.</summary>
    private volatile HttpBitmapDownload? _download;

    /// <inheritdoc/>
    public override bool IsDownloading
    {
        get
        {
            ReadPreamble();
            return _download is not null;
        }
    }

    /// <summary>Identifies the failures of decoding downloaded data, which are reported instead of thrown.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>Whether the failure is a decode failure.</returns>
    private static bool IsDownloadDecodeFailure(Exception exception) =>
        exception is ArgumentException or InvalidOperationException or InvalidDataException or NotSupportedException or FormatException or IOException;

    /// <summary>Initializes the placeholder and starts the download of the URI source or the read of the stream source.</summary>
    private void BeginDownload()
    {
        const int Dpi = 96;
        const int Stride = 4;
        var stream = _streamSource;
        if (stream is null)
        {
            EnsureUriAllowed(_uriSource!, _xpsOrigin);
        }

        var placeholder = Create(1, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, new byte[Stride], Stride);
        if ((_createOptions & BitmapCreateOptions.DelayCreation) != 0)
        {
            SetDeferredSnapshot(placeholder);
        }
        else
        {
            InitializeFrom(placeholder);
        }

        _initializing = false;
        _initialized = true;
        var dispatcher = Dispatcher ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;
        var download = stream is null ? new HttpBitmapDownload(dispatcher, _uriSource!, UriCachePolicy) : new HttpBitmapDownload(dispatcher, stream);
        _download = download;
        download.Add(this);
        if (!IsFrozen && (_createOptions & BitmapCreateOptions.DelayCreation) == 0)
        {
            WritePostscript();
        }

        download.Start();
    }

    /// <summary>Registers a clone with the original download.</summary>
    /// <param name="source">The source bitmap.</param>
    private void CopyDownload(BitmapImage source)
    {
        _download = source._download;
        if (_download is { } download && !download.CheckAccess())
        {
            throw new InvalidOperationException("The download belongs to a different dispatcher thread.");
        }

        _download?.Add(this);
    }

    /// <summary>Completes the download on the owning dispatcher.</summary>
    /// <param name="bytes">The response bytes, or null on transport failure.</param>
    /// <param name="error">The transport error, if any.</param>
    private void CompleteHttpDownload(byte[]? bytes, Exception? error)
    {
        if (error is null)
        {
            try
            {
                IImageDecoder decoder = ImageServices.Decoder;
                BitmapSource decoded = FinishDecoded(
                    BuiltInImageDecoding.Decode(decoder, bytes!, _createOptions)
                        ?? throw new ArgumentException("The JPEG XR pixel format is not supported by BitmapImage."),
                    bytes!);
                InstallDownloadedSnapshot(decoded);
            }
            catch (Exception exception) when (IsDownloadDecodeFailure(exception))
            {
                error = ToReportedFailure(exception);
            }
        }

        _download = null;
        if (error is not null)
        {
            RaiseDownloadFailed(new(error));
            return;
        }

        if ((_createOptions & BitmapCreateOptions.DelayCreation) == 0)
        {
            WritePostscript();
        }

        RaiseDownloadCompleted();
    }

    /// <summary>Wraps an HTTP decode failure as RPF reports it; a stream reports the failure of its decoder unchanged, as WPF's late-bound decoder does.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The reported failure.</returns>
    private Exception ToReportedFailure(Exception exception) =>
        _streamSource is not null || exception is NotSupportedException ? exception : new NotSupportedException("The downloaded image format is not supported.", exception);

    /// <summary>Installs or defers a downloaded snapshot.</summary>
    /// <param name="decoded">The decoded image.</param>
    private void InstallDownloadedSnapshot(BitmapSource decoded)
    {
        if ((_createOptions & BitmapCreateOptions.DelayCreation) != 0)
        {
            decoded.Freeze();
            lock (_realizationGate)
            {
                _deferredSnapshot = decoded;
                _delayPending = true;
            }

            return;
        }

        ReplaceClonedSnapshot(decoded);
        if ((_createOptions & BitmapCreateOptions.PreservePixelFormat) == 0)
        {
            return;
        }

        PreserveBmpNativeFormat();
    }

    /// <summary>Shares the response or the stream bytes between a bitmap and its live clones.</summary>
    private sealed class HttpBitmapDownload
    {
        /// <summary>The dispatcher that owns the bitmaps.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The requested URI, or null for a stream.</summary>
        private readonly Uri? _uri;

        /// <summary>The stream that cannot seek, or null for a URI.</summary>
        private readonly Stream? _stream;

        /// <summary>The cache policy of the request, or null.</summary>
        private readonly RequestCachePolicy? _policy;

        /// <summary>Protects listener registration and completion publication.</summary>
        private readonly Lock _gate = new();

        /// <summary>The live bitmap listeners and their dispatchers.</summary>
        private readonly List<(WeakReference<BitmapImage> Bitmap, Dispatcher Dispatcher)> _listeners = [];

        /// <summary>Whether the response has been published.</summary>
        private bool _finished;

        /// <summary>The completed response bytes.</summary>
        private byte[]? _result;

        /// <summary>The completed response error.</summary>
        private Exception? _error;

        /// <summary>Initializes a new instance of the <see cref="HttpBitmapDownload"/> class.</summary>
        /// <param name="dispatcher">The owner dispatcher.</param>
        /// <param name="uri">The requested image.</param>
        /// <param name="policy">The cache policy of the request, or null.</param>
        internal HttpBitmapDownload(Dispatcher dispatcher, Uri uri, RequestCachePolicy? policy)
        {
            _dispatcher = dispatcher;
            _uri = uri;
            _policy = policy;
        }

        /// <summary>Initializes a new instance of the <see cref="HttpBitmapDownload"/> class that reads a stream that cannot seek.</summary>
        /// <param name="dispatcher">The owner dispatcher.</param>
        /// <param name="stream">The stream, which is closed when it has been read, as WPF closes it.</param>
        internal HttpBitmapDownload(Dispatcher dispatcher, Stream stream)
        {
            _dispatcher = dispatcher;
            _stream = stream;
        }

        /// <summary>Adds a bitmap without extending its lifetime.</summary>
        /// <param name="bitmap">The listener.</param>
        internal void Add(BitmapImage bitmap)
        {
            var dispatcher = bitmap.Dispatcher ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;
            lock (_gate)
            {
                if (!_finished)
                {
                    _listeners.Add((new(bitmap), dispatcher));
                    return;
                }

                var listener = new WeakReference<BitmapImage>(bitmap);
                _ = dispatcher.BeginInvoke(() => CompleteListener(listener, _result, _error));
            }
        }

        /// <summary>Starts the transport operation or the read of the stream.</summary>
        internal void Start()
        {
            if (_stream is null)
            {
                _ = DownloadAsync();
                return;
            }

            BitmapStreamDownload.Start(_stream, OnStreamRead);
        }

        /// <summary>Checks whether the current thread owns the download dispatcher.</summary>
        /// <returns>Whether the dispatcher is accessible.</returns>
        internal bool CheckAccess() => _dispatcher.CheckAccess();

        /// <summary>Reports progress to a live listener.</summary>
        /// <param name="listener">The weak bitmap reference.</param>
        /// <param name="args">The progress notification.</param>
        private static void ReportProgress(WeakReference<BitmapImage> listener, DownloadProgressEventArgs args)
        {
            if (!listener.TryGetTarget(out var bitmap))
            {
                return;
            }

            bitmap.RaiseDownloadProgress(args);
        }

        /// <summary>Completes a live listener on its dispatcher.</summary>
        /// <param name="listener">The weak bitmap reference.</param>
        /// <param name="bytes">The downloaded bytes.</param>
        /// <param name="error">The download error.</param>
        private static void CompleteListener(WeakReference<BitmapImage> listener, byte[]? bytes, Exception? error)
        {
            if (!listener.TryGetTarget(out var bitmap))
            {
                return;
            }

            bitmap.CompleteHttpDownload(bytes, error);
        }

        /// <summary>Posts the result of reading the stream: progress and the bytes, or the failure, which the image receives without progress as in WPF.</summary>
        /// <param name="result">The bytes read and the failure, if any.</param>
        private void OnStreamRead(BitmapStreamDownload.Result result)
        {
            if (result.Error is null)
            {
                _ = _dispatcher.BeginInvoke(() => PublishProgress(BitmapStreamDownload.CompletePercent));
            }

            _ = _dispatcher.BeginInvoke(() => Publish(result.Error is null ? result.Bytes : null, result.Error));
        }

        /// <summary>Downloads bytes and posts the result to the dispatcher.</summary>
        /// <returns>The transport task.</returns>
        private async Task DownloadAsync()
        {
            const int BufferSize = 81_920;
            const int CompletePercent = 100;
            byte[]? bytes = null;
            Exception? error = null;
            try
            {
                using var request = BitmapRequestPolicy.CreateRequest(_uri!, _policy);
                using var response = await WebClients.SendAsync(request).ConfigureAwait(false);
                _ = response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength.GetValueOrDefault();
                if (total > MaximumEncodedBytes)
                {
                    throw new InvalidDataException("The bitmap payload exceeds the encoded input limit.");
                }

                await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                await using var output = total > 0 ? new MemoryStream((int)total) : new MemoryStream();
                byte[] buffer = new byte[BufferSize];
                int read;
                while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) != 0)
                {
                    if (output.Length > MaximumEncodedBytes - read)
                    {
                        throw new InvalidDataException("The bitmap payload exceeds the encoded input limit.");
                    }

                    output.Write(buffer, 0, read);
                    if (total > 0)
                    {
                        int progress = (int)Math.Min(CompletePercent, (double)output.Length * CompletePercent / total);
                        _ = _dispatcher.BeginInvoke(() => PublishProgress(progress));
                    }
                }

                bytes = output.ToArray();
            }
            catch (WebException exception)
            {
                error = exception;
            }
            catch (HttpRequestException exception)
            {
                var status = exception.StatusCode.HasValue ? WebExceptionStatus.ProtocolError : WebExceptionStatus.ConnectFailure;
                error = new WebException(exception.Message, exception, status, null);
            }
            catch (TaskCanceledException exception)
            {
                error = new WebException(exception.Message, exception, WebExceptionStatus.Timeout, null);
            }
            catch (IOException exception)
            {
                error = new WebException(exception.Message, exception, WebExceptionStatus.ReceiveFailure, null);
            }

            _ = _dispatcher.BeginInvoke(() => Publish(bytes, error));
        }

        /// <summary>Reports progress to each live bitmap.</summary>
        /// <param name="progress">The completed percentage.</param>
        private void PublishProgress(int progress)
        {
            var args = new DownloadProgressEventArgs(progress);
            (WeakReference<BitmapImage> Bitmap, Dispatcher Dispatcher)[] listeners;
            lock (_gate)
            {
                listeners = _listeners.ToArray();
            }

            foreach (var listener in listeners)
            {
                if (listener.Dispatcher.CheckAccess())
                {
                    ReportProgress(listener.Bitmap, args);
                }
                else
                {
                    _ = listener.Dispatcher.BeginInvoke(() => ReportProgress(listener.Bitmap, args));
                }
            }
        }

        /// <summary>Publishes the response to each live bitmap.</summary>
        /// <param name="bytes">The response bytes.</param>
        /// <param name="error">The transport error.</param>
        private void Publish(byte[]? bytes, Exception? error)
        {
            (WeakReference<BitmapImage> Bitmap, Dispatcher Dispatcher)[] listeners;
            lock (_gate)
            {
                _finished = true;
                _result = bytes;
                _error = error;
                listeners = _listeners.ToArray();
                _listeners.Clear();
            }

            foreach (var listener in listeners)
            {
                if (listener.Dispatcher.CheckAccess())
                {
                    CompleteListener(listener.Bitmap, bytes, error);
                }
                else
                {
                    _ = listener.Dispatcher.BeginInvoke(() => CompleteListener(listener.Bitmap, bytes, error));
                }
            }
        }
    }
}
