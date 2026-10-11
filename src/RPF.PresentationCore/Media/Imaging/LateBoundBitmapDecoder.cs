// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Net;
using System.Net.Cache;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Media.Imaging;

/// <summary>Defers bitmap container decoding until an asynchronous image download completes.</summary>
/// <remarks>
/// The download is an HTTP or HTTPS request, or the read of a caller stream that cannot seek, which is read on the thread pool and then
/// closed, as WPF's <c>BitmapDownload</c> does. RPF downloads at most 32 MiB of encoded data, then decodes all frames through the registered
/// <see cref="IImageFrameDecoder"/> on the owning dispatcher, or through the managed JPEG XR decoder when no host is registered. HTTP cache directives are sent to the
/// server; RPF has no persistent response cache, so CacheOnly reports a cache miss without a request.
/// Other response-cache behavior and format-specific decoder runtime types are not implemented.
/// </remarks>
public sealed class LateBoundBitmapDecoder : BitmapDecoder
{
    /// <summary>The maximum encoded response size.</summary>
    private const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>The host captured when the download starts, or null to choose the decoder from the downloaded bytes.</summary>
    private readonly IImageFrameDecoder? _host;

    /// <summary>The requested decoding options.</summary>
    private readonly BitmapCreateOptions _options;

    /// <summary>The requested cache behavior.</summary>
    private readonly BitmapCacheOption _cacheOption;

    /// <summary>The optional network cache policy.</summary>
    private readonly RequestCachePolicy? _cachePolicy;

    /// <summary>The dispatcher that publishes frame state and notifications.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The frame whose identity survives completion.</summary>
    private readonly BitmapFrame _firstFrame;

    /// <summary>The weakly retained clones that share the pending download.</summary>
    private readonly List<WeakReference<BitmapFrame>> _clones = [];

    /// <summary>The pending or completed collection.</summary>
    private ReadOnlyCollection<BitmapFrame> _frames;

    /// <summary>The completed real container decoder.</summary>
    private BitmapDecoder? _decoder;

    /// <summary>The completed response awaiting delayed decoder creation.</summary>
    private byte[]? _pendingBytes;

    /// <summary>Whether a caller obtained the downloading placeholder.</summary>
    private bool _frameRequested;

    /// <summary>Whether the dispatcher has published the terminal state.</summary>
    private bool _downloading = true;

    /// <summary>Whether the download or decoding failed.</summary>
    private bool _failed;

    /// <summary>Initializes a new instance of the <see cref="LateBoundBitmapDecoder"/> class.</summary>
    /// <param name="uri">The absolute HTTP or HTTPS image URI.</param>
    /// <param name="host">The captured complete-container decoder, or null when no host is registered: the decoder is then chosen from the downloaded bytes.</param>
    /// <param name="options">The requested bitmap options.</param>
    /// <param name="cacheOption">The requested frame cache option.</param>
    /// <param name="cachePolicy">The optional HTTP cache policy.</param>
    internal LateBoundBitmapDecoder(Uri uri, IImageFrameDecoder? host, BitmapCreateOptions options, BitmapCacheOption cacheOption, RequestCachePolicy? cachePolicy)
        : this(host, uri, options, cacheOption, cachePolicy) => StartDownload();

    /// <summary>Initializes a new instance of the <see cref="LateBoundBitmapDecoder"/> class that reads a stream that cannot seek.</summary>
    /// <param name="stream">The caller stream; it is read on the thread pool and closed, as WPF closes it.</param>
    /// <param name="host">The captured complete-container decoder, or null when no host is registered: the decoder is then chosen from the bytes read.</param>
    /// <param name="options">The requested bitmap options.</param>
    /// <param name="cacheOption">The requested frame cache option.</param>
    internal LateBoundBitmapDecoder(Stream stream, IImageFrameDecoder? host, BitmapCreateOptions options, BitmapCacheOption cacheOption)
        : this(host, null, options, cacheOption, null) => BitmapStreamDownload.Start(stream, OnStreamRead);

    /// <summary>Initializes a new instance of the <see cref="LateBoundBitmapDecoder"/> class with the state shared by the HTTP and stream downloads.</summary>
    /// <param name="host">The captured complete-container decoder, or null.</param>
    /// <param name="uri">The absolute HTTP or HTTPS image URI, or null for a stream.</param>
    /// <param name="options">The requested bitmap options.</param>
    /// <param name="cacheOption">The requested frame cache option.</param>
    /// <param name="cachePolicy">The optional HTTP cache policy.</param>
    private LateBoundBitmapDecoder(IImageFrameDecoder? host, Uri? uri, BitmapCreateOptions options, BitmapCacheOption cacheOption, RequestCachePolicy? cachePolicy)
        : base(uri)
    {
        SourceUri = uri;
        _host = host;
        _options = options;
        _cacheOption = cacheOption;
        _cachePolicy = cachePolicy;
        _dispatcher = Dispatcher ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _firstFrame = BitmapFrame.CreateDownloading(this);
        _frames = Array.AsReadOnly(new[] { _firstFrame });
    }

