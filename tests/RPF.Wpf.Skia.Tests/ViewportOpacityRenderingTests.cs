// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks opacity composition of a standalone viewport through the Skia renderer.</summary>
public sealed class ViewportOpacityRenderingTests
{
    /// <summary>Checks real additive viewport pixels over a colored background against WPF.</summary>
    /// <param name="opacity">The viewport opacity.</param>
    /// <param name="red">The expected red component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D, 20)]
    [Arguments(0.5D, 84)]
    [Arguments(1D, 147)]
    public async Task AdditiveViewportComposesOverColoredBackground(double opacity, int red)
    {
        const byte backgroundRed = 20;
        const byte backgroundGreen = 40;
        const byte backgroundBlue = 60;
        const byte emissiveRed = 128;
        const int sample = ViewportRasterFixture.Dimension / 2;
        const int timeoutMilliseconds = 5000;
        const int tolerance = 3;
        var viewport = ViewportRasterFixture.Visual();
        var model = (System.Windows.Media.Media3D.GeometryModel3D)((System.Windows.Media.Media3D.ModelVisual3D)viewport.Children[0]).Content!;
        model.Material = new System.Windows.Media.Media3D.EmissiveMaterial(new SolidColorBrush(Color.FromRgb(emissiveRed, 0, 0)));
        var source = ViewportRasterFixture.Source(viewport);
        await using var provider = new RPF.Viewport.SoftwareViewportProvider();
        RPF.Presentation.IViewportFrameLease? frame = null;
        if (!SpinWait.SpinUntil(() => (frame = provider.AcquireFrame(source, 1, 1)) is not null, timeoutMilliseconds))
        {
            throw new TimeoutException("The viewport frame was not produced.");
        }

        using var acquired = frame ?? throw new TimeoutException("The viewport frame was not produced.");
        viewport.Opacity = opacity;
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        using var bitmap = new SKBitmap(ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new(backgroundRed, backgroundGreen, backgroundBlue));
        renderer.Render(viewport, canvas);
        var actual = bitmap.GetPixel(sample, sample);
        await Assert.That((int)actual.Red).IsBetween(red - tolerance, red + tolerance);
        await Assert.That(actual.Green).IsEqualTo(backgroundGreen);
        await Assert.That(actual.Blue).IsEqualTo(backgroundBlue);
        await Assert.That(actual.Alpha).IsEqualTo(byte.MaxValue);
    }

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
