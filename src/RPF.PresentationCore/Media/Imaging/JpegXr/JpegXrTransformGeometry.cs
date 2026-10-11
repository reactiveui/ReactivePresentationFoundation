// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strFwdTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Describes where the 4x4 blocks of a channel sit in the macroblock row buffers of the forward transform.</summary>
/// <param name="Step">The distance between two neighboring block columns.</param>
/// <param name="Lower">The position of the bottom-left block of a macroblock.</param>
/// <param name="Width">The distance the block columns of one macroblock cover.</param>
/// <param name="Blocks">The number of vertically adjacent blocks of a block column in the current row.</param>
/// <param name="Offset">The distance from the upper to the lower block of a pre filter pair.</param>
internal readonly record struct JpegXrTransformGeometry(int Step, int Lower, int Width, int Blocks, int Offset)
{
    /// <summary>The distance between two neighboring block columns of a full-resolution or 4:2:2 channel.</summary>
    private const int WideStep = 64;

    /// <summary>The position of the bottom-left block of a full-resolution or 4:2:2 macroblock.</summary>
    private const int WideLower = 48;

    /// <summary>The distance the block columns of a full-resolution macroblock cover.</summary>
    private const int FullWidth = 192;

    /// <summary>The number of vertically adjacent blocks of a full-resolution or 4:2:2 block column.</summary>
    private const int WideBlocks = 3;

    /// <summary>The distance between two neighboring block columns of a 4:2:0 channel.</summary>
    private const int NarrowStep = 32;

    /// <summary>The position of the bottom-left block of a 4:2:0 macroblock.</summary>
    private const int NarrowLower = 16;

    /// <summary>The distance from the bottom-left block to its bottom-left sample pair.</summary>
    private const int BottomLeftOffset = 10;

    /// <summary>The distance from the bottom-left block to its last right sample.</summary>
    private const int LastOffset = 11;

    /// <summary>The distance from the bottom-left block to its bottom row.</summary>
    private const int BottomOffset = 12;

    /// <summary>Gets the geometry of a full-resolution channel.</summary>
    internal static JpegXrTransformGeometry Full { get; } = new(WideStep, WideLower, FullWidth, WideBlocks, 0);

    /// <summary>Gets the geometry of a 4:2:2 chroma channel.</summary>
    internal static JpegXrTransformGeometry Chroma422 { get; } = new(WideStep, WideLower, WideStep, WideBlocks, 0);

    /// <summary>Gets the geometry of a 4:2:0 chroma channel.</summary>
    internal static JpegXrTransformGeometry Chroma420 { get; } = new(NarrowStep, NarrowLower, NarrowStep, 1, NarrowStep);

    /// <summary>Gets the position of the bottom-left corner sample pair of a macroblock.</summary>
    internal int BottomLeft => Lower + BottomLeftOffset;

    /// <summary>Gets the distance back from a column to the last right sample of the previous macroblock.</summary>
    internal int Last => Lower + LastOffset;

    /// <summary>Gets the distance from a block to the bottom row of its right neighbor.</summary>
    internal int BottomDistance => Lower + BottomOffset;
}