    /// <summary>Gets the real container decoder after the download completes.</summary>
    public BitmapDecoder Decoder
    {
        get
        {
            VerifyAccess();
            if (!_downloading && !_failed)
            {
                EnsureDecoder();
            }

            return _decoder!;
        }
    }

    /// <inheritdoc/>
    public override BitmapCodecInfo CodecInfo => ReadCompletedDecoder()?.CodecInfo!;

    /// <inheritdoc/>
    public override ReadOnlyCollection<ColorContext>? ColorContexts => ReadCompletedDecoder()?.ColorContexts;

    /// <inheritdoc/>
    public override ReadOnlyCollection<BitmapFrame> Frames
    {
        get
        {
            if (IsDownloading)
            {
                _frameRequested = true;
                return _frames;
            }

            _ = ReadCompletedDecoder();
            return _frames;
        }
    }

    /// <inheritdoc/>
    public override bool IsDownloading
    {
        get
        {
            VerifyAccess();
            return _downloading;
        }
    }

    /// <inheritdoc/>
    public override BitmapPalette? Palette => ReadCompletedDecoder()?.Palette;

    /// <inheritdoc/>
    public override BitmapSource? Preview => ReadCompletedDecoder()?.Preview;

    /// <inheritdoc/>
    public override BitmapSource? Thumbnail => ReadCompletedDecoder()?.Thumbnail;

    /// <summary>Gets the original URI without accessing download state, or null for a stream.</summary>
    internal Uri? SourceUri { get; }

    /// <inheritdoc/>
    internal override void SealObject()
    {
    }

    /// <summary>Registers a clone without extending its lifetime.</summary>
    /// <param name="frame">The newly cloned pending frame.</param>
    internal void AddDownloadingFrame(BitmapFrame frame)
    {
        VerifyAccess();
        _clones.Add(new(frame));
    }

    /// <summary>Identifies the failures of decoding downloaded data, which are reported instead of thrown.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>Whether the failure is a decode failure.</returns>
    private static bool IsDecodeFailure(Exception exception) =>
        exception is ArgumentException or InvalidOperationException or InvalidDataException or NotSupportedException or FormatException or IOException;

    /// <summary>Reads completed state and preserves WPF's failed-decoder property behavior.</summary>
    /// <returns>The completed decoder, or null while pending.</returns>
    private BitmapDecoder? ReadCompletedDecoder()
    {
        VerifyAccess();
        if (_failed)
        {
            // WPF accesses its absent completed decoder after a failed asynchronous load.
            _decoder!.VerifyAccess();
        }

        if (!_downloading)
        {
            EnsureDecoder();
        }

        return _decoder;
    }

    /// <summary>Starts a network request or reports that the local cache is empty.</summary>
    private void StartDownload()
    {
        if (_cachePolicy?.Level == RequestCacheLevel.CacheOnly)
        {
            var cacheMiss = new WebException("No cached bitmap response is available.", WebExceptionStatus.CacheEntryNotFound);
            Post(() => Publish(null, cacheMiss));
            return;
        }

        _ = DownloadAsync();
    }

    /// <summary>Downloads bounded bytes without performing dispatcher-bound image work.</summary>
    /// <returns>The asynchronous transport operation.</returns>
    private async Task DownloadAsync()
    {
        byte[]? bytes = null;
        Exception? error = null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, SourceUri);
            ApplyCachePolicy(request);
            using var response = await WebClients.SendAsync(request).ConfigureAwait(false);
            _ = response.EnsureSuccessStatusCode();
            bytes = await ReadContentAsync(response).ConfigureAwait(false);
            if (bytes is null)
            {
                return;
            }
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
        catch (NotSupportedException exception)
        {
            error = exception;
        }

