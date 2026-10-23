// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies rendering of retained path based geometries and transformed primitives.</summary>
public sealed class GeometryPathRenderingTests
{
    /// <summary>A point inside the unfilled figure and outside the filled figure.</summary>
    private const int UnfilledInteriorX = 15;

    /// <summary>The 4 sample value used by geometry assertions.</summary>
    private const int SampleInt4 = 4;

    /// <summary>The 10 sample value used by geometry assertions.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 25 sample value used by geometry assertions.</summary>
    private const int SampleInt25 = 25;

    /// <summary>The 90 sample value used by geometry assertions.</summary>
    private const int SampleInt90 = 90;

    /// <summary>The 50 sample value used by geometry assertions.</summary>
    private const int SampleInt50 = 50;

    /// <summary>The 20 sample value used by geometry assertions.</summary>
    private const int SampleInt20 = 20;

    /// <summary>The 80 sample value used by geometry assertions.</summary>
    private const int SampleInt80 = 80;

    /// <summary>The 60 sample value used by geometry assertions.</summary>
    private const int SampleInt60 = 60;

    /// <summary>The 30 sample value used by geometry assertions.</summary>
    private const int SampleInt30 = 30;

    /// <summary>The 70 sample value used by geometry assertions.</summary>
    private const int SampleInt70 = 70;

    /// <summary>The 45 sample value used by geometry assertions.</summary>
    private const int SampleInt45 = 45;

    /// <summary>The 35 sample value used by geometry assertions.</summary>
    private const int SampleInt35 = 35;

    /// <summary>The 15 sample value used by geometry assertions.</summary>
    private const int SampleInt15 = 15;

    /// <summary>The 40 sample value used by geometry assertions.</summary>
    private const int SampleInt40 = 40;

    /// <summary>The 55 sample value used by geometry assertions.</summary>
    private const int SampleInt55 = 55;

    /// <summary>The test raster extent.</summary>
    private const int Extent = 100;

    /// <summary>Line geometries with a zero-sized bound in one axis still draw their stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalAndVerticalLineGeometriesRenderStroke()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            var pen = new Pen(Brushes.Blue, SampleInt4);
            drawing.DrawGeometry(null, pen, new LineGeometry(new(SampleInt10, SampleInt25), new(SampleInt90, SampleInt25)));
            drawing.DrawGeometry(null, pen, new LineGeometry(new(SampleInt25, SampleInt10), new(SampleInt25, SampleInt90)));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(SampleInt50, SampleInt25)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(SampleInt25, SampleInt50)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(SampleInt50, SampleInt50)).IsEqualTo(SKColors.White);
    }

    /// <summary>Path fill and stroke honor figure fill and segment stroke flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathGeometryHonorsFilledFiguresAndUnstrokedSegments()
    {
        var figure = new PathFigure(
            new(SampleInt20, SampleInt20),
            [
                new LineSegment(new(SampleInt80, SampleInt20), isStroked: false),
                new LineSegment(new(SampleInt80, SampleInt80), isStroked: true),
                new LineSegment(new(SampleInt20, SampleInt80), isStroked: true),
                new LineSegment(new(SampleInt20, SampleInt20), isStroked: true),
            ],
            closed: true);
        var unfilledFigure = new PathFigure(
            new(SampleInt10, SampleInt60),
            [
                new LineSegment(new(SampleInt30, SampleInt60), isStroked: false),
                new LineSegment(new(SampleInt30, SampleInt80), isStroked: false),
                new LineSegment(new(SampleInt10, SampleInt80), isStroked: false),
            ],
            closed: true)
        {
            IsFilled = false,
        };
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, new(Brushes.Blue, SampleInt4), new PathGeometry([figure, unfilledFigure], FillRule.Nonzero, Transform.Identity));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(SampleInt50, SampleInt50)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(SampleInt80, SampleInt50)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(SampleInt50, SampleInt20 - 1)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(UnfilledInteriorX, SampleInt70)).IsEqualTo(SKColors.White);
    }

    /// <summary>Affine transformed primitives render from their transformed contour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformedRectangleGeometryUsesTransformedPath()
    {
        var geometry = new RectangleGeometry(new(SampleInt10, SampleInt10, SampleInt20, SampleInt20)) { Transform = new TranslateTransform(SampleInt30, SampleInt20) };
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Orange, null, geometry);
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(SampleInt45, SampleInt35)).IsEqualTo(SKColors.Orange);
        await Assert.That(bitmap.GetPixel(SampleInt15, SampleInt15)).IsEqualTo(SKColors.White);
    }

    /// <summary>Stream and grouped geometries contribute their flattened filled contours.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamAndGroupedGeometryRenderFilledContours()
    {
        var stream = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var context = stream.Open())
        {
            context.BeginFigure(new(SampleInt10, SampleInt10), isFilled: true, isClosed: true);
            context.LineTo(new(SampleInt40, SampleInt10), isStroked: true, isSmoothJoin: false);
            context.LineTo(new(SampleInt40, SampleInt40), isStroked: true, isSmoothJoin: false);
            context.LineTo(new(SampleInt10, SampleInt40), isStroked: true, isSmoothJoin: false);
        }

        var group = new GeometryGroup();
        group.Children.Add(stream);
        group.Children.Add(new CombinedGeometry(
            GeometryCombineMode.Union,
            new RectangleGeometry(new(SampleInt55, SampleInt55, SampleInt15, SampleInt30)),
            new RectangleGeometry(new(SampleInt70, SampleInt55, SampleInt15, SampleInt30))));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Lime, null, group);
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(SampleInt25, SampleInt25)).IsEqualTo(SKColors.Lime);
        await Assert.That(bitmap.GetPixel(SampleInt70, SampleInt70)).IsEqualTo(SKColors.Lime);
    }

    /// <summary>Converted ellipse and transformed arc groups render their retained cubic fill.</summary>
    /// <param name="arcs">Whether to construct the circle from two native-converted arcs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertedGroupCurvesRenderFill(bool arcs)
    {
        GeometryGroup group = new() { Transform = new TranslateTransform(SampleInt10, 0) };
        if (arcs)
        {
            PathFigure figure = new(
                new(SampleInt10, SampleInt50),
                [
                    new ArcSegment(new(SampleInt50, SampleInt50), new(SampleInt20, SampleInt20), 0, false, SweepDirection.Clockwise, true),
                    new ArcSegment(new(SampleInt10, SampleInt50), new(SampleInt20, SampleInt20), 0, false, SweepDirection.Clockwise, true),
                ],
                true);
            group.Children.Add(new PathGeometry([figure]));
        }
        else
        {
            group.Children.Add(new EllipseGeometry(new(SampleInt30, SampleInt50), SampleInt20, SampleInt20));
        }

        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Blue, null, PathGeometry.CreateFromGeometry(group));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(SampleInt40, SampleInt50)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(SampleInt10, SampleInt10)).IsEqualTo(SKColors.White);
    }

    /// <summary>Renders a retained visual to a deterministic opaque-white surface.</summary>
    /// <param name="visual">The retained visual.</param>
    /// <returns>The rendered pixels.</returns>
    private static SKBitmap Render(DrawingVisual visual)
    {
        var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
