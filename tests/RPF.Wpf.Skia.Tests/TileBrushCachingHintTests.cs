// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that RenderOptions.CachingHint keeps the tile of raster image brushes and visual brushes between frames.</summary>
[NotInParallel]
public sealed class TileBrushCachingHintTests
{
    /// <summary>The output width.</summary>
    private const int OutputSize = 16;

    /// <summary>The output height of the first frame.</summary>
    private const int TileSize = 8;

    /// <summary>The height of a frame that is far taller than the first.</summary>
    private const int FarHeight = 40;

    /// <summary>The number of frames of the repeat tests.</summary>
    private const int Frames = 3;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sample column.</summary>
    private const int Sample = 4;

    /// <summary>The number of tiles painted when a tile is painted again once.</summary>
    private const int Repainted = 2;

    /// <summary>The offset of the red channel in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The dots per inch of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>A raster brush that asks for caching decodes and paints its tile once for repeated frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedImageBrushPaintsItsTileOnce()
    {
        var brush = CreateImageBrush(CachingHint.Cache);
        var before = SkiaBrushPaintFactory.RasterTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
            await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        }

        await Assert.That(SkiaBrushPaintFactory.RasterTileRenders - before).IsEqualTo(1);
    }

    /// <summary>Without the hint every frame paints its tile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhintedImageBrushPaintsEveryFrame()
    {
        var brush = CreateImageBrush(CachingHint.Unspecified);
        var before = SkiaBrushPaintFactory.RasterTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
        }

        await Assert.That(SkiaBrushPaintFactory.RasterTileRenders - before).IsEqualTo(Frames);
    }

    /// <summary>A size beyond the thresholds paints the raster tile again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageBrushTileIsRepaintedBeyondTheThresholds()
    {
        var brush = CreateImageBrush(CachingHint.Cache);
        var before = SkiaBrushPaintFactory.RasterTileRenders;
        using var first = Render(brush, TileSize);
        using var far = Render(brush, FarHeight);
        await Assert.That(far.Height).IsEqualTo(FarHeight);
        await Assert.That(SkiaBrushPaintFactory.RasterTileRenders - before).IsEqualTo(Repainted);
    }

    /// <summary>A visual brush that asks for caching paints its tile once while the visual does not change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedVisualBrushPaintsItsTileOnce()
    {
        var visual = CreateVisual(Colors.Red);
        var brush = CreateVisualBrush(visual, CachingHint.Cache);
        var before = SkiaBrushPaintFactory.VisualTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
            await Assert.That(bitmap.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        }

        await Assert.That(SkiaBrushPaintFactory.VisualTileRenders - before).IsEqualTo(1);
    }

    /// <summary>Invalidating the visual paints the tile again with the new content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidatedVisualRepaintsTheTile()
    {
        var visual = CreateVisual(Colors.Red);
        var brush = CreateVisualBrush(visual, CachingHint.Cache);
        var before = SkiaBrushPaintFactory.VisualTileRenders;
        using (var first = Render(brush, TileSize))
        {
            await Assert.That(first.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        }

        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Blue, null, new(0, 0, TileSize, TileSize));
        }

        using var second = Render(brush, TileSize);
        await Assert.That(second.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Blue);
        await Assert.That(SkiaBrushPaintFactory.VisualTileRenders - before).IsEqualTo(Repainted);
    }

    /// <summary>A replacement visual must supply its own content bounds even at the same invalidation version.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingVisualResolvesNewContentBounds()
    {
        var brush = CreateVisualBrush(CreateVisual(Colors.Red), CachingHint.Cache);
        using var first = Render(brush, TileSize);
        var replacement = RenderTestSurface.Rectangle(Brushes.Blue, new(TileSize, TileSize, TileSize, TileSize));
        brush.Visual = replacement;
        using var second = Render(brush, TileSize);
        await Assert.That(first.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Red);
        await Assert.That(second.GetPixel(Sample, Sample)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Without the hint a visual brush paints its tile every frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhintedVisualBrushPaintsEveryFrame()
    {
        var brush = CreateVisualBrush(CreateVisual(Colors.Red), CachingHint.Unspecified);
        var before = SkiaBrushPaintFactory.VisualTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
        }

        await Assert.That(SkiaBrushPaintFactory.VisualTileRenders - before).IsEqualTo(Frames);
    }

    /// <summary>Creates a frozen brush of a solid red bitmap.</summary>
    /// <param name="hint">The caching hint.</param>
    /// <returns>The brush.</returns>
    private static ImageBrush CreateImageBrush(CachingHint hint)
    {
        var pixels = new byte[TileSize * TileSize * BytesPerPixel];
        for (var i = 0; i < TileSize * TileSize; i++)
        {
            pixels[(i * BytesPerPixel) + RedOffset] = byte.MaxValue;
            pixels[(i * BytesPerPixel) + BytesPerPixel - 1] = byte.MaxValue;
        }

        var source = BitmapSource.Create(TileSize, TileSize, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, TileSize * BytesPerPixel);
        source.Freeze();
        ImageBrush brush = new(source);
        RenderOptions.SetCachingHint(brush, hint);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a visual that fills its square with a colour.</summary>
    /// <param name="color">The colour.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual(Color color)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawRectangle(new SolidColorBrush(color), null, new(0, 0, TileSize, TileSize));
        return visual;
    }

    /// <summary>Creates a visual brush.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="hint">The caching hint.</param>
    /// <returns>The brush.</returns>
    private static VisualBrush CreateVisualBrush(Visual visual, CachingHint hint)
    {
        VisualBrush brush = new(visual);
        RenderOptions.SetCachingHint(brush, hint);
        return brush;
    }

    /// <summary>Renders a brush into owned pixels.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The pixels.</returns>
    private static SKBitmap Render(Brush brush, int height)
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, new(0, 0, OutputSize, height));
        }

        SKBitmap bitmap = new(OutputSize, height);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
