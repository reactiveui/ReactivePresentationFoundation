// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts the pixel formats beyond the original raw storage set to straight-alpha BGRA.</summary>
internal static partial class RawBitmapConversion
{
    /// <summary>The number of bits to shift a 16-bit sample down to eight bits.</summary>
    private const int WordToByteShift = 8;

    /// <summary>The largest 16-bit sample.</summary>
    private const int WordMax = 65_535;

    /// <summary>The five-bit mask.</summary>
    private const int FiveBits = 0x1F;

    /// <summary>The shift of green in a 15-bit pixel.</summary>
    private const int Green555Shift = 5;

    /// <summary>The shift of red in a 15-bit pixel.</summary>
    private const int Red555Shift = 10;

    /// <summary>The ten-bit mask.</summary>
    private const int TenBits = 0x3FF;

    /// <summary>The shift of green in a 30-bit pixel.</summary>
    private const int Green101010Shift = 10;

    /// <summary>The shift of red in a 30-bit pixel.</summary>
    private const int Red101010Shift = 20;

    /// <summary>The shift that widens ten bits to sixteen.</summary>
    private const int TenToSixteenShift = 6;

    /// <summary>The shift that completes the widening of ten bits to sixteen.</summary>
    private const int TenToSixteenFill = 4;

    /// <summary>The bytes per 64-bit pixel.</summary>
    private const int Wide64Size = 8;

    /// <summary>The offset of the first alpha byte in a 64-bit pixel.</summary>
    private const int Rgba64AlphaOffset = 6;

    /// <summary>The offset of the second colour channel in a 64-bit pixel.</summary>
    private const int Rgba64Green = 2;

    /// <summary>The offset of the third colour channel in a 64-bit pixel.</summary>
    private const int Rgba64Blue = 4;

    /// <summary>The byte shift of a 15-bit channel to the top of a byte.</summary>
    private const int FiveBitLeftShift = 3;

    /// <summary>The byte shift that fills the low bits of a widened five-bit channel.</summary>
    private const int FiveBitFillShift = 2;

    /// <summary>The CMYK rounding offset.</summary>
    private const int CmykRound = 127;

    /// <summary>Gets whether the format is converted by the extended routines.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>True for formats beyond the original set of raw storage formats.</returns>
    internal static bool IsExtendedFormat(PixelFormat format) =>
        format.Id is PixelFormatId.Bgr555 or PixelFormatId.Bgr101010 or PixelFormatId.Cmyk32 or PixelFormatId.Prgba64 or PixelFormatId.Gray32Float or
            PixelFormatId.Rgb128Float or PixelFormatId.Rgba128Float or PixelFormatId.Prgba128Float;

    /// <summary>Converts an extended format to straight-alpha BGRA.</summary>
    /// <param name="pixels">The packed source rows.</param>
    /// <param name="format">The extended source format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The straight-alpha BGRA pixels.</returns>
    internal static byte[] ExtendedToBgra(byte[] pixels, PixelFormat format, int width)
    {
        return format.Id switch
        {
            PixelFormatId.Bgr555 => ExpandBgr555(pixels),
            PixelFormatId.Bgr101010 => ExpandBgr101010(pixels),
            PixelFormatId.Cmyk32 => ExpandCmyk(pixels, width),
            PixelFormatId.Prgba64 => ExpandPremultiplied64(pixels),
            _ => ExpandFloat(pixels, format, width),
        };
    }

    /// <summary>Expands 15-bit pixels.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ExpandBgr555(byte[] pixels)
    {
        var result = new byte[checked((pixels.Length / sizeof(ushort)) * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += sizeof(ushort), destination += BgraSize)
        {
            int value = BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(source));
            result[destination] = Widen5(value & FiveBits);
            result[destination + 1] = Widen5((value >> Green555Shift) & FiveBits);
            result[destination + RedOffset] = Widen5((value >> Red555Shift) & FiveBits);
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Widens a five-bit sample to eight bits.</summary>
    /// <param name="value">The sample.</param>
    /// <returns>The byte.</returns>
    private static byte Widen5(int value) => (byte)((value << FiveBitLeftShift) | (value >> FiveBitFillShift));

    /// <summary>Expands 30-bit pixels through their 16-bit widening, keeping the high byte.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ExpandBgr101010(byte[] pixels)
    {
        var result = new byte[checked((pixels.Length / sizeof(uint)) * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += sizeof(uint), destination += BgraSize)
        {
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(pixels.AsSpan(source));
            result[destination] = Widen10(value & TenBits);
            result[destination + 1] = Widen10((value >> Green101010Shift) & TenBits);
            result[destination + RedOffset] = Widen10((value >> Red101010Shift) & TenBits);
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Widens a ten-bit sample to sixteen bits and keeps the high byte.</summary>
    /// <param name="value">The sample.</param>
    /// <returns>The byte.</returns>
    private static byte Widen10(uint value) => (byte)(((value << TenToSixteenShift) | (value >> TenToSixteenFill)) >> WordToByteShift);

    /// <summary>Expands CMYK with WIC on Windows and the rounded multiplicative formula elsewhere.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ExpandCmyk(byte[] pixels, int width)
    {
        if (OperatingSystem.IsWindows() && RPF.Presentation.Native.WicCmykConversion.TryConvert(pixels, width, false, out var converted))
        {
            return converted;
        }

        var result = new byte[pixels.Length];
        for (int offset = 0; offset < pixels.Length; offset += BgraSize)
        {
            int key = byte.MaxValue - pixels[offset + AlphaOffset];
            result[offset + RedOffset] = (byte)((((byte.MaxValue - pixels[offset]) * key) + CmykRound) / byte.MaxValue);
            result[offset + 1] = (byte)((((byte.MaxValue - pixels[offset + 1]) * key) + CmykRound) / byte.MaxValue);
            result[offset] = (byte)((((byte.MaxValue - pixels[offset + RedOffset]) * key) + CmykRound) / byte.MaxValue);
            result[offset + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Expands premultiplied 64-bit pixels, keeping the high byte of each unassociated sample.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ExpandPremultiplied64(byte[] pixels)
    {
        var result = new byte[checked((pixels.Length / Wide64Size) * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += Wide64Size, destination += BgraSize)
        {
            int alpha = BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(source + Rgba64AlphaOffset));
            result[destination] = Unassociate(pixels, source + Rgba64Blue, alpha);
            result[destination + 1] = Unassociate(pixels, source + Rgba64Green, alpha);
            result[destination + RedOffset] = Unassociate(pixels, source, alpha);
            result[destination + AlphaOffset] = (byte)(alpha >> WordToByteShift);
        }

        return result;
    }

    /// <summary>Removes premultiplication from one 16-bit sample and keeps the high byte.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="offset">The sample offset.</param>
    /// <param name="alpha">The 16-bit alpha.</param>
    /// <returns>The straight byte.</returns>
    private static byte Unassociate(byte[] pixels, int offset, int alpha)
    {
        if (alpha == 0)
        {
            return 0;
        }

        long value = BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(offset));
        return (byte)(Math.Min(WordMax, ((value * WordMax) + (alpha >> 1)) / alpha) >> WordToByteShift);
    }

    /// <summary>Expands floating-point formats through the shared codec, converting linear light to sRGB.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="format">The float format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ExpandFloat(byte[] pixels, PixelFormat format, int width)
    {
        int height = pixels.Length / PixelRowCodec.RowBytes(width, format);
        return PixelRowCodec.Convert(pixels, format, PixelFormats.Bgra32, (width, height), null);
    }
}
