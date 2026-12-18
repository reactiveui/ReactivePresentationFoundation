// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts the pixels of a JPEG XR container format to the nearest WPF pixel format.</summary>
/// <remarks>
/// WPF returns the JPEG XR formats it has no <see cref="PixelFormats"/> member for as extended pixel formats, which RPF does not model. Those formats are
/// converted: 32 bits per pixel RGB orders to BGR, fixed point and half float samples to the float formats, RGBE to <see cref="PixelFormats.Rgb128Float"/>
/// and the wide and alpha CMYK formats to <see cref="PixelFormats.Cmyk32"/>.
/// </remarks>
internal static class JpegXrPixelConversion
{
    /// <summary>The bits per pixel of the 24-bit formats.</summary>
    private const int Bits24 = 24;

    /// <summary>The bits per pixel of the 32-bit formats.</summary>
    private const int Bits32 = 32;

    /// <summary>The bits per pixel of the 96-bit float format.</summary>
    private const int Bits96 = 96;

    /// <summary>The scale of the 16-bit fixed point samples, which have 13 fractional bits.</summary>
    private const float Fixed16Scale = 1F / (1 << 13);

    /// <summary>The scale of the 32-bit fixed point samples, which have 24 fractional bits.</summary>
    private const float Fixed32Scale = 1F / (1 << 24);

    /// <summary>The exponent bias of RGBE samples, including the eight mantissa bits.</summary>
    private const int RgbeBias = 136;

    /// <summary>The number of channels of a color pixel with alpha.</summary>
    private const int ColorAlphaChannels = 4;

    /// <summary>The number of channels of a color pixel.</summary>
    private const int ColorChannels = 3;

    /// <summary>The size of a float sample.</summary>
    private const int FloatSize = sizeof(float);

    /// <summary>The position of the exponent of an RGBE pixel.</summary>
    private const int ExponentPosition = 3;

    /// <summary>The position of the third channel of a pixel, which trades places with the first.</summary>
    private const int ThirdPosition = 2;

    /// <summary>The conversions of the container formats.</summary>
    private enum ConversionKind
    {
        /// <summary>The pixels are copied.</summary>
        Copy,

        /// <summary>The red and blue samples are swapped.</summary>
        SwapRedBlue,

        /// <summary>The samples are converted to float.</summary>
        Float,

        /// <summary>The RGBE pixels are converted to float.</summary>
        Rgbe,

        /// <summary>The CMYK pixels are reduced to 32 bits.</summary>
        Cmyk,
    }

    /// <summary>Returns the WPF pixel format a container format is decoded to.</summary>
    /// <param name="format">The container format.</param>
    /// <returns>The pixel format.</returns>
    internal static PixelFormat Target(JpegXrNativeFormat format) => format.BitDepth switch
    {
        JpegXrBitDepth.Bits1 => PixelFormats.BlackWhite,
        JpegXrBitDepth.Bits5 => PixelFormats.Bgr555,
        JpegXrBitDepth.Bits565 => PixelFormats.Bgr565,
        JpegXrBitDepth.Bits10 => PixelFormats.Bgr101010,
        _ => format.ColorFormat switch
        {
            JpegXrColorFormat.Cmyk => PixelFormats.Cmyk32,
            JpegXrColorFormat.Rgbe => PixelFormats.Rgb128Float,
            JpegXrColorFormat.YOnly => GrayTarget(format.BitDepth),
            _ => ColorTarget(format),
        },
    };

    /// <summary>Returns whether the pixels of a container format are written to the target format unchanged.</summary>
    /// <param name="format">The container format.</param>
    /// <returns><see langword="true"/> when no conversion is needed.</returns>
    internal static bool IsDirect(JpegXrNativeFormat format) => Kind(format) == ConversionKind.Copy;

    /// <summary>Converts one row of pixels.</summary>
    /// <param name="format">The container format.</param>
    /// <param name="source">The row in the container format.</param>
    /// <param name="target">The row in the target format.</param>
    /// <param name="width">The number of pixels.</param>
    internal static void ConvertRow(JpegXrNativeFormat format, ReadOnlySpan<byte> source, Span<byte> target, int width)
    {
        var kind = Kind(format);
        if (kind == ConversionKind.SwapRedBlue)
        {
            SwapRedBlue(source, target, width);
        }
        else if (kind == ConversionKind.Float)
        {
            ToFloat(format, source, target, width);
        }
        else if (kind == ConversionKind.Rgbe)
        {
            FromRgbe(source, target, width);
        }
        else if (kind == ConversionKind.Cmyk)
        {
            ToCmyk32(format, source, target, width);
        }
        else
        {
            source[..format.RowSize(width)].CopyTo(target);
        }
    }

