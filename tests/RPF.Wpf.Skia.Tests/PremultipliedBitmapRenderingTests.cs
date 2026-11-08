// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Tests native premultiplied bitmap rendering and PNG export.</summary>
public sealed class PremultipliedBitmapRenderingTests
{
    /// <summary>Valid premultiplied pixels at low and half opacity.</summary>
    private static readonly byte[] Pixels = [1, 3, 7, 7, 3, 17, 83, 128];

    /// <summary>Premultiplied conversion edge cases measured against WPF.</summary>
    private static readonly byte[] ConversionInput = [7, 3, 1, 7, 200, 120, 1, 32, 44, 55, 66, 0];

    /// <summary>The WPF output for the conversion edge cases.</summary>
    private static readonly byte[] ConversionExpected = [254, 109, 36, 7, 255, 255, 7, 32, 0, 0, 0, 0];

    /// <summary>Both renderer paths retain native premultiplied bytes over transparency.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderingPreservesNativePremultipliedPixels()
    {
        const int Width = 2;
        const int Stride = 8;
        const int Dpi = 96;
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, Pixels, Stride);
        using var image = Render(source, brush: false);
        using var brush = Render(source, brush: true);
        await Assert.That(image.GetPixelSpan().SequenceEqual(Pixels)).IsTrue();
        await Assert.That(brush.GetPixelSpan().SequenceEqual(Pixels)).IsTrue();
    }

    /// <summary>PNG export follows the WPF straight-alpha conversion for edge cases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngExportMatchesWpfStraightPixels()
    {
        const int Width = 3;
        const int Stride = 12;
        const int Dpi = 96;
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, ConversionInput, Stride);
        byte[] native = new byte[Stride];
        source.CopyPixels(native, Stride, 0);
        await Assert.That(native.SequenceEqual(ConversionInput)).IsTrue();
        var decoded = new SkiaImageDecoder().DecodeBgra32(source.GetEncodedBytes(), out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(decoded.SequenceEqual(ConversionExpected)).IsTrue();
    }

    /// <summary>Renders into an explicitly premultiplied Skia target.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="brush">Whether to use an image brush.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(BitmapSource source, bool brush)
    {
        const int Width = 2;
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            if (brush)
            {
                context.DrawRectangle(new ImageBrush(source), null, new(0, 0, Width, 1));
            }
            else
            {
                context.DrawImage(source, new(0, 0, Width, 1));
            }
        }

        var bitmap = new SKBitmap(new SKImageInfo(Width, 1, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
