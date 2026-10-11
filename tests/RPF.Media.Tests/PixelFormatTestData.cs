// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Builds bitmaps of every WPF pixel format for the format tests.</summary>
internal static class PixelFormatTestData
{
    /// <summary>The resolution of the test bitmaps.</summary>
    internal const double Dpi = 96;

    /// <summary>The names of every format that can hold pixels.</summary>
    private const string AllNameList =
        "Indexed1 Indexed2 Indexed4 Indexed8 BlackWhite Gray2 Gray4 Gray8 Gray16 Gray32Float Bgr555 Bgr565 Bgr101010 Bgr24 Rgb24 Bgr32 Bgra32 Pbgra32 Rgb48 Rgba64 Prgba64 " +
        "Rgb128Float Rgba128Float Prgba128Float Cmyk32";

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The multiplier of the byte pattern.</summary>
    private const int PatternStep = 37;

    /// <summary>The offset of the byte pattern.</summary>
    private const int PatternOffset = 11;

    /// <summary>The largest number of palette colours the tests use.</summary>
    private const int PaletteColors = 16;

    /// <summary>Gets the names of every format that can hold pixels.</summary>
    /// <returns>The names.</returns>
    internal static string[] AllNames() => AllNameList.Split(' ');

    /// <summary>Gets a pixel format by its WPF name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The format.</returns>
    internal static PixelFormat Format(string name) => (PixelFormat)new PixelFormatConverter().ConvertFromString(name)!;

    /// <summary>Gets the palette needed by a format, or null.</summary>
    /// <param name="format">The format.</param>
    /// <returns>A palette for indexed formats.</returns>
    internal static BitmapPalette? PaletteFor(PixelFormat format)
    {
        string name = format.ToString();
        if (!name.StartsWith("Indexed", StringComparison.Ordinal))
        {
            return null;
        }

        int count = Math.Min(1 << format.BitsPerPixel, PaletteColors);
        var colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            colors[i] = Color.FromRgb((byte)(i * PatternStep), (byte)(i * PatternOffset), (byte)(count - i));
        }

        return new(colors);
    }

    /// <summary>Gets the packed row length of a format.</summary>
    /// <param name="format">The format.</param>
    /// <param name="width">The width.</param>
    /// <returns>The length in bytes.</returns>
    internal static int RowBytes(PixelFormat format, int width) => ((width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;

    /// <summary>Creates a repeatable byte pattern.</summary>
    /// <param name="length">The length.</param>
    /// <param name="seed">The seed.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Pattern(int length, int seed)
    {
        byte[] bytes = new byte[length];
        for (int i = 0; i < length; i++)
        {
            bytes[i] = (byte)(((i + seed) * PatternStep) + PatternOffset);
        }

        return bytes;
    }

    /// <summary>Parses space separated hexadecimal bytes.</summary>
    /// <param name="hex">The text.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Hex(string hex)
    {
        string[] parts = hex.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Array.ConvertAll(parts, static part => byte.Parse(part, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
    }

    /// <summary>Parses space separated decimal bytes.</summary>
    /// <param name="decimals">The text.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Bytes(string decimals)
    {
        string[] parts = decimals.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Array.ConvertAll(parts, static part => byte.Parse(part, CultureInfo.InvariantCulture));
    }

    /// <summary>Parses space separated decimal numbers.</summary>
    /// <param name="decimals">The text.</param>
    /// <returns>The numbers.</returns>
    internal static int[] Ints(string decimals)
    {
        string[] parts = decimals.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Array.ConvertAll(parts, static part => int.Parse(part, CultureInfo.InvariantCulture));
    }

    /// <summary>Creates a bitmap from tightly packed rows.</summary>
    /// <param name="format">The format.</param>
    /// <param name="size">The width and height.</param>
    /// <param name="pixels">The packed pixels.</param>
    /// <param name="palette">The palette, or null to use the default for the format.</param>
    /// <returns>The bitmap.</returns>
    internal static BitmapSource Create(PixelFormat format, (int Width, int Height) size, byte[] pixels, BitmapPalette? palette = null) =>
        BitmapSource.Create(size.Width, size.Height, Dpi, Dpi, format, palette ?? PaletteFor(format), pixels, RowBytes(format, size.Width));

    /// <summary>Creates a one by one bitmap.</summary>
    /// <param name="format">The format.</param>
    /// <param name="pixel">The pixel bytes.</param>
    /// <returns>The bitmap.</returns>
    internal static BitmapSource One(PixelFormat format, byte[] pixel) => Create(format, (1, 1), pixel);

    /// <summary>Copies all pixels of a bitmap into packed rows.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The packed pixels.</returns>
    internal static byte[] Copy(BitmapSource bitmap)
    {
        int stride = RowBytes(bitmap.Format, bitmap.PixelWidth);
        byte[] result = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(result, stride, 0);
        return result;
    }

    /// <summary>Converts a bitmap with <see cref="FormatConvertedBitmap"/>.</summary>
    /// <param name="source">The source.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The destination palette.</param>
    /// <returns>The converted bitmap.</returns>
    internal static FormatConvertedBitmap Convert(BitmapSource source, PixelFormat format, BitmapPalette? palette = null) =>
        new(source, format, palette ?? PaletteFor(format), 0);

    /// <summary>Converts a bitmap and copies the resulting pixels.</summary>
    /// <param name="source">The source.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>The packed pixels.</returns>
    internal static byte[] ConvertBytes(BitmapSource source, PixelFormat format) => Copy(Convert(source, format));

    /// <summary>Clears the unused bits at the end of each row of a sub-byte format.</summary>
    /// <param name="packed">The packed rows.</param>
    /// <param name="format">The format.</param>
    /// <param name="width">The width.</param>
    /// <returns>A copy with zeroed padding bits.</returns>
    internal static byte[] ClearPadding(byte[] packed, PixelFormat format, int width)
    {
        byte[] result = (byte[])packed.Clone();
        int row = RowBytes(format, width);
        int used = (width * format.BitsPerPixel) % BitsPerByte;
        if (used == 0)
        {
            return result;
        }

        byte mask = (byte)(byte.MaxValue << (BitsPerByte - used));
        for (int i = row - 1; i < result.Length; i += row)
        {
            result[i] &= mask;
        }

        return result;
    }

    /// <summary>Compares copied pixels with expected decimal bytes.</summary>
    /// <param name="actual">The pixels.</param>
    /// <param name="expected">The expected bytes as decimal text.</param>
    /// <returns>True when equal.</returns>
    internal static bool Matches(byte[] actual, string expected) => actual.AsSpan().SequenceEqual(Bytes(expected));
}
