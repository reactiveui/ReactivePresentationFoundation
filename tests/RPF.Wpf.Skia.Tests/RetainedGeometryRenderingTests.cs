// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies retained primitive geometry rasterization and live mutation.</summary>
public sealed class RetainedGeometryRenderingTests
{
    /// <summary>The square raster extent.</summary>
    private const int Extent = 100;

    /// <summary>The outline thickness.</summary>
    private const int StrokeWidth = 4;

    /// <summary>The common ellipse center coordinate.</summary>
    private const int RasterCenter = 50;

    /// <summary>The common ellipse left coordinate.</summary>
    private const int RasterLeft = 20;

    /// <summary>The common ellipse top coordinate.</summary>
    private const int RasterTop = 30;

    /// <summary>The initial mutation-test center coordinate.</summary>
    private const int InitialCenter = 30;

    /// <summary>The mutated geometry center coordinate.</summary>
    private const int MutatedCenter = 70;

    /// <summary>The mutation-test horizontal radius.</summary>
    private const int MutationRadiusX = 15;

    /// <summary>The mutation-test vertical radius.</summary>
    private const int MutationRadiusY = 10;

    /// <summary>The shared raster ellipse bounds.</summary>
    private static readonly Rect RasterEllipseBounds = new(RasterLeft, RasterTop, 60, 40);

    /// <summary>Ellipse geometry renders curved fill and stroke rather than its rectangular bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometryRendersFillAndStroke()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, new(Brushes.Blue, StrokeWidth), new EllipseGeometry(RasterEllipseBounds));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RasterCenter, RasterTop)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(RasterLeft, RasterTop)).IsEqualTo(SKColors.White);
    }

    /// <summary>Mutating a retained ellipse changes subsequent pixels without reopening the drawing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometryMutationUpdatesRaster()
    {
        var geometry = new EllipseGeometry(new(InitialCenter, InitialCenter), MutationRadiusX, MutationRadiusY);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Lime, null, geometry);
        }

        using var baseline = Render(visual);
        geometry.Center = new(MutatedCenter, MutatedCenter);
        using var mutated = Render(visual);

        await Assert.That(baseline.GetPixel(InitialCenter, InitialCenter)).IsEqualTo(SKColors.Lime);
        await Assert.That(mutated.GetPixel(InitialCenter, InitialCenter)).IsEqualTo(SKColors.White);
        await Assert.That(mutated.GetPixel(MutatedCenter, MutatedCenter)).IsEqualTo(SKColors.Lime);
    }

    /// <summary>A stream inside a retained drawing group redraws after its writer closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedStreamPublicationUpdatesRaster()
    {
        var stream = new StreamGeometry();
        WriteSquare(stream, InitialCenter);
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Lime, null, stream));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawDrawing(group);
        }

        using var baseline = Render(visual);
        WriteSquare(stream, MutatedCenter);
        using var mutated = Render(visual);

        await Assert.That(baseline.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.White);
        await Assert.That(mutated.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.Lime);
    }

    /// <summary>A stream reached through a retained drawing brush invalidates and repaints its visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingBrushStreamPublicationInvalidatesAndUpdatesRaster()
    {
        var stream = new StreamGeometry();
        WriteSquare(stream, InitialCenter);
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new(0, 0, Extent, Extent))));
        group.Children.Add(new GeometryDrawing(Brushes.Lime, null, stream));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(new DrawingBrush(group), null, new(0, 0, Extent, Extent));
        }

        using var baseline = Render(visual);
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        WriteSquare(stream, MutatedCenter);
        using var mutated = Render(visual);

        await Assert.That(baseline.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.White);
        await Assert.That(invalidations).IsGreaterThan(0);
        await Assert.That(mutated.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.Lime);
    }

    /// <summary>An ellipse geometry clip removes the corners of its bounding rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometryClipRendersCurvedBoundary()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(new EllipseGeometry(RasterEllipseBounds));
            drawing.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            drawing.Pop();
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(RasterLeft, RasterTop)).IsEqualTo(SKColors.White);
    }

    /// <summary>Rectangle geometry uses the same canonical DrawGeometry path and preserves rounded corners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleGeometryRendersRoundedFill()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(
                Brushes.Orange,
                null,
                new RectangleGeometry(RasterEllipseBounds, MutationRadiusY, MutationRadiusY));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.Orange);
        await Assert.That(bitmap.GetPixel(RasterLeft, RasterTop)).IsEqualTo(SKColors.White);
    }

    /// <summary>A degenerate ellipse publishes no pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyEllipseGeometryRendersNoPixels()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, null, new EllipseGeometry());
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(RasterCenter, RasterCenter)).IsEqualTo(SKColors.White);
    }

    /// <summary>The WPF base geometry contract prevents external custom derivation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task GeometryHasOnlyInternalConstruction()
    {
        var constructors = typeof(Geometry).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsAssembly).IsTrue();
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

    /// <summary>Publishes a filled square in an existing stream.</summary>
    /// <param name="stream">The destination stream.</param>
    /// <param name="extent">The square extent.</param>
    private static void WriteSquare(StreamGeometry stream, double extent)
    {
        using var context = stream.Open();
        context.BeginFigure(new(0, 0), isFilled: true, isClosed: true);
        context.LineTo(new(extent, 0), isStroked: true, isSmoothJoin: false);
        context.LineTo(new(extent, extent), isStroked: true, isSmoothJoin: false);
        context.LineTo(new(0, extent), isStroked: true, isSmoothJoin: false);
    }
}
