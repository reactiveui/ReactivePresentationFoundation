// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Restricts rendering conversion to independently verified component and coordinate policies.</summary>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The component metric-inheritance flag.</summary>
    private const ushort UseMyMetricsMask = 0x0200;

    /// <summary>The verified maximum number of direct components per glyph with absent components or metric flags.</summary>
    private const int MaximumRestrictedCompositeComponents = 2;

    /// <summary>The verified maximum component-edge depth with absent components or metric flags.</summary>
    private const int MaximumRestrictedCompositeDepth = 3;

    /// <summary>The highest flattened root point count verified for absent components, metric flags or fractional transforms.</summary>
    private const int MaximumRestrictedCompositePointCount = 32_758;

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
    /// <returns>The clearing flag, whether the lower flattened point limit applies, and the metric source.</returns>
    private static (bool ClearsOutline, bool HasRestrictedPointCount, ushort MetricGlyphId) ValidateGraph(OpenTypeGlyphGraph graph)
    {
        var clearsOutline = false;
        var hasMetricFlags = false;
        var hasFractionalTransforms = false;
        var hasAbsentComponents = false;
        foreach (var glyph in graph.Glyphs.Values)
        {
            if (glyph.GlyphId != graph.RootGlyphId)
            {
                clearsOutline |= glyph.ContourCount == 0;
                hasAbsentComponents |= glyph.ContourCount is null;
            }

            foreach (var component in glyph.Components)
            {
                ValidateComponent(component);
                hasMetricFlags |= (component.Flags & UseMyMetricsMask) != 0;
                hasFractionalTransforms |= HasFractionalCoefficient(component.Transform);
            }
        }

        if (hasFractionalTransforms && graph.RootComponentDepth > MaximumFractionalTransformDepth)
        {
            throw new NotSupportedException("Fractional transforms require a composite of depth at most twenty.");
        }

        var restrictCompositeShape = hasMetricFlags || hasAbsentComponents;
        if (restrictCompositeShape)
        {
            ValidateRestrictedComponents(graph);
        }

        var metricGlyphId = hasMetricFlags ? FindMetricGlyphId(graph, graph.RootGlyphId) : graph.RootGlyphId;
        return (clearsOutline, restrictCompositeShape || hasFractionalTransforms, metricGlyphId);
    }

    /// <summary>Follows the last flagged direct component at each level of the bounded graph.</summary>
    /// <param name="graph">The validated reachable glyph graph of depth at most three.</param>
    /// <param name="glyphId">The current glyph whose direct components can supply metrics.</param>
    /// <returns>The glyph at the end of the selected chain.</returns>
    private static ushort FindMetricGlyphId(OpenTypeGlyphGraph graph, ushort glyphId)
    {
        var components = graph.Glyphs[glyphId].Components;
        for (var index = components.Count - 1; index >= 0; index--)
        {
            var component = components[index];
            if ((component.Flags & UseMyMetricsMask) != 0)
            {
                return FindMetricGlyphId(graph, component.GlyphId);
            }
        }

        return glyphId;
    }

    /// <summary>Restricts absent components and metric flags to a small graph with identity metric sources.</summary>
    /// <param name="graph">The validated reachable glyph graph.</param>
    private static void ValidateRestrictedComponents(OpenTypeGlyphGraph graph)
    {
        if (graph.RootComponentDepth > MaximumRestrictedCompositeDepth)
        {
            throw new NotSupportedException("Absent components and metric inheritance require a composite of depth at most three.");
        }

        foreach (var glyph in graph.Glyphs.Values)
        {
            if (glyph.Components.Count > MaximumRestrictedCompositeComponents)
            {
                throw new NotSupportedException("Absent components and metric inheritance support at most two direct components per composite glyph.");
            }

            foreach (var component in glyph.Components)
            {
                if ((component.Flags & UseMyMetricsMask) != 0 && component.Transform != IdentityTransform)
                {
                    throw new NotSupportedException("Metric inheritance requires an identity transform for each source.");
                }
            }
        }
    }

    /// <summary>Restricts offset flags to the verified placement rules.</summary>
    /// <param name="component">The validated raw component record.</param>
    private static void ValidateComponent(OpenTypeGlyphGraph.Component component)
    {
        if ((component.Flags & BothOffsetFlags) == BothOffsetFlags)
        {
            throw new NotSupportedException("Conflicting offset flags are outside the verified composite subset.");
        }

        if (component.Transform == IdentityTransform || (component.Flags & ScaledOffsetMask) == 0)
        {
            return;
        }

        throw new NotSupportedException("Scaled offsets with nonidentity transforms require separately verified native magnitude and rounding policies.");
    }

    /// <summary>Checks the verified profile for composites with singleton contours, absent components, inherited metrics or fractional transforms.</summary>
    /// <param name="graph">The bounded reachable graph, including its declared profile.</param>
    /// <param name="outline">The flattened contours, including the singleton points.</param>
    /// <param name="hasRestrictedPointCount">Whether absent components, metric flags or fractional transforms require the lower verified point limit.</param>
    private static void ValidateCompositeProfile(OpenTypeGlyphGraph graph, OpenTypeGlyphOutline outline, bool hasRestrictedPointCount)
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

        if (!hasSingletonContour && !hasRestrictedPointCount)
        {
            return;
        }

        var profile = graph.Profile;
        ValidateCompositeDeclarationBounds(profile);
        var maximumPointCount = hasRestrictedPointCount ? MaximumRestrictedCompositePointCount : short.MaxValue;
        ValidateCompositeProfileCounts(graph, outline.Contours.Count, pointCount, maximumPointCount);
        ValidateCompositeLeaves(graph, profile);
    }

    /// <summary>Identifies matrices subject to fractional composite profile checks.</summary>
    /// <param name="matrix">The raw signed F2DOT14 coefficients.</param>
    /// <returns>Whether at least one coefficient is fractional.</returns>
    private static bool HasFractionalCoefficient(OpenTypeGlyphGraph.ComponentTransform matrix)
        => matrix.XScale % IntegerCoefficientStep != 0 || matrix.Scale01 % IntegerCoefficientStep != 0 ||
           matrix.Scale10 % IntegerCoefficientStep != 0 || matrix.YScale % IntegerCoefficientStep != 0;

    /// <summary>Checks the flattened point count and the declarations required to hold the outline.</summary>
    /// <param name="graph">The bounded reachable graph, including its declared profile.</param>
    /// <param name="contourCount">The number of flattened contours.</param>
    /// <param name="pointCount">The number of flattened real points.</param>
    /// <param name="maximumPointCount">The verified flattened point limit for this composite.</param>
    private static void ValidateCompositeProfileCounts(OpenTypeGlyphGraph graph, int contourCount, long pointCount, int maximumPointCount)
    {
        if (pointCount > maximumPointCount)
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
            if (glyph.Components.Count != 0)
            {
                continue;
            }

            // The renderer expands an absent component into one real point and one contour.
            var isAbsentComponent = glyph.GlyphId != graph.RootGlyphId && glyph.ContourCount is null;
            var pointCount = isAbsentComponent ? 1 : glyph.Points.Count;
            var contourCount = isAbsentComponent ? 1 : glyph.ContourEnds.Count;
            if (pointCount > profile.MaxPoints || contourCount > profile.MaxContours)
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
