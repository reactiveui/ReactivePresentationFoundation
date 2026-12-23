// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that drawing an unchanged kept tile reuses the paint and the shader that wrap it instead of creating them for every frame.</summary>
[NotInParallel]
public sealed class KeptTilePaintAllocationTests
{
    /// <summary>The number of draws of one measurement.</summary>
    private const int Draws = 200;

    /// <summary>The edge of the tile content.</summary>
    private const int TileSize = 8;

    /// <summary>The width of the painted bounds.</summary>
    private const int BoundsWidth = 16;

    /// <summary>The origin of the drawing content.</summary>
    private const int Origin = 20;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of frames that draw the tile.</summary>
    private const int Frames = 2;

    /// <summary>The dots per inch of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The opacity that differs from the default.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>A kept drawing tile hands out one shared paint and allocates nothing once warmed up.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeptDrawingTileAllocatesNothingPerDraw()
    {
        var brush = CreateDrawingBrush();
        var bytes = MeasureShared(brush, out var first, out var last);
        await Assert.That(ReferenceEquals(first, last)).IsTrue();
        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>A kept raster tile hands out one shared paint and allocates nothing once warmed up.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeptRasterTileAllocatesNothingPerDraw()
    {
        var brush = CreateImageBrush(true);
        var bytes = MeasureShared(brush, out var first, out var last);
        await Assert.That(ReferenceEquals(first, last)).IsTrue();
        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>A kept visual tile hands out one shared paint while the visual is unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeptVisualTileSharesItsPaint()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, TileSize, TileSize));
        }

        VisualBrush brush = new(visual);
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        var bytes = MeasureShared(brush, out var first, out var last);
        await Assert.That(bytes).IsEqualTo(0);
        await Assert.That(ReferenceEquals(first, last)).IsTrue();
    }

    /// <summary>Replaying retained commands for an unchanged visual tile uses no managed frame allocations.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task CachedVisualDrawDoesNotAllocate()
    {
        var source = RenderTestSurface.Rectangle(Brushes.Red, new(0, 0, TileSize, TileSize));
        VisualBrush brush = new(source);
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        var target = RenderTestSurface.Rectangle(brush, new(0, 0, BoundsWidth, TileSize));
        using SKBitmap bitmap = new(BoundsWidth, TileSize);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        for (var index = 0; index < Draws; index++)
        {
            renderer.Render(target, canvas);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Draws; index++)
        {
            renderer.Render(target, canvas);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>A change of the brush opacity builds a new shared paint once. The tile itself stays unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpacityChangeBuildsANewPaintOnce()
    {
        var brush = CreateImageBrush(false);
        var bounds = new Rect(0, 0, BoundsWidth, TileSize);
        var before = SkiaBrushPaintFactory.RasterTileRenders;
        using (var painted = SkiaBrushPaintFactory.Acquire(brush, bounds))
        {
            await Assert.That(painted.Paint.Color.Alpha).IsEqualTo(byte.MaxValue);
        }

        using var opaque = SkiaBrushPaintFactory.Acquire(brush, bounds);
        brush.Opacity = HalfOpacity;
        using var faded = SkiaBrushPaintFactory.Acquire(brush, bounds);
        using var fadedAgain = SkiaBrushPaintFactory.Acquire(brush, bounds);
        await Assert.That(faded.Paint.Color.Alpha).IsLessThan(byte.MaxValue);
        await Assert.That(ReferenceEquals(opaque.Paint, faded.Paint)).IsFalse();
        await Assert.That(ReferenceEquals(faded.Paint, fadedAgain.Paint)).IsTrue();
        await Assert.That(SkiaBrushPaintFactory.RasterTileRenders - before).IsEqualTo(1);
    }

    /// <summary>A paint that a caller asks to own is not the shared one, and disposing it leaves the shared paint usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnedPaintIsNotTheSharedPaint()
    {
        var brush = CreateDrawingBrush();
        var bounds = new Rect(0, 0, BoundsWidth, TileSize);
        SkiaBrushPaintFactory.Acquire(brush, bounds).Dispose();

        using var shared = SkiaBrushPaintFactory.Acquire(brush, bounds);
        using var again = SkiaBrushPaintFactory.Acquire(brush, bounds);
        using (var owned = SkiaBrushPaintFactory.Create(brush, bounds))
        {
            owned.Style = SKPaintStyle.Stroke;
            await Assert.That(ReferenceEquals(owned, shared.Paint)).IsFalse();
        }

        await Assert.That(shared.Paint.Style).IsEqualTo(SKPaintStyle.Fill);
        await Assert.That(ReferenceEquals(again.Paint, shared.Paint)).IsTrue();
    }

    /// <summary>Draws a kept tile through the shared paint of the renderer and checks the pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedPaintDrawsTheTile()
    {
        var brush = CreateDrawingBrush();
        using SKBitmap bitmap = new(BoundsWidth, TileSize);
        using SKCanvas canvas = new(bitmap);
        for (var frame = 0; frame < Frames; frame++)
        {
            canvas.Clear(SKColors.Transparent);
            using var lease = SkiaBrushPaintFactory.Acquire(brush, new(0, 0, BoundsWidth, TileSize));
            canvas.DrawRect(new(0, 0, BoundsWidth, TileSize), lease.Paint);
            await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.Red);
            await Assert.That(bitmap.GetPixel(BoundsWidth - 1, 1)).IsEqualTo(SKColors.Blue);
        }
    }

    /// <summary>Warms the kept tile, then acquires the paint repeatedly and measures the managed allocations of the loop.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="first">Receives the paint of the first acquisition.</param>
    /// <param name="last">Receives the paint of the last acquisition.</param>
    /// <returns>The thread-local allocation growth over the loop.</returns>
    private static long MeasureShared(Brush brush, out SKPaint first, out SKPaint last)
    {
        var bounds = new Rect(0, 0, BoundsWidth, TileSize);
        SkiaBrushPaintFactory.Acquire(brush, bounds).Dispose();

        using (var warm = SkiaBrushPaintFactory.Acquire(brush, bounds))
        {
            first = warm.Paint;
        }

        for (var index = 0; index < Draws; index++)
        {
            using var lease = SkiaBrushPaintFactory.Acquire(brush, bounds);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        SKPaint? latest = null;
        for (var index = 0; index < Draws; index++)
        {
            using var lease = SkiaBrushPaintFactory.Acquire(brush, bounds);
            latest = lease.Paint;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        last = latest!;
        return allocated;
    }

    /// <summary>Creates the drawing of two colored squares.</summary>
    /// <returns>The drawing.</returns>
    private static DrawingGroup CreateDrawing()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(Origin, Origin, TileSize, TileSize))));
        group.Children.Add(new GeometryDrawing(Brushes.Blue, null, new RectangleGeometry(new Rect(Origin + TileSize, Origin, TileSize, TileSize))));
        return group;
    }

    /// <summary>Creates a frozen drawing brush that asks for caching.</summary>
    /// <returns>The brush.</returns>
    private static DrawingBrush CreateDrawingBrush()
    {
        DrawingBrush brush = new(CreateDrawing());
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a raster image brush of a frozen bitmap that asks for caching.</summary>
    /// <param name="freeze">Whether the brush is frozen.</param>
    /// <returns>The brush.</returns>
    private static ImageBrush CreateImageBrush(bool freeze)
    {
        var pixels = new byte[TileSize * TileSize * BytesPerPixel];
        for (var i = 0; i < TileSize * TileSize; i++)
        {
            pixels[(i * BytesPerPixel) + RedOffset] = byte.MaxValue;
            pixels[(i * BytesPerPixel) + AlphaOffset] = byte.MaxValue;
        }

        var source = BitmapSource.Create(TileSize, TileSize, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, TileSize * BytesPerPixel);
        source.Freeze();
        ImageBrush brush = new(source);
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        if (freeze)
        {
            brush.Freeze();
        }

        return brush;
    }
}
