// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Chooses the pixel format a cached bitmap uses when its creation options do not preserve the source format.</summary>
public sealed partial class CachedBitmap
{
    /// <summary>The number of bits of a sixteen-bit pixel.</summary>
    private const int SixteenBits = 16;

    /// <summary>The number of bits of an eight-bit pixel.</summary>
    private const int EightBits = 8;

    /// <summary>The number of bits of a four-bit pixel.</summary>
    private const int FourBits = 4;

    /// <summary>The number of bits of a two-bit pixel.</summary>
    private const int TwoBits = 2;

    /// <summary>Gets whether the format can be used by the renderer without conversion.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True for the thirteen rendering formats of WPF.</returns>
    internal static bool IsRenderingFormat(PixelFormat format) =>
        format.Id is PixelFormatId.Bgr555 or PixelFormatId.Bgr565 or PixelFormatId.Bgr32 or PixelFormatId.Bgra32 or PixelFormatId.Pbgra32 || IsPaletteOrGrayRenderingFormat(format);

    /// <summary>Gets the rendering format closest to a format, as WPF's <c>GetClosestDUCEFormat</c> does.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>The format a cached bitmap converts to.</returns>
    internal static PixelFormat GetClosestRenderingFormat(PixelFormat format)
    {
        if (IsRenderingFormat(format))
        {
            return format;
        }

        int bits = format.BitsPerPixel;
        if (bits <= EightBits)
        {
            return IndexedFormat(bits);
        }

        if (bits <= SixteenBits && format != PixelFormats.Gray16)
        {
            return PixelFormats.Bgr555;
        }

        return PixelRowCodec.HasAlpha(format) ? PixelFormats.Pbgra32 : PixelFormats.Bgr32;
    }

    /// <summary>Converts a bitmap to the closest rendering format when its own format is not one.</summary>
    /// <param name="source">The bitmap with raw pixels, or an encoded bitmap whose native format is unknown.</param>
    /// <returns>The source itself when no conversion applies, otherwise the converted bitmap.</returns>
    internal static BitmapSource ToRenderingFormat(BitmapSource source)
    {
        if (!((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels)
        {
            return source;
        }

        PixelFormat format = source.Format;
        return IsRenderingFormat(format) ? source : new FormatConvertedBitmap(source, GetClosestRenderingFormat(format), null, 0);
    }

    /// <summary>Gets whether the format is one of the indexed and gray rendering formats.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>True for the indexed, black and white and gray formats the renderer accepts.</returns>
    private static bool IsPaletteOrGrayRenderingFormat(PixelFormat format) =>
        format.Id is PixelFormatId.Indexed1 or PixelFormatId.BlackWhite or PixelFormatId.Indexed2 or PixelFormatId.Gray2 or PixelFormatId.Indexed4 or PixelFormatId.Gray4 or
            PixelFormatId.Indexed8 or PixelFormatId.Gray8;

    /// <summary>Gets the indexed format that holds a pixel of at most the given number of bits.</summary>
    /// <param name="bits">The bits per pixel, at most eight.</param>
    /// <returns>The indexed format.</returns>
    private static PixelFormat IndexedFormat(int bits) => bits switch
    {
        <= 1 => PixelFormats.Indexed1,
        <= TwoBits => PixelFormats.Indexed2,
        <= FourBits => PixelFormats.Indexed4,
        _ => PixelFormats.Indexed8,
    };
}
