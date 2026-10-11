// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks styled TextBlock inline fragments reach production Skia pixels.</summary>
[NotInParallel]
public sealed class TextBlockInlineRenderingTests
{
    /// <summary>The bitmap and layout width.</summary>
    private const int Width = 240;

    /// <summary>The bitmap and layout height.</summary>
    private const int Height = 80;

    /// <summary>The em size used for visible glyphs.</summary>
    private const double FontSize = 24;

    /// <summary>Paints differently formatted runs with their effective foreground colors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyledRunsPaintTheirOwnForegroundPixels()
    {
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var target = new Controls.TextBlock { FontSize = FontSize, FontFamily = new("Arial") };
            target.Inlines.Add(new Documents.Run("MM") { Foreground = Brushes.Red });
            var span = new Documents.Span { Foreground = Brushes.Blue, FontWeight = FontWeights.Bold };
            span.Inlines.Add(new Documents.Run("MM") { FontStyle = FontStyles.Italic });
            target.Inlines.Add(span);
            Layout(target);
            using var bitmap = new SKBitmap(Width, Height);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);
            new SkiaVisualRenderer().Render(target, canvas);
            var red = CountPixels(bitmap, SKColors.Red);
            var blue = CountPixels(bitmap, SKColors.Blue);
            await Assert.That(red.Count).IsGreaterThan(0);
            await Assert.That(blue.Count).IsGreaterThan(0);
            await Assert.That(blue.FirstX).IsGreaterThan(red.FirstX);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Paints an embedded child after text and removes its pixels after content removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineVisualIslandPaintsChildAndRemovalClearsItsPixels()
    {
        const double ChildWidth = 20;
        const double ChildHeight = 16;
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var target = new Controls.TextBlock { FontSize = FontSize };
            target.Inlines.Add(new Documents.Run("A"));
            var container = new Documents.InlineUIContainer(new Controls.Border { Width = ChildWidth, Height = ChildHeight, Background = Brushes.Green });
            target.Inlines.Add(container);
            Layout(target);
            using var bitmap = new SKBitmap(Width, Height);
            using var canvas = new SKCanvas(bitmap);
            var renderer = new SkiaVisualRenderer();
            canvas.Clear(SKColors.White);
            renderer.Render(target, canvas);
            var initial = CountPixels(bitmap, SKColors.Green);
            await Assert.That(initial.Count).IsGreaterThan(0);
            await Assert.That(initial.FirstX).IsGreaterThan(0);
            _ = target.Inlines.Remove(container);
            Layout(target);
            canvas.Clear(SKColors.White);
            renderer.Render(target, canvas);
            await Assert.That(CountPixels(bitmap, SKColors.Green).Count).IsEqualTo(0);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures and arranges using the output bitmap dimensions.</summary>
    /// <param name="target">The block.</param>
    private static void Layout(Controls.TextBlock target)
    {
        target.Measure(new(Width, Height));
        target.Arrange(new(0, 0, Width, Height));
    }

    /// <summary>Counts actual fully covered pixels and records their leftmost column.</summary>
    /// <param name="bitmap">The rendered output.</param>
    /// <param name="color">The expected foreground or fill.</param>
    /// <returns>The pixel count and first occupied column.</returns>
    private static (int Count, int FirstX) CountPixels(SKBitmap bitmap, SKColor color)
    {
        var count = 0;
        var firstX = bitmap.Width;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) == color)
                {
                    count++;
                    firstX = Math.Min(firstX, x);
                }
            }
        }

        return (count, firstX);
    }
}
