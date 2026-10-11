// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks when decoders decode their frames and which color profiles decoded frames expose.</summary>
[NotInParallel]
public sealed class BitmapDecoderCreateOptionsTests
{
    /// <summary>The size of the test ICC profile.</summary>
    private const int ProfileSize = 300;

    /// <summary>The offset of the ICC signature in the profile header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The number of bytes in the first JPEG profile segment.</summary>
    private const int FirstSegmentBytes = 150;

    /// <summary>The sequence number of the second profile segment.</summary>
    private const byte SecondSegment = 2;

    /// <summary>The number of segments of the split profile.</summary>
    private const byte TwoSegments = 2;

    /// <summary>The query of the camera manufacturer.</summary>
    private const string MakeQuery = "/app1/ifd/{ushort=271}";

    /// <summary>The tag that holds an ICC profile in a TIFF directory.</summary>
    private const string ProfileTag = "34675";

    /// <summary>Frames are not decoded until they are read, unless the cache option is OnLoad.</summary>
    /// <param name="cacheOption">The cache option.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.Default)]
    [Arguments(BitmapCacheOption.OnDemand)]
    [Arguments(BitmapCacheOption.None)]
    public async Task FramesAreDecodedOnFirstAccessUnlessOnLoad(BitmapCacheOption cacheOption)
    {
        var host = new CountingHost();
        var atCreate = -1;
        var afterFrames = -1;
        WithHost(host, () =>
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(Jpeg(JfifSegment())), BitmapCreateOptions.None, cacheOption);
            atCreate = host.Calls;
            _ = decoder.Frames;
            _ = decoder.Frames;
            afterFrames = host.Calls;
        });
        await Assert.That(atCreate).IsEqualTo(0);
        await Assert.That(afterFrames).IsEqualTo(1);
    }

    /// <summary>OnLoad decodes at creation unless DelayCreation is requested.</summary>
    /// <param name="options">The creation options.</param>
    /// <param name="expectedCalls">The number of host calls expected at creation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.None, 1)]
    [Arguments(BitmapCreateOptions.DelayCreation, 0)]
    [Arguments(BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreImageCache, 0)]
    public async Task OnLoadDecodesAtCreationUnlessDelayed(BitmapCreateOptions options, int expectedCalls)
    {
        var host = new CountingHost();
        var atCreate = -1;
        WithHost(host, () =>
        {
            _ = BitmapDecoder.Create(new MemoryStream(Jpeg(JfifSegment())), options, BitmapCacheOption.OnLoad);
            atCreate = host.Calls;
        });
        await Assert.That(atCreate).IsEqualTo(expectedCalls);
    }

    /// <summary>A decode error of a delayed decoder surfaces when the frames are first used, not at creation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayedDecodeErrorsSurfaceOnFirstFrameAccess()
    {
        var host = new CountingHost { Failure = new FormatException("corrupt") };
        var createFailed = false;
        var accessFailed = false;
        WithHost(host, () =>
        {
            BitmapDecoder? decoder = null;
            try
            {
                decoder = BitmapDecoder.Create(new MemoryStream(Jpeg(JfifSegment())), BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
            }
            catch (FormatException)
            {
                createFailed = true;
            }

            try
            {
                _ = decoder!.Frames;
            }
            catch (FormatException)
            {
                accessFailed = true;
            }
        });
        await Assert.That(createFailed).IsFalse();
        await Assert.That(accessFailed).IsTrue();
    }

    /// <summary>Data that no built-in container recognizes is still decoded at creation, so a host with more formats keeps working.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnrecognizedDataIsOfferedToTheHostAtCreation()
    {
        var host = new CountingHost();
        var atCreate = -1;
        var frames = -1;
        byte[] webp = [.. "RIFF"u8, 0x10, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8];
        WithHost(host, () =>
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(webp), BitmapCreateOptions.None, BitmapCacheOption.Default);
            atCreate = host.Calls;
            frames = decoder.Frames.Count;
        });
        await Assert.That(atCreate).IsEqualTo(1);
        await Assert.That(frames).IsEqualTo(1);
    }

    /// <summary>With every cache option the decoder has read the stream, so frames and metadata survive its closing.</summary>
    /// <param name="cacheOption">The cache option.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapCacheOption.Default)]
    [Arguments(BitmapCacheOption.OnDemand)]
    [Arguments(BitmapCacheOption.OnLoad)]
    public async Task ClosedStreamIsTolerated(BitmapCacheOption cacheOption)
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(MakeQuery, "Contoso");
        var stream = new MemoryStream(BitmapMetadataTestValues.Encode(new JpegBitmapEncoder(), metadata));
        var make = string.Empty;
        var pixels = 0;
        WithHost(1, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, cacheOption);
            stream.Dispose();
            var frame = decoder.Frames[0];
            make = Describe(((BitmapMetadata)frame.Metadata!).GetQuery(MakeQuery));
            pixels = frame.PixelWidth;
        });
        await Assert.That(make).IsEqualTo("string:Contoso");
        await Assert.That(pixels).IsEqualTo(1);
    }

    /// <summary>A profile split over several JPEG APP2 segments is exposed as one color context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegProfileSpanningSegmentsIsExposed()
    {
        var profile = Profile();
        var jpeg = Jpeg(
            JfifSegment(),
            IccSegment(1, TwoSegments, profile[..FirstSegmentBytes]),
            IccSegment(SecondSegment, TwoSegments, profile[FirstSegmentBytes..]));
        var description = DescribeContexts(jpeg, BitmapCreateOptions.None);
        await Assert.That(description).IsEqualTo($"1:{Convert.ToHexString(profile)}");
    }

    /// <summary>A JPEG whose profile segments arrive out of order is reassembled by sequence number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegProfileSegmentsAreOrderedBySequence()
    {
        var profile = Profile();
        var jpeg = Jpeg(
            IccSegment(SecondSegment, TwoSegments, profile[FirstSegmentBytes..]),
            IccSegment(1, TwoSegments, profile[..FirstSegmentBytes]));
        await Assert.That(DescribeContexts(jpeg, BitmapCreateOptions.None)).IsEqualTo($"1:{Convert.ToHexString(profile)}");
    }

    /// <summary>An incomplete or invalid JPEG profile is not exposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompleteOrInvalidJpegProfileIsIgnored()
    {
        var profile = Profile();
        var missingSegment = Jpeg(IccSegment(1, TwoSegments, profile[..FirstSegmentBytes]));
        var badHeader = Jpeg(IccSegment(1, 1, new byte[ProfileSize]));
        await Assert.That(DescribeContexts(missingSegment, BitmapCreateOptions.None)).IsEqualTo("none");
        await Assert.That(DescribeContexts(badHeader, BitmapCreateOptions.None)).IsEqualTo("none");
        await Assert.That(DescribeContexts(Jpeg(JfifSegment()), BitmapCreateOptions.None)).IsEqualTo("none");
    }

    /// <summary>The profile of a PNG iCCP chunk is decompressed and exposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngProfileIsDecompressed()
    {
        var profile = Profile();
        var png = Png(("iCCP", IccChunk(0x00, Deflate(profile))));
        await Assert.That(DescribeContexts(png, BitmapCreateOptions.None)).IsEqualTo($"1:{Convert.ToHexString(profile)}");
    }

    /// <summary>A corrupt or unknown-method PNG profile is not exposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorruptPngProfileIsIgnored()
    {
        var garbage = Png(("iCCP", IccChunk(0x00, [0x01, 0x02, 0x03])));
        var method = Png(("iCCP", IccChunk(0x01, Deflate(Profile()))));
        await Assert.That(DescribeContexts(garbage, BitmapCreateOptions.None)).IsEqualTo("none");
        await Assert.That(DescribeContexts(method, BitmapCreateOptions.None)).IsEqualTo("none");
    }

    /// <summary>The profile of TIFF tag 34675 is exposed for either byte order.</summary>
    /// <param name="bigEndian">Whether the file is big-endian.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TiffProfileTagIsExposed(bool bigEndian)
    {
        var profile = Profile();
        var tiff = Tiff(bigEndian, new BitmapMetadataTestIfd().Add($"{ProfileTag} undefined {Encoding.ASCII.GetString(profile)}"));
        await Assert.That(DescribeContexts(tiff, BitmapCreateOptions.None)).IsEqualTo($"1:{Convert.ToHexString(profile)}");
    }

    /// <summary>IgnoreColorProfile does not hide the embedded profile; it only stops the pixel conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoreColorProfileKeepsTheColorContexts()
    {
        var profile = Profile();
        var jpeg = Jpeg(IccSegment(1, 1, profile));
        await Assert.That(DescribeContexts(jpeg, BitmapCreateOptions.IgnoreColorProfile)).IsEqualTo($"1:{Convert.ToHexString(profile)}");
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

    /// <summary>Builds a JPEG APP2 segment that carries a slice of an ICC profile.</summary>
    /// <param name="sequence">The one-based sequence number.</param>
    /// <param name="total">The number of segments.</param>
    /// <param name="data">The profile slice.</param>
    /// <returns>The segment.</returns>
    private static byte[] IccSegment(byte sequence, byte total, byte[] data) => Segment(0xE2, [.. "ICC_PROFILE\0"u8, sequence, total, .. data]);

    /// <summary>Builds the payload of a PNG iCCP chunk.</summary>
    /// <param name="method">The compression method.</param>
    /// <param name="data">The compressed profile.</param>
    /// <returns>The payload.</returns>
    private static byte[] IccChunk(byte method, byte[] data) => [.. "test"u8, 0x00, method, .. data];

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

    /// <summary>Decodes an image and describes the color contexts of its first frame.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="options">The creation options.</param>
    /// <returns><c>none</c>, or the count and the first profile in hexadecimal.</returns>
    private static string DescribeContexts(byte[] bytes, BitmapCreateOptions options)
    {
        var result = "unset";
        WithHost(1, () =>
        {
            var contexts = BitmapDecoder.Create(new MemoryStream(bytes), options, BitmapCacheOption.OnLoad).Frames[0].ColorContexts;
            if (contexts is null)
            {
                result = "none";
                return;
            }

            using var stream = contexts[0].OpenProfileStream();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            result = $"{contexts.Count}:{Convert.ToHexString(copy.ToArray())}";
        });
        return result;
    }

    /// <summary>A host that counts how often it is asked to decode and can fail on request.</summary>
    private sealed class CountingHost : IImageFrameDecoder
    {
        /// <summary>The number of bytes in a BGRA pixel.</summary>
        private const int PixelStride = 4;

        /// <summary>The test image resolution.</summary>
        private const int Dpi = 96;

        /// <summary>Gets the number of container decodes.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets the exception to throw instead of decoding.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Blank();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Blank();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
        {
            Calls++;
            return Failure is null ? [Blank()] : throw Failure;
        }

        /// <summary>Creates a frozen one-pixel bitmap.</summary>
        /// <returns>The bitmap.</returns>
        private static BitmapSource Blank()
        {
            var result = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[PixelStride], PixelStride);
            result.Freeze();
            return result;
        }
    }
}
