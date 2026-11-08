// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Http;
using System.Windows.Threading;

namespace System.Windows.Media.Imaging;

/// <summary>Downloads HTTP bitmap sources without blocking the dispatcher.</summary>
public sealed partial class BitmapImage
{
    /// <summary>The active download shared with clones.</summary>
    private HttpBitmapDownload? _download;

    /// <inheritdoc/>
    public override bool IsDownloading
    {
        get
        {
            ReadPreamble();
            return _download is not null;
        }
    }

    /// <summary>Initializes the placeholder and starts a download.</summary>
    /// <param name="uri">The requested image.</param>
    private void BeginHttpDownload(Uri uri)
    {
        const int Dpi = 96;
        const int Stride = 4;
        EnsureUriAllowed(uri);
        InitializeFrom(Create(1, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, new byte[Stride], Stride));
        _initializing = false;
        _initialized = true;
        var download = new HttpBitmapDownload(Dispatcher, uri);
        _download = download;
        download.Add(this);
        WritePostscript();
        download.Start();
    }

    /// <summary>Registers a clone with the original download.</summary>
    /// <param name="source">The source bitmap.</param>
    private void CopyDownload(BitmapImage source)
    {
        _download = source._download;
        _download?.Add(this);
    }

    /// <summary>Completes the download on the owning dispatcher.</summary>
    /// <param name="bytes">The response bytes, or null on transport failure.</param>
    /// <param name="error">The transport error, if any.</param>
    private void CompleteHttpDownload(byte[]? bytes, Exception? error)
    {
        _download = null;
        if (error is null)
        {
            try
            {
                IImageDecoder decoder = ImageServices.Decoder;
                BitmapSource decoded = decoder is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes!, _createOptions) : decoder.Decode(bytes!);
                ReplaceClonedSnapshot(decoded);
                if ((_createOptions & BitmapCreateOptions.PreservePixelFormat) != 0)
                {
                    PreserveBmpNativeFormat();
                }
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or InvalidDataException or NotSupportedException or FormatException)
            {
                error = exception is NotSupportedException ? exception : new NotSupportedException("The downloaded image format is not supported.", exception);
            }
        }

        if (error is not null)
        {
            RaiseDownloadFailed(new(error));
            return;
        }

        WritePostscript();
        RaiseDownloadCompleted();
    }

    /// <summary>Shares the response between a bitmap and its live clones.</summary>
    private sealed class HttpBitmapDownload
    {
        /// <summary>The shared HTTP transport.</summary>
        private static readonly HttpClient Client = new(new SocketsHttpHandler { UseCookies = false });

        /// <summary>The dispatcher that owns the bitmaps.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The requested URI.</summary>
        private readonly Uri _uri;

        /// <summary>The live bitmap listeners.</summary>
        private readonly List<WeakReference<BitmapImage>> _listeners = [];

        /// <summary>Initializes a new instance of the <see cref="HttpBitmapDownload"/> class.</summary>
        /// <param name="dispatcher">The owner dispatcher.</param>
        /// <param name="uri">The requested image.</param>
        internal HttpBitmapDownload(Dispatcher dispatcher, Uri uri)
        {
            _dispatcher = dispatcher;
            _uri = uri;
        }

        /// <summary>Adds a bitmap without extending its lifetime.</summary>
        /// <param name="bitmap">The listener.</param>
        internal void Add(BitmapImage bitmap) => _listeners.Add(new(bitmap));

        /// <summary>Starts the transport operation.</summary>
        internal void Start() => _ = DownloadAsync();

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
                using var response = await Client.GetAsync(_uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                _ = response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                await using var output = new MemoryStream();
                byte[] buffer = new byte[BufferSize];
                long total = response.Content.Headers.ContentLength.GetValueOrDefault();
                int read;
                while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) != 0)
                {
                    output.Write(buffer, 0, read);
                    if (total > 0)
                    {
                        int progress = (int)Math.Min(CompletePercent, (double)output.Length * CompletePercent / total);
                        _ = _dispatcher.BeginInvoke(() => PublishProgress(progress));
                    }
                }

                bytes = output.ToArray();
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
            foreach (var listener in _listeners.ToArray())
            {
                if (listener.TryGetTarget(out var bitmap))
                {
                    bitmap.RaiseDownloadProgress(args);
                }
            }
        }

        /// <summary>Publishes the response to each live bitmap.</summary>
        /// <param name="bytes">The response bytes.</param>
        /// <param name="error">The transport error.</param>
        private void Publish(byte[]? bytes, Exception? error)
        {
            foreach (var listener in _listeners.ToArray())
            {
                if (listener.TryGetTarget(out var bitmap))
                {
                    bitmap.CompleteHttpDownload(bytes, error);
                }
            }

            _listeners.Clear();
        }
    }
}
