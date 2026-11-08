// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Quantizes grayscale pixels using WPF's observed error diffusion.</summary>
internal static partial class GrayBitmapConversion
{
    /// <summary>Converts a source region to packed grayscale using serpentine error diffusion.</summary>
    /// <param name="gray">The source Gray8 pixels.</param>
    /// <param name="pixels">The source BGRA pixels.</param>
    /// <param name="sourceWidth">The complete source width.</param>
    /// <param name="region">The requested source region.</param>
    /// <param name="bits">The output bits per pixel.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <returns>The packed grayscale rows.</returns>
    internal static byte[] Dither(byte[] gray, byte[] pixels, int sourceWidth, Int32Rect region, int bits, double alphaThreshold)
    {
        const int BitsPerByte = 8;
        const int Channels = 4;
        const int AlphaOffset = 3;
        int width = region.Width;
        int height = region.Height;
        int stride = checked((int)((((long)width * bits) + BitsPerByte - 1) / BitsPerByte));
        byte[] output = new byte[checked(stride * height)];
        var current = new int[width];
        var next = new int[width];
        int threshold = AlphaThresholdByte(alphaThreshold);
        for (int y = 0; y < region.Y + height; y++)
        {
            int direction = (y & 1) == 0 ? -1 : 1;
            int startX = y < region.Y ? 0 : region.X;
            for (int x = direction < 0 ? width - 1 : 0; (uint)x < (uint)width; x += direction)
            {
                int sourceIndex = (y * sourceWidth) + startX + x;
                int value = Math.Clamp(gray[sourceIndex] + (current[x] >> 4), 0, byte.MaxValue);
                int level = Quantize(value, bits);
                int error = value - (level * (byte.MaxValue / ((1 << bits) - 1)));
                if (y >= region.Y && pixels[(sourceIndex * Channels) + AlphaOffset] >= threshold)
                {
                    int bit = x * bits;
                    output[((y - region.Y) * stride) + (bit / BitsPerByte)] |= (byte)(level << (BitsPerByte - bits - (bit % BitsPerByte)));
                }

                Distribute(error, x, width, direction, current, next);
            }

            (current, next) = (next, current);
            Array.Clear(next);
        }

        return output;
    }

    /// <summary>Quantizes WPF's percentage alpha threshold to an eight-bit cutoff.</summary>
    /// <param name="alphaThreshold">The threshold percentage.</param>
    /// <returns>The first alpha value that is not masked.</returns>
    internal static int AlphaThresholdByte(double alphaThreshold)
    {
        const float AlphaScale = 2.55F;
        const double Half = 0.5;
        return double.IsNaN(alphaThreshold) ? 0 : (int)(((float)alphaThreshold * AlphaScale) + Half);
    }

    /// <summary>Maps a grayscale value to a packed sample.</summary>
    /// <param name="value">The corrected grayscale value.</param>
    /// <param name="bits">The output bit count.</param>
    /// <returns>The packed sample.</returns>
    private static int Quantize(int value, int bits)
    {
        const int NibbleShift = 4;
        const int TwoBits = 2;
        const int TwoBitBias = 2;
        const int TwoBitDivisor = 5;
        const int Midpoint = 8;
        int nibble = value >> NibbleShift;
        return bits switch
        {
            NibbleShift => nibble,
            TwoBits => (nibble + TwoBitBias) / TwoBitDivisor,
            _ => nibble >= Midpoint ? 1 : 0,
        };
    }

    /// <summary>Distributes a sample's error to adjacent pixels.</summary>
    /// <param name="error">The current quantization error.</param>
    /// <param name="x">The source column.</param>
    /// <param name="width">The row width.</param>
    /// <param name="direction">The horizontal scan direction.</param>
    /// <param name="current">Error accumulated in the current row.</param>
    /// <param name="next">Error accumulated in the next row.</param>
    private static void Distribute(int error, int x, int width, int direction, int[] current, int[] next)
    {
        const int CurrentWeight = 7;
        const int OppositeWeight = 3;
        const int VerticalWeight = 5;
        int following = x + direction;
        int opposite = x - direction;
        if ((uint)following < (uint)width)
        {
            current[following] += error * CurrentWeight;
            next[following] += error;
        }

        if ((uint)opposite < (uint)width)
        {
            next[opposite] += error * OppositeWeight;
        }

        next[x] += error * VerticalWeight;
    }
}
