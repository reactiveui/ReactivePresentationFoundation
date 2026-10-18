// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>An unimplemented custom geometry fails explicitly instead of painting incorrect bounds.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task UnsupportedGeometryFailsExplicitly()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Red, null, new UnsupportedGeometry());
        }

        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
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

    /// <summary>A deliberate custom geometry used to verify the explicit unsupported path.</summary>
    private sealed class UnsupportedGeometry : Geometry
    {
        /// <inheritdoc/>
        public override Rect Bounds => RasterEllipseBounds;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new UnsupportedGeometry();
    }
}
