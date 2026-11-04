// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts bounded simple TrueType polygons into frozen rendering geometry.</summary>
/// <remarks>
/// This internal subset uses native-WPF-observed single-precision scaling, baseline
/// y inversion and the declared xMin/left-side-bearing origin. Empty glyphs are supported.
/// Raw x/y and horizontally corrected x must remain in the inclusive signed-word range.
/// Out-of-range coordinates fail explicitly before output; native wrapping is not emulated.
/// Curves and all composites are rejected: DirectWrite cubic conversion, component
/// rounding and effective inherited metrics require additional verified policies.
/// Instructions, variations and style simulations are not applied. This is not the
/// public GlyphTypeface.GetGlyphOutline contract.
/// </remarks>
internal static class OpenTypePolygonGeometry
{
    /// <summary>Creates geometry from one validated simple polygon in a standalone font.</summary>
    /// <param name="data">The complete standalone TrueType SFNT, including horizontal metrics and Unicode cmap.</param>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="renderingEmSize">The positive finite rendering size representable as a nonzero finite float scale.</param>
    /// <param name="limits">The explicit raw graph work and allocation budgets; output commands never exceed the point budget.</param>
    /// <returns>A frozen nonzero-winding geometry with closed filled figures.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size, glyph index or limits are outside the supported domain.</exception>
    /// <exception cref="InvalidDataException">Font data, a resource budget or a scaled coordinate is invalid.</exception>
    /// <exception cref="NotSupportedException">The font format, coordinate range, curves or composite outlines are unsupported.</exception>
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
        ValidatePolygon(glyph, origin);
        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var context = geometry.Open())
        {
            var first = 0;
            foreach (var end in glyph.ContourEnds)
            {
                if (end == first)
                {
                    first = end + 1;
                    continue;
                }

                context.BeginFigure(Scale(glyph.Points[first], origin, scale), true, true);
                for (var index = first + 1; index <= end; index++)
                {
                    context.LineTo(Scale(glyph.Points[index], origin, scale), true, false);
                }

                first = end + 1;
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Rejects unsupported policies before constructing any output geometry.</summary>
    /// <param name="glyph">The validated raw root glyph.</param>
    /// <param name="origin">The horizontal origin correction.</param>
    private static void ValidatePolygon(OpenTypeGlyphGraph.Glyph glyph, int origin)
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

            if ((point.Flags & 1) == 0)
            {
                throw new NotSupportedException("Curve geometry requires verified native quadratic-to-cubic conversion and precision.");
            }
        }
    }

    /// <summary>Applies the verified float scale and baseline origin without fused arithmetic.</summary>
    /// <param name="point">The raw design-space point.</param>
    /// <param name="origin">The declared minimum x minus the horizontal bearing.</param>
    /// <param name="scale">The validated single-precision em scale.</param>
    /// <returns>The widened finite rendering coordinate.</returns>
    private static Point Scale(OpenTypeGlyphGraph.GlyphPoint point, int origin, float scale)
    {
        var horizontal = ((long)point.X - origin) * scale;
        var vertical = -(long)point.Y * scale;
        if (!float.IsFinite(horizontal) || !float.IsFinite(vertical))
        {
            throw new InvalidDataException("A scaled polygon coordinate exceeds the supported finite single-precision range.");
        }

        return new(horizontal, vertical);
    }
}
