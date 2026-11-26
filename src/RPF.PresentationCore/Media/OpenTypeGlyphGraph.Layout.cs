// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Defines bounded glyph readers, traversal state and SFNT layout constants.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>The required TrueType SFNT and maximum-profile version.</summary>
    private const uint TrueTypeVersion = 0x00010000;

    /// <summary>The Apple TrueType SFNT signature.</summary>
    private const uint AppleTrueTypeVersion = 0x74727565;

    /// <summary>The head table tag.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The maxp table tag.</summary>
    private const uint MaxpTag = 0x6D617870;

    /// <summary>The loca table tag.</summary>
    private const uint LocaTag = 0x6C6F6361;

    /// <summary>The glyf table tag.</summary>
    private const uint GlyfTag = 0x676C7966;

    /// <summary>The required head magic value.</summary>
    private const uint HeadMagic = 0x5F0F3CF5;

    /// <summary>The head table minimum length.</summary>
    private const int HeadLength = 54;

    /// <summary>The TrueType maximum-profile length.</summary>
    private const int MaxpLength = 32;

    /// <summary>The head magic field offset.</summary>
    private const int HeadMagicOffset = 12;

    /// <summary>The maximum-profile glyph-count offset.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The maximum-profile simple point limit offset.</summary>
    private const int MaxPointsOffset = 6;

    /// <summary>The maximum-profile simple contour limit offset.</summary>
    private const int MaxContoursOffset = 8;

    /// <summary>The maximum-profile composite point limit offset.</summary>
    private const int MaxCompositePointsOffset = 10;

    /// <summary>The maximum-profile composite contour limit offset.</summary>
    private const int MaxCompositeContoursOffset = 12;

    /// <summary>The maximum-profile direct component limit offset.</summary>
    private const int MaxComponentElementsOffset = 28;

    /// <summary>The maximum-profile component depth limit offset.</summary>
    private const int MaxComponentDepthOffset = 30;

    /// <summary>The head location-format offset.</summary>
    private const int LocaFormatOffset = 50;

    /// <summary>The head glyph-data-format offset.</summary>
    private const int GlyphDataFormatOffset = 52;

    /// <summary>The byte size of an SFNT word.</summary>
    private const int WordSize = 2;

    /// <summary>The byte size of an SFNT double word.</summary>
    private const int DoubleWordSize = 4;

    /// <summary>The common glyph-header byte length.</summary>
    private const int GlyphHeaderLength = 10;

    /// <summary>The active-path traversal state.</summary>
    private const byte ActiveState = 1;

    /// <summary>The completely decoded traversal state.</summary>
    private const byte CompleteState = 2;

    /// <summary>The simple on-curve bit.</summary>
    private const byte OnCurveFlag = 0x01;

    /// <summary>The simple short-x-vector bit.</summary>
    private const byte XShortFlag = 0x02;

    /// <summary>The simple short-y-vector bit.</summary>
    private const byte YShortFlag = 0x04;

    /// <summary>The simple repeat bit.</summary>
    private const byte RepeatFlag = 0x08;

    /// <summary>The simple same-x or positive-short-x bit.</summary>
    private const byte XSameFlag = 0x10;

    /// <summary>The simple same-y or positive-short-y bit.</summary>
    private const byte YSameFlag = 0x20;

    /// <summary>The reserved simple flag bit.</summary>
    private const byte ReservedSimpleFlag = 0x80;

    /// <summary>The composite word-sized-arguments bit.</summary>
    private const ushort WordArgumentsFlag = 0x0001;

    /// <summary>The composite signed-XY-arguments bit.</summary>
    private const ushort XyArgumentsFlag = 0x0002;

    /// <summary>The composite uniform-scale bit.</summary>
    private const ushort ScaleFlag = 0x0008;

    /// <summary>The composite continuation bit.</summary>
    private const ushort MoreComponentsFlag = 0x0020;

    /// <summary>The composite independent-axis-scale bit.</summary>
    private const ushort AxisScaleFlag = 0x0040;

    /// <summary>The composite matrix bit.</summary>
    private const ushort MatrixFlag = 0x0080;

    /// <summary>The composite instruction-presence bit.</summary>
    private const ushort InstructionsFlag = 0x0100;

    /// <summary>The mutually exclusive composite transform bits.</summary>
    private const ushort TransformMask = ScaleFlag | AxisScaleFlag | MatrixFlag;

    /// <summary>The reserved composite bits.</summary>
    private const ushort ReservedCompositeMask = 0xE010;

    /// <summary>The exact F2DOT14 representation of one.</summary>
    private const short F2Dot14One = 0x4000;

    /// <summary>Reads an unsigned word from a validated SFNT header.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Reads a signed word from a validated SFNT header.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The signed word.</returns>
    private static short I16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16BigEndian(data[offset..]);

    /// <summary>Reads an unsigned double word from a validated SFNT header.</summary>
    /// <param name="data">The containing table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned double word.</returns>
    private static uint U32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Rejects malformed glyph data and exhausted resource limits.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The TrueType glyph data is malformed, cyclic or exceeds the configured resource limits.");
    }

    /// <summary>Stores one iterative traversal frame.</summary>
    /// <param name="GlyphId">The active glyph.</param>
    /// <param name="NextComponent">The next child index.</param>
    /// <param name="Depth">The current root-to-node edge count.</param>
    private readonly record struct Frame(ushort GlyphId, int NextComponent, int Depth);
}
