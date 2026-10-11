// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace RPF.Wpf.Skia;

/// <content>Exposes the shaped glyphs and their outlines, which the XPS serializer writes.</content>
internal sealed partial class SkiaTextLayout
{
    /// <summary>The number of points a path segment can have.</summary>
    private const int MaximumPathPoints = 4;

    /// <summary>The number of points a quadratic curve of a converted conic adds.</summary>
    private const int ConicStep = 2;

    /// <summary>Describes the shaped runs of the text the layout was created for.</summary>
    /// <param name="text">The text of the layout.</param>
    /// <returns>The runs in logical order, each with its glyphs from left to right.</returns>
    internal List<ShapedTextRun> GetShapedRuns(string text)
    {
        List<ShapedTextRun> runs = [];
        foreach (var run in _runs)
        {
            var count = run.Result.Codepoints.Length;
            var offsets = Utf8OffsetMap.Create(text.AsSpan(run.Start, run.Length));
            var glyphs = new ushort[count];
            var advances = new double[count];
            var clusters = new int[count];
            double[]? raised = null;
            for (var index = 0; index < count; index++)
            {
                var position = run.Result.Points[index];
                glyphs[index] = checked((ushort)run.Result.Codepoints[index]);
                advances[index] = (index + 1 < count ? run.Result.Points[index + 1].X : run.Result.Width) - position.X;
                clusters[index] = offsets[(int)run.Result.Clusters[index]];
                if (position.Y != 0)
                {
                    raised ??= new double[count];
                    raised[index] = -position.Y;
                }
            }

            var face = run.Font.Face;
            var file = SkiaFontFiles.Find(face);
            var simulations = (run.Font.Style.Embolden ? StyleSimulations.BoldSimulation : StyleSimulations.None)
                | (run.Font.Style.SkewX != 0 ? StyleSimulations.ItalicSimulation : StyleSimulations.None);
            runs.Add(new(
                run.Start,
                run.Length,
                file.Path,
                face.FamilyName,
                FontWeight.FromOpenTypeWeight(face.FontWeight),
                face.FontSlant == SKFontStyleSlant.Upright ? FontStyles.Normal : FontStyles.Italic,
                simulations,
                IsRightToLeft,
                run.X,
                run.Result.Width,
                glyphs,
                advances,
                raised,
                clusters)
            {
                FaceIndex = file.FaceIndex,
            });
        }

        return runs;
    }

    /// <summary>Builds the outlines of the glyphs.</summary>
    /// <param name="fontSize">The font size.</param>
    /// <param name="baseline">The distance from the top of the text to its baseline.</param>
    /// <returns>The outlines relative to the top left of the text, or null when no glyph has an outline.</returns>
    internal PathGeometry? BuildOutline(double fontSize, double baseline)
    {
        var geometry = new PathGeometry { FillRule = FillRule.Nonzero };
        foreach (var run in _runs)
        {
            using var font = run.Font.CreateFont((float)fontSize);
            for (var index = 0; index < run.Result.Codepoints.Length; index++)
            {
                using var path = font.GetGlyphPath(checked((ushort)run.Result.Codepoints[index]));
                if (path is not null)
                {
                    var position = run.Result.Points[index];
                    AppendOutline(geometry, path, run.X + position.X, baseline + position.Y);
                }
            }
        }

        return geometry.Figures.Count == 0 ? null : geometry;
    }

    /// <summary>Adds the contours of a glyph path to a geometry.</summary>
    /// <param name="geometry">The geometry.</param>
    /// <param name="path">The glyph path.</param>
    /// <param name="x">The horizontal position of the glyph origin.</param>
    /// <param name="y">The vertical position of the glyph origin.</param>
    private static void AppendOutline(PathGeometry geometry, SKPath path, double x, double y)
    {
        using var iterator = path.CreateRawIterator();
        var points = new SKPoint[MaximumPathPoints];
        PathFigure? figure = null;
        SKPathVerb verb;
        while ((verb = iterator.Next(points)) != SKPathVerb.Done)
        {
            if (verb == SKPathVerb.Move)
            {
                figure = new(At(points[0], x, y), [], true);
                geometry.Figures.Add(figure);
            }
            else if (figure is not null)
            {
                AppendSegment(figure, verb, points, iterator.ConicWeight(), x, y);
            }
        }
    }

    /// <summary>Adds a segment of a glyph path to a figure.</summary>
    /// <param name="figure">The figure of the contour.</param>
    /// <param name="verb">The kind of segment.</param>
    /// <param name="points">The points of the segment, the first being its start.</param>
    /// <param name="weight">The weight of a conic.</param>
    /// <param name="x">The horizontal position of the glyph origin.</param>
    /// <param name="y">The vertical position of the glyph origin.</param>
    private static void AppendSegment(PathFigure figure, SKPathVerb verb, SKPoint[] points, float weight, double x, double y)
    {
        if (verb == SKPathVerb.Line)
        {
            figure.Segments.Add(new LineSegment(At(points[1], x, y), true));
        }
        else if (verb == SKPathVerb.Quad)
        {
            figure.Segments.Add(new QuadraticBezierSegment(At(points[1], x, y), At(points[2], x, y), true));
        }
        else if (verb == SKPathVerb.Conic)
        {
            AppendConic(figure, points, weight, x, y);
        }
        else if (verb == SKPathVerb.Cubic)
        {
            figure.Segments.Add(new BezierSegment(At(points[1], x, y), At(points[2], x, y), At(points[3], x, y), true));
        }
    }

    /// <summary>Moves a point of a glyph path to the position of the glyph.</summary>
    /// <param name="point">The point.</param>
    /// <param name="x">The horizontal position of the glyph origin.</param>
    /// <param name="y">The vertical position of the glyph origin.</param>
    /// <returns>The moved point.</returns>
    private static Point At(SKPoint point, double x, double y) => new(x + point.X, y + point.Y);

    /// <summary>Adds a conic of a glyph path as quadratic curves.</summary>
    /// <param name="figure">The figure of the contour.</param>
    /// <param name="points">The start, control and end points of the conic.</param>
    /// <param name="weight">The weight of the conic.</param>
    /// <param name="x">The horizontal position of the glyph origin.</param>
    /// <param name="y">The vertical position of the glyph origin.</param>
    private static void AppendConic(PathFigure figure, SKPoint[] points, float weight, double x, double y)
    {
        var quads = SKPath.ConvertConicToQuads(points[0], points[1], points[2], weight, 1);
        for (var index = 1; index + 1 < quads.Length; index += ConicStep)
        {
            figure.Segments.Add(new QuadraticBezierSegment(At(quads[index], x, y), At(quads[index + 1], x, y), true));
        }
    }
}
