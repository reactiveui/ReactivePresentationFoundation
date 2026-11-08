// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks color conversion from an encoded image through the host decoder.</summary>
[NotInParallel]
public sealed class ColorConvertedBitmapEncodedTests
{
    /// <summary>Decodes an untagged PNG through the unmanaged-color host capability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedPngUsesUnmanagedPixels()
    {
        const int Dpi = 96;
        const int Channels = 4;
        const int Quality = 100;
        const byte Blue = 191;
        const byte Green = 64;
        const byte Red = 128;
        using var sourceBitmap = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        sourceBitmap.SetPixel(0, 0, new(Red, Green, Blue));
        using var image = SKImage.FromBitmap(sourceBitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        var decoder = new SkiaImageDecoder();
        ImageServices.Decoder = decoder;
        var encoded = decoder.Decode(png.ToArray());
        byte[] pixels = [Blue, Green, Red, byte.MaxValue];
        var raw = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Channels);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc")));
        var adobe = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, "AdobeCompat-v2.icc")));
        var encodedResult = new ColorConvertedBitmap(encoded, srgb, adobe, PixelFormats.Bgra32);
        var rawResult = new ColorConvertedBitmap(raw, srgb, adobe, PixelFormats.Bgra32);
        byte[] encodedPixels = new byte[Channels];
        byte[] rawPixels = new byte[Channels];
        encodedResult.CopyPixels(encodedPixels, Channels, 0);
        rawResult.CopyPixels(rawPixels, Channels, 0);
        await Assert.That(encodedPixels.SequenceEqual(rawPixels)).IsTrue();
    }

    /// <summary>Renders converted premultiplied pixels through the image and brush paths.</summary>
    /// <param name="brush">Whether to render an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertedPixelsRender(bool brush)
    {
        const int Dpi = 96;
        const int Channels = 4;
        byte[] input = [191, 64, 128, 128];
        var raw = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Channels);
        var srgb = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc")));
        var adobe = new ColorContext(new Uri(Path.Combine(AppContext.BaseDirectory, "AdobeCompat-v2.icc")));
        var source = new ColorConvertedBitmap(raw, srgb, adobe, PixelFormats.Pbgra32);
        byte[] expected = new byte[Channels];
        source.CopyPixels(expected, Channels, 0);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            if (brush)
            {
                context.DrawRectangle(new ImageBrush(source), null, new(0, 0, 1, 1));
            }
            else
            {
                context.DrawImage(source, new(0, 0, 1, 1));
            }
        }

        using var target = new SKBitmap(new(1, 1, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(target.GetPixelSpan().SequenceEqual(expected)).IsTrue();
    }
}
