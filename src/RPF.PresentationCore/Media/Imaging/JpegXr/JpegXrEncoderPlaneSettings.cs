// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Describes how one JPEG XR image plane is encoded.</summary>
internal sealed class JpegXrEncoderPlaneSettings
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number 3.</summary>
    private const int Number3 = 3;

    /// <summary>The number 4.</summary>
    private const int Number4 = 4;

    /// <summary>Gets the internal color format.</summary>
    internal required JpegXrColorFormat ColorFormat { get; init; }

    /// <summary>Gets the number of channels.</summary>
    internal required int Channels { get; init; }

    /// <summary>Gets the overlap filtering.</summary>
    internal required JpegXrOverlap Overlap { get; init; }

    /// <summary>Gets the bands the plane keeps.</summary>
    internal required JpegXrSubband Subband { get; init; }

    /// <summary>Gets a value indicating whether the plane uses scaled arithmetic.</summary>
    internal required bool Scaled { get; init; }

    /// <summary>Gets the number of macroblock columns.</summary>
    internal required int MacroblockWidth { get; init; }

    /// <summary>Gets the number of macroblock rows.</summary>
    internal required int MacroblockHeight { get; init; }

    /// <summary>Gets the first macroblock column of each tile column.</summary>
    internal required int[] TileColumnStarts { get; init; }

    /// <summary>Gets the first macroblock row of each tile row.</summary>
    internal required int[] TileRowStarts { get; init; }

    /// <summary>Gets the DC quantizer index of each channel.</summary>
    internal required int[] DcIndices { get; init; }

    /// <summary>Gets the chroma lowpass index, or zero to share the DC indices.</summary>
    internal int ChromaLowpassIndex { get; init; }

    /// <summary>Gets a value indicating whether the lowpass and highpass quantizers vary with macroblock brightness.</summary>
    internal bool Adaptive { get; init; }

    /// <summary>Gets the highpass quantizer index of each channel.</summary>
    internal required int[] HighpassIndices { get; init; }

    /// <summary>Gets a value indicating whether the chroma is subsampled.</summary>
    internal bool Subsampled => ColorFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;

    /// <summary>Gets the number of bands the packets carry.</summary>
    internal int BandCount => Subband switch
    {
        JpegXrSubband.DcOnly => 1,
        JpegXrSubband.NoHighpass => Number2,
        JpegXrSubband.NoFlexbits => Number3,
        _ => Number4,
    };
}
