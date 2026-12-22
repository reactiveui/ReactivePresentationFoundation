// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RPF.Media.Tests;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares asynchronous HTTP bitmap loading with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapImageHttpContractTests
{
    /// <summary>The successful image path.</summary>
    private const string ImagePath = "image";

    /// <summary>Loads and color-converts a network image after the dispatcher completes its download.</summary>
    /// <param name="https">Whether the image is served over TLS.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ColorConvertedHttpImageUpdatesAfterDownload(bool https)
    {
        const int ExpectedWidth = 2;
        const int Stride = 8;
        const string RedPixels = "0000FFFF0000FFFF";
        using var certificate = BitmapTestTls.Load(https);
        await using var server = new ImageServer(certificate);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var profile = new Uri(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc"));
        var image = server.UriFor(ImagePath);
        var extension = new ColorConvertedBitmapExtension($"{image.AbsoluteUri} {profile.AbsoluteUri} {profile.AbsoluteUri}");
        var bitmap = (ColorConvertedBitmap)extension.ProvideValue(new UriServices(new Uri(AppContext.BaseDirectory)));
        int initialWidth = bitmap.PixelWidth;
        bool completed = false;
        bool changed = false;
        bool changedBeforeCompletion = false;
        Exception? failure = null;
        var frame = new DispatcherFrame();
        bitmap.Changed += (_, _) => changed = true;
        bitmap.DownloadCompleted += (_, _) =>
        {
            completed = true;
            changedBeforeCompletion = changed;
            frame.Continue = false;
        };
        bitmap.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        server.Release();
        Pump(frame);
        int finalWidth = bitmap.PixelWidth;
        byte[] pixels = new byte[Stride];
        bitmap.Source.CopyPixels(pixels, Stride, 0);
        await Assert.That(initialWidth).IsEqualTo(1);
        await Assert.That(completed).IsTrue();
        await Assert.That(changedBeforeCompletion).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(finalWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
    }

    /// <summary>Loads a delayed bitmap, including a redirect over HTTP or HTTPS.</summary>
    /// <param name="redirect">Whether the first response redirects.</param>
    /// <param name="https">Whether the image is served over TLS.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task HttpImageUpdatesAfterDownload(bool redirect, bool https)
    {
        const int ExpectedWidth = 2;
        const int MaximumProgress = 100;
        using var certificate = BitmapTestTls.Load(https);
        await using var server = new ImageServer(certificate);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var bitmap = new BitmapImage(server.UriFor(redirect ? "redirect" : ImagePath));
        bool initialDownload = bitmap.IsDownloading;
        int initialWidth = bitmap.PixelWidth;
        bool completed = false;
        bool changed = false;
        bool changedBeforeCompletion = false;
        Exception? failure = null;
        var progress = new List<int>();
        int progressAtCompletion = 0;
        var frame = new DispatcherFrame();
        bitmap.DownloadProgress += (_, args) => progress.Add(args.Progress);
        bitmap.Changed += (_, _) => changed = true;
        bitmap.DownloadCompleted += (_, _) =>
        {
            completed = true;
            changedBeforeCompletion = changed;
            progressAtCompletion = progress.Count;
            frame.Continue = false;
        };
        bitmap.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        server.Release();
        Pump(frame);
        bool finalDownload = bitmap.IsDownloading;
        int finalWidth = bitmap.PixelWidth;
        await Assert.That(initialDownload).IsTrue();
        await Assert.That(initialWidth).IsEqualTo(1);
        await Assert.That(completed).IsTrue();
        await Assert.That(changedBeforeCompletion).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(progressAtCompletion > 0).IsTrue();
        await Assert.That(progress.TrueForAll(static value => value is >= 0 and <= MaximumProgress)).IsTrue();
        await Assert.That(finalDownload).IsFalse();
        await Assert.That(finalWidth).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Clones a bitmap while its download is pending.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingCloneTracksDownload()
    {
        const int ExpectedWidth = 2;
        const int ExpectedCompletions = 2;
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var source = new BitmapImage(server.UriFor(ImagePath));
        var clone = source.Clone();
        bool sourcePending = source.IsDownloading;
        bool clonePending = clone.IsDownloading;
        bool canFreeze = clone.CanFreeze;
        int completed = 0;
        var frame = new DispatcherFrame();
        EventHandler handler = (_, _) =>
        {
            completed++;
            if (completed != ExpectedCompletions)
            {
                return;
            }

            frame.Continue = false;
        };
        source.DownloadCompleted += handler;
        clone.DownloadCompleted += handler;
        server.Release();
        Pump(frame);
        int sourceWidth = source.PixelWidth;
        int cloneWidth = clone.PixelWidth;
        await Assert.That(sourcePending).IsTrue();
        await Assert.That(clonePending).IsTrue();
        await Assert.That(canFreeze).IsFalse();
        await Assert.That(completed).IsEqualTo(ExpectedCompletions);
        await Assert.That(sourceWidth).IsEqualTo(ExpectedWidth);
        await Assert.That(cloneWidth).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Rejects an untrusted image asynchronously without sending an HTTP request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UntrustedHttpsImageFailsAsynchronously()
    {
        using var certificate = BitmapTestTls.Untrusted();
        var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var server = new HttpColorContextContractTests.ProfileServer([], clientAccepted: accepted.SetResult, certificate: certificate, expectRejection: true);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var bitmap = new BitmapImage(server.UriFor(ImagePath));
        var frame = new DispatcherFrame();
        Exception? failure = null;
        bool completed = false;
        bitmap.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        bitmap.DownloadCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        Pump(frame);
        var downloading = bitmap.IsDownloading;
        var width = bitmap.PixelWidth;
        await Assert.That(accepted.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(server.RequestCount).IsZero();
        await Assert.That(failure).IsTypeOf<WebException>();
        await Assert.That(completed).IsFalse();
        await Assert.That(downloading).IsFalse();
        await Assert.That(width).IsEqualTo(1);
    }

    /// <summary>Checks a missing or invalid image reports an asynchronous failure.</summary>
    /// <param name="invalid">Whether to serve invalid image bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HttpImageFailureIsReportedAsynchronously(bool invalid)
    {
        await using var server = new ImageServer();
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var bitmap = new BitmapImage(server.UriFor(invalid ? "invalid" : "missing"));
        bool initialDownload = bitmap.IsDownloading;
        int initialWidth = bitmap.PixelWidth;
        bool completed = false;
        Exception? failure = null;
        var frame = new DispatcherFrame();
        bitmap.DownloadCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        bitmap.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        server.Release();
        Pump(frame);
        bool finalDownload = bitmap.IsDownloading;
        int finalWidth = bitmap.PixelWidth;
        await Assert.That(initialDownload).IsTrue();
        await Assert.That(initialWidth).IsEqualTo(1);
        await Assert.That(completed).IsFalse();
        await Assert.That(failure).IsNotNull();
        if (invalid)
        {
            await Assert.That(failure).IsTypeOf<NotSupportedException>();
        }
        else
        {
            await Assert.That(failure).IsTypeOf<WebException>();
        }

        await Assert.That(finalDownload).IsFalse();
        await Assert.That(finalWidth).IsEqualTo(1);
    }

    /// <summary>Pumps the owning dispatcher until the notification or timeout.</summary>
    /// <param name="frame">The frame stopped by the notification.</param>
    private static void Pump(DispatcherFrame frame)
    {
        const int TimeoutSeconds = 10;
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(TimeoutSeconds), token);
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        });
        Dispatcher.PushFrame(frame);
        cancellation.Cancel();
    }

    /// <summary>Provides a base URI to the markup extension.</summary>
    /// <param name="baseUri">The markup base URI.</param>
    private sealed class UriServices(Uri baseUri) : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }

    /// <summary>Serves test-owned delayed bitmap responses.</summary>
    private sealed class ImageServer : IAsyncDisposable
    {
        /// <summary>A two-pixel red BMP.</summary>
        private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

        /// <summary>The listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>The optional TLS certificate.</summary>
        private readonly X509Certificate2? _certificate;

        /// <summary>Bounds the server lifetime.</summary>
        private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(20));

        /// <summary>Controls when responses may be sent.</summary>
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The listener task.</summary>
        private readonly Task _task;

        /// <summary>Initializes a new instance of the <see cref="ImageServer"/> class.</summary>
        /// <param name="certificate">The certificate for TLS, or null for HTTP.</param>
        internal ImageServer(X509Certificate2? certificate = null)
        {
            _certificate = certificate;
            _listener.Start();
            _task = Task.Run(ServeAsync);
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Stop();
            try
            {
                await _task;
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (SocketException) when (_cancellation.IsCancellationRequested)
            {
            }
            finally
            {
                ((IDisposable)_listener).Dispose();
                _cancellation.Dispose();
            }
        }

        /// <summary>Returns a URI for this server.</summary>
        /// <param name="path">The resource path.</param>
        /// <returns>The URI.</returns>
        internal Uri UriFor(string path) => new($"{(_certificate is null ? "http" : "https")}://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/{path}");

        /// <summary>Allows the server to send its responses.</summary>
        internal void Release() => _release.TrySetResult();

        /// <summary>Accepts and answers requests.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                await RespondAsync(client);
            }
        }

        /// <summary>Handles one request.</summary>
        /// <param name="client">The client.</param>
        /// <returns>The response task.</returns>
        private async Task RespondAsync(TcpClient client)
        {
            const int BufferSize = 1024;
            await using var network = client.GetStream();
            await using var tls = _certificate is null ? null : new SslStream(network, leaveInnerStreamOpen: true);
            if (tls is not null)
            {
                await tls.AuthenticateAsServerAsync(BitmapTestTls.Options(_certificate), _cancellation.Token);
            }

            Stream stream = tls ?? (Stream)network;
            using var reader = new StreamReader(stream, Encoding.ASCII, false, BufferSize, leaveOpen: true);
            string? firstLine = await reader.ReadLineAsync(_cancellation.Token);
            if (firstLine is null)
            {
                return;
            }

            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the remaining headers before sending the response.
            }

            await _release.Task.WaitAsync(_cancellation.Token);
            string path = firstLine.Split(' ')[1];
            byte[] body = path switch
            {
                "/image" => Convert.FromBase64String(Bmp),
                "/invalid" => "invalid"u8.ToArray(),
                _ => [],
            };
            string status = path switch
            {
                "/redirect" => "302 Found",
                "/missing" => "404 Not Found",
                _ => "200 OK",
            };
            string location = path == "/redirect" ? "Location: /image\r\n" : string.Empty;
            byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{location}Content-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header, _cancellation.Token);
            await stream.WriteAsync(body, _cancellation.Token);
        }
    }
}
