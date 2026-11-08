// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts bounded simple and composite TrueType contours into frozen geometry.</summary>
/// <remarks>
/// This internal subset uses native-WPF-observed separately rounded single-precision scaling, baseline
/// y inversion and the declared xMin/left-side-bearing origin. Empty glyphs are supported.
/// Raw x/y and horizontally corrected x must remain in the inclusive signed-word range.
/// Out-of-range base coordinates fail explicitly. Italic simulation wraps the corrected
/// coordinates after applying the shear to real points.
/// Quadratic conversion uses empirically verified native float weights after exact
/// design-space implied-point construction. Each component transform rounds its individual
/// coefficient products to the nearest 1/64 design unit with ties away from zero. Components may
/// use default or unscaled integer offsets, scaled offsets with identity matrices, or
/// ordinary real-point attachments.
/// A present zero-contour component anywhere in a composite clears the entire outline
/// after graph validation, bounded assembly and root-range validation, including when
/// other components use ordinary real-point attachments or inherited metrics. Singleton
/// contours retain their attachment points and emit no figures. Composites with singleton
/// contours, absent components, inherited metrics or fractional transforms must declare
/// sufficient point, contour and depth limits. Simple and composite point declarations up to 65526 and
/// direct component declarations up to 65531 are empirically verified. The flattened
/// root point limit is 32758 for graphs with absent components, metric flags or fractional
/// transforms, and 32767 for other composites with singleton contours. Graphs with absent
/// components or metric flags may have up to three component edges per path and up to two
/// direct components per glyph. Graphs with fractional transforms may have up to 20 component edges per path.
/// Every flagged component must have an identity transform. The unplaced
/// horizontal origin comes from the last flagged direct component at each level, stopping
/// at the current glyph when none is flagged. An absent component supplies a singleton
/// contour at (0, 0) before placement and uses zero as xMin when it supplies the metric
/// origin. Phantom points, conflicting offset flags and scaled offsets with nonidentity
/// matrices are rejected. Every product, transformed point and translated point must remain in
/// the selected signed-word domain.
/// Instructions and variations are not applied. This is not the
/// public GlyphTypeface.GetGlyphOutline contract.
/// </remarks>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The verified maximum component-edge depth for graphs with fractional transforms.</summary>
    private const int MaximumFractionalTransformDepth = 20;

    /// <summary>The fixed-point factor used by native WPF when computing the em scale.</summary>
    private const float NativeEmScaleFactor = 65_536F;

    /// <summary>The empirically observed separately rounded float endpoint weight.</summary>
    private const float CubicThird = 1F / 0x03;

    /// <summary>The complementary float control weight, which differs from rounded two divided by three.</summary>
    private const float CubicComplement = 1F - CubicThird;

    /// <summary>Creates geometry from one validated glyph in a standalone font.</summary>
    /// <param name="data">The complete standalone TrueType SFNT, including horizontal metrics and a supported cmap.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The positive finite rendering size representable as a nonzero finite float scale.</param>
    /// <param name="limits">The raw graph budgets, also used as default aggregate expansion/storage limits.</param>
    /// <returns>A frozen nonzero-winding geometry with closed filled figures.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size, glyph index or limits are outside the supported domain.</exception>
    /// <exception cref="InvalidDataException">Font data, a resource budget or a scaled coordinate is invalid.</exception>
    /// <exception cref="NotSupportedException">The font format, coordinate range or composite outline is unsupported.</exception>
    internal static StreamGeometry Read(ReadOnlySpan<byte> data, int glyphId, double renderingEmSize, OpenTypeGlyphGraph.ReadLimits limits)
        => Read(data, glyphId, renderingEmSize, limits, new(limits.MaximumPoints, limits.MaximumPoints, limits.MaximumPoints, limits.MaximumComponents, limits.MaximumDepth));

    /// <summary>Creates geometry with independent raw decoding and flattened storage/work budgets.</summary>
    /// <param name="data">The complete standalone TrueType SFNT.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The positive finite rendering size within the supported float domain.</param>
    /// <param name="limits">The independent raw decoding budgets.</param>
    /// <param name="expansionLimits">The cumulative cached-point/contour, emitted-segment, component-operation and path-depth budgets.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <param name="italicSimulation">Whether to shear the assembled real points.</param>
    /// <returns>The complete frozen geometry.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A size, glyph index or limit is unsupported.</exception>
    /// <exception cref="InvalidDataException">Font data, a coordinate conversion or a work/storage budget is invalid.</exception>
    /// <exception cref="NotSupportedException">A component policy or coordinate lies outside the verified subset.</exception>
    internal static StreamGeometry Read(
        ReadOnlySpan<byte> data,
        int glyphId,
        double renderingEmSize,
        OpenTypeGlyphGraph.ReadLimits limits,
        OpenTypeGlyphOutline.ExpansionLimits expansionLimits,
        int directoryOffset = 0,
        bool italicSimulation = false)
    {
        var (metrics, scale) = ReadMetricsAndScale(data, renderingEmSize, directoryOffset);
        var graph = OpenTypeGlyphGraph.Read(data, glyphId, limits, directoryOffset);
        var (clearsOutline, hasRestrictedPointCount, metricGlyphId) = ValidateGraph(graph);
        var metricGlyph = graph.Glyphs[metricGlyphId];
        var origin = (metricGlyph.Bounds?.XMin ?? 0) - metrics.GetLeftSideBearing(metricGlyph.GlyphId);
        var outline = OpenTypeGlyphOutline.CreateForGeometry(
            graph,
            expansionLimits,
            italicSimulation ? CreateItalicTransform(origin) : null);
        ValidateCompositeProfile(graph, outline, hasRestrictedPointCount);
        if (!italicSimulation)
        {
            ValidateRootRange(outline, origin);
        }

        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        if (!clearsOutline)
        {
            using var context = geometry.Open();
            WriteContours(context, outline, italicSimulation ? 0 : origin, scale);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Reads the horizontal metrics and validates the native single-precision rendering scale.</summary>
    /// <param name="data">The complete TrueType font.</param>
    /// <param name="renderingEmSize">The rendering size in device-independent units.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset.</param>
    /// <returns>The horizontal metrics and scale.</returns>
    private static (OpenTypeFontMetrics Metrics, float Scale) ReadMetricsAndScale(ReadOnlySpan<byte> data, double renderingEmSize, int directoryOffset)
    {
        var size = (float)renderingEmSize;
        if (!double.IsFinite(renderingEmSize) || !float.IsFinite(size) || size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderingEmSize));
        }

        var metrics = OpenTypeFontMetrics.Parse(data, directoryOffset);
        var fixedPointSize = size / NativeEmScaleFactor;
        var fixedPointScale = fixedPointSize / metrics.UnitsPerEm;
        var scale = fixedPointScale * NativeEmScaleFactor;
        if (scale == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderingEmSize));
        }

        return (metrics, scale);
    }

    /// <summary>Creates the per-glyph transform with its selected horizontal metric origin.</summary>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <returns>The real-point transform.</returns>
    private static Func<OpenTypeGlyphOutline.OutlinePoint, OpenTypeGlyphOutline.OutlinePoint> CreateItalicTransform(int origin) =>
        point => SimulateItalicPoint(point, origin);

    /// <summary>Corrects the baseline origin and shears a real point before constructing implied points.</summary>
    /// <param name="point">The real point in the assembled glyph.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <returns>The transformed design point with the corrected origin.</returns>
    private static OpenTypeGlyphOutline.OutlinePoint SimulateItalicPoint(OpenTypeGlyphOutline.OutlinePoint point, int origin)
    {
        const int fractionScale = 64;
        ValidateCorrectedPoint(point, origin);
        return point with { X = OpenTypeItalicSimulation.GetOutlineX(point.X - origin, point.Y, fractionScale) };
    }

    /// <summary>Writes exact mathematical contour commands with native-observed float conversion.</summary>
    /// <param name="context">The exclusively owned output context.</param>
    /// <param name="outline">The exact design-space line/quadratic contours.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <param name="scale">The single-precision em scale.</param>
    private static void WriteContours(StreamGeometryContext context, OpenTypeGlyphOutline outline, int origin, float scale)
    {
        foreach (var contour in outline.Contours)
        {
            if (contour.RawPointCount == 1)
            {
                continue;
            }

            var previous = Scale(contour.Start, origin, scale);
            context.BeginFigure(Widen(previous), true, true);
            foreach (var segment in contour.Segments)
            {
                var endpoint = Scale(segment.End, origin, scale);
                if (segment.Kind == OpenTypeGlyphOutline.SegmentKind.Line)
                {
                    context.LineTo(Widen(endpoint), true, false);
                }
                else
                {
                    var control = Scale(segment.Control, origin, scale);
                    context.BezierTo(Weighted(previous, control), Weighted(endpoint, control), Widen(endpoint), true, false);
                }

                previous = endpoint;
            }
        }
    }

    /// <summary>Applies the verified float scale and baseline origin without fused arithmetic.</summary>
    /// <param name="point">The raw design-space point.</param>
    /// <param name="origin">The declared minimum x minus the horizontal bearing.</param>
    /// <param name="scale">The validated single-precision em scale.</param>
    /// <returns>The finite single-precision rendering coordinate.</returns>
    private static FloatPoint Scale(OpenTypeGlyphOutline.OutlinePoint point, int origin, float scale)
    {
        var horizontal = (float)(point.X - origin) * scale;
        var vertical = (float)-point.Y * scale;
        if (!float.IsFinite(horizontal) || !float.IsFinite(vertical))
        {
            throw new InvalidDataException("A scaled glyph coordinate exceeds the supported finite single-precision range.");
        }

        return new(horizontal, vertical);
    }

    /// <summary>Combines separately rounded float products without a fused multiply-add.</summary>
    /// <param name="endpoint">The scaled quadratic endpoint.</param>
    /// <param name="control">The scaled quadratic control.</param>
    /// <returns>The widened cubic control.</returns>
    private static Point Weighted(FloatPoint endpoint, FloatPoint control)
    {
        var horizontal = (endpoint.X * CubicThird) + (control.X * CubicComplement);
        var vertical = (endpoint.Y * CubicThird) + (control.Y * CubicComplement);
        return Widen(new(horizontal, vertical));
    }

    /// <summary>Widens stored float values, normalizing zero coordinates as observed in native glyph output.</summary>
    /// <param name="point">The finite float point.</param>
    /// <returns>The geometry coordinate.</returns>
    private static Point Widen(FloatPoint point) => new(WidenCoordinate(point.X), WidenCoordinate(point.Y));

    /// <summary>Normalizes either signed zero while preserving every nonzero float value.</summary>
    /// <param name="value">The coordinate to widen.</param>
    /// <returns>The widened coordinate.</returns>
    private static double WidenCoordinate(float value) => (BitConverter.SingleToInt32Bits(value) & 0x7fffffff) == 0 ? 0D : value;

    /// <summary>Preserves native precision through coordinate and cubic conversion.</summary>
    /// <param name="X">The horizontal float coordinate.</param>
    /// <param name="Y">The vertical float coordinate.</param>
    private readonly record struct FloatPoint(float X, float Y);
}
