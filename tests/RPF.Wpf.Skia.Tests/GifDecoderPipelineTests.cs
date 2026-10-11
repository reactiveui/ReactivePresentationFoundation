// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks consistent GIF first-image decoding and PNG export.</summary>
public sealed class GifDecoderPipelineTests
{
    /// <summary>A 2x1 logical screen with a single blue 1x1 image at x=1.</summary>
    private const string Gif = "R0lGODlhAgABAIAAAP8AAAAA/yH5BAkAAAAALAEAAAABAAEAAAICTAEAOw==";

    /// <summary>BGRA and PNG output use the frame rectangle rather than the logical screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectPixelsAndPngUseFirstImageRectangle()
    {
        var decoder = new SkiaImageDecoder();
        byte[] data = Convert.FromBase64String(Gif);
        byte[] pixels = decoder.DecodeBgra32(data, out int width, out int height);
        byte[] png = decoder.EncodePng(data);
        using var bitmap = SKBitmap.Decode(png);
        await Assert.That(width).IsEqualTo(1);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("FF0000FF");
        await Assert.That(bitmap.Width).IsEqualTo(1);
        await Assert.That(bitmap.Height).IsEqualTo(1);
        await Assert.That(bitmap.GetPixel(0, 0).Blue).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Both image rendering paths consume the decoded frame snapshot.</summary>
    /// <param name="brush">Whether to render through an image brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RenderingUsesFirstImageRectangle(bool brush)
    {
        var source = new SkiaImageDecoder().Decode(Convert.FromBase64String(Gif));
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

        using var result = new SKBitmap(1, 1);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(result.GetPixel(0, 0)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Incomplete headers, palettes and image data are rejected by the indexed reader.</summary>
    /// <param name="length">The retained prefix length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(6)]
    [Arguments(13)]
    [Arguments(25)]
    [Arguments(35)]
    public async Task TruncatedDataIsNotDecoded(int length)
    {
        byte[] data = Convert.FromBase64String(Gif);
        bool decoded = GifIndexedFrame.TryDecode(data.AsSpan(0, length), out var frame);
        await Assert.That(decoded).IsFalse();
        await Assert.That(frame).IsNull();
    }
}
