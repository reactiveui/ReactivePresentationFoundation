// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Converts supported raw pixel storage to straight-alpha BGRA for rendering and PNG.</summary>
internal static partial class RawBitmapConversion
{
    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int BgraSize = 4;

    /// <summary>The number of bytes in a packed RGB pixel.</summary>
    private const int RgbSize = 3;

    /// <summary>The red channel position in BGRA.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha channel position in BGRA.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Creates BGRA pixels while leaving native bytes unchanged.</summary>
    /// <param name="pixels">The packed source pixels.</param>
    /// <param name="format">The native format.</param>
    /// <param name="width">The source width in pixels.</param>
    /// <returns>The BGRA pixels, or the input for BGRA32.</returns>
    internal static byte[] ToBgra(byte[] pixels, PixelFormat format, int width)
    {
        if (format == PixelFormats.Bgra32)
        {
            return pixels;
        }

        return IsExtendedFormat(format) ? ExtendedToBgra(pixels, format, width) : ToBgraBasic(pixels, format, width);
    }

    /// <summary>Checks whether a format uses packed grayscale samples.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>Whether the format is packed grayscale.</returns>
    internal static bool IsPackedGray(PixelFormat format) => format == PixelFormats.BlackWhite || format == PixelFormats.Gray2 || format == PixelFormats.Gray4;

    /// <summary>Checks whether a format stores sixteen-bit RGB channels.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>Whether the format uses supported wide RGB channels.</returns>
    internal static bool IsWideRgb(PixelFormat format) => format == PixelFormats.Rgb48 || format == PixelFormats.Rgba64;

