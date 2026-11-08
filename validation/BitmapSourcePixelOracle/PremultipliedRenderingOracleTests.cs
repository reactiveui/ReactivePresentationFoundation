// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BitmapSourcePixelOracle;

/// <summary>Records WPF rendering of valid premultiplied pixels.</summary>
public sealed class PremultipliedRenderingOracleTests
{
    /// <summary>Native premultiplied pixels with low and half alpha.</summary>
    private static readonly byte[] Pixels = [1, 3, 7, 7, 3, 17, 83, 128];

    /// <summary>Drawing onto transparency preserves the native premultiplied bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawPreservesPremultipliedPixels()
    {
        const int Width = 2;
        const int Dpi = 96;
        const int Stride = 8;
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, Pixels, Stride);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawImage(source, new(0, 0, Width, 1));
        }

        var target = new RenderTargetBitmap(Width, 1, Dpi, Dpi, PixelFormats.Pbgra32);
        target.Render(visual);
        byte[] output = new byte[Stride];
        target.CopyPixels(output, Stride, 0);
        await Assert.That(output.SequenceEqual(Pixels)).IsTrue();
    }
}
