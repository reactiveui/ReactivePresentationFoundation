// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of PNG images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The size of the PNG signature.</summary>
    private const int PngSignatureSize = 8;

    /// <summary>The size of a chunk header (length and type) and its checksum.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>The offset of the type within a chunk.</summary>
    private const int ChunkTypeOffset = 4;

    /// <summary>The offset of the data within a chunk.</summary>
    private const int ChunkDataOffset = 8;

    /// <summary>The size of the data of the header chunk.</summary>
    private const int PngHeaderDataSize = 13;

    /// <summary>The offset after the header chunk.</summary>
    private const int PngHeaderEnd = PngSignatureSize + ChunkOverhead + PngHeaderDataSize;

    /// <summary>The offset of the width.</summary>
    private const int PngWidthOffset = PngSignatureSize + ChunkDataOffset;

    /// <summary>The offset of the height.</summary>
    private const int PngHeightOffset = PngWidthOffset + sizeof(uint);

    /// <summary>The offset of the bit depth.</summary>
    private const int PngDepthOffset = PngHeightOffset + sizeof(uint);

    /// <summary>The offset of the color type.</summary>
    private const int PngColorTypeOffset = PngDepthOffset + 1;

    /// <summary>The size of the data of the physical size chunk.</summary>
    private const int PhysicalSizeLength = 9;

    /// <summary>The offset of the unit within the physical size chunk.</summary>
    private const int PhysicalUnitOffset = 8;

    /// <summary>The unit of the physical size chunk that means pixels per meter.</summary>
    private const byte PerMeter = 1;

    /// <summary>The offset of the blue sample within a palette entry.</summary>
    private const int BlueOffset = 2;

    /// <summary>The number of bytes of a palette entry.</summary>
    private const int PaletteEntrySize = 3;

    /// <summary>The opacity of a palette entry that the transparency chunk does not cover.</summary>
    private const byte Opaque = byte.MaxValue;

    /// <summary>The bit depth of two bits.</summary>
    private const byte TwoBits = 2;

    /// <summary>The bit depth of four bits.</summary>
    private const byte FourBits = 4;

    /// <summary>The bit depth of eight bits.</summary>
    private const byte EightBits = 8;

    /// <summary>The bit depth of sixteen bits.</summary>
    private const byte SixteenBits = 16;

    /// <summary>The color type of gray images.</summary>
    private const byte PngGray = 0;

    /// <summary>The color type of true color images.</summary>
    private const byte PngTrueColor = 2;

    /// <summary>The color type of palette images.</summary>
    private const byte PngIndexed = 3;

    /// <summary>The color type of gray images with alpha.</summary>
    private const byte PngGrayAlpha = 4;

    /// <summary>The color type of true color images with alpha.</summary>
    private const byte PngTrueColorAlpha = 6;

    /// <summary>Reads the header of a PNG image up to its first image data chunk.</summary>
    /// <param name="png">The encoded image, or its first bytes.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadPng(ReadOnlySpan<byte> png, out ImageHeader? header)
    {
        header = null;
        if (png.Length < PngHeaderEnd)
        {
            return ImageHeaderStatus.NeedMore;
        }

        if (!TryReadPngSize(png, out int width, out int height))
        {
            return ImageHeaderStatus.Invalid;
        }

        var status = ScanPngChunks(png, out var palette, out var transparency, out double dpiX, out double dpiY);
        if (status != ImageHeaderStatus.Ready)
        {
            return status;
        }

        byte colorType = png[PngColorTypeOffset];
        if (PngFormat(png[PngDepthOffset], colorType, !transparency.IsEmpty) is not { } format)
        {
            return ImageHeaderStatus.Invalid;
        }

        var colors = colorType == PngIndexed ? PngPalette(palette, transparency, png[PngDepthOffset]) : null;
        if (colorType == PngIndexed && colors is null)
        {
            return ImageHeaderStatus.Invalid;
        }

        header = new(width, height, format, colors, dpiX, dpiY, true);
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Reads the size from the header chunk.</summary>
    /// <param name="png">The encoded image, at least as long as the header chunk.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>Whether the first chunk is a header chunk with a size that fits an integer.</returns>
    private static bool TryReadPngSize(ReadOnlySpan<byte> png, out int width, out int height)
    {
        uint rawWidth = BinaryPrimitives.ReadUInt32BigEndian(png[PngWidthOffset..]);
        uint rawHeight = BinaryPrimitives.ReadUInt32BigEndian(png[PngHeightOffset..]);
        width = (int)rawWidth;
        height = (int)rawHeight;
        return BinaryPrimitives.ReadUInt32BigEndian(png[PngSignatureSize..]) == PngHeaderDataSize &&
            png.Slice(PngSignatureSize + ChunkTypeOffset, sizeof(uint)).SequenceEqual("IHDR"u8) &&
            rawWidth <= int.MaxValue && rawHeight <= int.MaxValue;
    }

    /// <summary>Walks the chunks before the image data and collects the palette, the transparency and the physical size.</summary>
    /// <param name="png">The encoded image, or its first bytes.</param>
    /// <param name="palette">The data of the palette chunk, or empty.</param>
    /// <param name="transparency">The data of the transparency chunk, or empty.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>Ready when the first image data chunk was reached.</returns>
    private static ImageHeaderStatus ScanPngChunks(ReadOnlySpan<byte> png, out ReadOnlySpan<byte> palette, out ReadOnlySpan<byte> transparency, out double dpiX, out double dpiY)
    {
        palette = default;
        transparency = default;
        dpiX = DefaultDpi;
        dpiY = DefaultDpi;
        long next = PngHeaderEnd;
        for (long position = PngHeaderEnd; position <= png.Length - ChunkDataOffset; position = next)
        {
            int at = (int)position;
            uint length = BinaryPrimitives.ReadUInt32BigEndian(png[at..]);
            next = position + ChunkOverhead + length;
            var type = png.Slice(at + ChunkTypeOffset, sizeof(uint));
            if (type.SequenceEqual("IDAT"u8))
            {
                return ImageHeaderStatus.Ready;
            }

            if (type.SequenceEqual("IEND"u8))
            {
                return ImageHeaderStatus.Invalid;
            }

            if (next > png.Length)
            {
                return ImageHeaderStatus.NeedMore;
            }

            CapturePngChunk(type, png.Slice(at + ChunkDataOffset, (int)length), ref palette, ref transparency, ref dpiX, ref dpiY);
        }

        return ImageHeaderStatus.NeedMore;
    }

    /// <summary>Keeps the data of the chunks that the header uses.</summary>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The chunk data.</param>
    /// <param name="palette">Receives the palette.</param>
    /// <param name="transparency">Receives the transparency.</param>
    /// <param name="dpiX">Receives the horizontal resolution.</param>
    /// <param name="dpiY">Receives the vertical resolution.</param>
    private static void CapturePngChunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data, ref ReadOnlySpan<byte> palette, ref ReadOnlySpan<byte> transparency, ref double dpiX, ref double dpiY)
    {
        if (type.SequenceEqual("PLTE"u8))
        {
            palette = data;
        }
        else if (type.SequenceEqual("tRNS"u8))
        {
            transparency = data;
        }
        else if (type.SequenceEqual("pHYs"u8) && data.Length == PhysicalSizeLength)
        {
            bool meters = data[PhysicalUnitOffset] == PerMeter;
            dpiX = meters ? ToDpi(BinaryPrimitives.ReadUInt32BigEndian(data)) : DefaultDpi;
            dpiY = meters ? ToDpi(BinaryPrimitives.ReadUInt32BigEndian(data[sizeof(uint)..])) : DefaultDpi;
        }
    }

    /// <summary>Gets the pixel format that a Windows imaging codec reports for a PNG image.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <param name="colorType">The PNG color type.</param>
    /// <param name="transparent">Whether a transparency chunk precedes the image data.</param>
    /// <returns>The format, or null for a combination that PNG does not allow.</returns>
    private static PixelFormat? PngFormat(byte depth, byte colorType, bool transparent) => colorType switch
    {
        PngGray => PngGrayFormat(depth, transparent),
        PngTrueColor => PngTrueColorFormat(depth, transparent),
        PngIndexed => PngIndexedFormat(depth),
        PngGrayAlpha or PngTrueColorAlpha => PngAlphaFormat(depth),
        _ => null,
    };

    /// <summary>Gets the format of a gray PNG image.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <param name="transparent">Whether the image has a transparent gray value.</param>
    /// <returns>The format, or null for an invalid depth.</returns>
    private static PixelFormat? PngGrayFormat(byte depth, bool transparent)
    {
        if (transparent)
        {
            return PngAlphaFormat(depth is 1 or TwoBits or FourBits or EightBits ? EightBits : depth);
        }

        return depth switch
        {
            1 => PixelFormats.BlackWhite,
            TwoBits => PixelFormats.Gray2,
            FourBits => PixelFormats.Gray4,
            EightBits => PixelFormats.Gray8,
            SixteenBits => PixelFormats.Gray16,
            _ => null,
        };
    }

    /// <summary>Gets the format of a true color PNG image.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <param name="transparent">Whether the image has a transparent color.</param>
    /// <returns>The format, or null for an invalid depth.</returns>
    private static PixelFormat? PngTrueColorFormat(byte depth, bool transparent)
    {
        return transparent
            ? PngAlphaFormat(depth)
            : depth switch
            {
                EightBits => PixelFormats.Bgr24,
                SixteenBits => PixelFormats.Rgb48,
                _ => null,
            };
    }

    /// <summary>Gets the format of a palette PNG image.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <returns>The format, or null for an invalid depth.</returns>
    private static PixelFormat? PngIndexedFormat(byte depth) => depth switch
    {
        1 => PixelFormats.Indexed1,
        TwoBits => PixelFormats.Indexed2,
        FourBits => PixelFormats.Indexed4,
        EightBits => PixelFormats.Indexed8,
        _ => null,
    };

    /// <summary>Gets the format of a PNG image with an alpha channel.</summary>
    /// <param name="depth">The bit depth.</param>
    /// <returns>The straight alpha format, or null for an invalid depth.</returns>
    private static PixelFormat? PngAlphaFormat(byte depth) => depth switch
    {
        EightBits => PixelFormats.Bgra32,
        SixteenBits => PixelFormats.Rgba64,
        _ => null,
    };

    /// <summary>Builds the palette of a palette PNG image.</summary>
    /// <param name="palette">The data of the palette chunk.</param>
    /// <param name="transparency">The data of the transparency chunk, holding one opacity per leading entry.</param>
    /// <param name="depth">The bit depth, which limits the number of entries.</param>
    /// <returns>The palette, or null when the chunk is missing or damaged.</returns>
    private static BitmapPalette? PngPalette(ReadOnlySpan<byte> palette, ReadOnlySpan<byte> transparency, byte depth)
    {
        int count = palette.Length / PaletteEntrySize;
        if (count == 0 || palette.Length % PaletteEntrySize != 0 || count > 1 << depth)
        {
            return null;
        }

        var colors = new Color[count];
        for (int index = 0; index < colors.Length; index++)
        {
            int offset = index * PaletteEntrySize;
            byte alpha = index < transparency.Length ? transparency[index] : Opaque;
            colors[index] = Color.FromArgb(alpha, palette[offset], palette[offset + 1], palette[offset + BlueOffset]);
        }

        return new(colors);
    }
}
