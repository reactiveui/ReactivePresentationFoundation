// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks rendering and export for byte-aligned raw pixel formats.</summary>
public sealed class RawPixelFormatRenderingTests
{
    /// <summary>Raw 24-bit color samples.</summary>
    private static readonly byte[] ThreeChannel = [10, 20, 30, 40, 50, 60];

    /// <summary>Raw BGR32 samples including unused non-opaque bytes.</summary>
    private static readonly byte[] Bgr32 = [10, 20, 30, 77, 40, 50, 60, 99];

    /// <summary>Raw grayscale samples.</summary>
    private static readonly byte[] Gray = [32, 128];

    /// <summary>Expected converted BGRA bytes for BGR formats.</summary>
    private static readonly byte[] ExpectedBgr = [10, 20, 30, 255, 40, 50, 60, 255];

    /// <summary>Expected converted BGRA bytes for RGB24.</summary>
    private static readonly byte[] ExpectedRgb = [30, 20, 10, 255, 60, 50, 40, 255];

    /// <summary>Expected converted BGRA bytes for Gray8.</summary>
    private static readonly byte[] ExpectedGray = [32, 32, 32, 255, 128, 128, 128, 255];

    /// <summary>Both renderer paths and PNG preserve the WPF reference colors.</summary>
    /// <param name="name">The source format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24")]
    [Arguments("Rgb24")]
    [Arguments("Bgr32")]
    [Arguments("Gray8")]
    public async Task FormatRendersAndEncodes(string name)
    {
        const int Width = 2;
        const int Dpi = 96;
        (PixelFormat format, byte[] pixels, byte[] expected) = name switch
        {
            "Bgr24" => (PixelFormats.Bgr24, ThreeChannel, ExpectedBgr),
            "Rgb24" => (PixelFormats.Rgb24, ThreeChannel, ExpectedRgb),
            "Bgr32" => (PixelFormats.Bgr32, Bgr32, ExpectedBgr),
            "Gray8" => (PixelFormats.Gray8, Gray, ExpectedGray),
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, null, pixels, pixels.Length);
        var decoded = new SkiaImageDecoder().DecodeBgra32(source.GetEncodedBytes(), out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(decoded.SequenceEqual(expected)).IsTrue();
        using var image = Render(source, brush: false);
        using var brush = Render(source, brush: true);
        var expectedColor = new SKColor(expected[2], expected[1], expected[0], byte.MaxValue);
        const int SecondPixelOffset = 4;
        const int RedOffset = 2;
        var secondColor = new SKColor(expected[SecondPixelOffset + RedOffset], expected[SecondPixelOffset + 1], expected[SecondPixelOffset], byte.MaxValue);
        await Assert.That(image.GetPixel(0, 0)).IsEqualTo(expectedColor);
        await Assert.That(brush.GetPixel(0, 0)).IsEqualTo(expectedColor);
        await Assert.That(image.GetPixel(1, 0)).IsEqualTo(secondColor);
        await Assert.That(brush.GetPixel(1, 0)).IsEqualTo(secondColor);
    }

    /// <summary>Renders through the image or image-brush path.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="brush">Whether to render with an image brush.</param>
    /// <returns>The rendered pixels.</returns>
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

        var result = new SKBitmap(Width, 1);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return result;
    }
}
