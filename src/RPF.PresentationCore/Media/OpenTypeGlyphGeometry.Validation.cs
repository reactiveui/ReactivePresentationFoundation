// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Restricts rendering conversion to independently verified component and coordinate policies.</summary>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The component metric-inheritance flag.</summary>
    private const ushort UseMyMetricsMask = 0x0200;

    /// <summary>The mutually exclusive component-offset flags.</summary>
    private const ushort BothOffsetFlags = 0x1800;

    /// <summary>The exact raw F2DOT14 identity matrix.</summary>
    private static readonly OpenTypeGlyphGraph.ComponentTransform IdentityTransform = new(0x4000, 0, 0, 0x4000);

    /// <summary>Rejects unsupported components before assembling flattened points.</summary>
    /// <param name="graph">The independently bounded reachable glyph graph.</param>
    private static void ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var compound = graph.Glyphs[graph.RootGlyphId].ContourCount < 0;
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (compound && glyph.Components.Count == 0)
            {
                ValidateComponentLeaf(glyph);
            }

            foreach (var component in glyph.Components)
            {
                if (component.Transform != IdentityTransform || (component.Flags & UseMyMetricsMask) != 0 || (component.Flags & BothOffsetFlags) == BothOffsetFlags)
                {
                    throw new NotSupportedException("Only identity components without metric inheritance or conflicting offset flags are supported.");
                }
            }
        }
    }

    /// <summary>Excludes native empty-component clearing and unverified singleton-component behavior.</summary>
    /// <param name="glyph">The raw simple component leaf.</param>
    private static void ValidateComponentLeaf(OpenTypeGlyphGraph.Glyph glyph)
    {
        if (glyph.Points.Count == 0)
        {
            throw new NotSupportedException("Empty components can clear the native composite and are outside the verified subset.");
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
