// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts bounded simple and composite TrueType contours into frozen geometry.</summary>
/// <remarks>
/// This reader uses native-WPF-observed separately rounded single-precision scaling, baseline
/// y inversion and the declared xMin/left-side-bearing origin. Empty glyphs are supported.
/// Italic simulation wraps the corrected coordinates after applying the shear to real points.
/// Quadratic conversion uses empirically verified native float weights after exact
/// design-space implied-point construction. Each component transform rounds its individual
/// coefficient products to the nearest 1/64 design unit with ties away from zero. Components may
/// use default or unscaled integer offsets, scaled offsets (the offset passes through the component matrix)
/// or ordinary real-point attachments; when both offset flags are set the unscaled offset wins.
/// A present zero-contour component anywhere in a composite clears the entire outline,
/// including when other components use ordinary real-point attachments or inherited metrics. Singleton
/// contours retain their attachment points and emit no figures. The unplaced
/// horizontal origin comes from the last flagged direct component at each level, stopping
/// at the current glyph when none is flagged. An absent component supplies a singleton
/// contour at (0, 0) before placement and uses zero as xMin when it supplies the metric
/// origin. An attachment to a phantom point is rejected as malformed. Composite depth, point count and
/// component count are bounded only by the resource limits of the caller; the declarations of the
/// maximum profile are not enforced.
/// Instructions and variations are not applied. This is not the
/// public GlyphTypeface.GetGlyphOutline contract.
/// </remarks>
internal static partial class OpenTypeGlyphGeometry
{
    /// <summary>The fixed-point factor used by native WPF when computing the em scale.</summary>
    private const float NativeEmScaleFactor = 65_536F;

    /// <summary>The empirically observed separately rounded float endpoint weight.</summary>
    private const float CubicThird = 1F / 0x03;

    /// <summary>The complementary float control weight, which differs from rounded two divided by three.</summary>
    private const float CubicComplement = 1F - CubicThird;

    /// <summary>Creates geometry from one validated glyph in a standalone font.</summary>
    /// <param name="data">The complete standalone TrueType SFNT, including horizontal metrics and a supported cmap.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The rendering size, positive in single precision.</param>
    /// <param name="limits">The raw graph budgets, also used as default aggregate expansion/storage limits.</param>
    /// <returns>A frozen nonzero-winding geometry with closed filled figures.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size, glyph index or limits are outside the supported domain.</exception>
    /// <exception cref="InvalidDataException">Font data or a resource budget is invalid.</exception>
    internal static StreamGeometry Read(ReadOnlySpan<byte> data, int glyphId, double renderingEmSize, OpenTypeGlyphGraph.ReadLimits limits)
        => Read(data, glyphId, renderingEmSize, limits, new(limits.MaximumPoints, limits.MaximumPoints, limits.MaximumPoints, limits.MaximumComponents, limits.MaximumDepth));

    /// <summary>Creates geometry with independent raw decoding and flattened storage/work budgets.</summary>
    /// <param name="data">The complete standalone TrueType SFNT.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The rendering size, positive in single precision.</param>
    /// <param name="limits">The independent raw decoding budgets.</param>
    /// <param name="expansionLimits">The cumulative cached-point/contour, emitted-segment, component-operation and path-depth budgets.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <param name="italicSimulation">Whether to shear the assembled real points.</param>
    /// <returns>The complete frozen geometry.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A size, glyph index or limit is unsupported.</exception>
    /// <exception cref="InvalidDataException">Font data or a work/storage budget is invalid.</exception>
    internal static StreamGeometry Read(
        ReadOnlySpan<byte> data,
        int glyphId,
        double renderingEmSize,
        OpenTypeGlyphGraph.ReadLimits limits,
        OpenTypeGlyphOutline.ExpansionLimits expansionLimits,
        int directoryOffset = 0,
        bool italicSimulation = false)
    {
        _ = CheckSize(renderingEmSize);
        var metrics = OpenTypeFontMetrics.Parse(data, directoryOffset);
        OpenTypeGlyphGraph.ValidateLimits(limits);
        return Read(data, OpenTypeGlyphGraph.ReadTables(data, directoryOffset), metrics, glyphId, renderingEmSize, new(limits, expansionLimits), (italicSimulation, false, false));
    }

