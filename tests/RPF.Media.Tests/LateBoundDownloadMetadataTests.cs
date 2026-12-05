// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that the frames of a completed HTTP download expose the metadata and color profiles of the downloaded file.</summary>
[NotInParallel]
public sealed class LateBoundDownloadMetadataTests
{
    /// <summary>The size of the test ICC profile.</summary>
    private const int ProfileSize = 300;

    /// <summary>The offset of the ICC signature in the profile header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The text of the downloaded title.</summary>
    private const string DownloadedTitle = "Downloaded";

    /// <summary>The query of the downloaded title.</summary>
    private const string TitleQuery = "/tEXt/{str=Title}";

    /// <summary>The frame a caller obtained while the download ran, its metadata and its profiles after the download are those of the downloaded file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletedDownloadKeepsTheRequestedFrameAndExposesMetadataAndColorContexts()
    {
        var png = Png(("tEXt", TextChunk("Title", DownloadedTitle)), ("iCCP", [.. "test"u8, 0x00, 0x00, .. Deflate(Profile())]));
        await using var server = new FileServer(png);
        var uri = server.Start();
        BitmapFrame? requested = null;
        BitmapFrame? afterwards = null;
        var metadataBefore = new object();
        var contextsBefore = new object();
        var failed = false;
        WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            requested = decoder.Frames[0];
            metadataBefore = requested.Metadata ?? metadataBefore;
            contextsBefore = requested.ColorContexts ?? contextsBefore;
            var pump = new DispatcherFrame();
            decoder.DownloadCompleted += (_, _) => pump.Continue = false;
            decoder.DownloadFailed += (_, _) =>
            {
                failed = true;
                pump.Continue = false;
            };
            Dispatcher.PushFrame(pump);
            afterwards = decoder.Frames[0];
        });
        var metadata = (BitmapMetadata)requested!.Metadata!;
        await Assert.That(failed).IsFalse();
        await Assert.That(afterwards).IsSameReferenceAs(requested);
        await Assert.That(Describe(metadata.GetQuery(TitleQuery))).IsEqualTo($"string:{DownloadedTitle}");
        await Assert.That(metadata.Format).IsEqualTo("png");
        await Assert.That(requested.ColorContexts).IsNotNull();
        await Assert.That(requested.ColorContexts!.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(metadataBefore, requested.Metadata)).IsFalse();
        await Assert.That(ReferenceEquals(contextsBefore, requested.ColorContexts)).IsFalse();
    }

    /// <summary>After the download Decoder gives the inner decoder and the frame requested during the download keeps its identity (LateBoundBitmapDecoder.Decoder).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletedDownloadExposesTheInnerDecoder()
    {
        await using var server = new FileServer(Png());
        var uri = server.Start();
        LateBoundBitmapDecoder? late = null;
        BitmapFrame? requested = null;
        var downloadingBefore = false;
        WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
            late = decoder as LateBoundBitmapDecoder;
            requested = decoder.Frames[0];
            downloadingBefore = decoder.IsDownloading;
            var pump = new DispatcherFrame();
            decoder.DownloadCompleted += (_, _) => pump.Continue = false;
            decoder.DownloadFailed += (_, _) => pump.Continue = false;
            Dispatcher.PushFrame(pump);
        });
        await Assert.That(late).IsNotNull();
        await Assert.That(downloadingBefore).IsTrue();
        await Assert.That(late!.IsDownloading).IsFalse();
        await Assert.That(late.Decoder).IsNotNull();
        await Assert.That(late.Decoder.Frames.Count).IsEqualTo(late.Frames.Count);
        await Assert.That(late.Frames[0]).IsSameReferenceAs(requested);
    }

    /// <summary>Builds a minimal valid ICC profile: a 128-byte header and an empty tag table, padded to the test size.</summary>
    /// <returns>The profile.</returns>
    private static byte[] Profile()
    {
        var profile = new byte[ProfileSize];
        BinaryPrimitives.WriteUInt32BigEndian(profile, ProfileSize);
        "acsp"u8.CopyTo(profile.AsSpan(SignatureOffset));
        return profile;
    }

    /// <summary>Compresses data with zlib.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The zlib stream.</returns>
    private static byte[] Deflate(byte[] data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
        {
            zlib.Write(data);
        }

        return output.ToArray();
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
            return new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/image.png");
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
