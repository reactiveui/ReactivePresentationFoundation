// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Builds the headers of encoded images and a counting image host for the lazy decoding tests.</summary>
internal static class ImageHeaderTestImages
{
    /// <summary>The marker of a baseline frame header.</summary>
    internal const byte BaselineFrame = 0xC0;

    /// <summary>The PNG color type of gray.</summary>
    internal const byte PngGray = 0;

    /// <summary>The PNG color type of true color.</summary>
    internal const byte PngTrueColor = 2;

    /// <summary>The PNG color type of indexed color.</summary>
    internal const byte PngIndexed = 3;

    /// <summary>The PNG color type of true color with alpha.</summary>
    internal const byte PngTrueColorAlpha = 6;

    /// <summary>The number of bits of a byte sample.</summary>
    internal const byte EightBits = 8;

    /// <summary>The resolution of the test pixels.</summary>
    internal const int Dpi = 96;

    /// <summary>The size of a 32-bit integer.</summary>
    private const int UInt32Size = 4;

    /// <summary>The size of a JPEG frame header without components.</summary>
    private const int FrameHeaderLength = 6;

    /// <summary>The size of a JPEG component entry.</summary>
    private const int ComponentLength = 3;

    /// <summary>The offset of the width in a JPEG frame header.</summary>
    private const int WidthOffset = 3;

    /// <summary>The offset of the sampling factors of the first component in a JPEG frame header.</summary>
    private const int SamplingOffset = 7;

    /// <summary>The offset of the file size in a BMP file.</summary>
    private const int FileSizeField = 2;

    /// <summary>The size of a PNG chunk header and checksum.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The offset of the chunk type.</summary>
    private const int TypeOffset = 4;

    /// <summary>The offset of the chunk data.</summary>
    private const int DataOffset = 8;

    /// <summary>The size of a BMP file header.</summary>
    private const int BmpFileHeader = 14;

    /// <summary>The size of a BMP info header.</summary>
    private const int BmpInfoHeader = 40;

    /// <summary>The offset of the pixel data in a BMP file field.</summary>
    private const int BmpDataOffsetField = 10;

    /// <summary>The offset of the width in a BMP file.</summary>
    private const int BmpWidthField = 18;

    /// <summary>The offset of the height in a BMP file.</summary>
    private const int BmpHeightField = 22;

    /// <summary>The offset of the plane count in a BMP file.</summary>
    private const int BmpPlanesField = 26;

    /// <summary>The offset of the bit count in a BMP file.</summary>
    private const int BmpBitCountField = 28;

    /// <summary>The offset of the horizontal resolution in a BMP file.</summary>
    private const int BmpXPelsField = 38;

    /// <summary>The offset of the vertical resolution in a BMP file.</summary>
    private const int BmpYPelsField = 42;

    /// <summary>The offset of the used color count in a BMP file.</summary>
    private const int BmpColorsUsedField = 46;

    /// <summary>The size of a BMP color table entry.</summary>
    private const int BmpColorEntry = 4;

    /// <summary>Builds a PNG that ends after its first image data chunk.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="depth">The bit depth.</param>
    /// <param name="colorType">The color type.</param>
    /// <param name="palette">The palette chunk data, or null.</param>
    /// <param name="transparency">The transparency chunk data, or null.</param>
    /// <param name="pixelsPerMeter">The resolution in pixels per meter, or 0 for none.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Png(int width, int height, byte depth, byte colorType, byte[]? palette, byte[]? transparency, uint pixelsPerMeter)
    {
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(UInt32Size), (uint)height);
        header[8] = depth;
        header[9] = colorType;
        var bytes = new List<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        bytes.AddRange(Chunk("IHDR"u8, header));
        if (pixelsPerMeter != 0)
        {
            var physical = new byte[9];
            BinaryPrimitives.WriteUInt32BigEndian(physical, pixelsPerMeter);
            BinaryPrimitives.WriteUInt32BigEndian(physical.AsSpan(UInt32Size), pixelsPerMeter);
            physical[8] = 1;
            bytes.AddRange(Chunk("pHYs"u8, physical));
        }

        if (palette is not null)
        {
            bytes.AddRange(Chunk("PLTE"u8, palette));
        }

        if (transparency is not null)
        {
            bytes.AddRange(Chunk("tRNS"u8, transparency));
        }

        bytes.AddRange(Chunk("IDAT"u8, [0]));
        return [.. bytes];
    }

    /// <summary>Builds a 1x1 PNG of a color type and depth without palette or transparency.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <param name="colorType">The color type.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Png(byte depth, byte colorType) => Png(1, 1, depth, colorType, null, null, 0);

    /// <summary>Builds a JPEG with a frame header.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="components">The number of components.</param>
    /// <param name="precision">The sample precision.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Jpeg(int width, int height, byte components, byte precision)
    {
        var payload = new byte[FrameHeaderLength + (components * ComponentLength)];
        payload[0] = precision;
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(1), (ushort)height);
        BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(WidthOffset), (ushort)width);
        payload[5] = components;
        for (int i = 0; i < components; i++)
        {
            payload[FrameHeaderLength + (i * ComponentLength)] = (byte)(i + 1);
            payload[SamplingOffset + (i * ComponentLength)] = 0x11;
        }

        return BitmapMetadataTestImages.Jpeg(BitmapMetadataTestImages.Segment(BaselineFrame, payload));
    }

    /// <summary>Builds a BMP file with a 40 byte info header and a color table, without pixel data.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="colors">The number of color table entries.</param>
    /// <param name="pixelsPerMeter">The resolution in pixels per meter.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Bmp(int width, int height, ushort bits, int colors, int pixelsPerMeter)
    {
        int tableLength = colors * BmpColorEntry;
        var bytes = new byte[BmpFileHeader + BmpInfoHeader + tableLength];
        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(FileSizeField), bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpDataOffsetField), bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpFileHeader), BmpInfoHeader);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpWidthField), width);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpHeightField), height);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(BmpPlanesField), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(BmpBitCountField), bits);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpXPelsField), pixelsPerMeter);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpYPelsField), pixelsPerMeter);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(BmpColorsUsedField), colors);
        for (int i = 0; i < colors; i++)
        {
            bytes[BmpFileHeader + BmpInfoHeader + (i * BmpColorEntry)] = (byte)i;
        }

        return bytes;
    }

    /// <summary>Loads an image from memory.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="options">The creation options.</param>
    /// <param name="cache">The cache option.</param>
    /// <returns>The image.</returns>
    internal static BitmapImage Load(byte[] bytes, BitmapCreateOptions options, BitmapCacheOption cache)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = new MemoryStream(bytes, false);
        image.CreateOptions = options;
        image.CacheOption = cache;
        image.EndInit();
        return image;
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

    /// <summary>A host that decodes every image to one Bgra32 pixel and counts the decodes.</summary>
    internal sealed class CountingHost : IImageFrameDecoder
    {
        /// <summary>The number of bytes in a BGRA pixel.</summary>
        private const int PixelStride = 4;

        /// <summary>The bytes of the pixel.</summary>
        private static readonly byte[] PixelData = [1, 2, 3, byte.MaxValue];

        /// <summary>Gets the number of decodes so far.</summary>
        internal int Decodes { get; private set; }

        /// <summary>Gets or sets the failure thrown by every decode, or null.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Pixel();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Pixel();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [Pixel()];

        /// <summary>Counts the decode and creates the pixel.</summary>
        /// <returns>The frozen bitmap.</returns>
        private BitmapSource Pixel()
        {
            Decodes++;
            if (Failure is { } failure)
            {
                throw failure;
            }

            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, PixelData, PixelStride);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
