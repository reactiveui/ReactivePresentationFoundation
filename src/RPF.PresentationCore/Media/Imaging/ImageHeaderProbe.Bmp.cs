// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads the header of BMP images.</summary>
internal static partial class ImageHeaderProbe
{
    /// <summary>The size of the file header of a BMP image.</summary>
    private const int BmpFileHeaderSize = 14;

    /// <summary>The size of the bitmap info header of Windows.</summary>
    private const int BmpInfoHeaderSize = 40;

    /// <summary>The size of the info header that holds an alpha mask.</summary>
    private const int BmpAlphaHeaderSize = 56;

    /// <summary>The offset of the width of an info header.</summary>
    private const int InfoWidthOffset = 18;

    /// <summary>The offset of the height of an info header.</summary>
    private const int InfoHeightOffset = 22;

    /// <summary>The offset of the bits per pixel of an info header.</summary>
    private const int InfoBitsOffset = 28;

    /// <summary>The offset of the compression of an info header.</summary>
    private const int InfoCompressionOffset = 30;

    /// <summary>The offset of the horizontal density of an info header.</summary>
    private const int InfoXDensityOffset = 38;

    /// <summary>The offset of the vertical density of an info header.</summary>
    private const int InfoYDensityOffset = 42;

    /// <summary>The offset of the number of palette entries of an info header.</summary>
    private const int InfoColorsUsedOffset = 46;

    /// <summary>The size of a file with an info header.</summary>
    private const int InfoHeaderEnd = BmpFileHeaderSize + BmpInfoHeaderSize;

    /// <summary>The offset of the green mask that follows an info header with bit fields.</summary>
    private const int GreenMaskOffset = InfoHeaderEnd + sizeof(uint);

    /// <summary>The offset of the alpha mask that follows the color masks.</summary>
    private const int AlphaMaskOffset = InfoHeaderEnd + (3 * sizeof(uint));

    /// <summary>The compression of uncompressed pixels.</summary>
    private const uint Uncompressed = 0;

    /// <summary>The compression with bit fields for the color channels.</summary>
    private const uint BitFields = 3;

    /// <summary>The compression with bit fields for the color and alpha channels.</summary>
    private const uint AlphaBitFields = 6;

    /// <summary>The green mask of 565 pixels.</summary>
    private const uint Green565 = 0x07E0;

    /// <summary>The bits per pixel of indexed images of two colors.</summary>
    private const int BmpOneBit = 1;

    /// <summary>The bits per pixel of indexed images of sixteen colors.</summary>
    private const int BmpFourBits = 4;

    /// <summary>The bits per pixel of indexed images of 256 colors.</summary>
    private const int BmpEightBits = 8;

    /// <summary>The bits per pixel of 555 and 565 images.</summary>
    private const int BmpSixteenBits = 16;

    /// <summary>The bits per pixel of true color images.</summary>
    private const int BmpTwentyFourBits = 24;

    /// <summary>The bits per pixel of true color images with a padding or alpha byte.</summary>
    private const int BmpThirtyTwoBits = 32;

    /// <summary>The size of an entry of the color table of an info header.</summary>
    private const int ColorTableEntrySize = 4;

    /// <summary>The offset of the green sample within a color table entry.</summary>
    private const int TableGreen = 1;

    /// <summary>The offset of the red sample within a color table entry.</summary>
    private const int TableRed = 2;

    /// <summary>Reads the header of a BMP image.</summary>
    /// <param name="bmp">The encoded image, or its first bytes.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome; images with a core header, with run-length compression or with embedded JPEG or PNG data are left to the host.</returns>
    private static ImageHeaderStatus ReadBmp(ReadOnlySpan<byte> bmp, out ImageHeader? header)
    {
        header = null;
        if (bmp.Length < BmpFileHeaderSize + sizeof(uint))
        {
            return ImageHeaderStatus.NeedMore;
        }

        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(bmp[BmpFileHeaderSize..]);
        if (headerSize < BmpInfoHeaderSize)
        {
            return ImageHeaderStatus.Unsupported;
        }

        if (bmp.Length < InfoHeaderEnd)
        {
            return ImageHeaderStatus.NeedMore;
        }

        int width = BinaryPrimitives.ReadInt32LittleEndian(bmp[InfoWidthOffset..]);
        int height = BinaryPrimitives.ReadInt32LittleEndian(bmp[InfoHeightOffset..]);
        header = null;
        return width <= 0 || height == 0 || height == int.MinValue ? ImageHeaderStatus.Invalid : ReadBmpFormat(bmp, headerSize, width, Math.Abs(height), out header);
    }

