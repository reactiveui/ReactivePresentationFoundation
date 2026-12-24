// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Matches the WPF 11 cached display conversion of JPEG XR floating-point pixels.</summary>
internal static class JpegXrDisplayConversion
{
    /// <summary>The number of bytes of a displayed pixel.</summary>
    private const int DisplayPixelSize = 4;

    /// <summary>The number of bytes of a float RGB pixel, including its unused fourth lane.</summary>
    private const int FloatColorPixelSize = 16;

    /// <summary>The offset of the third sample.</summary>
    private const int BlueSampleOffset = 8;

    /// <summary>The red byte of a display pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The opaque padding byte of a display pixel.</summary>
    private const int OpaqueOffset = 3;

    /// <summary>Gets the first positive Float32 bit pattern producing each nonzero byte in the WPF 11 WIC conversion.</summary>
    /// <remarks>Measured at every adjacent float transition and checked against 1,048,576 native gray/RGB samples. See docs/graphics/images-and-bitmaps.md.</remarks>
    private static ReadOnlySpan<int> Thresholds =>
    [
        0x391C5136, 0x39EA79D1, 0x3A436584, 0x3A88C710, 0x3AAFDB5D, 0x3AD6EFAA, 0x3AFE03F8, 0x3B128C23,
        0x3B261649, 0x3B39A070, 0x3B4D2A97, 0x3B60B4BE, 0x3B743EE5, 0x3B8DA999, 0x3B976EAD, 0x3BA133C0,
        0x3BB4BDE7, 0x3BBE82FA, 0x3BD20D21, 0x3BDBD234, 0x3BEF5C5B, 0x3C017341, 0x3C0655CB, 0x3C101ADE,
        0x3C19DFF2, 0x3C23A505, 0x3C2D6A18, 0x3C372F2B, 0x3C45D6C8, 0x3C4F9BDC, 0x3C5960EF, 0x3C68088C,
        0x3C71CDA0, 0x3C803A9F, 0x3C878E6D, 0x3C8C70F7, 0x3C93C4C5, 0x3C9B1894, 0x3CA26C62, 0x3CA9C031,
        0x3CB113FF, 0x3CBAD913, 0x3CC22CE1, 0x3CC980B0, 0x3CD345C3, 0x3CDA9992, 0x3CE45EA5, 0x3CEE23B8,
        0x3CF7E8CC, 0x3CFF3C9A, 0x3D0480D7, 0x3D0A9C03, 0x3D0F7E8D, 0x3D146117, 0x3D1943A0, 0x3D1F5ECC,
        0x3D244156, 0x3D2A5C82, 0x3D3077AE, 0x3D3692DA, 0x3D3CAE06, 0x3D42C932, 0x3D48E45F, 0x3D4EFF8B,
        0x3D551AB7, 0x3D5B35E3, 0x3D6289B1, 0x3D69DD80, 0x3D6FF8AC, 0x3D774C7B, 0x3D7EA049, 0x3D82FA0C,
        0x3D86A3F3, 0x3D8A4DDB, 0x3D8DF7C2, 0x3D923DFA, 0x3D95E7E2, 0x3D9A2E1A, 0x3D9DD801, 0x3DA21E3A,
        0x3DA66472, 0x3DAAAAAB, 0x3DAEF0E3, 0x3DB3371C, 0x3DB819A5, 0x3DBC5FDE, 0x3DC0A616, 0x3DC588A0,
        0x3DCA6B2A, 0x3DCEB162, 0x3DD393EC, 0x3DD87675, 0x3DDDF550, 0x3DE2D7DA, 0x3DE7BA64, 0x3DED393F,
        0x3DF21BC8, 0x3DF79AA3, 0x3DFD197E, 0x3E00FE04, 0x3E03BD72, 0x3E06CB08, 0x3E098A75, 0x3E0C49E3,
        0x3E0F5779, 0x3E1216E6, 0x3E15247C, 0x3E183212, 0x3E1AF180, 0x3E1DFF15, 0x3E215AD4, 0x3E24686A,
        0x3E277600, 0x3E2AD1BF, 0x3E2DDF55, 0x3E313B14, 0x3E3496D2, 0x3E37F291, 0x3E3B4E50, 0x3E3EAA0E,
        0x3E4205CD, 0x3E45AFB4, 0x3E490B73, 0x3E4CB55A, 0x3E501119, 0x3E53BB00, 0x3E5764E7, 0x3E5B0ECF,
        0x3E5F06DE, 0x3E62B0C6, 0x3E665AAD, 0x3E6A52BD, 0x3E6E4ACD, 0x3E7242DD, 0x3E763AED, 0x3E7A32FC,
        0x3E7E2B0C, 0x3E81118E, 0x3E8334AB, 0x3E8530B2, 0x3E8753CF, 0x3E8976EB, 0x3E8B9A07, 0x3E8DBD23,
        0x3E8FE040, 0x3E92035C, 0x3E944D8C, 0x3E9670A9, 0x3E98BAD9, 0x3E9B050A, 0x3E9D4F3A, 0x3E9F996B,
        0x3EA1E39B, 0x3EA454E0, 0x3EA69F11, 0x3EA91055, 0x3EAB5A86, 0x3EADCBCB, 0x3EB03D10, 0x3EB2AE54,
        0x3EB546AE, 0x3EB7B7F2, 0x3EBA504C, 0x3EBCC190, 0x3EBF59EA, 0x3EC1F243, 0x3EC48A9C, 0x3EC722F5,
        0x3EC9E263, 0x3ECC7ABC, 0x3ECF3A29, 0x3ED1D282, 0x3ED491F0, 0x3ED7515D, 0x3EDA10CB, 0x3EDCD038,
        0x3EDFB6BA, 0x3EE27627, 0x3EE55CA9, 0x3EE8432B, 0x3EEB29AD, 0x3EEE102E, 0x3EF0F6B0, 0x3EF3DD32,
        0x3EF6EAC8, 0x3EF9F85E, 0x3EFCDEE0, 0x3EFFEC76, 0x3F017D06, 0x3F0303D1, 0x3F049E26, 0x3F0624F1,
        0x3F07BF47, 0x3F094612, 0x3F0AE067, 0x3F0C7ABC, 0x3F0E289B, 0x3F0FC2F0, 0x3F115D46, 0x3F130B25,
        0x3F14B904, 0x3F165359, 0x3F180139, 0x3F19C2A2, 0x3F1B7082, 0x3F1D1E61, 0x3F1EDFCA, 0x3F20A134,
        0x3F22629D, 0x3F242407, 0x3F25E570, 0x3F27A6DA, 0x3F296843, 0x3F2B3D37, 0x3F2D122A, 0x3F2EE71E,
        0x3F30BC12, 0x3F329105, 0x3F3465F9, 0x3F364E77, 0x3F38236A, 0x3F3A0BE8, 0x3F3BF466, 0x3F3DDCE4,
        0x3F3FC561, 0x3F41C169, 0x3F43A9E7, 0x3F45A5EF, 0x3F47A1F7, 0x3F498A75, 0x3F4B9A07, 0x3F4D960F,
        0x3F4F9217, 0x3F51A1A9, 0x3F539DB1, 0x3F55AD43, 0x3F57BCD5, 0x3F59DFF1, 0x3F5BEF83, 0x3F5DFF15,
        0x3F602232, 0x3F62454E, 0x3F64686A, 0x3F668B86, 0x3F68AEA3, 0x3F6AD1BF, 0x3F6D0865, 0x3F6F2B81,
        0x3F716228, 0x3F7398CE, 0x3F75CF75, 0x3F7819A5, 0x3F7A504C, 0x3F7C9A7C, 0x3F7EE4AD,
    ];

