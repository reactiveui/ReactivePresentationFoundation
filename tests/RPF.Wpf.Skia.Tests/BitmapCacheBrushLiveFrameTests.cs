// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks cache snapshot playback shares its host's actual viewport ownership.</summary>
public sealed class BitmapCacheBrushLiveFrameTests
{
    /// <summary>The number of targets retired over two completed ownership cycles.</summary>
    private const int RetiredCycles = 2;

    /// <summary>Repaints preserve the target until the outer root omits its brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewportCacheSnapshotRetainsPixelsUntilOuterRootOmitsBrush()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        var viewport = ViewportRasterFixture.Visual();
        var brush = new BitmapCacheBrush(viewport);
        using var bitmap = new SKBitmap(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        using var canvas = new SKCanvas(bitmap);
        var visible = true;
        var root = new ViewportBorrowRoot(context =>
        {
            if (!visible)
            {
                return;
            }

            context.DrawRectangle(brush, null, new(0, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        });
        canvas.Clear(SKColors.Black);
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.White);
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(0);
        visible = false;
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(1);
        visible = true;
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.White);
        visible = false;
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(RetiredCycles);
    }

    /// <summary>A newer nested render of the same root keeps its cache snapshot observations alive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantSameRootPreservesCacheSnapshotViewportObservations()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        var brush = new BitmapCacheBrush(ViewportRasterFixture.Visual());
        using var bitmap = new SKBitmap(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        using var canvas = new SKCanvas(bitmap);
        var reenter = false;
        var nested = false;
        ViewportBorrowRoot? root = null;
        root = new(context =>
        {
            if (reenter && !nested)
            {
                nested = true;
                try
                {
                    renderer.Render(root!, canvas);
                }
                finally
                {
                    nested = false;
                }

                return;
            }

            context.DrawRectangle(brush, null, new(0, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        });
        renderer.Render(root, canvas);
        reenter = true;
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(0);
        root.Visibility = Visibility.Hidden;
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(1);
    }

    /// <summary>A failed cache snapshot restores traversal, renderer, and canvas state before recovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingCacheSnapshotRestoresAmbientRendererAndRetiresOmittedViewport()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        var viewport = ViewportRasterFixture.Visual();
        var fail = false;
        var source = new ViewportBorrowRoot(context =>
        {
            if (fail)
            {
                throw new InvalidOperationException("cache snapshot failure");
            }

            viewport.RenderDrawing(context);
        });
        source.Measure(new(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        source.Arrange(new(0, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var brush = new BitmapCacheBrush(source);
        var root = new ViewportBorrowRoot(context => context.DrawRectangle(brush, null, new(0, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension)));
        using var bitmap = new SKBitmap(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        using var canvas = new SKCanvas(bitmap);
        renderer.Render(root, canvas);
        fail = true;
        await Assert.That(() => renderer.Render(root, canvas)).Throws<InvalidOperationException>();
        await Assert.That(provider.Released).IsEqualTo(1);
        fail = false;
        renderer.Render(root, canvas);
        await Assert.That(bitmap.GetPixel(1, 1)).IsEqualTo(SKColors.White);
        root.Visibility = Visibility.Hidden;
        renderer.Render(root, canvas);
        await Assert.That(provider.Released).IsEqualTo(RetiredCycles);
    }
}
