// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Media.Imaging;

/// <summary>Converts the BGRA pixels that an image host decodes to the pixel format that a Windows imaging codec reports for the image.</summary>
internal static class NativeFormatConversion
{
    /// <summary>The number of bytes of a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of bits of a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The largest value of a byte sample.</summary>
    private const int MaximumSample = byte.MaxValue;

    /// <summary>The value added before a division by the largest sample, which rounds to the nearest level.</summary>
    private const int RoundingOffset = MaximumSample / 2;

    /// <summary>The offset of the green sample of a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red sample of a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha sample of a BGRA pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The bit position of the alpha channel of a packed color.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bit position of the red channel of a packed color.</summary>
    private const int RedShift = 16;

    /// <summary>The bit position of the green channel of a packed color.</summary>
    private const int GreenShift = 8;

    /// <summary>Tells whether a format is one that an image host reports when it hands over BGRA pixels of an image.</summary>
    /// <param name="format">The format of the decoded snapshot.</param>
    /// <returns>True for <c>Bgra32</c> and <c>Bgr32</c>.</returns>
    internal static bool IsHostFormat(PixelFormat format) => format == PixelFormats.Bgra32 || format == PixelFormats.Bgr32;

    /// <summary>Converts a decoded image to a pixel format.</summary>
    /// <param name="image">The decoded image.</param>
    /// <param name="target">The pixel format of the result.</param>
    /// <param name="palette">The palette of an indexed target.</param>
    /// <returns>The converted frozen image, or <paramref name="image"/> when it has the format already, has no pixels or cannot be converted.</returns>
    internal static BitmapSource ToFormat(BitmapSource image, PixelFormat target, BitmapPalette? palette)
    {
        if (!((IBgraBitmapPixels)image).HasBgra32Pixels || image.Format == target)
        {
            return image;
        }

        var converted = Create(image, target, palette);
        if (converted is null)
        {
            return image;
        }

        converted.Freeze();
        return converted;
    }

    /// <summary>Creates the image in the format.</summary>
    /// <param name="image">The decoded image.</param>
    /// <param name="target">The pixel format of the result.</param>
    /// <param name="palette">The palette of an indexed target.</param>
    /// <returns>The converted image, or null when it cannot be converted.</returns>
    private static BitmapSource? Create(BitmapSource image, PixelFormat target, BitmapPalette? palette)
    {
        if (IsGray(target))
        {
            return ToGray(image, target);
        }

        return IsIndexed(target) ? ToIndexed(image, target, palette) : ToOtherFormat(image, target);
    }

    /// <summary>Tells whether a format stores one gray sample per pixel in at most eight bits.</summary>
    /// <param name="format">The format.</param>
    /// <returns>Whether the format is black and white, <c>Gray2</c>, <c>Gray4</c> or <c>Gray8</c>.</returns>
    private static bool IsGray(PixelFormat format) => format == PixelFormats.BlackWhite || format == PixelFormats.Gray2 || format == PixelFormats.Gray4 || format == PixelFormats.Gray8;

    /// <summary>Tells whether a format stores palette indices.</summary>
    /// <param name="format">The format.</param>
    /// <returns>Whether the format is one of the indexed formats.</returns>
    private static bool IsIndexed(PixelFormat format) => format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 || format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8;

