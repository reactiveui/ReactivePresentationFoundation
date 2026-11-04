// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Decodes simple contour endpoints, repeated flags and signed coordinate deltas.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Reads simple glyph data without inserting implied curve points.</summary>
    /// <param name="reader">The bounded glyph reader after its header.</param>
    /// <param name="id">The glyph ID.</param>
    /// <param name="contours">The nonnegative contour count.</param>
    /// <param name="bounds">The declared bounds.</param>
    /// <param name="budget">The remaining budgets.</param>
    /// <returns>The raw simple glyph.</returns>
    private static Glyph ReadSimple(ref GlyphReader reader, ushort id, short contours, GlyphBounds bounds, Budget budget)
    {
        if (contours == 0)
        {
            var emptyInstructions = reader.Remaining >= WordSize ? ReadInstructions(ref reader, budget) : [];
            return new(id, contours, bounds, [], [], [], emptyInstructions);
        }

        Require(contours <= budget.RemainingPoints);
        var endpoints = ReadEndpoints(ref reader, contours);
        var pointCount = endpoints[^1] + 1;
        budget.ChargePoints(pointCount);
        var instructions = ReadInstructions(ref reader, budget);
        var flags = ReadFlags(ref reader, pointCount);
        var points = ReadPoints(ref reader, flags);
        return new(id, contours, bounds, endpoints, points, [], instructions);
    }

    /// <summary>Reads strictly increasing contour endpoints before allocating point storage.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="contours">The positive contour count.</param>
    /// <returns>The contour endpoint indices.</returns>
    private static ushort[] ReadEndpoints(ref GlyphReader reader, int contours)
    {
        var bytes = reader.ReadBytes(contours * WordSize);
        var endpoints = new ushort[contours];
        for (var i = 0; i < endpoints.Length; i++)
        {
            endpoints[i] = U16(bytes, i * WordSize);
            Require(i == 0 || endpoints[i] > endpoints[i - 1]);
        }

        return endpoints;
    }

    /// <summary>Expands flag repetitions using their additional-repeat-count semantics.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="pointCount">The previously charged point count.</param>
    /// <returns>The logical flags with the storage-only repeat bit cleared.</returns>
    private static byte[] ReadFlags(ref GlyphReader reader, int pointCount)
    {
        var flags = new byte[pointCount];
        for (var index = 0; index < flags.Length;)
        {
            var value = reader.ReadByte();
            Require((value & ReservedSimpleFlag) == 0);
            var additional = (value & RepeatFlag) != 0 ? reader.ReadByte() : 0;
            Require(additional < flags.Length - index);
            var count = additional + 1;
            flags.AsSpan(index, count).Fill((byte)(value & ~RepeatFlag));
            index += count;
        }

        return flags;
    }

    /// <summary>Accumulates exact signed x and y deltas in the source point order.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="flags">The expanded logical flags.</param>
    /// <returns>The raw accumulated points.</returns>
    private static GlyphPoint[] ReadPoints(ref GlyphReader reader, byte[] flags)
    {
        var points = new GlyphPoint[flags.Length];
        var coordinate = 0;
        for (var i = 0; i < points.Length; i++)
        {
            coordinate += ReadDelta(ref reader, flags[i], XShortFlag, XSameFlag);
            points[i] = new(coordinate, 0, flags[i]);
        }

        coordinate = 0;
        for (var i = 0; i < points.Length; i++)
        {
            coordinate += ReadDelta(ref reader, flags[i], YShortFlag, YSameFlag);
            points[i] = new(points[i].X, coordinate, flags[i]);
        }

        return points;
    }

    /// <summary>Reads a zero, signed-byte-magnitude or signed-word coordinate delta.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="flags">The logical point flags.</param>
    /// <param name="shortMask">The corresponding short-vector bit.</param>
    /// <param name="sameMask">The corresponding same-or-positive bit.</param>
    /// <returns>The exact signed delta.</returns>
    private static int ReadDelta(ref GlyphReader reader, byte flags, byte shortMask, byte sameMask)
    {
        if ((flags & shortMask) != 0)
        {
            var magnitude = reader.ReadByte();
            return (flags & sameMask) != 0 ? magnitude : -magnitude;
        }

        return (flags & sameMask) != 0 ? 0 : reader.ReadInt16();
    }
}