    /// <summary>Expands packed, MSB-first palette indices to straight-alpha BGRA.</summary>
    /// <param name="pixels">The tightly packed source rows.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bits">The index bit width.</param>
    /// <param name="palette">The ARGB palette colors.</param>
    /// <returns>The expanded pixels.</returns>
    internal static byte[] IndexedToBgra(byte[] pixels, int width, int height, int bits, uint[] palette)
    {
        const int BitsPerByte = 8;
        const int GreenShift = 8;
        const int RedShift = 16;
        const int AlphaShift = 24;
        const uint OpaqueBlack = 0xFF000000;
        int stride = checked(((width * bits) + BitsPerByte - 1) / BitsPerByte);
        int mask = (1 << bits) - 1;
        var result = new byte[checked(width * height * BgraSize)];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int bit = x * bits;
                int index = (pixels[(y * stride) + (bit / BitsPerByte)] >> (BitsPerByte - bits - (bit % BitsPerByte))) & mask;
                uint color = index < palette.Length ? palette[index] : OpaqueBlack;
                int destination = ((y * width) + x) * BgraSize;
                result[destination] = (byte)color;
                result[destination + 1] = (byte)(color >> GreenShift);
                result[destination + RedOffset] = (byte)(color >> RedShift);
                result[destination + AlphaOffset] = (byte)(color >> AlphaShift);
            }
        }

        return result;
    }

    /// <summary>Creates BGRA pixels for the original set of raw storage formats.</summary>
    /// <param name="pixels">The packed source pixels.</param>
    /// <param name="format">The native format.</param>
    /// <param name="width">The source width in pixels.</param>
    /// <returns>The BGRA pixels.</returns>
    private static byte[] ToBgraBasic(byte[] pixels, PixelFormat format, int width)
    {
        if (IsByteOrWideGray(format))
        {
            return ExpandByteOrWideGray(pixels, format);
        }

        if (IsPackedGray(format))
        {
            return ExpandPackedGray(pixels, width, format.BitsPerPixel);
        }

        if (format == PixelFormats.Pbgra32)
        {
            return ExpandPremultiplied(pixels, width);
        }

        if (IsSpecialRgb(format))
        {
            return ExpandSpecialRgb(pixels, format);
        }

        int size = format == PixelFormats.Bgr32 ? BgraSize : RgbSize;
        var result = new byte[checked((pixels.Length / size) * BgraSize)];
        bool rgb = format == PixelFormats.Rgb24;
        for (int source = 0, destination = 0; source < pixels.Length; source += size, destination += BgraSize)
        {
            result[destination] = pixels[source + (rgb ? RedOffset : 0)];
            result[destination + 1] = pixels[source + 1];
            result[destination + RedOffset] = pixels[source + (rgb ? 0 : RedOffset)];
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Checks grayscale formats stored as whole-byte samples.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>Whether the format is Gray8 or Gray16.</returns>
    private static bool IsByteOrWideGray(PixelFormat format) => format == PixelFormats.Gray8 || format == PixelFormats.Gray16;

    /// <summary>Expands whole-byte grayscale samples.</summary>
    /// <param name="pixels">The source samples.</param>
    /// <param name="format">The source format.</param>
    /// <returns>Opaque BGRA pixels.</returns>
    private static byte[] ExpandByteOrWideGray(byte[] pixels, PixelFormat format) =>
        format == PixelFormats.Gray8 ? ExpandGray(pixels) : Gray16Projection.ToBgra(pixels);

    /// <summary>Projects little-endian sixteen-bit RGB channels into straight BGRA.</summary>
    /// <param name="pixels">The native source pixels.</param>
    /// <param name="alpha">Whether each source pixel has an alpha channel.</param>
    /// <returns>The projected pixels.</returns>
    private static byte[] ExpandRgb16(byte[] pixels, bool alpha)
    {
        const int Rgb48Size = 6;
        const int Rgba64Size = 8;
        const int GreenHigh = 3;
        const int BlueHigh = 5;
        const int AlphaHigh = 7;
        int size = alpha ? Rgba64Size : Rgb48Size;
        var result = new byte[checked((pixels.Length / size) * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += size, destination += BgraSize)
        {
            result[destination] = pixels[source + BlueHigh];
            result[destination + 1] = pixels[source + GreenHigh];
            result[destination + RedOffset] = pixels[source + 1];
            result[destination + AlphaOffset] = alpha ? pixels[source + AlphaHigh] : byte.MaxValue;
        }

        return result;
    }

    /// <summary>Expands grayscale samples to opaque BGRA.</summary>
    /// <param name="pixels">The grayscale samples.</param>
    /// <returns>The expanded pixels.</returns>
    private static byte[] ExpandGray(byte[] pixels)
    {
        var result = new byte[checked(pixels.Length * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source++, destination += BgraSize)
        {
            result[destination] = pixels[source];
            result[destination + 1] = pixels[source];
            result[destination + RedOffset] = pixels[source];
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Expands packed MSB-first grayscale rows to opaque BGRA.</summary>
    /// <param name="pixels">The packed samples.</param>
    /// <param name="width">The row width in pixels.</param>
    /// <param name="bits">The number of bits per sample.</param>
    /// <returns>The expanded pixels.</returns>
    private static byte[] ExpandPackedGray(byte[] pixels, int width, int bits)
    {
        const int BitsPerByte = 8;
        int stride = checked(((width * bits) + BitsPerByte - 1) / BitsPerByte);
        int height = pixels.Length / stride;
        int mask = (1 << bits) - 1;
        var result = new byte[checked(width * height * BgraSize)];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int bit = x * bits;
                int sample = (pixels[(y * stride) + (bit / BitsPerByte)] >> (BitsPerByte - bits - (bit % BitsPerByte))) & mask;
                byte intensity = (byte)((sample * byte.MaxValue) / mask);
                int destination = ((y * width) + x) * BgraSize;
                result[destination] = intensity;
                result[destination + 1] = intensity;
                result[destination + RedOffset] = intensity;
                result[destination + AlphaOffset] = byte.MaxValue;
            }
        }

        return result;
    }

    /// <summary>Converts WPF premultiplied channels to straight-alpha BGRA.</summary>
    /// <param name="pixels">The native premultiplied pixels.</param>
    /// <param name="width">The source width in pixels.</param>
    /// <returns>The straight-alpha pixels.</returns>
    private static byte[] ExpandPremultiplied(byte[] pixels, int width)
    {
        const int FractionBits = 16;
        var result = new byte[pixels.Length];
        for (int index = 0; index < pixels.Length; index += BgraSize)
        {
            byte alpha = pixels[index + AlphaOffset];
            long factor = alpha == 0 ? 0 : ((long)byte.MaxValue << FractionBits) / alpha;
            int x = (index / BgraSize) % width;
            bool transparentBlock = alpha == 0 && PreserveTransparentBlock(pixels, index, x, width);
            for (int channel = 0; channel < AlphaOffset; channel++)
            {
                byte value = pixels[index + channel];
                if (alpha == 0)
                {
                    result[index + channel] = transparentBlock ? value : (byte)0;
                }
                else
                {
                    result[index + channel] = (byte)Math.Min(byte.MaxValue, (value * factor) >> FractionBits);
                }
            }

            result[index + AlphaOffset] = alpha;
        }

        return result;
    }

    /// <summary>Checks WPF's observed binary-alpha block conversion fast path.</summary>
    /// <param name="pixels">The premultiplied source.</param>
    /// <param name="index">The byte offset of the current pixel.</param>
    /// <param name="x">The pixel column.</param>
    /// <param name="width">The row width.</param>
    /// <returns>Whether this block is copied without conversion.</returns>
    private static bool PreserveTransparentBlock(byte[] pixels, int index, int x, int width)
    {
        // WIC on the verified Windows x64 host copies binary-alpha SIMD blocks unchanged.
        // Scalar tails convert even fully transparent pixels. Other processors may differ.
        const int LargeBlock = 8;
        const int SmallBlock = 4;
        int largeEnd = width - (width % LargeBlock);
        int blockSize = x < largeEnd ? LargeBlock : SmallBlock;
        int startX = x < largeEnd ? x - (x % LargeBlock) : largeEnd;
        if (startX + blockSize > width || x >= startX + blockSize)
        {
            return false;
        }

        int start = index - ((x - startX) * BgraSize);
        for (int pixel = 0; pixel < blockSize; pixel++)
        {
            byte alpha = pixels[start + (pixel * BgraSize) + AlphaOffset];
            if (alpha is not (0 or byte.MaxValue))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks RGB formats that require special unpacking.</summary>
    /// <param name="format">The source format.</param>
    /// <returns>Whether special unpacking is needed.</returns>
    private static bool IsSpecialRgb(PixelFormat format) => IsWideRgb(format) || format == PixelFormats.Bgr565;

    /// <summary>Unpacks a supported special RGB format.</summary>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="format">The source format.</param>
    /// <returns>The expanded BGRA pixels.</returns>
    private static byte[] ExpandSpecialRgb(byte[] pixels, PixelFormat format) => format == PixelFormats.Bgr565 ? ExpandBgr565(pixels) : ExpandRgb16(pixels, format == PixelFormats.Rgba64);

    /// <summary>Expands little-endian BGR565 pixels to opaque BGRA.</summary>
    /// <param name="pixels">The packed source pixels.</param>
    /// <returns>The expanded BGRA pixels.</returns>
    private static byte[] ExpandBgr565(byte[] pixels)
    {
        const int GreenShift = 5;
        const int RedShift = 11;
        const int FiveBitMask = 31;
        const int SixBitMask = 63;
        const int FiveBitLeft = 3;
        const int FiveBitRight = 2;
        const int SixBitLeft = 2;
        const int SixBitRight = 4;
        var result = new byte[checked((pixels.Length / sizeof(ushort)) * BgraSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += sizeof(ushort), destination += BgraSize)
        {
            int value = pixels[source] | (pixels[source + 1] << 8);
            int blue = value & FiveBitMask;
            int green = (value >> GreenShift) & SixBitMask;
            int red = (value >> RedShift) & FiveBitMask;
            result[destination] = (byte)((blue << FiveBitLeft) | (blue >> FiveBitRight));
            result[destination + 1] = (byte)((green << SixBitLeft) | (green >> SixBitRight));
            result[destination + RedOffset] = (byte)((red << FiveBitLeft) | (red >> FiveBitRight));
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }
}
