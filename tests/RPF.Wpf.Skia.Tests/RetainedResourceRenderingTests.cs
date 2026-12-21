// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the native resources the renderer keeps between frames follow changes of the resources they were built from.</summary>
public sealed class RetainedResourceRenderingTests
{
    /// <summary>The edge of the test raster.</summary>
    private const int Extent = 40;

    /// <summary>The near edge of the drawn shapes.</summary>
    private const int Near = 2;

    /// <summary>The far edge of the drawn shapes.</summary>
    private const int Far = 38;

    /// <summary>A coordinate inside the near half of the raster.</summary>
    private const int NearSample = 8;

    /// <summary>A coordinate inside the far half of the raster.</summary>
    private const int FarSample = 32;

    /// <summary>The vertical coordinate of a sample below the diagonal and inside the first triangle.</summary>
    private const int LowerSample = 24;

    /// <summary>The vertical coordinate of a sample above the diagonal and outside the first triangle.</summary>
    private const int UpperSample = 10;

    /// <summary>The edge of the test bitmap.</summary>
    private const int BitmapSize = 4;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The dots per inch of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The width of the first gradient rectangle.</summary>
    private const int FirstWidth = 10;

    /// <summary>The right edge of the second gradient rectangle.</summary>
    private const int SecondRight = 39;

    /// <summary>The height of the gradient rectangles.</summary>
    private const int GradientHeight = 10;

    /// <summary>The largest channel difference accepted at a gradient end.</summary>
    private const int GradientTolerance = 40;

