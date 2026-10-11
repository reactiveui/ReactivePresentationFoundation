// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strcodec.c and image/decode/strdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the JPEG XR sample layout tables and the sample format conversions.</summary>
internal static class JpegXrSamples
{
    /// <summary>The number of mantissa bits of a single precision float.</summary>
    private const int FloatMantissaBits = 23;

    /// <summary>The exponent bias of a single precision float.</summary>
    private const int FloatExponentBias = 127;

    /// <summary>The mask of the magnitude of a half precision float.</summary>
    private const int HalfMagnitude = 0x7fff;

    /// <summary>The mantissa bits of a shared exponent sample.</summary>
    private const int RgbeMantissaBits = 7;

    /// <summary>The implicit leading bit of a shared exponent sample.</summary>
    private const int RgbeLeadingBit = 0x80;

    /// <summary>The mask of the stored mantissa of a shared exponent sample.</summary>
    private const int RgbeMantissaMask = 0x7f;

    /// <summary>The position of each pixel of a 16x16 macroblock, by row and column.</summary>
    private static readonly byte[] LayoutTable =
    [
        0, 1, 5, 4, 64, 65, 69, 68, 128, 129, 133, 132, 192, 193, 197, 196,
        2, 3, 7, 6, 66, 67, 71, 70, 130, 131, 135, 134, 194, 195, 199, 198,
        10, 11, 15, 14, 74, 75, 79, 78, 138, 139, 143, 142, 202, 203, 207, 206,
        8, 9, 13, 12, 72, 73, 77, 76, 136, 137, 141, 140, 200, 201, 205, 204,
        16, 17, 21, 20, 80, 81, 85, 84, 144, 145, 149, 148, 208, 209, 213, 212,
        18, 19, 23, 22, 82, 83, 87, 86, 146, 147, 151, 150, 210, 211, 215, 214,
        26, 27, 31, 30, 90, 91, 95, 94, 154, 155, 159, 158, 218, 219, 223, 222,
        24, 25, 29, 28, 88, 89, 93, 92, 152, 153, 157, 156, 216, 217, 221, 220,
        32, 33, 37, 36, 96, 97, 101, 100, 160, 161, 165, 164, 224, 225, 229, 228,
        34, 35, 39, 38, 98, 99, 103, 102, 162, 163, 167, 166, 226, 227, 231, 230,
        42, 43, 47, 46, 106, 107, 111, 110, 170, 171, 175, 174, 234, 235, 239, 238,
        40, 41, 45, 44, 104, 105, 109, 108, 168, 169, 173, 172, 232, 233, 237, 236,
        48, 49, 53, 52, 112, 113, 117, 116, 176, 177, 181, 180, 240, 241, 245, 244,
        50, 51, 55, 54, 114, 115, 119, 118, 178, 179, 183, 182, 242, 243, 247, 246,
        58, 59, 63, 62, 122, 123, 127, 126, 186, 187, 191, 190, 250, 251, 255, 254,
        56, 57, 61, 60, 120, 121, 125, 124, 184, 185, 189, 188, 248, 249, 253, 252,
    ];

    /// <summary>The position of each pixel of an 8x8 4:2:0 chroma macroblock, by row and column.</summary>
    private static readonly byte[] Layout420Table =
    [
        0, 1, 5, 4, 32, 33, 37, 36,
        2, 3, 7, 6, 34, 35, 39, 38,
        10, 11, 15, 14, 42, 43, 47, 46,
        8, 9, 13, 12, 40, 41, 45, 44,
        16, 17, 21, 20, 48, 49, 53, 52,
        18, 19, 23, 22, 50, 51, 55, 54,
        26, 27, 31, 30, 58, 59, 63, 62,
        24, 25, 29, 28, 56, 57, 61, 60,
    ];

    /// <summary>Gets the position of each pixel of a 16x16 macroblock, by row and column.</summary>
    internal static ReadOnlySpan<byte> Layout => LayoutTable;

    /// <summary>Gets the position of each pixel of an 8x8 4:2:0 chroma macroblock, by row and column.</summary>
    internal static ReadOnlySpan<byte> Layout420 => Layout420Table;

    /// <summary>Converts a fixed point sample with an exponent to a single precision float.</summary>
    /// <param name="value">The sample.</param>
    /// <param name="exponentBias">The exponent bias of the codestream.</param>
    /// <param name="mantissaBits">The mantissa length of the codestream.</param>
    /// <returns>The float.</returns>
    internal static float ToSingle(int value, int exponentBias, int mantissaBits)
    {
        var sign = value >> 31;
        var magnitude = (value ^ sign) - sign;
        var normalizer = 1 << mantissaBits;
        var exponent = (int)((uint)magnitude >> mantissaBits);
        var mantissa = (magnitude & (normalizer - 1)) | normalizer;
        if (exponent == 0)
        {
            mantissa ^= normalizer;
            exponent = 1;
        }

        exponent += FloatExponentBias - exponentBias;
        while (mantissa < normalizer && exponent > 1 && mantissa > 0)
        {
            exponent--;
            mantissa <<= 1;
        }

        if (mantissa < normalizer)
        {
            exponent = 0;
        }
        else
        {
            mantissa ^= normalizer;
        }

        mantissa <<= FloatMantissaBits - mantissaBits;
        var bits = (sign & int.MinValue) | (exponent << FloatMantissaBits) | mantissa;
        return BitConverter.Int32BitsToSingle(bits);
    }

    /// <summary>Converts a sign-magnitude sample to a half precision float bit pattern.</summary>
    /// <param name="value">The sample.</param>
    /// <returns>The half precision bits.</returns>
    internal static ushort ToHalf(int value)
    {
        var sign = value >> 31;
        return (ushort)(((value & HalfMagnitude) ^ sign) - sign);
    }

    /// <summary>Writes three samples as a shared exponent pixel.</summary>
    /// <param name="red">The red sample.</param>
    /// <param name="green">The green sample.</param>
    /// <param name="blue">The blue sample.</param>
    /// <param name="destination">The four bytes of the pixel.</param>
    internal static void WriteRgbe(int red, int green, int blue, Span<byte> destination)
    {
        var redExponent = Split(red, out var r);
        var greenExponent = Split(green, out var g);
        var blueExponent = Split(blue, out var b);
        var exponent = Math.Max(Math.Max(redExponent, greenExponent), blueExponent);
        destination[0] = Align(r, exponent - redExponent);
        destination[1] = Align(g, exponent - greenExponent);
        destination[2] = Align(b, exponent - blueExponent);
        destination[3] = (byte)exponent;
    }

    /// <summary>Splits a sample into a mantissa and an exponent.</summary>
    /// <param name="value">The sample.</param>
    /// <param name="mantissa">Receives the mantissa.</param>
    /// <returns>The exponent.</returns>
    private static int Split(int value, out int mantissa)
    {
        if (value <= 0)
        {
            mantissa = 0;
            return 0;
        }

        if ((value >> RgbeMantissaBits) > 1)
        {
            mantissa = (value & RgbeMantissaMask) | RgbeLeadingBit;
            return (byte)(value >> RgbeMantissaBits);
        }

        mantissa = (byte)value;
        return 1;
    }

    /// <summary>Shifts a mantissa to a larger shared exponent with rounding.</summary>
    /// <param name="mantissa">The mantissa.</param>
    /// <param name="shift">The exponent difference.</param>
    /// <returns>The aligned mantissa.</returns>
    private static byte Align(int mantissa, int shift) =>
        shift == 0 ? (byte)mantissa : (byte)(((mantissa << 1) + 1) >> (shift + 1));
}
