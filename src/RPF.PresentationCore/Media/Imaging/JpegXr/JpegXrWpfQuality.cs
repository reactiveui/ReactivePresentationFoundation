// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Imaging;

/// <summary>Maps the WPF image quality to the JPEG XR quantizer indices observed with Windows Desktop 11.</summary>
internal static class JpegXrWpfQuality
{
    /// <summary>The first luma index of the repeating part of the quantizer table.</summary>
    private const int CycleStart = 48;

    /// <summary>The number of luma indices for each doubling of the quantizer step.</summary>
    private const int CycleLength = 16;

    /// <summary>The number of indices per row.</summary>
    private const int RowSize = 4;

    /// <summary>The chroma DC, chroma lowpass, luma highpass and chroma highpass indices by luma DC index.</summary>
    private static readonly byte[] Quantizers =
    [
        0, 0, 0, 0, 0, 0, 0, 0, 3, 6, 3, 8, 5, 9, 5, 11,
        7, 11, 6, 15, 8, 14, 8, 18, 10, 16, 9, 21, 12, 19, 11, 24,
        13, 21, 12, 27, 15, 24, 14, 31, 17, 26, 15, 32, 18, 29, 17, 34,
        20, 31, 18, 36, 22, 32, 20, 37, 23, 34, 21, 39, 25, 35, 23, 40,
        27, 36, 24, 42, 28, 37, 26, 44, 30, 39, 27, 45, 31, 40, 29, 47,
        32, 41, 30, 48, 33, 42, 31, 48, 34, 44, 32, 49, 35, 45, 33, 50,
        35, 46, 34, 51, 36, 47, 34, 52, 37, 48, 35, 52, 38, 48, 36, 53,
        39, 49, 37, 54, 40, 50, 37, 55, 40, 50, 38, 56, 41, 51, 39, 56,
        43, 52, 40, 58, 44, 53, 42, 60, 46, 55, 43, 61, 47, 56, 45, 63,
        48, 57, 46, 64, 49, 58, 47, 65, 50, 60, 48, 65, 51, 61, 49, 66,
        52, 62, 50, 67, 52, 63, 50, 68, 53, 64, 51, 69, 54, 64, 52, 69,
        55, 65, 53, 70, 56, 66, 53, 71, 56, 66, 54, 72, 57, 67, 55, 73,
        59, 68, 56, 74, 61, 69, 58, 76, 62, 71, 59, 77, 63, 72, 61, 79,
        64, 73, 62, 80, 65, 74, 63, 81, 66, 76, 64, 81, 67, 77, 65, 82,
        68, 78, 66, 83, 68, 79, 66, 84, 69, 80, 67, 85, 70, 80, 68, 85,
        71, 81, 69, 86, 72, 82, 69, 87, 73, 82, 70, 88, 73, 83, 71, 89,
    ];

    /// <summary>Checks whether the source uses a measured WPF quality curve.</summary>
    /// <param name="format">The source layout.</param>
    /// <returns>Whether an image quality profile is available.</returns>
    internal static bool Supports(JpegXrNativeFormat format) =>
        format.BitDepth is JpegXrBitDepth.Bits1 or JpegXrBitDepth.Bits8 or JpegXrBitDepth.Bits16 ||
        (format.BitDepth == JpegXrBitDepth.Bits32Float && format.ColorFormat == JpegXrColorFormat.YOnly);

