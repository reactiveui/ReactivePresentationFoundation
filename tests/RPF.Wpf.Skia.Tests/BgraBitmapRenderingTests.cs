// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises the internal raw bitmap representation through both Skia render paths.</summary>
public sealed class BgraBitmapRenderingTests
{
    /// <summary>The width of the two-color fixture.</summary>
    private const int Width = 2;

    /// <summary>Opaque color channel.</summary>
    private const byte Full = byte.MaxValue;

    /// <summary>Half alpha.</summary>
    private const byte Half = 128;

    /// <summary>Tests direct image drawing, snapshot ownership, clone and nonstandard DPI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageDrawsClonedRawSnapshot()
    {
        const int DpiX = 120;
        const int DpiY = 144;
        byte[] pixels = [0, 0, Full, Full, Full, 0, 0, Full];
        var source = CreateSource(pixels, Width, 1, DpiX, DpiY);
        pixels[2] = 0;
        var clone = (BitmapSource)source.Clone();
        clone.Freeze();
        var image = new Controls.Image { Width = Width, Height = 1, Source = clone, Stretch = Stretch.Fill };
        image.Measure(new(Width, 1));
        image.Arrange(new(0, 0, Width, 1));
        using var result = new SKBitmap(Width, 1);
        using var canvas = new SKCanvas(result);
        new SkiaVisualRenderer().Render(image, canvas);
        await Assert.That(result.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(result.GetPixel(1, 0)).IsEqualTo(SKColors.Blue);
        await Assert.That(clone.DpiX).IsEqualTo(DpiX);
        await Assert.That(clone.DpiY).IsEqualTo(DpiY);
    }

    /// <summary>Tests image brush channel order and unpremultiplied alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageBrushDrawsStraightAlphaBgra()
    {
        const int Dpi = 96;
        var source = CreateSource([0, 0, Full, Half], 1, 1, Dpi, Dpi);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new ImageBrush(source), null, new(0, 0, 1, 1));
        }

        using var result = new SKBitmap(1, 1);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        var pixel = result.GetPixel(0, 0);
        await Assert.That(pixel.Red).IsEqualTo(Full);
        await Assert.That(pixel.Blue).IsEqualTo((byte)0);
        await Assert.That(pixel.Alpha).IsEqualTo(Half);
    }

    /// <summary>Calls the internal factory before the WPF raw-pixel factory is implemented.</summary>
    /// <param name="pixels">The straight-alpha pixels.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The test snapshot.</returns>
    private static BitmapSource CreateSource(byte[] pixels, int width, int height, double dpiX, double dpiY)
    {
        var factory = typeof(BitmapSource).GetMethod("CreateBgra32", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The bitmap snapshot factory is unavailable.");
        return (BitmapSource)factory.Invoke(null, [pixels, width, height, dpiX, dpiY])!;
    }
}