    /// <summary>Creates geometry from the glyph tables and horizontal metrics of a face that were read before.</summary>
    /// <param name="data">The complete font bytes that <paramref name="tables"/> and <paramref name="metrics"/> were read from.</param>
    /// <param name="tables">The validated glyph tables of the face.</param>
    /// <param name="metrics">The horizontal metrics of the face.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The rendering size, positive in single precision.</param>
    /// <param name="limits">The raw decoding and the expansion budgets.</param>
    /// <param name="simulation">The shear, orientation and design-unit rounding of the requested outline.</param>
    /// <returns>The complete frozen geometry.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A size, glyph index or limit is unsupported.</exception>
    /// <exception cref="InvalidDataException">Font data or a work/storage budget is invalid.</exception>
    internal static StreamGeometry Read(
        ReadOnlySpan<byte> data,
        OpenTypeGlyphGraph.GlyphTables tables,
        OpenTypeFontMetrics metrics,
        int glyphId,
        double renderingEmSize,
        in OutlineLimits limits,
        (bool Italic, bool Sideways, bool Rounded) simulation = default)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        var scale = GetScale(CheckSize(renderingEmSize), metrics.UnitsPerEm);
        var graph = OpenTypeGlyphGraph.Read(data, tables, glyphId, limits.Read, simulation.Rounded);
        var (clearsOutline, metricGlyphId) = ValidateGraph(graph);
        var metricGlyph = graph.Glyphs[metricGlyphId];
        var origin = GetOrigin(data, simulation.Rounded ? null : tables.Instance, metricGlyph, metrics);
        Func<OpenTypeGlyphOutline.OutlinePoint, OpenTypeGlyphOutline.OutlinePoint>? transform = null;
        if (simulation.Italic)
        {
            transform = simulation.Sideways ? CreateSidewaysItalicTransform(origin, metrics.GetAdvanceWidth(glyphId)) : CreateItalicTransform(origin);
        }

