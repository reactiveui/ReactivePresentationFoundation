// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Decodes composite records while preserving placement and rasterizer flags.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Reads complete raw component records and any trailing composite instructions.</summary>
    /// <param name="reader">The bounded reader after the glyph header.</param>
    /// <param name="id">The glyph ID.</param>
    /// <param name="contours">The original negative contour count.</param>
    /// <param name="bounds">The declared bounds.</param>
    /// <param name="glyphCount">The exclusive component glyph ID limit.</param>
    /// <param name="budget">The remaining budgets.</param>
    /// <returns>The raw composite glyph.</returns>
    private static Glyph ReadComposite(ref GlyphReader reader, ushort id, short contours, GlyphBounds bounds, int glyphCount, Budget budget)
    {
        var components = new List<Component>();
        var hasInstructions = false;
        ushort flags;
        do
        {
            budget.ChargeComponent();
            flags = reader.ReadUInt16();
            Require((flags & ReservedCompositeMask) == 0);
            Require(System.Numerics.BitOperations.PopCount((uint)(flags & TransformMask)) <= 1);
            Require(components.Count != 0 || (flags & XyArgumentsFlag) != 0);
            var child = reader.ReadUInt16();
            Require(child < glyphCount);
            var arguments = ReadArguments(ref reader, flags);
            var transform = ReadTransform(ref reader, flags);
            components.Add(new(flags, child, arguments.First, arguments.Second, transform));
            hasInstructions |= (flags & InstructionsFlag) != 0;
        }
        while ((flags & MoreComponentsFlag) != 0);

        var instructions = hasInstructions ? ReadInstructions(ref reader, budget) : [];
        return new(id, contours, bounds, [], [], components.ToArray(), instructions);
    }

    /// <summary>Reads signed XY offsets or unsigned point-number arguments at the selected width.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="flags">The component flags.</param>
    /// <returns>The exact argument values without resolving their placement.</returns>
    private static (int First, int Second) ReadArguments(ref GlyphReader reader, ushort flags)
    {
        var signed = (flags & XyArgumentsFlag) != 0;
        if ((flags & WordArgumentsFlag) != 0)
        {
            var first = reader.ReadUInt16();
            var second = reader.ReadUInt16();
            return signed ? (unchecked((short)first), unchecked((short)second)) : (first, second);
        }

        var firstByte = reader.ReadByte();
        var secondByte = reader.ReadByte();
        return signed ? (unchecked((sbyte)firstByte), unchecked((sbyte)secondByte)) : (firstByte, secondByte);
    }

    /// <summary>Reads one mutually exclusive transform layout without converting fixed-point coefficients.</summary>
    /// <param name="reader">The bounded glyph reader.</param>
    /// <param name="flags">The checked component flags.</param>
    /// <returns>The raw F2DOT14 coefficients, with an exact identity default.</returns>
    private static ComponentTransform ReadTransform(ref GlyphReader reader, ushort flags)
    {
        if ((flags & ScaleFlag) != 0)
        {
            var scale = reader.ReadInt16();
            return new(scale, 0, 0, scale);
        }

        if ((flags & AxisScaleFlag) != 0)
        {
            return new(reader.ReadInt16(), 0, 0, reader.ReadInt16());
        }

        return (flags & MatrixFlag) != 0
            ? new(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16())
            : new(F2Dot14One, 0, 0, F2Dot14One);
    }
}
