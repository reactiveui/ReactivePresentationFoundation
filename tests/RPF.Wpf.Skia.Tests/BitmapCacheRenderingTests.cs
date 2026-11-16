// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that a visual with a BitmapCache is rasterized once and reused until invalidated.</summary>
public sealed class BitmapCacheRenderingTests
{
    /// <summary>The square edge.</summary>
    private const int Extent = 16;

    /// <summary>The square origin.</summary>
    private const int Origin = 12;

    /// <summary>The sample inset inside the square.</summary>
    private const int Inset = 2;

    /// <summary>The cache render scale.</summary>
    private const double CacheScale = 2;

    /// <summary>A cached and an uncached visual render the same pixels; the cached one is recorded once across frames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedSubtreeRendersIdenticallyAndOnce()
    {
        var plain = new CountingVisual();
        var cached = new CountingVisual { CacheMode = new BitmapCache() };
        SkiaVisualRenderer renderer = new();
        using var expected = RenderTestSurface.Render(renderer, plain);
        using var first = RenderTestSurface.Render(renderer, cached);
        var rendersAfterFirst = cached.Renders;
        using var second = RenderTestSurface.Render(renderer, cached);
        await Assert.That(RenderTestSurface.AreEqual(expected, first)).IsTrue();
        await Assert.That(RenderTestSurface.AreEqual(expected, second)).IsTrue();
        await Assert.That(cached.Renders).IsEqualTo(rendersAfterFirst);
    }

    /// <summary>Invalidating the visual makes the next frame rasterize it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidationRefreshesTheCache()
    {
        var cached = new CountingVisual { CacheMode = new BitmapCache() };
        SkiaVisualRenderer renderer = new();
        using var first = RenderTestSurface.Render(renderer, cached);
        var before = cached.Renders;
        cached.Color = Brushes.Blue;
        cached.InvalidateVisual();
        using var second = RenderTestSurface.Render(renderer, cached);
        await Assert.That(cached.Renders > before).IsTrue();
        await Assert.That(first.GetPixel(Origin + Inset, Origin + Inset)).IsEqualTo(SKColors.Red);
        await Assert.That(second.GetPixel(Origin + Inset, Origin + Inset)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>A higher RenderAtScale rasterizes more pixels without changing the layout size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderAtScaleKeepsLogicalSize()
    {
        var cached = new CountingVisual { CacheMode = new BitmapCache(CacheScale) };
        using var bitmap = RenderTestSurface.Render(cached);
        await Assert.That(bitmap.GetPixel(Origin + Inset, Origin + Inset)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Origin - 1, Origin + Inset).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(Origin + Extent, Origin + Inset).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A visual that counts how often it is replayed.</summary>
    private sealed class CountingVisual : ContainerVisual
    {
        /// <summary>Gets or sets the fill.</summary>
        internal Brush Color { get; set; } = Brushes.Red;

        /// <summary>Gets the number of replays.</summary>
        internal int Renders { get; private set; }

        /// <inheritdoc/>
        public override void RenderDrawing(DrawingContext context)
        {
            Renders++;
            context.DrawRectangle(Color, null, new(Origin, Origin, Extent, Extent));
        }
    }
}
