// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares native poly curves with independently built Skia strokes.</summary>
public sealed class NativePolyCurveRenderingTests
{
    /// <summary>The test canvas extent.</summary>
    private const int Surface = 80;

    /// <summary>The curve start coordinate.</summary>
    private const float StartX = 9.25F;

    /// <summary>The curve start vertical coordinate.</summary>
    private const float StartY = 55.5F;

    /// <summary>The first curve control horizontal coordinate.</summary>
    private const float ControlX = 20.5F;

    /// <summary>The first curve control vertical coordinate.</summary>
    private const float ControlY = 8.25F;

    /// <summary>The second control horizontal coordinate.</summary>
    private const float Control2X = 37.75F;

    /// <summary>The second control vertical coordinate.</summary>
    private const float Control2Y = 12.5F;

    /// <summary>The first curve endpoint horizontal coordinate.</summary>
    private const float CurveX = 46.25F;

    /// <summary>The first curve endpoint vertical coordinate.</summary>
    private const float CurveY = 42.75F;

    /// <summary>The second curve control horizontal coordinate.</summary>
    private const float Control3X = 58.5F;

    /// <summary>The second curve control vertical coordinate.</summary>
    private const float Control3Y = 70.25F;

    /// <summary>The final curve endpoint horizontal coordinate.</summary>
    private const float EndX = 68.5F;

    /// <summary>The final curve endpoint vertical coordinate.</summary>
    private const float EndY = 35.25F;

    /// <summary>The move target after the unstroked curve gap.</summary>
    private const float GapX = 14.5F;

    /// <summary>The gap target vertical coordinate.</summary>
    private const float GapY = 18.75F;

    /// <summary>The first stroked line endpoint horizontal coordinate.</summary>
    private const float LineX = 25.25F;

    /// <summary>The first stroked line endpoint vertical coordinate.</summary>
    private const float LineY = 68.5F;

    /// <summary>The last line endpoint horizontal coordinate.</summary>
    private const float LastX = 70.25F;

    /// <summary>The last line endpoint vertical coordinate.</summary>
    private const float LastY = 62.25F;

    /// <summary>The geometry's horizontal translation.</summary>
    private const int OffsetX = 4;

    /// <summary>The geometry's vertical translation.</summary>
    private const int OffsetY = 3;

    /// <summary>The native stroke width.</summary>
    private const float StrokeWidth = 1.25F;

    /// <summary>Poly curve stroke geometry matches an independent native path.</summary>
    /// <param name="quadratic">Whether to render a poly quadratic curve.</param>
    /// <returns>The complete bitmap comparison.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PolyCurveStrokeMatchesNativePath(bool quadratic)
    {
        using var actual = RenderRetained(quadratic);
        using var reference = RenderNative(quadratic);
        await Assert.That(CountDifferences(actual, reference)).IsEqualTo(0);
    }

    /// <summary>Creates a transformed unfilled poly curve with a deliberate stroke gap.</summary>
    /// <param name="quadratic">Whether to use quadratic controls.</param>
    /// <returns>The source geometry.</returns>
    private static PathGeometry CreateGeometry(bool quadratic)
    {
        Point[] points = quadratic
            ? [new(ControlX, ControlY), new(CurveX, CurveY), new(Control3X, Control3Y), new(EndX, EndY)]
            : [new(ControlX, ControlY), new(Control2X, Control2Y), new(CurveX, CurveY), new(Control2X, Control2Y), new(Control3X, Control3Y), new(EndX, EndY)];
        PathSegment curve = quadratic
            ? new PolyQuadraticBezierSegment(points, true)
            : new PolyBezierSegment(points, true);
        PathSegment gap = quadratic
            ? new QuadraticBezierSegment(new(Control3X, Control3Y), new(GapX, GapY), false)
            : new BezierSegment(new(Control2X, Control2Y), new(Control3X, Control3Y), new(GapX, GapY), false);
        PathFigure figure = new(new(StartX, StartY), [curve, gap, new PolyLineSegment([new(LineX, LineY), new(LastX, LastY)], true)], false)
        {
            IsFilled = false,
        };
        return new([figure]) { Transform = new TranslateTransform(OffsetX, OffsetY) };
    }

    /// <summary>Renders the retained geometry with a blue native stroke.</summary>
    /// <param name="quadratic">Whether to use quadratic controls.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap RenderRetained(bool quadratic)
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, new(Brushes.Blue, StrokeWidth), CreateGeometry(quadratic));
        }

        SKBitmap bitmap = new(Surface, Surface);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Renders the independent path builder reference with matching paint.</summary>
    /// <param name="quadratic">Whether to issue quadratic native verbs.</param>
    /// <returns>The independent bitmap.</returns>
    private static SKBitmap RenderNative(bool quadratic)
    {
        using SKPathBuilder builder = new();
        builder.MoveTo(StartX + OffsetX, StartY + OffsetY);
        AppendCurve(builder, quadratic);
        builder.MoveTo(GapX + OffsetX, GapY + OffsetY);
        builder.LineTo(LineX + OffsetX, LineY + OffsetY);
        builder.LineTo(LastX + OffsetX, LastY + OffsetY);
        using var path = builder.Detach();
        SKBitmap bitmap = new(Surface, Surface);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        using SKPaint paint = new()
        {
            Color = SKColors.Blue,
            IsAntialias = true,
            StrokeWidth = StrokeWidth,
            Style = SKPaintStyle.Stroke,
        };
        canvas.DrawPath(path, paint);
        return bitmap;
    }

    /// <summary>Appends two native curve verbs to the reference builder.</summary>
    /// <param name="builder">The reference path builder.</param>
    /// <param name="quadratic">Whether to issue quadratic verbs.</param>
    private static void AppendCurve(SKPathBuilder builder, bool quadratic)
    {
        if (quadratic)
        {
            builder.QuadTo(ControlX + OffsetX, ControlY + OffsetY, CurveX + OffsetX, CurveY + OffsetY);
            builder.QuadTo(Control3X + OffsetX, Control3Y + OffsetY, EndX + OffsetX, EndY + OffsetY);
            return;
        }

        builder.CubicTo(ControlX + OffsetX, ControlY + OffsetY, Control2X + OffsetX, Control2Y + OffsetY, CurveX + OffsetX, CurveY + OffsetY);
        builder.CubicTo(Control2X + OffsetX, Control2Y + OffsetY, Control3X + OffsetX, Control3Y + OffsetY, EndX + OffsetX, EndY + OffsetY);
    }

    /// <summary>Counts every differing pixel in the rendered bitmaps.</summary>
    /// <param name="actual">The retained rendering.</param>
    /// <param name="reference">The independent native rendering.</param>
    /// <returns>The number of differing pixels.</returns>
    private static int CountDifferences(SKBitmap actual, SKBitmap reference)
    {
        var differences = 0;
        for (var y = 0; y < Surface; y++)
        {
            for (var x = 0; x < Surface; x++)
            {
                if (actual.GetPixel(x, y) != reference.GetPixel(x, y))
                {
                    differences++;
                }
            }
        }

        return differences;
    }
}