    /// <summary>The offset of the green channel in a pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>A mutable path geometry is drawn with its new contour after one of its segments moves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AMovedSegmentOfAMutablePathIsDrawnWithItsNewContour()
    {
        var corner = new LineSegment(new(Near, Far), true);
        var figure = new PathFigure(new(Near, Near), [new LineSegment(new(Far, Near), true), corner], true);
        var geometry = new PathGeometry([figure]);
        var visual = Draw(geometry);
        var renderer = new SkiaVisualRenderer();
        using var before = Render(renderer, visual);
        corner.Point = new(Far, Far);
        using var after = Render(renderer, visual);
        await Assert.That(before.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(before.GetPixel(FarSample, UpperSample)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(FarSample, UpperSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>A mutable stream geometry, whose content changes without a change notification, is drawn with its rewritten content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARewrittenMutableStreamIsDrawnWithItsNewContent()
    {
        var geometry = new StreamGeometry();
        Write(geometry, new(Near, Far));
        var visual = Draw(geometry);
        var renderer = new SkiaVisualRenderer();
        using var before = Render(renderer, visual);
        Write(geometry, new(Far, Far));
        using var after = Render(renderer, visual);
        await Assert.That(before.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(after.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(FarSample, UpperSample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>A frozen stream geometry is drawn the same by each frame and by another renderer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFrozenStreamIsDrawnTheSameByEachFrame()
    {
        var geometry = new StreamGeometry();
        Write(geometry, new(Near, Far));
        geometry.Freeze();
        var visual = Draw(geometry);
        var renderer = new SkiaVisualRenderer();
        using var first = Render(renderer, visual);
        using var second = Render(renderer, visual);
        using var other = Render(new(), visual);
        await Assert.That(first.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(first.GetPixel(FarSample, FarSample)).IsEqualTo(SKColors.White);
        await Assert.That(second.Bytes.AsSpan().SequenceEqual(first.Bytes)).IsTrue();
        await Assert.That(other.Bytes.AsSpan().SequenceEqual(first.Bytes)).IsTrue();
    }

    /// <summary>The pixels written to a mutable writeable bitmap after a frame drew it are drawn by the next frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelsWrittenToAWriteableBitmapAreDrawnByTheNextFrame()
    {
        var bitmap = new WriteableBitmap(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null);
        Fill(bitmap, SKColors.Red);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(bitmap, new(0, 0, Extent, Extent));
        }

        var renderer = new SkiaVisualRenderer();
        using var before = Render(renderer, visual);
        using var unchanged = Render(renderer, visual);
        Fill(bitmap, SKColors.Lime);
        using var after = Render(renderer, visual);
        await Assert.That(before.GetPixel(NearSample, NearSample)).IsEqualTo(SKColors.Red);
        await Assert.That(unchanged.GetPixel(NearSample, NearSample)).IsEqualTo(SKColors.Red);
        await Assert.That(after.GetPixel(NearSample, NearSample)).IsEqualTo(SKColors.Lime);
    }

    /// <summary>A frozen gradient relative to the painted bounds is placed on each of the bounds it is drawn at.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFrozenRelativeGradientIsPlacedOnEachBoundsItIsDrawnAt()
    {
        var brush = new LinearGradientBrush(Colors.Red, Colors.Lime, 0);
        brush.Freeze();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, new(0, 0, FirstWidth, GradientHeight));
            context.DrawRectangle(brush, null, new(FirstWidth, GradientHeight, SecondRight - FirstWidth, GradientHeight));
        }

        var renderer = new SkiaVisualRenderer();
        using var first = Render(renderer, visual);
        using var second = Render(renderer, visual);
        await Assert.That(IsNear(first.GetPixel(0, 1), SKColors.Red)).IsTrue();
        await Assert.That(IsNear(first.GetPixel(FirstWidth - 1, 1), SKColors.Lime)).IsTrue();
        await Assert.That(IsNear(first.GetPixel(FirstWidth, GradientHeight + 1), SKColors.Red)).IsTrue();
        await Assert.That(IsNear(first.GetPixel(SecondRight - 1, GradientHeight + 1), SKColors.Lime)).IsTrue();
        await Assert.That(second.Bytes.AsSpan().SequenceEqual(first.Bytes)).IsTrue();
    }

    /// <summary>A path shape draws a moved segment of its mutable data, as the copy it draws follows the data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APathShapeDrawsAMovedSegmentOfItsData()
    {
        var corner = new LineSegment(new(Near, Far), true);
        var data = new PathGeometry([new PathFigure(new(Near, Near), [new LineSegment(new(Far, Near), true), corner], true)]);
        var path = new Path { Data = data, Fill = Brushes.Blue };
        var renderer = new SkiaVisualRenderer();
        LayOut(path);
        using var before = Render(renderer, path);
        corner.Point = new(Far, Far);
        LayOut(path);
        using var after = Render(renderer, path);
        await Assert.That(before.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(after.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(FarSample, UpperSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(data.IsFrozen).IsFalse();
    }

    /// <summary>A shape draws its defining geometry, as WPF does, not a geometry that an override of its rendered geometry returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AShapeDrawsItsDefiningGeometryRatherThanAnOverride()
    {
        var shape = new OverridingShape { Fill = Brushes.Blue };
        LayOut(shape);
        using var bitmap = Render(new(), shape);
        await Assert.That(bitmap.GetPixel(NearSample, LowerSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(FarSample, UpperSample)).IsEqualTo(SKColors.White);
        await Assert.That(shape.RenderedGeometry.FillContains(new Point(FarSample, UpperSample))).IsTrue();
    }

    /// <summary>Measures and arranges an element on the raster.</summary>
    /// <param name="element">The element.</param>
    private static void LayOut(UIElement element)
    {
        element.Measure(new(Extent, Extent));
        element.Arrange(new(0, 0, Extent, Extent));
        element.UpdateLayout();
    }

    /// <summary>Fills a geometry in blue.</summary>
    /// <param name="geometry">The geometry.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual Draw(Geometry geometry)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawGeometry(Brushes.Blue, null, geometry);
        return visual;
    }

    /// <summary>Writes a closed triangle whose third corner is given into a stream geometry.</summary>
    /// <param name="geometry">The stream geometry.</param>
    /// <param name="corner">The third corner.</param>
    private static void Write(StreamGeometry geometry, Point corner)
    {
        using var context = geometry.Open();
        context.BeginFigure(new(Near, Near), true, true);
        context.LineTo(new(Far, Near), true, false);
        context.LineTo(corner, true, false);
    }

    /// <summary>Writes one color to every pixel of a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="color">The color.</param>
    private static void Fill(WriteableBitmap bitmap, SKColor color)
    {
        var pixels = new byte[BitmapSize * BitmapSize * PixelBytes];
        for (var index = 0; index < pixels.Length; index += PixelBytes)
        {
            pixels[index] = color.Blue;
            pixels[index + GreenOffset] = color.Green;
            pixels[index + RedOffset] = color.Red;
            pixels[index + PixelBytes - 1] = color.Alpha;
        }

        bitmap.WritePixels(new(0, 0, BitmapSize, BitmapSize), pixels, BitmapSize * PixelBytes, 0);
    }

    /// <summary>Checks that two colors differ by no more than the gradient tolerance in each channel.</summary>
    /// <param name="actual">The drawn color.</param>
    /// <param name="expected">The expected color.</param>
    /// <returns>Whether the colors are near.</returns>
    private static bool IsNear(SKColor actual, SKColor expected) =>
        Math.Abs(actual.Red - expected.Red) <= GradientTolerance &&
        Math.Abs(actual.Green - expected.Green) <= GradientTolerance &&
        Math.Abs(actual.Blue - expected.Blue) <= GradientTolerance;

    /// <summary>Renders a visual on a white raster.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="visual">The visual.</param>
    /// <returns>The raster.</returns>
    private static SKBitmap Render(SkiaVisualRenderer renderer, Visual visual)
    {
        var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        return bitmap;
    }

    /// <summary>A shape defined by the lower left triangle whose rendered geometry property returns the upper right one.</summary>
    private sealed class OverridingShape : Shape
    {
        /// <inheritdoc/>
        public override Geometry RenderedGeometry =>
            new PathGeometry([new PathFigure(new(Near, Near), [new LineSegment(new(Far, Near), true), new LineSegment(new(Far, Far), true)], true)]);

        /// <inheritdoc/>
        protected override Geometry DefiningGeometry =>
            new PathGeometry([new PathFigure(new(Near, Near), [new LineSegment(new(Far, Near), true), new LineSegment(new(Near, Far), true)], true)]);
    }
}
