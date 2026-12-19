// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Media.Tests;

/// <summary>
/// Checks that a stream that cannot seek is read off the dispatcher thread, as WPF's <c>BitmapDecoder.CreateFromUriOrStream</c> does with a
/// <see cref="LateBoundBitmapDecoder"/> and <c>BitmapDownload</c>: the decoder, <see cref="BitmapFrame.Create(Stream)"/> and <see cref="BitmapImage"/>
/// report a download and complete it on the dispatcher.
/// </summary>
[NotInParallel]
public sealed class NonSeekableStreamDecodeTests
{
    /// <summary>The width of the test image.</summary>
    private const int Width = 37;

    /// <summary>The height of the test image.</summary>
    private const int Height = 23;

    /// <summary>The percentage WPF reports when a stream of unknown length has been read.</summary>
    private const int Complete = 100;

    /// <summary>The bytes of a stream read before it fails.</summary>
    private const int BytesBeforeFailure = 16;

    /// <summary>The number of milliseconds the dispatcher is pumped before a test gives up.</summary>
    private const int PumpMilliseconds = 10_000;

    /// <summary>The record of a progress event at 100 percent.</summary>
    private const string Progressed = "progress:100";

    /// <summary>The record of a completion event.</summary>
    private const string Completed = "completed";

    /// <summary>The number of decoder properties read while downloading.</summary>
    private const int PendingProperties = 5;

    /// <summary>The number of events of a failed read: the failure, the progress and the failure of the partial data.</summary>
    private const int ReadFailureEvents = 3;

    /// <summary>The number of events of a failed decode: the progress and the failure.</summary>
    private const int DecodeFailureEvents = 2;

    /// <summary>Bytes that are no image.</summary>
    private static readonly byte[] Garbage = [0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08];

