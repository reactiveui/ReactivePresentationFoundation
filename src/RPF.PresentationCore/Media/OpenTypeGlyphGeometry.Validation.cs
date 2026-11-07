// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Restricts rendering conversion to independently verified component and coordinate policies.</summary>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The component metric-inheritance flag.</summary>
    private const ushort UseMyMetricsMask = 0x0200;

    /// <summary>The component XY placement flag.</summary>
    private const ushort XyArgumentsMask = 0x0002;

    /// <summary>The verified maximum number of direct components when inheriting metrics.</summary>
    private const int MaximumMetricComponents = 2;

    /// <summary>The mutually exclusive component-offset flags.</summary>
    private const ushort BothOffsetFlags = 0x1800;

    /// <summary>The scaled-offset flag, unresolved for nonidentity transforms.</summary>
    private const ushort ScaledOffsetMask = 0x0800;

    /// <summary>The exact raw F2DOT14 integer-coefficient step.</summary>
    private const int IntegerCoefficientStep = 0x4000;

    /// <summary>The highest point declaration verified against native WPF for these composite profiles.</summary>
    private const int MaximumSupportedCompositePointDeclaration = 65_526;

    /// <summary>The highest direct component declaration verified against native WPF for these composite profiles.</summary>
    private const int MaximumSupportedCompositeComponentDeclaration = 65_531;

    /// <summary>The exact raw F2DOT14 identity matrix.</summary>
    private static readonly OpenTypeGlyphGraph.ComponentTransform IdentityTransform = new(0x4000, 0, 0, 0x4000);

    /// <summary>Rejects unsupported components before assembling flattened points.</summary>
    /// <param name="graph">The independently bounded reachable glyph graph.</param>
    /// <returns>Whether a present zero-contour leaf clears the outline and the inherited metric source, if any.</returns>
    private static (bool ClearsOutline, ushort? MetricGlyphId) ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var clearsOutline = false;
        var inheritsMetrics = false;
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
                if ((component.Flags & UseMyMetricsMask) != 0)
                {
                    inheritsMetrics = true;
                }
            }
        }

        if (!inheritsMetrics)
        {
            return (clearsOutline, null);
        }

        ValidateMetricComponents(graph, clearsOutline);
        return (clearsOutline, FindMetricGlyphId(graph));
    }

    /// <summary>Finds the last direct component selected as a metric source.</summary>
    /// <param name="graph">The validated reachable glyph graph.</param>
    /// <returns>The selected metric glyph, if a direct component supplies one.</returns>
    private static ushort? FindMetricGlyphId(OpenTypeGlyphGraph graph)
    {
        ushort? metricGlyphId = null;
        foreach (var component in graph.Glyphs[graph.RootGlyphId].Components)
        {
            if ((component.Flags & UseMyMetricsMask) != 0)
            {
                metricGlyphId = component.GlyphId;
            }
        }

        return metricGlyphId;
    }

    /// <summary>Restricts metric inheritance to a small direct composite with XY placement.</summary>
    /// <param name="graph">The validated reachable glyph graph.</param>
    /// <param name="clearsOutline">Whether the graph contains a zero-contour component.</param>
    private static void ValidateMetricComponents(OpenTypeGlyphGraph graph, bool clearsOutline)
    {
        var components = graph.Glyphs[graph.RootGlyphId].Components;
        if (clearsOutline || graph.RootComponentDepth != 1 || components.Count > MaximumMetricComponents)
        {
            throw new NotSupportedException("Metric inheritance requires one or two direct simple components with contours.");
        }

        foreach (var component in components)
        {
            if ((component.Flags & XyArgumentsMask) == 0)
            {
                throw new NotSupportedException("Metric inheritance requires XY placement for every component.");
            }

            if ((component.Flags & UseMyMetricsMask) != 0 && component.Transform != IdentityTransform)
            {
                throw new NotSupportedException("Metric inheritance requires an identity transform for each source.");
            }
        }
    }

    /// <summary>Restricts transforms to exact integer products with verified unscaled placement.</summary>
    /// <param name="component">The validated raw component record.</param>
    private static void ValidateComponent(OpenTypeGlyphGraph.Component component)
    {
        if ((component.Flags & BothOffsetFlags) == BothOffsetFlags)
        {
            throw new NotSupportedException("Conflicting offset flags are outside the verified composite subset.");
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

    /// <summary>Checks the verified profile for composites with singleton contours or inherited metrics.</summary>
    /// <param name="graph">The bounded reachable graph, including its declared profile.</param>
    /// <param name="outline">The flattened contours, including the singleton points.</param>
    /// <param name="inheritsMetrics">Whether a component supplies the outline's horizontal origin.</param>
    private static void ValidateCompositeProfile(OpenTypeGlyphGraph graph, OpenTypeGlyphOutline outline, bool inheritsMetrics)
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

        if (inheritsMetrics && hasSingletonContour)
        {
            throw new NotSupportedException("Metric inheritance with singleton contours is outside the verified composite subset.");
        }

        if (!hasSingletonContour && !inheritsMetrics)
        {
            return;
        }

        var profile = graph.Profile;
        ValidateCompositeDeclarationBounds(profile);
        ValidateCompositeProfileCounts(graph, outline.Contours.Count, pointCount);
        ValidateCompositeLeaves(graph, profile);
    }

    /// <summary>Checks the flattened point count and the declarations required to hold the outline.</summary>
    /// <param name="graph">The bounded reachable graph, including its declared profile.</param>
    /// <param name="contourCount">The number of flattened contours.</param>
    /// <param name="pointCount">The number of flattened real points.</param>
    private static void ValidateCompositeProfileCounts(OpenTypeGlyphGraph graph, int contourCount, long pointCount)
    {
        if (pointCount > short.MaxValue)
        {
            throw new NotSupportedException("The composite outline exceeds the supported root point count.");
        }

        var profile = graph.Profile;
        if (graph.RootComponentDepth <= profile.MaxComponentDepth &&
            contourCount <= profile.MaxCompositeContours &&
            pointCount <= profile.MaxCompositePoints)
        {
            return;
        }

        throw new NotSupportedException("The TrueType maximum profile underdeclares the composite outline.");
    }

    /// <summary>Checks the independently verified maximum declarations for checked composite profiles.</summary>
    /// <param name="profile">The declared TrueType maximum profile.</param>
    private static void ValidateCompositeDeclarationBounds(OpenTypeGlyphGraph.MaximumProfile profile)
    {
        // These independent declaration bounds are empirical: larger values can clear the native outline.
        if (profile.MaxPoints <= MaximumSupportedCompositePointDeclaration &&
            profile.MaxCompositePoints <= MaximumSupportedCompositePointDeclaration &&
            profile.MaxComponentElements <= MaximumSupportedCompositeComponentDeclaration)
        {
            return;
        }

        throw new NotSupportedException("The TrueType maximum profile exceeds the supported point or direct component declaration for the composite outline.");
    }

    /// <summary>Checks the declared simple-glyph limits for each leaf in a checked composite profile.</summary>
    /// <param name="graph">The bounded reachable graph.</param>
    /// <param name="profile">The declared TrueType maximum profile.</param>
    private static void ValidateCompositeLeaves(OpenTypeGlyphGraph graph, OpenTypeGlyphGraph.MaximumProfile profile)
    {
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (glyph.Components.Count == 0 && (glyph.Points.Count > profile.MaxPoints || glyph.ContourEnds.Count > profile.MaxContours))
            {
                throw new NotSupportedException("The TrueType maximum profile underdeclares a simple glyph in the composite outline.");
            }
        }
    }

    /// <summary>Checks the root origin correction for every raw/control/implied point before geometry allocation.</summary>
    /// <param name="outline">The signed-word assembled contours.</param>
    /// <param name="origin">The selected metric glyph's declared minimum minus its raw bearing.</param>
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
