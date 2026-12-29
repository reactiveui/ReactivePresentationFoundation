// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Converts through the shared float codec.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <summary>Gets whether the destination is produced by the shared float codec rather than a measured WIC table.</summary>
    /// <param name="format">The destination format.</param>
    /// <returns>True for the formats beyond the original conversion set.</returns>
    private static bool IsCodecDestination(PixelFormat format) =>
        format.Id is PixelFormatId.Bgr555 or PixelFormatId.Bgr565 or PixelFormatId.Bgr101010 or PixelFormatId.Gray16 or PixelFormatId.Prgba64 or PixelFormatId.Cmyk32 or
            PixelFormatId.Gray32Float or PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Gets whether a destination is written from eight-bit BGRA, as WIC converts into 15-bit, 16-bit and CMYK formats from its BGRA canonical form.</summary>
    /// <param name="format">The destination format.</param>
    /// <returns>True for the destinations converted from eight-bit BGRA.</returns>
    private static bool IsEightBitDestination(PixelFormat format) => format.Id is PixelFormatId.Bgr555 or PixelFormatId.Bgr565 or PixelFormatId.Cmyk32;

    /// <summary>Gets whether a source keeps more than eight bits per channel and must be read natively.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>True for the wide and floating-point sources.</returns>
    private static bool IsWideSource(PixelFormat format) =>
        format.Id is PixelFormatId.Gray16 or PixelFormatId.Rgb48 or PixelFormatId.Rgba64 or PixelFormatId.Prgba64 or PixelFormatId.Bgr101010 or
            PixelFormatId.Gray32Float or PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Gets whether a source needs the float codec to reach 16-bit RGB destinations without losing precision.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <returns>True for sources that the earlier 16-bit routines do not carry.</returns>
    private static bool IsPreciseSource(BitmapSource source) =>
        ((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels &&
        source.Format.Id is PixelFormatId.Prgba64 or PixelFormatId.Bgr101010 or PixelFormatId.Gray32Float or PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Gets whether the shared codec converts the source to the destination.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>True when the codec path applies.</returns>
    private static bool UsesCodec(BitmapSource source, PixelFormat format) =>
        IsCodecDestination(format) || ((format == PixelFormats.Rgb48 || format == PixelFormats.Rgba64) && IsPreciseSource(source));

    /// <summary>Turns straight BGRA pixels into a destination that keeps eight-bit channels directly.</summary>
    /// <param name="pixels">The straight BGRA pixels, modified in place for premultiplied output.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>The packed destination pixels.</returns>
    private static byte[] FinishDirectFormat(byte[] pixels, PixelFormat format)
    {
        if (format == PixelFormats.Pbgra32)
        {
            ColorConvertedBitmap.Premultiply(pixels);
        }

        return format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24 ? PackThreeChannels(pixels, format == PixelFormats.Rgb24) : pixels;
    }

    /// <summary>Converts to a wide destination through the codec or the measured routines.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The packed destination pixels.</returns>
    private static byte[] GetWideOrCodecPixels(BitmapSource source, PixelFormat format, int width, int height) =>
        UsesCodec(source, format) ? ConvertWithCodec(source, format, width, height) : GetWideDestinationPixels(source, format, width, height);

    /// <summary>Converts through the shared codec.</summary>
    /// <remarks>
    /// Sources with eight bits per channel and every destination of the eight-bit class go through straight eight-bit BGRA, WIC's canonical form for integer formats.
    /// Wide and floating-point sources are read natively into the float intermediate, which holds their samples exactly.
    /// </remarks>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The packed destination pixels.</returns>
    private static byte[] ConvertWithCodec(BitmapSource source, PixelFormat format, int width, int height)
    {
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (available.HasBgra32Pixels && !IsEightBitDestination(format) && IsWideSource(source.Format))
        {
            int stride = PixelRowCodec.RowBytes(width, source.Format);
            byte[] native = new byte[checked(stride * height)];
            source.CopyPixels(native, stride, 0);
            return PixelRowCodec.Convert(native, source.Format, format, (width, height), null);
        }

        byte[] pixels = GetFormatConversionPixels(source, width, height);
        return format == PixelFormats.Cmyk32 && OperatingSystem.IsWindows() &&
            RPF.Presentation.Native.WicCmykConversion.TryConvert(pixels, width, true, out var cmyk)
            ? cmyk
            : PixelRowCodec.Convert(pixels, PixelFormats.Bgra32, format, (width, height), null);
    }
}

#nullable restore annotations