    /// <summary>Chooses the WPF indices for the main plane and returns its overlap level.</summary>
    /// <param name="format">The source pixel layout.</param>
    /// <param name="quality">The normalized image quality.</param>
    /// <param name="indices">The DC, highpass and lowpass settings.</param>
    /// <returns>The overlap chosen for the sample depth.</returns>
    internal static JpegXrOverlap Apply(JpegXrNativeFormat format, float quality, Span<int> indices)
    {
        const float TwoLevelLimit = 0.4F;
        const float NoOverlapStart = 0.9F;
        const float Gray16Base = 208F;
        const float Gray16Scale = 192F;
        if (quality >= 1F)
        {
            indices[0] = 1;
            return JpegXrOverlap.None;
        }

        const float FloatScale = 240F;
        var wide = format.BitDepth is JpegXrBitDepth.Bits16 or JpegXrBitDepth.Bits32Float;
        var luma = format.BitDepth switch
        {
            JpegXrBitDepth.Bits16 => (int)(Gray16Base - (Gray16Scale * quality * quality)),
            JpegXrBitDepth.Bits32Float => (int)(byte.MaxValue - (FloatScale * quality * quality)),
            _ => LumaIndex(quality),
        };
        SetIndices(format.ColorFormat, luma, indices);
        if (wide || quality >= NoOverlapStart)
        {
            return JpegXrOverlap.None;
        }

        return quality <= TwoLevelLimit ? JpegXrOverlap.Two : JpegXrOverlap.One;
    }

    /// <summary>Expands the luma index into per-band quantizer indices.</summary>
    /// <param name="colorFormat">The source color model.</param>
    /// <param name="luma">The base luma index.</param>
    /// <param name="indices">The destination indices.</param>
    private static void SetIndices(JpegXrColorFormat colorFormat, int luma, Span<int> indices)
    {
        const int ChromaLowpass = 6;
        const int LumaHighpass = 3;
        const int FirstChromaHighpass = 4;
        const int SecondChromaHighpass = 5;
        const int V = 2;
        const int HighpassColumn = 2;
        const int ChromaHighpassColumn = 3;
        indices[0] = luma;
        if (colorFormat == JpegXrColorFormat.Cmyk)
        {
            const int FirstStep = 16;
            const int SecondStep = 48;
            const int MiddleOffset = 18;
            const int UpperOffset = 20;
            indices[1] = luma switch
            {
                < FirstStep => luma + luma,
                <= SecondStep => luma + MiddleOffset,
                _ => luma + UpperOffset,
            };
            indices[V] = indices[1];
        }
        else if (colorFormat != JpegXrColorFormat.YOnly)
        {
            var offset = luma < CycleStart ? 0 : ((luma - CycleStart) / CycleLength) * CycleLength;
            var row = Quantizers.AsSpan((luma - offset) * RowSize, RowSize);
            indices[1] = row[0] + offset;
            indices[V] = indices[1];
            indices[ChromaLowpass] = row[1] + offset;
            indices[LumaHighpass] = row[HighpassColumn] + offset;
            indices[FirstChromaHighpass] = row[ChromaHighpassColumn] + offset;
            indices[SecondChromaHighpass] = indices[FirstChromaHighpass];
        }
    }

    /// <summary>Maps 8-bit image quality to the piecewise linear luma index.</summary>
    /// <param name="quality">The normalized quality below one.</param>
    /// <returns>The luma DC and lowpass index.</returns>
    private static int LumaIndex(float quality)
    {
        const float MinimumRangeEnd = 0.1F;
        const float LowRangeEnd = 0.4F;
        const float MidRangeEnd = 0.8F;
        const float HighRangeEnd = 0.9F;
        const float MinimumBase = 112F;
        const float MinimumSlope = 480F;
        const float LowBase = 69.01F;
        const float LowSlope = 51F;
        const float MidBase = 64F;
        const float MidSlope = 40F;
        const float HighSlope = 160F;
        const float FinestBase = 142F;
        const float FinestSlope = 140F;
        return quality switch
        {
            <= MinimumRangeEnd => (int)(MinimumBase - (MinimumSlope * quality)),
            <= LowRangeEnd => (int)(LowBase - (LowSlope * quality)),
            <= MidRangeEnd => (int)(MidBase - (MidSlope * quality)),
            <= HighRangeEnd => (int)(HighSlope - (HighSlope * quality)),
            _ => (int)(FinestBase - (FinestSlope * quality)),
        };
    }
}
