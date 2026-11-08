// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Creates format-converted bitmap snapshots.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <summary>Validates palettes required by indexed destination formats.</summary>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The requested palette.</param>
    private static void ValidatePalette(PixelFormat format, BitmapPalette palette)
    {
        bool indexed = format == PixelFormats.Indexed1 || format == PixelFormats.Indexed2 || format == PixelFormats.Indexed4 || format == PixelFormats.Indexed8;
        if (indexed && palette is null)
        {
            throw new InvalidOperationException("An indexed pixel format requires a palette.");
        }

        if (!indexed || palette.Colors.Count <= (1 << format.BitsPerPixel))
        {
            return;
        }

        throw new InvalidOperationException("The palette has too many colors for the pixel format.");
    }

    /// <summary>Creates a converted snapshot in the supported destination formats.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="palette">The destination palette.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <returns>The converted snapshot.</returns>
    private static BitmapSource ConvertSnapshot(BitmapSource source, PixelFormat format, BitmapPalette palette, double alphaThreshold)
    {
        const int MaximumThreshold = 100;
        if (alphaThreshold < 0 || alphaThreshold > MaximumThreshold)
        {
            throw new ArgumentException("The alpha threshold must be between 0 and 100.");
        }

        if (!IsSupportedFormat(format) && !IsSameGrayFormat(source, format))
        {
            throw new NotSupportedException("Pixel format not supported.");
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        byte[] pixels = GetDestinationPixels(source, format, width, height);
        int stride = RowBytes(width, format);
        return BitmapSource.Create(width, height, source.DpiX, source.DpiY, format, palette, pixels, stride);
    }

    /// <summary>Checks which destination formats can be represented by this converter.</summary>
    /// <param name="format">The requested format.</param>
    /// <returns>Whether conversion is supported.</returns>
    private static bool IsSupportedFormat(PixelFormat format) => format == PixelFormats.Bgra32 || format == PixelFormats.Pbgra32 ||
        format == PixelFormats.Bgr32 || format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24 || format == PixelFormats.Gray8;

    /// <summary>Checks whether an existing native grayscale snapshot can be copied unchanged.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>Whether the source already has the requested grayscale format.</returns>
    private static bool IsSameGrayFormat(BitmapSource source, PixelFormat format) =>
        (format == PixelFormats.Gray8 || RawBitmapConversion.IsPackedGray(format)) &&
        ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels && source.Format == format;

    /// <summary>Converts source pixels into the requested storage layout.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    /// <returns>Owned destination bytes.</returns>
    private static byte[] GetDestinationPixels(BitmapSource source, PixelFormat format, int width, int height)
    {
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (available.HasBgra32Pixels && source.Format == format)
        {
            int stride = RowBytes(width, format);
            var native = new byte[checked(stride * height)];
            source.CopyPixels(native, stride, 0);
            return native;
        }

        byte[] pixels = ColorConvertedBitmap.GetStraightPixels(source, width, height);
        if (format == PixelFormats.Gray8)
        {
            return GrayBitmapConversion.ToGray8(pixels);
        }

        if (format == PixelFormats.Pbgra32)
        {
            ColorConvertedBitmap.Premultiply(pixels);
        }

        return format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24 ? PackThreeChannels(pixels, format == PixelFormats.Rgb24) : pixels;
    }

    /// <summary>Gets the number of bytes required for a destination row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>The minimum stride.</returns>
    private static int RowBytes(int width, PixelFormat format)
    {
        const int BitsPerByte = 8;
        return checked((int)((((long)width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte));
    }

    /// <summary>Packs straight BGRA channels into an opaque three-channel format.</summary>
    /// <param name="pixels">The source BGRA pixels.</param>
    /// <param name="rgb">Whether red precedes blue.</param>
    /// <returns>The packed output.</returns>
    private static byte[] PackThreeChannels(byte[] pixels, bool rgb)
    {
        const int SourceChannels = 4;
        const int DestinationChannels = 3;
        const int RedOffset = 2;
        byte[] result = new byte[checked((pixels.Length / SourceChannels) * DestinationChannels)];
        for (int source = 0, destination = 0; source < pixels.Length; source += SourceChannels, destination += DestinationChannels)
        {
            result[destination] = pixels[source + (rgb ? RedOffset : 0)];
            result[destination + 1] = pixels[source + 1];
            result[destination + RedOffset] = pixels[source + (rgb ? 0 : RedOffset)];
        }

        return result;
    }
}

#nullable restore annotations