    /// <summary>Reads the pixel format, palette and resolution of a BMP image with an info header.</summary>
    /// <param name="bmp">The encoded image, or its first bytes.</param>
    /// <param name="headerSize">The size of the info header.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadBmpFormat(ReadOnlySpan<byte> bmp, uint headerSize, int width, int height, out ImageHeader? header)
    {
        header = null;
        uint compression = BinaryPrimitives.ReadUInt32LittleEndian(bmp[InfoCompressionOffset..]);
        int bits = BinaryPrimitives.ReadUInt16LittleEndian(bmp[InfoBitsOffset..]);
        if (compression is not (Uncompressed or BitFields or AlphaBitFields))
        {
            return ImageHeaderStatus.Unsupported;
        }

        if (bits <= BmpEightBits)
        {
            return ReadIndexedBmp(bmp, headerSize, width, height, bits, out header);
        }

        if (bmp.Length < AlphaMaskOffset + sizeof(uint) && (compression != Uncompressed || headerSize >= BmpAlphaHeaderSize))
        {
            return ImageHeaderStatus.NeedMore;
        }

        if (TrueColorFormat(bmp, headerSize, compression, bits) is not { } format)
        {
            return ImageHeaderStatus.Unsupported;
        }

        header = BmpHeader(bmp, width, height, format, null);
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Reads the header of a BMP image with a color table.</summary>
    /// <param name="bmp">The encoded image, or its first bytes.</param>
    /// <param name="headerSize">The size of the info header.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="header">The header.</param>
    /// <returns>The outcome.</returns>
    private static ImageHeaderStatus ReadIndexedBmp(ReadOnlySpan<byte> bmp, uint headerSize, int width, int height, int bits, out ImageHeader? header)
    {
        header = null;
        if (IndexedBmpFormat(bits) is not { } format)
        {
            return ImageHeaderStatus.Unsupported;
        }

        long tableStart = BmpFileHeaderSize + (long)headerSize;
        long used = BinaryPrimitives.ReadUInt32LittleEndian(bmp[InfoColorsUsedOffset..]);
        long entries = used == 0 || used > 1L << bits ? 1L << bits : used;
        if (bmp.Length < tableStart + (entries * ColorTableEntrySize))
        {
            return ImageHeaderStatus.NeedMore;
        }

        var colors = new Color[entries];
        for (int index = 0; index < colors.Length; index++)
        {
            int at = (int)tableStart + (index * ColorTableEntrySize);
            colors[index] = Color.FromRgb(bmp[at + TableRed], bmp[at + TableGreen], bmp[at]);
        }

        header = BmpHeader(bmp, width, height, format, new(colors));
        return ImageHeaderStatus.Ready;
    }

    /// <summary>Gets the pixel format of a BMP image with a color table.</summary>
    /// <param name="bits">The bits per pixel.</param>
    /// <returns>The indexed format, or null for a depth that has no color table.</returns>
    private static PixelFormat? IndexedBmpFormat(int bits) => bits switch
    {
        BmpOneBit => PixelFormats.Indexed1,
        BmpFourBits => PixelFormats.Indexed4,
        BmpEightBits => PixelFormats.Indexed8,
        _ => null,
    };

    /// <summary>Tells whether a 32-bit BMP image declares an alpha channel.</summary>
    /// <param name="bmp">The encoded image, long enough to hold the masks.</param>
    /// <param name="headerSize">The size of the info header.</param>
    /// <param name="compression">The compression.</param>
    /// <returns>Whether the header has an alpha mask that is not empty.</returns>
    private static bool HasAlphaMask(ReadOnlySpan<byte> bmp, uint headerSize, uint compression) =>
        (compression == AlphaBitFields || (compression != Uncompressed && headerSize >= BmpAlphaHeaderSize)) && BinaryPrimitives.ReadUInt32LittleEndian(bmp[AlphaMaskOffset..]) != 0;

    /// <summary>Gets the pixel format of a BMP image without a color table.</summary>
    /// <param name="bmp">The encoded image, long enough to hold the masks when the compression has them.</param>
    /// <param name="headerSize">The size of the info header.</param>
    /// <param name="compression">The compression.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <returns>The format a Windows imaging codec reports, or null for an unsupported depth.</returns>
    private static PixelFormat? TrueColorFormat(ReadOnlySpan<byte> bmp, uint headerSize, uint compression, int bits)
    {
        bool masks = compression != Uncompressed;
        return bits switch
        {
            BmpSixteenBits => masks && BinaryPrimitives.ReadUInt32LittleEndian(bmp[GreenMaskOffset..]) == Green565 ? PixelFormats.Bgr565 : PixelFormats.Bgr555,
            BmpTwentyFourBits => PixelFormats.Bgr24,
            BmpThirtyTwoBits => HasAlphaMask(bmp, headerSize, compression) ? PixelFormats.Bgra32 : PixelFormats.Bgr32,
            _ => null,
        };
    }

    /// <summary>Creates the header of a BMP image with its resolution.</summary>
    /// <param name="bmp">The encoded image, which holds an info header.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="palette">The palette, or null.</param>
    /// <returns>The header.</returns>
    private static ImageHeader BmpHeader(ReadOnlySpan<byte> bmp, int width, int height, PixelFormat format, BitmapPalette? palette)
    {
        int x = BinaryPrimitives.ReadInt32LittleEndian(bmp[InfoXDensityOffset..]);
        int y = BinaryPrimitives.ReadInt32LittleEndian(bmp[InfoYDensityOffset..]);
        return x > 0 && y > 0
            ? new(width, height, format, palette, ToDpi(x), ToDpi(y), true)
            : new(width, height, format, palette, DefaultDpi, DefaultDpi, true);
    }
}