        _ = TryPost(() => Publish(bytes, error));
    }

    /// <summary>Reads the bounded response and posts progress while its dispatcher remains active.</summary>
    /// <param name="response">The successful response.</param>
    /// <returns>The response bytes, or null if the dispatcher has shut down.</returns>
    private async Task<byte[]?> ReadContentAsync(HttpResponseMessage response)
    {
        const int BufferSize = 81_920;
        const int CompletePercent = 100;
        long total = response.Content.Headers.ContentLength.GetValueOrDefault();
        if (total > MaximumEncodedBytes)
        {
            throw new NotSupportedException("The bitmap response exceeds the portable decoder limit.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        await using var output = new MemoryStream();
        byte[] buffer = new byte[BufferSize];
        int lastProgress = -1;
        int read;
        while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) != 0)
        {
            if (output.Length > MaximumEncodedBytes - read)
            {
                throw new NotSupportedException("The bitmap response exceeds the portable decoder limit.");
            }

            output.Write(buffer, 0, read);
            if (total <= 0)
            {
                continue;
            }

            int progress = (int)Math.Min(CompletePercent, output.Length * CompletePercent / total);
            if (progress == lastProgress)
            {
                continue;
            }

            lastProgress = progress;
            if (!TryPost(() => PublishProgress(progress)))
            {
                return null;
            }
        }

        return output.ToArray();
    }

    /// <summary>Posts the result of reading a stream in the order of WPF's <c>BitmapDownload.ReadCallback</c>.</summary>
    /// <param name="result">The bytes read and the failure, if any.</param>
    private void OnStreamRead(BitmapStreamDownload.Result result)
    {
        if (result.Error is null)
        {
            _ = TryPost(() => PublishProgress(BitmapStreamDownload.CompletePercent)) && TryPost(() => Publish(result.Bytes, null));
            return;
        }

        var error = result.Error;
        if (TryPost(() => Publish(null, error)) && result.ReadFailed)
        {
            _ = TryPost(() => PublishPartial(result.Bytes));
        }
    }

    /// <summary>
    /// Hands the bytes read before a stream failure to a decoder, as WPF's download thread still calls the decoder after it reported the
    /// failure: the decoder raises progress and then a second failure or a completion. Its frames stopped listening at the first failure,
    /// and the decoder stays failed.
    /// </summary>
    /// <param name="bytes">The bytes read before the failure.</param>
    private void PublishPartial(byte[] bytes)
    {
        RaiseDownloadProgress(new(BitmapStreamDownload.CompletePercent));
        if ((_options & BitmapCreateOptions.DelayCreation) == 0)
        {
            try
            {
                _ = CreateSnapshot(bytes, _host ?? GetFrameDecoder(bytes), _options, _cacheOption, null, false);
            }
            catch (Exception exception) when (IsDecodeFailure(exception))
            {
                RaiseDownloadFailed(new(exception));
                return;
            }
        }

        RaiseDownloadCompleted();
    }

    /// <summary>Wraps an HTTP decode failure as RPF reports it; a stream reports the failure of its decoder unchanged, as WPF does.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The reported failure.</returns>
    private Exception ToReportedFailure(Exception exception) =>
        SourceUri is null || exception is NotSupportedException ? exception : new NotSupportedException("The downloaded image format is not supported.", exception);

    /// <summary>Queues a private operation while preserving dispatcher exception routing.</summary>
    /// <param name="action">The notification to publish.</param>
    private void Post(Action action) => _ = _dispatcher.Schedule(action, DispatcherPriority.Normal, _dispatcher.Timestamp, observeFailure: true);

    /// <summary>Posts a transport notification unless the owning dispatcher has shut down.</summary>
    /// <param name="action">The notification to publish.</param>
    /// <returns>Whether the dispatcher accepted the notification.</returns>
    private bool TryPost(Action action)
    {
        try
        {
            Post(action);
            return true;
        }
        catch (InvalidOperationException exception) when (exception.Data[DispatcherShutdownMarker.DataKey] is true)
        {
            return false;
        }
    }

    /// <summary>Expresses supported request policy as standard HTTP cache directives.</summary>
    /// <param name="request">The outgoing request.</param>
    private void ApplyCachePolicy(HttpRequestMessage request)
    {
        request.Headers.CacheControl = _cachePolicy?.Level switch
        {
            RequestCacheLevel.Reload or RequestCacheLevel.Revalidate => new CacheControlHeaderValue { NoCache = true },
            RequestCacheLevel.NoCacheNoStore => new CacheControlHeaderValue { NoCache = true, NoStore = true },
            _ => null,
        };
    }

    /// <summary>Publishes frame progress before decoder progress on the owner thread.</summary>
    /// <param name="progress">The completed percentage.</param>
    private void PublishProgress(int progress)
    {
        var args = new DownloadProgressEventArgs(progress);
        var clones = _clones.ToArray();
        _firstFrame.RaiseDownloadProgress(args);
        foreach (var reference in clones)
        {
            if (reference.TryGetTarget(out var frame))
            {
                frame.RaiseDownloadProgress(args);
            }
        }

        RaiseDownloadProgress(args);
    }

    /// <summary>Decodes and publishes terminal state before notifying event subscribers.</summary>
    /// <param name="bytes">The bounded encoded response.</param>
    /// <param name="error">The transport failure, if any.</param>
    private void Publish(byte[]? bytes, Exception? error)
    {
        if (ShouldDelay(error))
        {
            PublishDelayed(bytes!);
            return;
        }

        if (error is null)
        {
            try
            {
                _decoder = CreateCompletedDecoder(bytes!, _options);
            }
            catch (Exception exception) when (IsDecodeFailure(exception))
            {
                error = ToReportedFailure(exception);
            }
        }

        _downloading = false;
        if (error is not null)
        {
            _failed = true;
            var args = new ExceptionEventArgs(error);
            _firstFrame.RaiseDownloadFailed(args);
            NotifyClones(args);
            RaiseDownloadFailed(args);
            return;
        }

        if (_frameRequested)
        {
            _firstFrame.RaiseDownloadedChanged();
            _firstFrame.RaiseDownloadCompleted();
        }

        NotifyClones(null);
        RaiseDownloadCompleted();
    }

    /// <summary>Checks whether a successful response should defer decoder creation.</summary>
    /// <param name="error">The transport failure, if any.</param>
    /// <returns>Whether decoder creation should be delayed.</returns>
    private bool ShouldDelay(Exception? error) => error is null && (_options & BitmapCreateOptions.DelayCreation) != 0;

    /// <summary>Publishes download completion while retaining bytes for lazy decoding.</summary>
    /// <param name="bytes">The downloaded response.</param>
    private void PublishDelayed(byte[] bytes)
    {
        _pendingBytes = bytes;
        _downloading = false;
        if (_frameRequested)
        {
            _firstFrame.RaiseDownloadedChanged();
            _firstFrame.RaiseDownloadCompleted();
        }

        if (_clones.Exists(static reference => reference.TryGetTarget(out _)))
        {
            EnsureDecoder();
        }

        NotifyClones(null);
        RaiseDownloadCompleted();
    }

    /// <summary>Creates a delayed decoder only when the completed container is requested.</summary>
    private void EnsureDecoder()
    {
        if (_decoder is not null || _pendingBytes is null)
        {
            return;
        }

        try
        {
            _decoder = CreateCompletedDecoder(_pendingBytes, _options & ~BitmapCreateOptions.DelayCreation);
            _pendingBytes = null;
        }
        catch (Exception exception) when (SourceUri is not null && exception is ArgumentException or InvalidOperationException or InvalidDataException or FormatException)
        {
            throw new NotSupportedException("The downloaded image format is not supported.", exception);
        }
    }

    /// <summary>Creates the real decoder and transfers an exposed placeholder and its clones.</summary>
    /// <param name="bytes">The encoded response.</param>
    /// <param name="options">The options for the completed decoder.</param>
    /// <returns>The completed decoder.</returns>
    private BitmapDecoder CreateCompletedDecoder(byte[] bytes, BitmapCreateOptions options)
    {
        var decoder = CreateSnapshot(bytes, _host ?? GetFrameDecoder(bytes), options, _cacheOption, SourceUri, false);
        if (_frameRequested)
        {
            decoder.RetainDownloadingFrame(_firstFrame);
        }

        _frames = decoder.Frames;
        CompleteClones(decoder);
        return decoder;
    }

    /// <summary>Updates clone pixels before publishing terminal download notifications.</summary>
    /// <param name="decoder">The real completed container decoder.</param>
    private void CompleteClones(BitmapDecoder decoder)
    {
        foreach (var reference in _clones)
        {
            if (reference.TryGetTarget(out var frame))
            {
                frame.CompleteDownload(_firstFrame, decoder);
            }
        }
    }

    /// <summary>Notifies each live clone and releases its pending registration.</summary>
    /// <param name="failure">The failure notification, or null after successful decoding.</param>
    private void NotifyClones(ExceptionEventArgs? failure)
    {
        foreach (var reference in _clones)
        {
            if (!reference.TryGetTarget(out var frame))
            {
                continue;
            }

            if (failure is not null)
            {
                frame.RaiseDownloadFailed(failure);
                continue;
            }

            if (!frame.IsFrozen)
            {
                frame.RaiseDownloadedChanged();
            }

            frame.RaiseDownloadCompleted();
        }

        _clones.Clear();
    }
}
