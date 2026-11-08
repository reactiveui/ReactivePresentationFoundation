// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks opacity composition of a standalone viewport through the Skia renderer.</summary>
public sealed class ViewportOpacityRenderingTests
{
    /// <summary>Checks pixel output across visible, transparent, and recovered rendering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewportOpacityComposesPixelsAndCanResumeRendering()
    {
        const int Sample = ViewportRasterFixture.Dimension / 2;
        const double HalfOpacity = 0.5;
        const double AboveFullOpacity = 1.25;
        var viewport = ViewportRasterFixture.Visual();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        using var bitmap = new SKBitmap(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        using var canvas = new SKCanvas(bitmap);

        var full = RenderPixel(1);
        var half = RenderPixel(HalfOpacity);
        var zero = RenderPixel(0);
        var aboveOne = RenderPixel(AboveFullOpacity);
        var nan = RenderPixel(double.NaN);
        var recovered = RenderPixel(1);

        await Assert.That(full).IsEqualTo(SKColors.White);
        await Assert.That(Math.Abs(half.Red - (full.Red * HalfOpacity))).IsLessThanOrEqualTo(1D);
        await Assert.That(zero).IsEqualTo(SKColors.Black);
        await Assert.That(aboveOne).IsEqualTo(full);
        await Assert.That(nan).IsEqualTo(SKColors.Black);
        await Assert.That(recovered).IsEqualTo(full);

        SKColor RenderPixel(double opacity)
        {
            viewport.Opacity = opacity;
            canvas.Clear(SKColors.Black);
            renderer.Render(viewport, canvas);
            return bitmap.GetPixel(Sample, Sample);
        }
    }
}
