// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Restricts rendering conversion to independently verified component and coordinate policies.</summary>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The component metric-inheritance flag.</summary>
    private const ushort UseMyMetricsMask = 0x0200;

    /// <summary>The flag that selects XY offsets instead of point attachments.</summary>
    private const ushort XyArgumentsMask = 0x0002;

    /// <summary>The mutually exclusive component-offset flags.</summary>
    private const ushort BothOffsetFlags = 0x1800;

    /// <summary>The scaled-offset flag, unresolved for nonidentity transforms.</summary>
    private const ushort ScaledOffsetMask = 0x0800;

    /// <summary>The exact raw F2DOT14 integer-coefficient step.</summary>
    private const int IntegerCoefficientStep = 0x4000;

    /// <summary>The exact raw F2DOT14 identity matrix.</summary>
    private static readonly OpenTypeGlyphGraph.ComponentTransform IdentityTransform = new(0x4000, 0, 0, 0x4000);

    /// <summary>Rejects unsupported components before assembling flattened points.</summary>
    /// <param name="graph">The independently bounded reachable glyph graph.</param>
    /// <returns>Whether a present zero-contour leaf clears the requested composite outline.</returns>
    private static bool ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var compound = graph.Glyphs[graph.RootGlyphId].ContourCount < 0;
        var clearsOutline = false;
        var hasPointAttachment = false;
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (compound && glyph.Components.Count == 0)
            {
                clearsOutline |= ValidateComponentLeaf(glyph);
            }

            foreach (var component in glyph.Components)
            {
                ValidateComponent(component);
                hasPointAttachment |= (component.Flags & XyArgumentsMask) == 0;
            }
        }

        if (clearsOutline && hasPointAttachment)
        {
            throw new NotSupportedException("Composites with a zero-contour component and point attachments are outside the verified subset.");
        }

        return clearsOutline;
    }

    /// <summary>Restricts transforms to exact integer products with verified unscaled placement.</summary>
    /// <param name="component">The validated raw component record.</param>
    private static void ValidateComponent(OpenTypeGlyphGraph.Component component)
    {
        if ((component.Flags & UseMyMetricsMask) != 0 || (component.Flags & BothOffsetFlags) == BothOffsetFlags)
        {
            throw new NotSupportedException("Metric inheritance and conflicting offset flags are outside the verified composite subset.");
        }

        var matrix = component.Transform;
        if (matrix.XScale % IntegerCoefficientStep != 0 || matrix.Scale01 % IntegerCoefficientStep != 0 || matrix.Scale10 % IntegerCoefficientStep != 0 || matrix.YScale % IntegerCoefficientStep != 0)
        {
            throw new NotSupportedException("Fractional component matrices require separately verified native quantization policies.");
        }

        if (matrix == IdentityTransform || (component.Flags & ScaledOffsetMask) == 0)
        {
            return;
        }

        throw new NotSupportedException("Scaled offsets with nonidentity transforms require separately verified native magnitude and rounding policies.");
    }

    /// <summary>Recognizes present zero-contour leaves and rejects absent or singleton leaves.</summary>
    /// <param name="glyph">The raw simple component leaf.</param>
    /// <returns>Whether the leaf is a present zero-contour glyph.</returns>
    private static bool ValidateComponentLeaf(OpenTypeGlyphGraph.Glyph glyph)
    {
        if (glyph.ContourCount == 0 && glyph.Bounds is not null)
        {
            return true;
        }

        if (glyph.Points.Count == 0)
        {
            throw new NotSupportedException("Components without a glyph record are outside the verified composite subset.");
        }

        var first = 0;
        foreach (var end in glyph.ContourEnds)
        {
            if (end == first)
            {
                throw new NotSupportedException("Singleton component contours are outside the verified composite subset.");
            }

            first = end + 1;
        }

        return false;
    }

    /// <summary>Checks the root origin correction for every raw/control/implied point before geometry allocation.</summary>
    /// <param name="outline">The signed-word assembled contours.</param>
    /// <param name="origin">The root declared minimum minus its independent bearing.</param>
    private static void ValidateRootRange(OpenTypeGlyphOutline outline, int origin)
    {
        foreach (var contour in outline.Contours)
        {
            ValidateCorrectedPoint(contour.Start, origin);
            foreach (var segment in contour.Segments)
            {
                if (segment.Kind == OpenTypeGlyphOutline.SegmentKind.Quadratic)
                {
                    ValidateCorrectedPoint(segment.Control, origin);
                }

                ValidateCorrectedPoint(segment.End, origin);
            }
        }
    }

    /// <summary>Rejects corrected coordinates that would enter native signed-word wrapping.</summary>
    /// <param name="point">The exact assembled design point.</param>
    /// <param name="origin">The root origin correction.</param>
    private static void ValidateCorrectedPoint(OpenTypeGlyphOutline.OutlinePoint point, int origin)
    {
        var corrected = point.X - origin;
        if (corrected is >= short.MinValue and <= short.MaxValue)
        {
            return;
        }

        throw new NotSupportedException("A horizontally corrected root coordinate exceeds the verified signed-word range.");
    }
}
