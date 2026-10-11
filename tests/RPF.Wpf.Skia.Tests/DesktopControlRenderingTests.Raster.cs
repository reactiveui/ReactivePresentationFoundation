// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies desktop control behavior through retained raster output.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>Measures, arranges, and paints a control on an opaque surface.</summary>
    /// <param name="element">The root visual.</param>
    /// <param name="width">The surface width.</param>
    /// <param name="height">The surface height.</param>
    /// <returns>The caller-owned raster image.</returns>
    private static SKBitmap Render(FrameworkElement element, int width, int height)
    {
        // As in WPF, an element that is in no tree and has no content takes its theme style when it is initialized.
        if (!element.IsInitialized)
        {
            element.BeginInit();
            element.EndInit();
        }

        element.Measure(new(width, height));
        element.Arrange(new(0, 0, width, height));
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);
        return bitmap;
    }

    /// <summary>Checks the last pane pixel, the complete grip, and the next pane pixel.</summary>
    /// <param name="bitmap">The painted grid.</param>
    /// <param name="boundary">The first grip column.</param>
    /// <param name="grip">The grip width.</param>
    /// <param name="row">The sampled row.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertBoundary(SKBitmap bitmap, int boundary, int grip, int row)
    {
        await Assert.That(bitmap.GetPixel(boundary - 1, row)).IsEqualTo(SKColors.Red);
        for (var offset = 0; offset < grip; offset++)
        {
            await Assert.That(bitmap.GetPixel(boundary + offset, row)).IsEqualTo(SKColors.Black);
        }

        await Assert.That(bitmap.GetPixel(boundary + grip, row)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Checks the last upper pane pixel, the complete horizontal grip, and the lower pane pixel.</summary>
    /// <param name="bitmap">The painted grid.</param>
    /// <param name="boundary">The first grip row.</param>
    /// <param name="grip">The grip height.</param>
    /// <param name="column">The sampled column.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRowBoundary(SKBitmap bitmap, int boundary, int grip, int column)
    {
        await Assert.That(bitmap.GetPixel(column, boundary - 1)).IsEqualTo(SKColors.Red);
        for (var offset = 0; offset < grip; offset++)
        {
            await Assert.That(bitmap.GetPixel(column, boundary + offset)).IsEqualTo(SKColors.Black);
        }

        await Assert.That(bitmap.GetPixel(column, boundary + grip)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Counts changed pixels without depending on a particular platform font rasterizer.</summary>
    /// <param name="first">The first image.</param>
    /// <param name="second">The second image.</param>
    /// <returns>The number of changed pixels.</returns>
    private static int CountDifferentPixels(SKBitmap first, SKBitmap second)
    {
        var count = 0;
        for (var y = 0; y < first.Height; y++)
        {
            for (var x = 0; x < first.Width; x++)
            {
                if (first.GetPixel(x, y) != second.GetPixel(x, y))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>Counts glyph ink inside the border exclusion region.</summary>
    /// <param name="bitmap">The password image.</param>
    /// <param name="inset">The excluded edge width.</param>
    /// <returns>The visible dark pixel count.</returns>
    private static int CountDarkPixels(SKBitmap bitmap, int inset)
    {
        const int Threshold = 128;
        var count = 0;
        for (var y = inset; y < bitmap.Height - inset; y++)
        {
            for (var x = inset; x < bitmap.Width - inset; x++)
            {
                if (bitmap.GetPixel(x, y).Red < Threshold)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