    /// <summary>Returns the WPF pixel format of a gray container format.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <returns>The pixel format.</returns>
    private static PixelFormat GrayTarget(JpegXrBitDepth bitDepth) => bitDepth switch
    {
        JpegXrBitDepth.Bits8 => PixelFormats.Gray8,
        JpegXrBitDepth.Bits16 => PixelFormats.Gray16,
        _ => PixelFormats.Gray32Float,
    };

    /// <summary>Returns the WPF pixel format of a color container format by its alpha channel.</summary>
    /// <param name="format">The container format.</param>
    /// <param name="opaque">The pixel format without alpha.</param>
    /// <param name="premultiplied">The pixel format with premultiplied alpha.</param>
    /// <param name="straight">The pixel format with straight alpha.</param>
    /// <returns>The pixel format.</returns>
    private static PixelFormat AlphaTarget(JpegXrNativeFormat format, PixelFormat opaque, PixelFormat premultiplied, PixelFormat straight)
    {
        if (!format.HasAlpha)
        {
            return opaque;
        }

        return format.Premultiplied ? premultiplied : straight;
    }

    /// <summary>Returns the WPF pixel format of a color container format.</summary>
    /// <param name="format">The container format.</param>
    /// <returns>The pixel format.</returns>
    private static PixelFormat ColorTarget(JpegXrNativeFormat format)
    {
        if (format.BitDepth == JpegXrBitDepth.Bits8 && format.BitsPerPixel == Bits24)
        {
            return format.Bgr ? PixelFormats.Bgr24 : PixelFormats.Rgb24;
        }

        return format.BitDepth switch
        {
            JpegXrBitDepth.Bits8 => AlphaTarget(format, PixelFormats.Bgr32, PixelFormats.Pbgra32, PixelFormats.Bgra32),
            JpegXrBitDepth.Bits16 => AlphaTarget(format, PixelFormats.Rgb48, PixelFormats.Prgba64, PixelFormats.Rgba64),
            _ => AlphaTarget(format, PixelFormats.Rgb128Float, PixelFormats.Prgba128Float, PixelFormats.Rgba128Float),
        };
    }

    /// <summary>Returns the conversion a container format needs.</summary>
    /// <param name="format">The container format.</param>
    /// <returns>The conversion.</returns>
    private static ConversionKind Kind(JpegXrNativeFormat format) => format.ColorFormat switch
    {
        JpegXrColorFormat.Rgbe => ConversionKind.Rgbe,
        JpegXrColorFormat.Cmyk => format.BitsPerPixel == Bits32 ? ConversionKind.Copy : ConversionKind.Cmyk,
        _ => SampleKind(format),
    };

    /// <summary>Returns the conversion a container format that is not RGBE or CMYK needs.</summary>
    /// <param name="format">The container format.</param>
    /// <returns>The conversion.</returns>
    private static ConversionKind SampleKind(JpegXrNativeFormat format) => format.BitDepth switch
    {
        JpegXrBitDepth.Bits16Signed or JpegXrBitDepth.Bits16Float or JpegXrBitDepth.Bits32Signed => ConversionKind.Float,
        JpegXrBitDepth.Bits32Float when format.BitsPerPixel == Bits96 => ConversionKind.Float,
        JpegXrBitDepth.Bits8 when HasRgbOrder(format) => ConversionKind.SwapRedBlue,
        _ => ConversionKind.Copy,
    };

    /// <summary>Returns whether a container format stores 32-bit pixels in red, green, blue order.</summary>
    /// <param name="format">The container format.</param>
    /// <returns><see langword="true"/> for the 32-bit RGB orders.</returns>
    private static bool HasRgbOrder(JpegXrNativeFormat format) =>
        format.ColorFormat == JpegXrColorFormat.Rgb && format.BitsPerPixel == Bits32 && !format.Bgr;