    /// <summary>Converts through the format converter.</summary>
    /// <param name="image">The decoded image.</param>
    /// <param name="target">The pixel format of the result.</param>
    /// <returns>The converted image, or null when the converter does not support the format.</returns>
    private static FormatConvertedBitmap? ToOtherFormat(BitmapSource image, PixelFormat target)
    {
        try
        {
            return new(image, target, null, 0);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Packs the gray level of the pixels, which an image host fills with the gray value in every color channel.</summary>
    /// <param name="image">The decoded image.</param>
    /// <param name="target">The gray format.</param>
    /// <returns>The packed image.</returns>
    private static BitmapSource ToGray(BitmapSource image, PixelFormat target)
    {
        int bits = target.BitsPerPixel;
        int maximum = (1 << bits) - 1;
        var bgra = ReadBgra(image);
        int width = image.PixelWidth;
        int stride = RowBytes(width, bits);
        var packed = new byte[stride * image.PixelHeight];
        for (int y = 0; y < image.PixelHeight; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int level = ((bgra[((y * width) + x) * BytesPerPixel] * maximum) + RoundingOffset) / MaximumSample;
                Store(packed, y * stride, x, bits, level);
            }
        }

        return BitmapSource.Create(width, image.PixelHeight, image.DpiX, image.DpiY, target, null, packed, stride);
    }

    /// <summary>Replaces each pixel by the index of its color in a palette.</summary>
    /// <param name="image">The decoded image.</param>
    /// <param name="target">The indexed format.</param>
    /// <param name="palette">The palette, whose colors were the source of the pixels.</param>
    /// <returns>The indexed image, or null when there is no palette.</returns>
    private static BitmapSource? ToIndexed(BitmapSource image, PixelFormat target, BitmapPalette? palette)
    {
        if (palette is null || palette.Colors.Count == 0)
        {
            return null;
        }

        int bits = target.BitsPerPixel;
        var colors = PackColors(palette);
        var exact = new Dictionary<uint, byte>(colors.Length);
        for (int index = 0; index < colors.Length; index++)
        {
            _ = exact.TryAdd(colors[index], (byte)index);
        }

        var bgra = ReadBgra(image);
        int width = image.PixelWidth;
        int stride = RowBytes(width, bits);
        var packed = new byte[stride * image.PixelHeight];
        for (int y = 0; y < image.PixelHeight; y++)
        {
            for (int x = 0; x < width; x++)
            {
                uint color = PackPixel(bgra, ((y * width) + x) * BytesPerPixel);
                int index = exact.TryGetValue(color, out byte found) ? found : Nearest(colors, color);
                Store(packed, y * stride, x, bits, index);
            }
        }

        return BitmapSource.Create(width, image.PixelHeight, image.DpiX, image.DpiY, target, palette, packed, stride);
    }

    /// <summary>Reads the BGRA pixels of an image.</summary>
    /// <param name="image">The image.</param>
    /// <returns>The tightly packed pixels.</returns>
    private static byte[] ReadBgra(BitmapSource image)
    {
        var bgra = new byte[checked(image.PixelWidth * image.PixelHeight * BytesPerPixel)];
        ((IBgraBitmapPixels)image).CopyBgra32Pixels(bgra);
        return bgra;
    }

    /// <summary>Gets the number of bytes of a packed row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <returns>The row size.</returns>
    private static int RowBytes(int width, int bits) => ((width * bits) + BitsPerByte - 1) / BitsPerByte;

    /// <summary>Stores a sample of at most eight bits in a packed row, the first pixel in the high bits.</summary>
    /// <param name="packed">The packed pixels.</param>
    /// <param name="rowStart">The offset of the row.</param>
    /// <param name="x">The column.</param>
    /// <param name="bits">The bits per pixel.</param>
    /// <param name="value">The sample.</param>
    private static void Store(byte[] packed, int rowStart, int x, int bits, int value)
    {
        int bitOffset = x * bits;
        int shift = BitsPerByte - bits - (bitOffset % BitsPerByte);
        packed[rowStart + (bitOffset / BitsPerByte)] |= (byte)(value << shift);
    }

    /// <summary>Packs the colors of a palette as straight alpha ARGB values.</summary>
    /// <param name="palette">The palette.</param>
    /// <returns>The packed colors.</returns>
    private static uint[] PackColors(BitmapPalette palette)
    {
        var source = palette.Colors;
        var colors = new uint[source.Count];
        for (int index = 0; index < colors.Length; index++)
        {
            var color = source[index];
            colors[index] = ((uint)color.A << AlphaShift) | ((uint)color.R << RedShift) | ((uint)color.G << GreenShift) | color.B;
        }

        return colors;
    }

    /// <summary>Packs one BGRA pixel as an ARGB value.</summary>
    /// <param name="bgra">The pixels.</param>
    /// <param name="offset">The offset of the pixel.</param>
    /// <returns>The packed color.</returns>
    private static uint PackPixel(byte[] bgra, int offset) =>
        ((uint)bgra[offset + AlphaOffset] << AlphaShift) | ((uint)bgra[offset + RedOffset] << RedShift) | ((uint)bgra[offset + GreenOffset] << GreenShift) | bgra[offset];

    /// <summary>Finds the palette entry closest to a color.</summary>
    /// <param name="colors">The packed colors of the palette.</param>
    /// <param name="color">The packed color.</param>
    /// <returns>The index of the entry with the smallest squared channel distance.</returns>
    private static int Nearest(uint[] colors, uint color)
    {
        int best = 0;
        long bestDistance = long.MaxValue;
        for (int index = 0; index < colors.Length; index++)
        {
            long distance = Distance(colors[index], color);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = index;
            }
        }

        return best;
    }

    /// <summary>Gets the squared distance of two packed colors over their four channels.</summary>
    /// <param name="first">The first color.</param>
    /// <param name="second">The second color.</param>
    /// <returns>The sum of the squared channel differences.</returns>
    private static long Distance(uint first, uint second)
    {
        long sum = 0;
        for (int shift = 0; shift < AlphaShift + BitsPerByte; shift += BitsPerByte)
        {
            long difference = (long)((first >> shift) & MaximumSample) - ((second >> shift) & MaximumSample);
            sum += difference * difference;
        }

        return sum;
    }
}
