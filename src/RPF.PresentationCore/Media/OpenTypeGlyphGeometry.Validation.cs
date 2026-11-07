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

    /// <summary>The scaled-offset flag, unresolved for nonidentity transforms.</summary>
    private const ushort ScaledOffsetMask = 0x0800;

    /// <summary>The exact raw F2DOT14 integer-coefficient step.</summary>
    private const int IntegerCoefficientStep = 0x4000;

    /// <summary>The highest point declaration verified against native WPF for singleton composites.</summary>
    private const int MaximumSupportedSingletonPointDeclaration = 65_526;

    /// <summary>The highest direct component declaration verified against native WPF for singleton composites.</summary>
    private const int MaximumSupportedSingletonComponentDeclaration = 65_531;

    /// <summary>The exact raw F2DOT14 identity matrix.</summary>
    private static readonly OpenTypeGlyphGraph.ComponentTransform IdentityTransform = new(0x4000, 0, 0, 0x4000);

    /// <summary>Rejects unsupported components before assembling flattened points.</summary>
    /// <param name="graph">The independently bounded reachable glyph graph.</param>
    /// <returns>Whether a present zero-contour leaf clears the requested composite outline.</returns>
    private static bool ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var clearsOutline = false;
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (graph.RootComponentDepth != 0 && glyph.Components.Count == 0)
            {
                if (glyph.Bounds is null)
                {
                    throw new NotSupportedException("Components without a glyph record are outside the verified composite subset.");
                }

                clearsOutline |= glyph.ContourCount == 0;
            }

            foreach (var component in glyph.Components)
            {
                ValidateComponent(component);
            }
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

    /// <summary>Checks the declared TrueType limits required by composites that contain singleton contours.</summary>
    /// <param name="graph">The bounded reachable graph, including its declared profile.</param>
    /// <param name="outline">The flattened contours, including the singleton points.</param>
    private static void ValidateSingletonCompositeProfile(OpenTypeGlyphGraph graph, OpenTypeGlyphOutline outline)
    {
        if (graph.RootComponentDepth == 0)
        {
            return;
        }

        long pointCount = 0;
        var hasSingletonContour = false;
        foreach (var contour in outline.Contours)
        {
            pointCount += contour.RawPointCount;
            hasSingletonContour |= contour.RawPointCount == 1;
        }

        if (!hasSingletonContour)
        {
            return;
        }

        var profile = graph.Profile;
        ValidateSingletonCompositeDeclarationBounds(profile);

        if (pointCount > short.MaxValue)
        {
            throw new NotSupportedException("The composite outline containing a singleton contour exceeds the supported root point count.");
        }

        if (graph.RootComponentDepth > profile.MaxComponentDepth ||
            outline.Contours.Count > profile.MaxCompositeContours ||
            pointCount > profile.MaxCompositePoints)
        {
            throw new NotSupportedException("The TrueType maximum profile underdeclares the composite outline containing a singleton contour.");
        }

        ValidateSingletonCompositeLeaves(graph, profile);
    }

    /// <summary>Checks the independently verified maximum declarations for singleton composites.</summary>
    /// <param name="profile">The declared TrueType maximum profile.</param>
    private static void ValidateSingletonCompositeDeclarationBounds(OpenTypeGlyphGraph.MaximumProfile profile)
    {
        // These independent declaration bounds are empirical: larger values can clear the native outline.
        if (profile.MaxPoints <= MaximumSupportedSingletonPointDeclaration &&
            profile.MaxCompositePoints <= MaximumSupportedSingletonPointDeclaration &&
            profile.MaxComponentElements <= MaximumSupportedSingletonComponentDeclaration)
        {
            return;
        }

        throw new NotSupportedException("The TrueType maximum profile exceeds the supported point or direct component declaration for a singleton composite outline.");
    }

    /// <summary>Checks the declared simple-glyph limits for each leaf in a singleton composite.</summary>
    /// <param name="graph">The bounded reachable graph.</param>
    /// <param name="profile">The declared TrueType maximum profile.</param>
    private static void ValidateSingletonCompositeLeaves(OpenTypeGlyphGraph graph, OpenTypeGlyphGraph.MaximumProfile profile)
    {
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (glyph.Components.Count == 0 && (glyph.Points.Count > profile.MaxPoints || glyph.ContourEnds.Count > profile.MaxContours))
            {
                throw new NotSupportedException("The TrueType maximum profile underdeclares a simple glyph in a composite outline containing a singleton contour.");
            }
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
