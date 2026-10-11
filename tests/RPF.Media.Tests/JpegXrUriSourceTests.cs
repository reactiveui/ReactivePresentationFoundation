// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the URI forms that WPF's decoders accept beyond absolute file and pack URIs: a relative URI names a file relative to the current
/// directory, the format-specific decoders read FTP, HTTP and HTTPS URIs synchronously, and an HTTP download of a JPEG XR file decodes with the
/// managed decoder when no frame decoder is registered.
/// </summary>
[NotInParallel]
public sealed class JpegXrUriSourceTests
{
    /// <summary>The width of the test image.</summary>
    private const int Width = 37;

    /// <summary>The height of the test image.</summary>
    private const int Height = 23;

    /// <summary>The name of the file on the FTP server.</summary>
    private const string FtpName = "images/photo.jxr";

    /// <summary>The field of the registered decoder.</summary>
    private static readonly FieldInfo DecoderField = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>A relative URI names a file relative to the current directory, for BitmapDecoder.Create and the format-specific constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeUriReadsTheFileInTheCurrentDirectory()
    {
        var name = $"{Path.GetRandomFileName()}.jxr";
        var path = Path.Combine(Environment.CurrentDirectory, name);
        await File.WriteAllBytesAsync(path, JpegXrContainerTests.Encode(Width, Height, 0));
        try
        {
            var uri = new Uri(name, UriKind.Relative);
            var created = 0;
            var constructed = 0;
            Type? type = null;
            BitmapMetadataTestImages.WithHost(1, () =>
            {
                var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                type = decoder.GetType();
                created = decoder.Frames[0].PixelWidth;
                constructed = new WmpBitmapDecoder(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth;
            });

            await Assert.That(type).IsEqualTo(typeof(WmpBitmapDecoder));
            await Assert.That(created).IsEqualTo(Width);
            await Assert.That(constructed).IsEqualTo(Width);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The format-specific constructor downloads an HTTP URI before it returns, as WPF does, and needs no registered frame decoder for JPEG XR.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormatSpecificDecoderReadsAnHttpUriSynchronously()
    {
        await using var server = new FileServer(JpegXrContainerTests.Encode(Width, Height, 0));
        var uri = server.Start();
        var width = 0;
        var downloading = true;
        WithoutFrameDecoder(() =>
        {
            var decoder = new WmpBitmapDecoder(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            downloading = decoder.IsDownloading;
            width = decoder.Frames[0].PixelWidth;
        });

        await Assert.That(downloading).IsFalse();
        await Assert.That(width).IsEqualTo(Width);
    }

    /// <summary>The format-specific constructor reads an FTP URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormatSpecificDecoderReadsAnFtpUri()
    {
        using var server = new FakeFtpServer(new() { [FtpName] = JpegXrContainerTests.Encode(Width, Height, 0) });
        var width = 0;
        WithoutFrameDecoder(() => width = new WmpBitmapDecoder(server.GetUri(FtpName), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth);

        await Assert.That(width).IsEqualTo(Width);
    }

    /// <summary>An HTTP download of a JPEG XR file completes with the managed decoder when no frame decoder is registered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HttpDownloadOfJpegXrDecodesWithoutAFrameDecoder()
    {
        await using var server = new FileServer(JpegXrContainerTests.Encode(Width, Height, 0));
        var uri = server.Start();
        var failed = false;
        var width = 0;
        Type? inner = null;
        WithoutFrameDecoder(() =>
        {
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var pump = new DispatcherFrame();
            decoder.DownloadCompleted += (_, _) => pump.Continue = false;
            decoder.DownloadFailed += (_, _) =>
            {
                failed = true;
                pump.Continue = false;
            };
            Dispatcher.PushFrame(pump);
            if (!failed)
            {
                inner = ((LateBoundBitmapDecoder)decoder).Decoder.GetType();
                width = decoder.Frames[0].PixelWidth;
            }
        });

        await Assert.That(failed).IsFalse();
        await Assert.That(inner).IsEqualTo(typeof(WmpBitmapDecoder));
        await Assert.That(width).IsEqualTo(Width);
    }

    /// <summary>Runs an action with no registered image decoder.</summary>
    /// <param name="action">The action.</param>
    private static void WithoutFrameDecoder(Action action)
    {
        var previous = DecoderField.GetValue(null);
        DecoderField.SetValue(null, null);
        try
        {
            action();
        }
        finally
        {
            DecoderField.SetValue(null, previous);
        }
    }

    /// <summary>Serves one file to the first request.</summary>
    /// <param name="body">The response body.</param>
    private sealed class FileServer(byte[] body) : IAsyncDisposable
    {
        /// <summary>The size of the request header buffer.</summary>
        private const int BufferSize = 1024;

        /// <summary>The number of seconds the server lives.</summary>
        private const int LifetimeSeconds = 20;

        /// <summary>The loopback listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Bounds the server lifetime.</summary>
        private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(LifetimeSeconds));

        /// <summary>The server task, which starts with <see cref="Start"/>.</summary>
        private Task? _task;

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Stop();
            try
            {
                await (_task ?? Task.CompletedTask);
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

        /// <summary>Starts the listener.</summary>
        /// <returns>The URI of the file.</returns>
        internal Uri Start()
        {
            _listener.Start();
            _task = Task.Run(ServeAsync);
            return new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/image.jxr");
        }

        /// <summary>Serves the file.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, BufferSize, leaveOpen: true);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the request headers before sending the image.
            }

            var header = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header, _cancellation.Token);
            await stream.WriteAsync(body, _cancellation.Token);
        }
    }
}
