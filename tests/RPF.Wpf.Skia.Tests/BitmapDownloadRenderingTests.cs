// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that retained bitmap draws observe asynchronous snapshot changes.</summary>
[NotInParallel]
public sealed class BitmapDownloadRenderingTests
{
    /// <summary>The test surface size.</summary>
    private const int SurfaceSize = 8;

    /// <summary>The center sample coordinate.</summary>
    private const int Center = SurfaceSize / 2;

    /// <summary>Renders the same source before and after its HTTP download.</summary>
    /// <param name="converted">Whether to render a format-converted source.</param>
    /// <param name="brush">Whether to render through an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DownloadReplacesRenderedPlaceholder(bool converted, bool brush)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var server = new ImageServer();
        var image = new BitmapImage(server.Uri);
        BitmapSource source = converted ? new FormatConvertedBitmap(image, PixelFormats.Bgra32, null!, 0) : image;
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            if (brush)
            {
                drawing.DrawRectangle(new ImageBrush(source), null, new(0, 0, SurfaceSize, SurfaceSize));
            }
            else
            {
                drawing.DrawImage(source, new(0, 0, SurfaceSize, SurfaceSize));
            }
        }

        using var output = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(output);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        SKColor before = output.GetPixel(Center, Center);

        var frame = new DispatcherFrame();
        bool completed = false;
        Exception? failure = null;
        source.DownloadCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        source.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        server.Release();
        Pump(frame);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        SKColor after = output.GetPixel(Center, Center);

        await Assert.That(completed).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(before.Alpha).IsEqualTo((byte)0);
        await Assert.That(after).IsEqualTo(SKColors.Red);
    }

    /// <summary>A frozen delayed HTTP image must not cache its temporary placeholder.</summary>
    /// <param name="brush">Whether to render through an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenDelayedDownloadReplacesRenderedPlaceholder(bool brush)
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        await using var server = new ImageServer();
        BitmapImage image = new();
        image.BeginInit();
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.UriSource = server.Uri;
        image.EndInit();
        var frame = new DispatcherFrame();
        bool completed = false;
        Exception? failure = null;
        image.DownloadCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        image.DownloadFailed += (_, args) =>
        {
            failure = args.ErrorException;
            frame.Continue = false;
        };
        image.Freeze();
        bool initiallyDownloading = image.IsDownloading;

        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            if (brush)
            {
                drawing.DrawRectangle(new ImageBrush(image), null, new(0, 0, SurfaceSize, SurfaceSize));
            }
            else
            {
                drawing.DrawImage(image, new(0, 0, SurfaceSize, SurfaceSize));
            }
        }

        using var output = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(output);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        SKColor before = output.GetPixel(Center, Center);
        bool downloadingAfterRender = image.IsDownloading;
        server.Release();
        Pump(frame);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        SKColor after = output.GetPixel(Center, Center);

        await Assert.That(initiallyDownloading).IsFalse();
        await Assert.That(downloadingAfterRender).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(before.Alpha).IsEqualTo((byte)0);
        await Assert.That(after).IsEqualTo(SKColors.Red);
    }

    /// <summary>Pumps the dispatcher until download completion or a bounded timeout.</summary>
    /// <param name="frame">The completion frame.</param>
    private static void Pump(DispatcherFrame frame)
    {
        const int TimeoutSeconds = 10;
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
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

    /// <summary>Serves one response after the initial render has completed.</summary>
    private sealed class ImageServer : IAsyncDisposable
    {
        /// <summary>A two-pixel red BMP.</summary>
        private const string RedBitmap = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

        /// <summary>The loopback listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Bounds the server lifetime.</summary>
        private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(20));

        /// <summary>Releases the response after the initial render.</summary>
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The server task.</summary>
        private readonly Task _task;

        /// <summary>Initializes a new instance of the <see cref="ImageServer"/> class.</summary>
        internal ImageServer()
        {
            _listener.Start();
            _task = Task.Run(ServeAsync);
        }

        /// <summary>Gets the test image URI.</summary>
        internal Uri Uri => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/image");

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

        /// <summary>Allows the server to send its response.</summary>
        internal void Release() => _release.TrySetResult();

        /// <summary>Serves the requested image.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            const int BufferSize = 1024;
            using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, BufferSize, leaveOpen: true);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the request headers before sending the image.
            }

            await _release.Task.WaitAsync(_cancellation.Token);
            byte[] body = Convert.FromBase64String(RedBitmap);
            byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header, _cancellation.Token);
            await stream.WriteAsync(body, _cancellation.Token);
        }
    }
}
