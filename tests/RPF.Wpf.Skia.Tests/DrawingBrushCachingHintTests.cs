// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that RenderOptions.CachingHint keeps the tile of a frozen drawing brush between frames within the invalidation thresholds.</summary>
[NotInParallel]
public sealed class DrawingBrushCachingHintTests
{
    /// <summary>The output width.</summary>
    private const int OutputSize = 16;

    /// <summary>The output height of the first frame.</summary>
    private const int TileSize = 8;

    /// <summary>The height of a frame that is a little taller than the first.</summary>
    private const int NearbyHeight = 9;

    /// <summary>The height of a frame that is far taller than the first.</summary>
    private const int FarHeight = 40;

    /// <summary>The number of frames of the repeat tests.</summary>
    private const int Frames = 3;

    /// <summary>The first sample column.</summary>
    private const int LeftSample = 2;

    /// <summary>The second sample column.</summary>
    private const int RightSample = 13;

    /// <summary>The sample row.</summary>
    private const int CenterSample = 4;

    /// <summary>A brush that asks for caching paints its tile once for repeated frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedBrushPaintsItsTileOnce()
    {
        var brush = CreateBrush(CachingHint.Cache, true);
        var before = SkiaBrushPaintFactory.DrawingTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
            await Assert.That(bitmap.GetPixel(LeftSample, CenterSample)).IsEqualTo(SKColors.Red);
            await Assert.That(bitmap.GetPixel(RightSample, CenterSample)).IsEqualTo(SKColors.Blue);
        }

        await Assert.That(SkiaBrushPaintFactory.DrawingTileRenders - before).IsEqualTo(1);
    }

    /// <summary>Without the hint every frame paints its tile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhintedBrushPaintsEveryFrame()
    {
        var brush = CreateBrush(CachingHint.Unspecified, true);
        var before = SkiaBrushPaintFactory.DrawingTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
        }

        await Assert.That(SkiaBrushPaintFactory.DrawingTileRenders - before).IsEqualTo(Frames);
    }

    /// <summary>A brush that is not frozen can change, so its tile is not kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnfrozenBrushIsNotCached()
    {
        var brush = CreateBrush(CachingHint.Cache, false);
        var before = SkiaBrushPaintFactory.DrawingTileRenders;
        for (var frame = 0; frame < Frames; frame++)
        {
            using var bitmap = Render(brush, TileSize);
        }

        await Assert.That(SkiaBrushPaintFactory.DrawingTileRenders - before).IsEqualTo(Frames);
    }

    /// <summary>A size within the thresholds reuses the tile, a size beyond them paints it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeBeyondTheThresholdsInvalidatesTheTile()
    {
        var brush = CreateBrush(CachingHint.Cache, true);
        var before = SkiaBrushPaintFactory.DrawingTileRenders;
        using var first = Render(brush, TileSize);
        using var nearby = Render(brush, NearbyHeight);
        await Assert.That(first.Height).IsEqualTo(TileSize);
        await Assert.That(nearby.Height).IsEqualTo(NearbyHeight);
        await Assert.That(SkiaBrushPaintFactory.DrawingTileRenders - before).IsEqualTo(1);
        using var far = Render(brush, FarHeight);
        await Assert.That(far.Height).IsEqualTo(FarHeight);
        await Assert.That(SkiaBrushPaintFactory.DrawingTileRenders - before).IsEqualTo(Frames - 1);
    }

    /// <summary>Creates a brush of two colored squares.</summary>
    /// <param name="hint">The caching hint.</param>
    /// <param name="freeze">Whether the brush is frozen.</param>
    /// <returns>The brush.</returns>
    private static DrawingBrush CreateBrush(CachingHint hint, bool freeze)
    {
        const int Origin = 20;
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(Origin, Origin, TileSize, TileSize))));
        group.Children.Add(new GeometryDrawing(Brushes.Blue, null, new RectangleGeometry(new Rect(Origin + TileSize, Origin, TileSize, TileSize))));
        DrawingBrush brush = new(group);
        RenderOptions.SetCachingHint(brush, hint);
        if (freeze)
        {
            brush.Freeze();
        }

        return brush;
    }

    /// <summary>Renders a brush into owned pixels.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The pixels.</returns>
    private static SKBitmap Render(DrawingBrush brush, int height)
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
