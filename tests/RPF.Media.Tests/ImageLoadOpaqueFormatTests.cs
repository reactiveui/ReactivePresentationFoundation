// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks which encoded images give opaque color pixels and that a BitmapImage then takes the closest rendering format.</summary>
[NotInParallel]
public sealed class ImageLoadOpaqueFormatTests
{
    /// <summary>The marker of a baseline frame header.</summary>
    private const byte BaselineFrame = 0xC0;

    /// <summary>The marker of the Huffman tables, which is not a frame header.</summary>
    private const byte HuffmanTables = 0xC4;

    /// <summary>The sample precision of the test images.</summary>
    private const byte BitDepth = 8;

    /// <summary>The component count of a color JPEG.</summary>
    private const byte ColorComponents = 3;

    /// <summary>The PNG color type of true color.</summary>
    private const byte TrueColor = 2;

    /// <summary>The PNG color type of true color with alpha.</summary>
    private const byte TrueColorAlpha = 6;

    /// <summary>The size of a PNG chunk header and checksum.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The offset of the chunk type.</summary>
    private const int TypeOffset = 4;

    /// <summary>The offset of the chunk data.</summary>
    private const int DataOffset = 8;

    /// <summary>The number of bytes of a truncated JPEG.</summary>
    private const int TruncatedJpeg = 6;

    /// <summary>The length of a PNG signature.</summary>
    private const int SignatureLength = 8;

    /// <summary>A three-component JPEG is opaque color, a gray one is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JpegComponentsDecideOpacity()
    {
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Jpeg(BaselineFrame, ColorComponents))).IsTrue();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Jpeg(BaselineFrame, 1))).IsFalse();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Jpeg(HuffmanTables, ColorComponents))).IsFalse();
    }

    /// <summary>A PNG of true color is opaque unless it has a transparency chunk.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngColorTypeAndTransparencyDecideOpacity()
    {
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Png(TrueColor, false))).IsTrue();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Png(TrueColor, true))).IsFalse();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Png(TrueColorAlpha, false))).IsFalse();
    }

    /// <summary>Data that is no image and truncated data are not opaque.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherDataIsNotOpaque()
    {
        await Assert.That(OpaqueImageProbe.IsOpaqueColor([])).IsFalse();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Jpeg(BaselineFrame, ColorComponents).AsSpan(0, TruncatedJpeg))).IsFalse();
        await Assert.That(OpaqueImageProbe.IsOpaqueColor(Png(TrueColor, false).AsSpan(0, SignatureLength))).IsFalse();
    }

    /// <summary>An opaque color image becomes Bgr32 unless the pixel format is preserved, which keeps the native Bgr24 of a three-component JPEG.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpaqueImageTakesTheRenderingFormat()
    {
        PixelFormat? rendered = null;
        PixelFormat? preserved = null;
        BitmapMetadataTestImages.WithHost(new BgraHost(), () =>
        {
            rendered = Load(Jpeg(BaselineFrame, ColorComponents), BitmapCreateOptions.None).Format;
            preserved = Load(Jpeg(BaselineFrame, ColorComponents), BitmapCreateOptions.PreservePixelFormat).Format;
        });

        await Assert.That(rendered == PixelFormats.Bgr32).IsTrue();
        await Assert.That(preserved == PixelFormats.Bgr24).IsTrue();
    }

    /// <summary>Loads an image from memory.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="options">The creation options.</param>
    /// <returns>The image.</returns>
    private static BitmapImage Load(byte[] bytes, BitmapCreateOptions options)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = new MemoryStream(bytes, false);
        image.CreateOptions = options;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        return image;
    }

    /// <summary>Builds a JPEG with one frame header.</summary>
    /// <param name="marker">The marker of the segment.</param>
    /// <param name="components">The number of components the header declares.</param>
    /// <returns>The image.</returns>
    private static byte[] Jpeg(byte marker, byte components) =>
        BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.Segment(marker, [BitDepth, 0, 1, 0, 1, components, 1, 0x11, 0]));

    /// <summary>Builds the start of a PNG: header chunk, optional transparency chunk and an image data chunk.</summary>
    /// <param name="colorType">The color type.</param>
    /// <param name="transparency">Whether to include a tRNS chunk.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Png(byte colorType, bool transparency)
    {
        var bytes = new List<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        bytes.AddRange(Chunk("IHDR"u8, [0, 0, 0, 1, 0, 0, 0, 1, BitDepth, colorType, 0, 0, 0]));
        if (transparency)
        {
            bytes.AddRange(Chunk("tRNS"u8, [0, 0, 0, 0, 0, 0]));
        }

        bytes.AddRange(Chunk("IDAT"u8, [0]));
        return [.. bytes];
    }

    /// <summary>Builds a PNG chunk with an unchecked checksum.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <returns>The chunk.</returns>
    private static byte[] Chunk(ReadOnlySpan<byte> type, byte[] data)
    {
        var chunk = new byte[data.Length + ChunkOverhead];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, (uint)data.Length);
        type.CopyTo(chunk.AsSpan(TypeOffset));
        data.CopyTo(chunk, DataOffset);
        return chunk;
    }

    /// <summary>A host that decodes every image to one opaque Bgra32 pixel.</summary>
    private sealed class BgraHost : IImageFrameDecoder
    {
        /// <summary>The number of bytes in a BGRA pixel.</summary>
        private const int PixelStride = 4;

        /// <summary>The test image resolution.</summary>
        private const int Dpi = 96;

        /// <summary>The bytes of the opaque pixel.</summary>
        private static readonly byte[] PixelData = [1, 0, 1, byte.MaxValue];

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Pixel();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Pixel();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [Pixel()];

        /// <summary>Creates the pixel.</summary>
        /// <returns>The frozen bitmap.</returns>
        private static BitmapSource Pixel()
        {
            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, PixelData, PixelStride);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