    /// <summary>Swaps the red and blue samples of 32 bits per pixel RGB pixels.</summary>
    /// <param name="source">The source row.</param>
    /// <param name="target">The target row.</param>
    /// <param name="width">The number of pixels.</param>
    private static void SwapRedBlue(ReadOnlySpan<byte> source, Span<byte> target, int width)
    {
        for (var x = 0; x < width; x++)
        {
            var i = x * ColorAlphaChannels;
            target[i] = source[i + ThirdPosition];
            target[i + 1] = source[i + 1];
            target[i + ThirdPosition] = source[i];
            target[i + ExponentPosition] = source[i + ExponentPosition];
        }
    }

    /// <summary>Converts fixed point, half float and 96 bits per pixel float pixels to float pixels.</summary>
    /// <param name="format">The container format.</param>
    /// <param name="source">The source row.</param>
    /// <param name="target">The target row.</param>
    /// <param name="width">The number of pixels.</param>
    private static void ToFloat(JpegXrNativeFormat format, ReadOnlySpan<byte> source, Span<byte> target, int width)
    {
        var gray = format.ColorFormat == JpegXrColorFormat.YOnly;
        var channels = format.HasAlpha ? ColorAlphaChannels : ColorChannels;
        if (gray)
        {
            channels = 1;
        }

        var targetPixel = (gray ? 1 : ColorAlphaChannels) * FloatSize;
        var size = format.ElementSize;
        var sourcePixel = format.PixelSize;
        for (var x = 0; x < width; x++)
        {
            for (var ch = 0; ch < channels; ch++)
            {
                var value = ReadFloat(format.BitDepth, source[((x * sourcePixel) + (ch * size))..]);
                BinaryPrimitives.WriteSingleLittleEndian(target[((x * targetPixel) + (ch * FloatSize))..], value);
            }
        }
    }

    /// <summary>Reads one sample as a float.</summary>
    /// <param name="bitDepth">The sample format.</param>
    /// <param name="source">The sample.</param>
    /// <returns>The value.</returns>
    private static float ReadFloat(JpegXrBitDepth bitDepth, ReadOnlySpan<byte> source) => bitDepth switch
    {
        JpegXrBitDepth.Bits16Signed => BinaryPrimitives.ReadInt16LittleEndian(source) * Fixed16Scale,
        JpegXrBitDepth.Bits16Float => (float)BinaryPrimitives.ReadHalfLittleEndian(source),
        JpegXrBitDepth.Bits32Signed => BinaryPrimitives.ReadInt32LittleEndian(source) * Fixed32Scale,
        _ => BinaryPrimitives.ReadSingleLittleEndian(source),
    };

    /// <summary>Converts RGBE pixels to float pixels.</summary>
    /// <param name="source">The source row.</param>
    /// <param name="target">The target row.</param>
    /// <param name="width">The number of pixels.</param>
    private static void FromRgbe(ReadOnlySpan<byte> source, Span<byte> target, int width)
    {
        const int TargetPixel = ColorAlphaChannels * FloatSize;
        for (var x = 0; x < width; x++)
        {
            var pixel = source.Slice(x * ColorAlphaChannels, ColorAlphaChannels);
            var exponent = pixel[ExponentPosition];
            var scale = exponent == 0 ? 0F : MathF.ScaleB(1F, exponent - RgbeBias);
            var row = target.Slice(x * TargetPixel, TargetPixel);
            for (var ch = 0; ch < ColorChannels; ch++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(row[(ch * FloatSize)..], pixel[ch] * scale);
            }
        }
    }

    /// <summary>Converts the alpha and 16-bit CMYK pixels to 32 bits per pixel CMYK.</summary>
    /// <param name="format">The container format.</param>
    /// <param name="source">The source row.</param>
    /// <param name="target">The target row.</param>
    /// <param name="width">The number of pixels.</param>
    private static void ToCmyk32(JpegXrNativeFormat format, ReadOnlySpan<byte> source, Span<byte> target, int width)
    {
        var size = format.ElementSize;
        var pixel = format.PixelSize;
        var high = size - 1;
        for (var x = 0; x < width; x++)
        {
            for (var ch = 0; ch < ColorAlphaChannels; ch++)
            {
                target[(x * ColorAlphaChannels) + ch] = source[(x * pixel) + (ch * size) + high];
            }
        }
    }
}
