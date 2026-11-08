// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Converts supported raw pixel storage to straight-alpha BGRA for rendering and PNG.</summary>
internal static class RawBitmapConversion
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
    /// <returns>The BGRA pixels, or the input for BGRA32.</returns>
    internal static byte[] ToBgra(byte[] pixels, PixelFormat format)
    {
        if (format == PixelFormats.Bgra32)
        {
            return pixels;
        }

        if (format == PixelFormats.Gray8)
        {
            return ExpandGray(pixels);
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
}
