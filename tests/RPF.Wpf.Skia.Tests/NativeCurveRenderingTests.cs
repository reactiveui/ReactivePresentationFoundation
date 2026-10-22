// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares retained curves with independently built native Skia contours.</summary>
public sealed class NativeCurveRenderingTests
{
    /// <summary>The test canvas extent.</summary>
    private const int Surface = 80;

    /// <summary>The fractional left contour coordinate.</summary>
    private const float Inset = 8.25F;

    /// <summary>The fractional top contour coordinate.</summary>
    private const float Near = 16.5F;

    /// <summary>The fractional far contour coordinate.</summary>
    private const float Far = 64.75F;

    /// <summary>The quadratic control's horizontal coordinate.</summary>
    private const float Middle = 32.25F;

    /// <summary>The curve controls' vertical coordinate.</summary>
    private const float Top = 1.25F;

    /// <summary>The geometry's horizontal translation.</summary>
    private const int OffsetX = 7;

    /// <summary>The geometry's vertical translation.</summary>
    private const int OffsetY = 5;

    /// <summary>Fractional transformed curves preserve all clip coverage pixels.</summary>
    /// <param name="quadratic">Whether the curve has one control point.</param>
    /// <returns>The raster comparison.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurveClipMatchesNativePath(bool quadratic)
    {
        using var actual = Render(Curve(quadratic, false), clip: true);
        using var reference = RenderNative(quadratic, clip: true);
        await Assert.That(CountDifferences(actual, reference)).IsEqualTo(0);
    }

    /// <summary>Path and stream fills retain their original curve controls.</summary>
    /// <param name="quadratic">Whether the curve has one control point.</param>
    /// <param name="stream">Whether to use streamed geometry.</param>
    /// <returns>The full bitmap comparison.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task CurveFillMatchesNativePath(bool quadratic, bool stream)
    {
        using var actual = Render(Curve(quadratic, stream), clip: false);
        using var reference = RenderNative(quadratic, clip: false);
        await Assert.That(CountDifferences(actual, reference)).IsEqualTo(0);
    }

    /// <summary>Null collections retain the old empty-clip behavior.</summary>
    /// <param name="figures">Whether the figures collection itself is null.</param>
    /// <returns>The empty coverage comparison.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullClipCollectionsAreEmpty(bool figures)
    {
        PathGeometry geometry = figures ? new() { Figures = null! } : new([new PathFigure { Segments = null! }]);
        using var actual = Render(geometry, clip: true);
        using SKBitmap reference = new(Surface, Surface);
        using SKCanvas canvas = new(reference);
        canvas.Clear(SKColors.White);
        await Assert.That(CountDifferences(actual, reference)).IsEqualTo(0);
    }

    /// <summary>Mixed arc contours retain the established whole-path fallback.</summary>
    /// <returns>The fallback bitmap comparison.</returns>
    [Test]
    public async Task MixedArcPathMatchesExplicitFlattening()
    {
        PathFigure figure = new(
            new(Inset, Near),
            [
                new BezierSegment(new(Near, Top), new(Far, Top), new(Far, Near), true),
                new ArcSegment(new(Far, Far), new(Near, Near), 0, false, SweepDirection.Clockwise, true),
            ],
            true);
        PathGeometry geometry = new([figure]) { Transform = new TranslateTransform(OffsetX, OffsetY) };
        using var actual = Render(geometry, clip: false);
        using var reference = Render(geometry.GetFlattenedPathGeometry(), clip: false);
        await Assert.That(CountDifferences(actual, reference)).IsEqualTo(0);
    }

    /// <summary>Creates equivalent retained and streamed contours.</summary>
    /// <param name="quadratic">Whether the curve is quadratic.</param>
    /// <param name="stream">Whether to use streamed storage.</param>
    /// <returns>The transformed source geometry.</returns>
    private static Geometry Curve(bool quadratic, bool stream)
    {
        if (!stream)
        {
            PathSegment curve = quadratic
                ? new QuadraticBezierSegment(new(Middle, Top), new(Far, Near), true)
                : new BezierSegment(new(Near, Top), new(Far, Top), new(Far, Near), true);
            return new PathGeometry([new PathFigure(new(Inset, Near), [curve, new LineSegment(new(Far, Far), true), new LineSegment(new(Inset, Far), true)], true)])
            {
                Transform = new TranslateTransform(OffsetX, OffsetY),
            };
        }

        StreamGeometry geometry = new() { Transform = new TranslateTransform(OffsetX, OffsetY) };
        using var context = geometry.Open();
        context.BeginFigure(new(Inset, Near), isFilled: true, isClosed: true);
        if (quadratic)
        {
            context.QuadraticBezierTo(new(Middle, Top), new(Far, Near), isStroked: true, isSmoothJoin: false);
        }
        else
        {
            context.BezierTo(new(Near, Top), new(Far, Top), new(Far, Near), isStroked: true, isSmoothJoin: false);
        }

        context.LineTo(new(Far, Far), isStroked: true, isSmoothJoin: false);
        context.LineTo(new(Inset, Far), isStroked: true, isSmoothJoin: false);
        return geometry;
    }

    /// <summary>Paints a retained fill or geometry clip over white.</summary>
    /// <param name="geometry">The source contour.</param>
    /// <param name="clip">Whether to use the contour as a clip.</param>
    /// <returns>The owned rendered bitmap.</returns>
    private static SKBitmap Render(Geometry geometry, bool clip)
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            if (clip)
            {
                drawing.PushClip(geometry);
                drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Surface, Surface));
            }
            else
            {
                drawing.DrawGeometry(Brushes.Red, null, geometry);
            }
        }

        SKBitmap bitmap = new(Surface, Surface);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Constructs the reference contour directly in native coordinates.</summary>
    /// <param name="quadratic">Whether to issue a native quadratic verb.</param>
    /// <param name="clip">Whether to clip the reference rectangle.</param>
    /// <returns>The independent reference bitmap.</returns>
    private static SKBitmap RenderNative(bool quadratic, bool clip)
    {
        using SKPathBuilder builder = new();
        builder.MoveTo(Inset + OffsetX, Near + OffsetY);
        if (quadratic)
        {
            builder.QuadTo(Middle + OffsetX, Top + OffsetY, Far + OffsetX, Near + OffsetY);
        }
        else
        {
            builder.CubicTo(Near + OffsetX, Top + OffsetY, Far + OffsetX, Top + OffsetY, Far + OffsetX, Near + OffsetY);
        }

        builder.LineTo(Far + OffsetX, Far + OffsetY);
        builder.LineTo(Inset + OffsetX, Far + OffsetY);
        builder.Close();
        using var path = builder.Detach();
        SKBitmap bitmap = new(Surface, Surface);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        using SKPaint paint = new() { Color = SKColors.Red, IsAntialias = true };
        if (clip)
        {
            canvas.ClipPath(path, antialias: true);
            canvas.DrawRect(new(0, 0, Surface, Surface), paint);
        }
        else
        {
            canvas.DrawPath(path, paint);
        }

        return bitmap;
    }

    /// <summary>Counts every differing pixel before asynchronous assertions.</summary>
    /// <param name="first">The rendered bitmap.</param>
    /// <param name="second">The independent reference.</param>
    /// <returns>The total differing pixel count.</returns>
    private static int CountDifferences(SKBitmap first, SKBitmap second)
    {
        var differences = 0;
        for (var y = 0; y < Surface; y++)
        {
            for (var x = 0; x < Surface; x++)
            {
                if (first.GetPixel(x, y) != second.GetPixel(x, y))
                {
                    differences++;
                }
            }
        }

        return differences;
    }
}
