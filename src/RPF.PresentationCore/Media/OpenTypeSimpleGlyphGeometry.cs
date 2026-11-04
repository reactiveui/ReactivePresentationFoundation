// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts bounded simple TrueType contours into frozen line/cubic geometry.</summary>
/// <remarks>
/// This internal subset uses native-WPF-observed single-precision scaling, baseline
/// y inversion and the declared xMin/left-side-bearing origin. Empty glyphs are supported.
/// Raw x/y and horizontally corrected x must remain in the inclusive signed-word range.
/// Out-of-range coordinates fail explicitly before output; native wrapping is not emulated.
/// Quadratic conversion uses empirically verified native float weights after exact
/// design-space implied-point construction. Composite rounding and effective inherited
/// metrics require additional verified policies; all composites remain rejected.
/// Instructions, variations and style simulations are not applied. This is not the
/// public GlyphTypeface.GetGlyphOutline contract.
/// </remarks>
internal static class OpenTypeSimpleGlyphGeometry
{
    /// <summary>The empirically observed separately rounded float endpoint weight.</summary>
    private const float CubicThird = 1F / 0x03;

    /// <summary>The complementary float control weight, which differs from rounded two divided by three.</summary>
    private const float CubicComplement = 1F - CubicThird;

    /// <summary>Creates geometry from one validated simple glyph in a standalone font.</summary>
    /// <param name="data">The complete standalone TrueType SFNT, including horizontal metrics and Unicode cmap.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The positive finite rendering size representable as a nonzero finite float scale.</param>
    /// <param name="limits">The explicit raw graph budgets; intermediate storage and output segments are bounded by decoded points and contours.</param>
    /// <returns>A frozen nonzero-winding geometry with closed filled figures.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size, glyph index or limits are outside the supported domain.</exception>
    /// <exception cref="InvalidDataException">Font data, a resource budget or a scaled coordinate is invalid.</exception>
    /// <exception cref="NotSupportedException">The font format, coordinate range or composite outline is unsupported.</exception>
    internal static StreamGeometry Read(ReadOnlySpan<byte> data, int glyphId, double renderingEmSize, OpenTypeGlyphGraph.ReadLimits limits)
    {
        var size = (float)renderingEmSize;
        if (!double.IsFinite(renderingEmSize) || !float.IsFinite(size) || size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderingEmSize));
        }

        var metrics = OpenTypeFontMetrics.Parse(data);
        var scale = size / metrics.UnitsPerEm;
        if (scale == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderingEmSize));
        }

        var graph = OpenTypeGlyphGraph.Read(data, glyphId, limits);
        var glyph = graph.Glyphs[graph.RootGlyphId];
        var origin = (glyph.Bounds?.XMin ?? 0) - metrics.GetLeftSideBearing(glyphId);
        ValidateSimple(glyph, origin);
        var outline = OpenTypeGlyphOutline.Create(graph, new(glyph.Points.Count, glyph.ContourEnds.Count, glyph.Points.Count, 0, 0));
        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var context = geometry.Open())
        {
            WriteContours(context, glyph, outline, origin, scale);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Rejects unsupported policies before constructing any output geometry.</summary>
    /// <param name="glyph">The validated raw root glyph.</param>
    /// <param name="origin">The horizontal origin correction.</param>
    private static void ValidateSimple(OpenTypeGlyphGraph.Glyph glyph, int origin)
    {
        if (glyph.ContourCount < 0)
        {
            throw new NotSupportedException("Composite geometry requires separately verified transform, rounding and inherited-metric policies.");
        }

        foreach (var point in glyph.Points)
        {
            var corrected = (long)point.X - origin;
            if (point.X is < short.MinValue or > short.MaxValue || point.Y is < short.MinValue or > short.MaxValue || corrected is < short.MinValue or > short.MaxValue)
            {
                throw new NotSupportedException("Raw and horizontally corrected coordinates must remain in the verified signed-word range.");
            }
        }
    }

    /// <summary>Writes exact mathematical contour commands with native-observed float conversion.</summary>
    /// <param name="context">The exclusively owned output context.</param>
    /// <param name="glyph">The validated raw contour endpoints.</param>
    /// <param name="outline">The exact design-space line/quadratic contours.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <param name="scale">The single-precision em scale.</param>
    private static void WriteContours(StreamGeometryContext context, OpenTypeGlyphGraph.Glyph glyph, OpenTypeGlyphOutline outline, int origin, float scale)
    {
        var first = 0;
        for (var index = 0; index < outline.Contours.Count; index++)
        {
            var end = glyph.ContourEnds[index];
            var singleton = first == end;
            first = end + 1;
            if (singleton)
            {
                continue;
            }

            var contour = outline.Contours[index];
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
        return new(horizontal, vertical);
    }

    /// <summary>Widens stored float values without additional arithmetic.</summary>
    /// <param name="point">The finite float point.</param>
    /// <returns>The geometry coordinate.</returns>
    private static Point Widen(FloatPoint point) => new(point.X, point.Y);

    /// <summary>Preserves native precision through coordinate and cubic conversion.</summary>
    /// <param name="X">The horizontal float coordinate.</param>
    /// <param name="Y">The vertical float coordinate.</param>
    private readonly record struct FloatPoint(float X, float Y);
}