        var outline = OpenTypeGlyphOutline.CreateForGeometry(
            graph,
            limits.Expansion,
            transform);
        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        if (!clearsOutline)
        {
            using var context = geometry.Open();
            WriteContours(context, outline, simulation.Italic && !simulation.Sideways ? 0 : origin, scale);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Validates the rendering size in single precision.</summary>
    /// <param name="renderingEmSize">The rendering size in device-independent units.</param>
    /// <returns>The positive single-precision size, which may be infinite.</returns>
    private static float CheckSize(double renderingEmSize)
    {
        var size = (float)renderingEmSize;
        return size > 0 ? size : throw new ArgumentOutOfRangeException(nameof(renderingEmSize));
    }

    /// <summary>Computes the native single-precision rendering scale.</summary>
    /// <param name="size">The validated single-precision rendering size.</param>
    /// <param name="unitsPerEm">The design units per em of the face.</param>
    /// <returns>The scale; infinite for a size that overflows single precision and zero when it underflows.</returns>
    private static float GetScale(float size, int unitsPerEm)
    {
        var fixedPointSize = size / NativeEmScaleFactor;
        var fixedPointScale = fixedPointSize / unitsPerEm;
        return fixedPointScale * NativeEmScaleFactor;
    }

    /// <summary>Gets the horizontal origin of a glyph: its minimum x coordinate minus its left side bearing.</summary>
    /// <param name="data">The complete TrueType font.</param>
    /// <param name="instance">The range of the private table of an instance of a variable font, or null.</param>
    /// <param name="glyph">The glyph whose metrics the outline takes.</param>
    /// <param name="metrics">The horizontal metrics of the font.</param>
    /// <returns>The origin in design units; unrounded for an instance of a variable font, which keeps exact values in a private table.</returns>
    private static double GetOrigin(ReadOnlySpan<byte> data, OpenTypeFontMetrics.TableRange? instance, OpenTypeGlyphGraph.Glyph glyph, OpenTypeFontMetrics metrics)
    {
        if (instance is { } range)
        {
            var table = data.Slice(range.Offset, range.Length);
            var minimum = OpenTypeInstanceData.GetField(table, glyph.GlyphId, OpenTypeInstanceData.MinimumXField);
            var bearing = OpenTypeInstanceData.GetField(table, glyph.GlyphId, OpenTypeInstanceData.LeftBearingField);
            if (double.IsFinite(minimum) && double.IsFinite(bearing))
            {
                return minimum - bearing;
            }
        }

        return (glyph.Bounds?.XMin ?? 0) - metrics.GetLeftSideBearing(glyph.GlyphId);
    }

    /// <summary>Creates the per-glyph transform with its selected horizontal metric origin.</summary>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <returns>The real-point transform.</returns>
    private static Func<OpenTypeGlyphOutline.OutlinePoint, OpenTypeGlyphOutline.OutlinePoint> CreateItalicTransform(double origin) =>
        point => SimulateItalicPoint(point, origin);

    /// <summary>Creates the design-point shear for a subsequently rotated outline.</summary>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <param name="advance">The horizontal advance.</param>
    /// <returns>The real-point transform.</returns>
    private static Func<OpenTypeGlyphOutline.OutlinePoint, OpenTypeGlyphOutline.OutlinePoint> CreateSidewaysItalicTransform(double origin, int advance)
    {
        const int precision = 64;
        const double half = 0.5;
        var displacement = (Math.Round(OpenTypeItalicSimulation.GetOffset(origin) * precision, MidpointRounding.AwayFromZero) / precision)
            + Math.Floor(OpenTypeItalicSimulation.GetOffset(advance * half));
        return point => point with
        {
            Y = point.Y - (Math.Round(OpenTypeItalicSimulation.GetOffset(point.X) * precision, MidpointRounding.AwayFromZero) / precision) + displacement,
        };
    }

    /// <summary>Corrects the baseline origin and shears a real point before constructing implied points.</summary>
    /// <param name="point">The real point in the assembled glyph.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <returns>The transformed design point with the corrected origin.</returns>
    private static OpenTypeGlyphOutline.OutlinePoint SimulateItalicPoint(OpenTypeGlyphOutline.OutlinePoint point, double origin)
    {
        const int fractionScale = 64;
        return point with { X = OpenTypeItalicSimulation.GetOutlineX(point.X - origin, point.Y, fractionScale) };
    }

    /// <summary>Writes exact mathematical contour commands with native-observed float conversion.</summary>
    /// <param name="context">The exclusively owned output context.</param>
    /// <param name="outline">The exact design-space line/quadratic contours.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <param name="scale">The single-precision em scale.</param>
    private static void WriteContours(StreamGeometryContext context, OpenTypeGlyphOutline outline, double origin, float scale)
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
    /// <returns>The single-precision rendering coordinate, infinite or NaN when a product overflows.</returns>
    private static FloatPoint Scale(OpenTypeGlyphOutline.OutlinePoint point, double origin, float scale) =>
        new((float)(point.X - origin) * scale, (float)-point.Y * scale);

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
    /// <param name="point">The float point.</param>
    /// <returns>The geometry coordinate.</returns>
    private static Point Widen(FloatPoint point) => new(WidenCoordinate(point.X), WidenCoordinate(point.Y));

    /// <summary>Normalizes either signed zero while preserving every nonzero float value.</summary>
    /// <param name="value">The coordinate to widen.</param>
    /// <returns>The widened coordinate.</returns>
    private static double WidenCoordinate(float value) => (BitConverter.SingleToInt32Bits(value) & 0x7fffffff) == 0 ? 0D : value;

    /// <summary>Bounds the work and storage of one outline.</summary>
    /// <param name="Read">The raw glyph-graph decoding budgets.</param>
    /// <param name="Expansion">The cumulative cached-point/contour, emitted-segment, component-operation and path-depth budgets.</param>
    internal readonly record struct OutlineLimits(OpenTypeGlyphGraph.ReadLimits Read, OpenTypeGlyphOutline.ExpansionLimits Expansion);

    /// <summary>Preserves native precision through coordinate and cubic conversion.</summary>
    /// <param name="X">The horizontal float coordinate.</param>
    /// <param name="Y">The vertical float coordinate.</param>
    private readonly record struct FloatPoint(float X, float Y);
}
