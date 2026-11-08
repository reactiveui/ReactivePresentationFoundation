// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Tests indexed bitmap rendering and PNG export.</summary>
public sealed class IndexedBitmapRenderingTests
{
    /// <summary>The expected PNG pixel data.</summary>
    private static readonly byte[] Expected = [56, 34, 12, 255, 33, 22, 11, 128];

    /// <summary>Expected transparent color and the opaque missing-index fallback.</summary>
    private static readonly byte[] ExpectedMissing = [56, 34, 12, 0, 0, 0, 0, 255];

    /// <summary>Checks both renderer paths and the encoded pixel result.</summary>
    /// <param name="bits">The indexed bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task IndexedBitmapRendersAndEncodes(int bits)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const byte Red = 12;
        const byte Green = 34;
        const byte Blue = 56;
        const byte SecondRed = 11;
        const byte SecondGreen = 22;
        const byte SecondBlue = 33;
        const byte Half = 128;
        int length = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] data = new byte[length];
        data[bits / BitsPerByte] = (byte)(1 << (BitsPerByte - bits - (bits % BitsPerByte)));
        var palette = new BitmapPalette([Color.FromArgb(byte.MaxValue, Red, Green, Blue), Color.FromArgb(Half, SecondRed, SecondGreen, SecondBlue)]);
        var format = Format(bits);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, format, palette, data, length);
        var decoded = new SkiaImageDecoder().DecodeBgra32(source.GetEncodedBytes(), out int width, out int height);
        await Assert.That(width).IsEqualTo(Width);
        await Assert.That(height).IsEqualTo(1);
        await Assert.That(decoded.SequenceEqual(Expected)).IsTrue();
        using var image = Render(source, brush: false);
        using var brush = Render(source, brush: true);
        var color = new SKColor(Red, Green, Blue, byte.MaxValue);
        await Assert.That(image.GetPixel(0, 0)).IsEqualTo(color);
        await Assert.That(brush.GetPixel(0, 0)).IsEqualTo(color);
        await Assert.That(image.GetPixel(1, 0).Alpha).IsEqualTo(Half);
        await Assert.That(brush.GetPixel(1, 0).Alpha).IsEqualTo(Half);
    }

    /// <summary>Preserves transparent RGB and uses opaque black for an absent palette entry.</summary>
    /// <param name="bits">The indexed bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task MissingIndexAndTransparentPaletteEncode(int bits)
    {
        const int Width = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const byte Red = 12;
        const byte Green = 34;
        const byte Blue = 56;
        int length = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] data = new byte[length];
        data[bits / BitsPerByte] = (byte)(1 << (BitsPerByte - bits - (bits % BitsPerByte)));
        var palette = new BitmapPalette([Color.FromArgb(0, Red, Green, Blue)]);
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, Format(bits), palette, data, length);
        var decoded = new SkiaImageDecoder().DecodeBgra32(source.GetEncodedBytes(), out _, out _);
        await Assert.That(decoded.SequenceEqual(ExpectedMissing)).IsTrue();
    }

    /// <summary>Maps bits per index to a WPF format.</summary>
    /// <param name="bits">Bits per index.</param>
    /// <returns>The indexed format.</returns>
    private static PixelFormat Format(int bits)
    {
        const int Two = 2;
        const int Four = 4;
        const int Eight = 8;
        return bits switch
        {
            1 => PixelFormats.Indexed1,
            Two => PixelFormats.Indexed2,
            Four => PixelFormats.Indexed4,
            Eight => PixelFormats.Indexed8,
            _ => throw new ArgumentOutOfRangeException(nameof(bits)),
        };
    }

    /// <summary>Renders through the image or image-brush path.</summary>
    /// <param name="source">The bitmap source.</param>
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

        var result = new SKBitmap(Width, 1);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return result;
    }
}