    /// <summary>Converts gray or RGB float snapshots to the WPF display bytes, preserving other formats.</summary>
    /// <param name="source">The native decoded snapshot.</param>
    /// <returns>The converted frozen snapshot, or the original for other formats.</returns>
    internal static BitmapSource Convert(BitmapSource source)
    {
        bool gray = source.Format == PixelFormats.Gray32Float;
        if (!gray && source.Format != PixelFormats.Rgb128Float)
        {
            return source;
        }

        byte[]? pixels = source.GetStoredPixels(source.Format);
        if (pixels is null)
        {
            return source;
        }

        int pixelSize = gray ? sizeof(float) : FloatColorPixelSize;
        var result = new byte[checked(source.PixelWidth * source.PixelHeight * DisplayPixelSize)];
        for (int input = 0, output = 0; output < result.Length; input += pixelSize, output += DisplayPixelSize)
        {
            byte red = Encode(BinaryPrimitives.ReadSingleLittleEndian(pixels.AsSpan(input)));
            result[output] = gray ? red : Encode(BinaryPrimitives.ReadSingleLittleEndian(pixels.AsSpan(input + BlueSampleOffset)));
            result[output + 1] = gray ? red : Encode(BinaryPrimitives.ReadSingleLittleEndian(pixels.AsSpan(input + sizeof(float))));
            result[output + RedOffset] = red;
            result[output + OpaqueOffset] = byte.MaxValue;
        }

        var converted = BitmapSource.CreateFromOwnedPixels(result, source.PixelWidth, source.PixelHeight, (source.DpiX, source.DpiY), PixelFormats.Bgr32);
        converted.Freeze();
        return converted;
    }

    /// <summary>Maps linear light to the exact quantized WIC sRGB byte.</summary>
    /// <param name="value">The linear sample.</param>
    /// <returns>The display sample, clamped with NaN mapped to zero.</returns>
    internal static byte Encode(float value)
    {
        if (!(value > 0))
        {
            return 0;
        }

        int bits = BitConverter.SingleToInt32Bits(value);
        ReadOnlySpan<int> thresholds = Thresholds;
        int low = 0;
        int high = thresholds.Length;
        while (low < high)
        {
            int middle = low + ((high - low) >> 1);
            if (bits >= thresholds[middle])
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return (byte)low;
    }
}