    /// <summary>BitmapDecoder.Create returns a downloading LateBoundBitmapDecoder whose placeholder frame keeps its identity when the stream has been read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderCreateReturnsALateBoundDecoderThatCompletesOnTheDispatcher()
    {
        var events = new List<string>();
        var frameEvents = new List<string>();
        var stream = new ForwardOnlyStream(Image());
        BitmapDecoder? decoder = null;
        BitmapFrame? requested = null;
        var downloading = false;
        var frameDownloading = false;
        var placeholderWidth = 0;
        PixelFormat placeholderFormat = default;
        object?[] whileDownloading = [];
        BitmapDecoder? innerWhileDownloading = null;
        var after = (Downloading: true, FrameDownloading: true, Width: 0, Count: 0);
        BitmapDecoder? inner = null;
        BitmapFrame? afterwards = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            downloading = decoder.IsDownloading;
            requested = decoder.Frames[0];
            frameDownloading = requested.IsDownloading;
            placeholderWidth = requested.PixelWidth;
            placeholderFormat = requested.Format;
            whileDownloading = [decoder.Palette, decoder.Thumbnail, decoder.Preview, decoder.CodecInfo, decoder.ColorContexts];
            innerWhileDownloading = (decoder as LateBoundBitmapDecoder)?.Decoder;
            Record(decoder, events);
            Record(requested, frameEvents);
            PumpUntil(() => !decoder.IsDownloading);
            inner = (decoder as LateBoundBitmapDecoder)?.Decoder;
            afterwards = decoder.Frames[0];
            after = (decoder.IsDownloading, afterwards.IsDownloading, afterwards.PixelWidth, decoder.Frames.Count);
        });

        await Assert.That(decoder).IsTypeOf<LateBoundBitmapDecoder>();
        await Assert.That(downloading).IsTrue();
        await Assert.That(frameDownloading).IsTrue();
        await Assert.That(placeholderWidth).IsEqualTo(1);
        await Assert.That(placeholderFormat).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(whileDownloading.Length).IsEqualTo(PendingProperties);
        foreach (var value in whileDownloading)
        {
            await Assert.That(value).IsNull();
        }

        await Assert.That(innerWhileDownloading).IsNull();
        await Assert.That(events).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(frameEvents).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(after.Downloading).IsFalse();
        await Assert.That(after.FrameDownloading).IsFalse();
        await Assert.That(after.Width).IsEqualTo(Width);
        await Assert.That(after.Count).IsEqualTo(1);
        await Assert.That(inner).IsTypeOf<WmpBitmapDecoder>();
        await Assert.That(afterwards).IsSameReferenceAs(requested);
        await Assert.That(stream.Disposed).IsTrue();
    }

    /// <summary>Data that no codec decodes raises DownloadFailed with the exception the seekable path throws; the failed decoder then has no inner decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndecodableDataRaisesDownloadFailed()
    {
        var events = new List<string>();
        var frameEvents = new List<string>();
        Type? expected = null;
        Exception? reported = null;
        Exception? framesAccess = null;
        BitmapDecoder? inner = null;
        var downloading = true;
        BitmapMetadataTestImages.WithHost(new RejectingHost(), () =>
        {
            expected = SeekableFailure(Garbage, BitmapCreateOptions.None)?.GetType();
            var decoder = BitmapDecoder.Create(new ForwardOnlyStream(Garbage), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Record(decoder, events);
            Record(decoder.Frames[0], frameEvents);
            decoder.DownloadFailed += (_, args) => reported = args.ErrorException;
            PumpUntil(() => !decoder.IsDownloading);
            downloading = decoder.IsDownloading;
            inner = ((LateBoundBitmapDecoder)decoder).Decoder;
            framesAccess = Catch(() => decoder.Frames);
        });

        await Assert.That(expected).IsNotNull();
        await Assert.That(downloading).IsFalse();
        await Assert.That(reported!.GetType()).IsEqualTo(expected);
        await Assert.That(events).IsEquivalentTo([Progressed, $"failed:{expected!.Name}"]);
        await Assert.That(frameEvents).IsEquivalentTo([Progressed, $"failed:{expected.Name}"]);
        await Assert.That(inner).IsNull();
        await Assert.That(framesAccess).IsTypeOf<NullReferenceException>();
    }

    /// <summary>A closed stream cannot be read: Create returns, and the download fails with the NotSupportedException of Stream.BeginRead.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedStreamFailsTheDownload()
    {
        var events = new List<string>();
        BitmapDecoder? decoder = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var stream = new MemoryStream(Garbage);
            stream.Dispose();
            decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Record(decoder, events);
            PumpUntil(() => !decoder.IsDownloading);
        });

        await Assert.That(decoder).IsTypeOf<LateBoundBitmapDecoder>();
        await Assert.That(events).IsEquivalentTo([$"failed:{nameof(NotSupportedException)}"]);
    }

    /// <summary>
    /// A read failure is reported first; as in WPF's <c>BitmapDownload.ReadCallback</c>, the bytes read before it are then handed to the decoder,
    /// which reports their decode failure again. The frame stops listening at the first failure.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadFailureIsReportedBeforeThePartialDataIsDecoded()
    {
        var events = new List<string>();
        var frameEvents = new List<string>();
        var stream = new FailingStream(Image(), BytesBeforeFailure);
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Record(decoder, events);
            Record(decoder.Frames[0], frameEvents);
            PumpUntil(() => events.Count >= ReadFailureEvents);
        });

        await Assert.That(events.Count).IsEqualTo(ReadFailureEvents);
        await Assert.That(events[0]).IsEqualTo($"failed:{nameof(IOException)}");
        await Assert.That(events[1]).IsEqualTo(Progressed);
        await Assert.That(events[2]).StartsWith("failed:");
        await Assert.That(frameEvents).IsEquivalentTo([$"failed:{nameof(IOException)}"]);
        await Assert.That(stream.Disposed).IsTrue();
    }

    /// <summary>With DelayCreation the download completes without decoding; the failure is thrown when the frames are read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayCreationCompletesAndThrowsWhenTheFramesAreRead()
    {
        var events = new List<string>();
        Type? expected = null;
        Exception? framesAccess = null;
        BitmapMetadataTestImages.WithHost(new RejectingHost(), () =>
        {
            expected = SeekableFailure(Garbage, BitmapCreateOptions.None)?.GetType();
            var decoder = BitmapDecoder.Create(new ForwardOnlyStream(Garbage), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
            Record(decoder, events);
            PumpUntil(() => !decoder.IsDownloading);
            framesAccess = Catch(() => decoder.Frames);
        });

        await Assert.That(expected).IsNotNull();
        await Assert.That(events).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(framesAccess?.GetType()).IsEqualTo(expected);
    }

    /// <summary>BitmapFrame.Create returns the downloading placeholder frame, which becomes the decoded frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameCreateReturnsTheDownloadingPlaceholder()
    {
        var events = new List<string>();
        var before = (Downloading: false, Width: 0);
        var after = (Downloading: true, Width: 0, Height: 0);
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var frame = BitmapFrame.Create(new ForwardOnlyStream(Image()));
            before = (frame.IsDownloading, frame.PixelWidth);
            Record(frame, events);
            PumpUntil(() => !frame.IsDownloading);
            after = (frame.IsDownloading, frame.PixelWidth, frame.PixelHeight);
        });

        await Assert.That(before.Downloading).IsTrue();
        await Assert.That(before.Width).IsEqualTo(1);
        await Assert.That(events).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(after.Downloading).IsFalse();
        await Assert.That(after.Width).IsEqualTo(Width);
        await Assert.That(after.Height).IsEqualTo(Height);
    }

    /// <summary>A BitmapImage over a stream that cannot seek downloads it: a 1 x 1 placeholder until the dispatcher completes the download.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImageDownloadsTheStream()
    {
        var events = new List<string>();
        var stream = new ForwardOnlyStream(Image());
        var before = (Downloading: false, Width: 0);
        var after = (Downloading: true, Width: 0, Height: 0);
        Stream? source = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            before = (image.IsDownloading, image.PixelWidth);
            Record(image, events);
            PumpUntil(() => !image.IsDownloading);
            after = (image.IsDownloading, image.PixelWidth, image.PixelHeight);
            source = image.StreamSource;
        });

        await Assert.That(before.Downloading).IsTrue();
        await Assert.That(before.Width).IsEqualTo(1);
        await Assert.That(events).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(after.Downloading).IsFalse();
        await Assert.That(after.Width).IsEqualTo(Width);
        await Assert.That(after.Height).IsEqualTo(Height);
        await Assert.That(source).IsSameReferenceAs(stream);
        await Assert.That(stream.Disposed).IsTrue();
    }

    /// <summary>A BitmapImage over undecodable data that cannot seek reports DownloadFailed instead of throwing from EndInit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImageReportsUndecodableDataAsDownloadFailed()
    {
        var events = new List<string>();
        var downloading = false;
        BitmapMetadataTestImages.WithHost(new RejectingHost(), () =>
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = new ForwardOnlyStream(Garbage);
            image.EndInit();
            downloading = image.IsDownloading;
            Record(image, events);
            PumpUntil(() => !image.IsDownloading);
        });

        await Assert.That(downloading).IsTrue();
        await Assert.That(events.Count).IsEqualTo(DecodeFailureEvents);
        await Assert.That(events[0]).IsEqualTo(Progressed);
        await Assert.That(events[1]).StartsWith("failed:");
    }

    /// <summary>A BitmapImage with DelayCreation starts the download when it is first used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedBitmapImageDownloadsOnFirstUse()
    {
        var events = new List<string>();
        var stream = new ForwardOnlyStream(Image());
        var readAtEndInit = true;
        var width = 0;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CreateOptions = BitmapCreateOptions.DelayCreation;
            image.EndInit();
            readAtEndInit = stream.Reads > 0;
            Record(image, events);
            _ = image.PixelWidth;
            PumpUntil(() => !image.IsDownloading);
            width = image.PixelWidth;
        });

        await Assert.That(readAtEndInit).IsFalse();
        await Assert.That(events).IsEquivalentTo([Progressed, Completed]);
        await Assert.That(width).IsEqualTo(Width);
    }

    /// <summary>A decoder without a URI, built-in or late-bound, formats as "image" (SafeSecurityHelper.IMAGE).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodersWithoutAUriFormatAsImage()
    {
        string? late = null;
        string? snapshot = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(new ForwardOnlyStream(Image()), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            late = decoder.ToString();
            PumpUntil(() => !decoder.IsDownloading);
            snapshot = BitmapDecoder.Create(new MemoryStream(Image(), false), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).ToString();
        });

        await Assert.That(late).IsEqualTo("image");
        await Assert.That(snapshot).IsEqualTo("image");
    }

    /// <summary>A format-specific decoder reads a stream that cannot seek before its constructor returns (BitmapDecoder.GetSeekableStream).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormatSpecificDecoderReadsTheStreamSynchronously()
    {
        var downloading = true;
        var width = 0;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            var decoder = new WmpBitmapDecoder(new ForwardOnlyStream(Image()), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            downloading = decoder.IsDownloading;
            width = decoder.Frames[0].PixelWidth;
        });

        await Assert.That(downloading).IsFalse();
        await Assert.That(width).IsEqualTo(Width);
    }

    /// <summary>Encodes the test image.</summary>
    /// <returns>A JPEG XR file.</returns>
    private static byte[] Image() => JpegXrContainerTests.Encode(Width, Height, 0);

    /// <summary>Returns the exception the seekable path throws for the data.</summary>
    /// <param name="bytes">The encoded data.</param>
    /// <param name="options">The creation options.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? SeekableFailure(byte[] bytes, BitmapCreateOptions options) =>
        Catch(() => BitmapDecoder.Create(new MemoryStream(bytes, false), options, BitmapCacheOption.OnLoad).Frames);

    /// <summary>Runs an action and returns its exception.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Catch(Func<object> action)
    {
        try
        {
            _ = action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records the download events of a decoder.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <param name="events">The record.</param>
    private static void Record(BitmapDecoder decoder, List<string> events)
    {
        decoder.DownloadProgress += (_, args) => events.Add($"progress:{args.Progress}");
        decoder.DownloadCompleted += (_, _) => events.Add(Completed);
        decoder.DownloadFailed += (_, args) => events.Add($"failed:{args.ErrorException.GetType().Name}");
    }

    /// <summary>Records the download events of a bitmap.</summary>
    /// <param name="source">The bitmap.</param>
    /// <param name="events">The record.</param>
    private static void Record(BitmapSource source, List<string> events)
    {
        source.DownloadProgress += (_, args) => events.Add($"progress:{args.Progress}");
        source.DownloadCompleted += (_, _) => events.Add(Completed);
        source.DownloadFailed += (_, args) => events.Add($"failed:{args.ErrorException.GetType().Name}");
    }

    /// <summary>Runs the dispatcher until a condition holds or the time runs out.</summary>
    /// <param name="done">The condition.</param>
    private static void PumpUntil(Func<bool> done)
    {
        var deadline = Environment.TickCount64 + PumpMilliseconds;
        while (!done() && Environment.TickCount64 < deadline)
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
            Thread.Sleep(1);
        }

        // Let the operations queued with the terminal one run, as the progress before a completion is.
        var last = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => last.Continue = false);
        Dispatcher.PushFrame(last);
    }

    /// <summary>A stream that reports no seeking and records its reads and disposal; span reads come through the array read, as Stream.Read(Span) calls it for a derived MemoryStream.</summary>
    /// <param name="data">The bytes.</param>
    private class ForwardOnlyStream(byte[] data) : MemoryStream(data, false)
    {
        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>Gets a value indicating whether the stream was disposed.</summary>
        internal bool Disposed { get; private set; }

        /// <summary>Gets the number of reads.</summary>
        internal int Reads { get; private set; }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            Reads++;
            return base.Read(buffer, offset, count);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    /// <summary>A stream that cannot seek and fails after some bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="limit">The number of bytes read before the failure.</param>
    private sealed class FailingStream(byte[] data, int limit) : ForwardOnlyStream(data)
    {
        /// <summary>The bytes read so far.</summary>
        private int _read;

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_read >= limit)
            {
                throw new IOException("The stream failed.");
            }

            int read = base.Read(buffer, offset, Math.Min(count, limit - _read));
            _read += read;
            return read;
        }
    }

    /// <summary>A decoder host that rejects every container, as WIC rejects data no codec recognizes.</summary>
    private sealed class RejectingHost : IImageFrameDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => throw Rejected();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => throw Rejected();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => throw Rejected();

        /// <summary>Creates the failure WPF reports for data no codec recognizes.</summary>
        /// <returns>The failure.</returns>
        private static NotSupportedException Rejected() => new("No imaging component suitable to complete this operation was found.");
    }
}
