// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks host and character backgrounds through the production Skia renderer.</summary>
[NotInParallel]
public sealed class TextBlockBackgroundRenderingTests
{
    /// <summary>The output bitmap width.</summary>
    private const int Width = 240;

    /// <summary>The output bitmap height.</summary>
    private const int Height = 96;

    /// <summary>The ordinary text size.</summary>
    private const double FontSize = 24;

    /// <summary>The font family shared by measurement and rendering expectations.</summary>
    private const string FontName = "Arial";

    /// <summary>The previous process-wide text backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the production measurement backend.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the original backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Fills the entire arranged host even when no text exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyTextBlockPaintsHostBackgroundPixels()
    {
        var target = new Controls.TextBlock { FontSize = FontSize, Background = Brushes.Green };
        Layout(target);
        using var bitmap = Render(target);
        var bounds = FindPixels(bitmap, SKColors.Green);
        await Assert.That(bounds.Count).IsEqualTo(Width * Height);
        await Assert.That(bounds.Rect).IsEqualTo(new(0, 0, Width, Height));
    }

    /// <summary>Paints each wrapped fill using the run's own ascent and height before black glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedMixedSizeBackgroundPixelBoxesFollowRunBaselines()
    {
        const double LargeSize = 36;
        var small = Format("MM", FontSize);
        var large = Format("MM", LargeSize);
        var wrapWidth = small.Width + large.Width + 1;
        var target = new Controls.TextBlock { FontFamily = new(FontName), FontSize = FontSize, TextWrapping = TextWrapping.Wrap };
        target.Inlines.Add(new Documents.Run("MM") { Background = Brushes.Red });
        target.Inlines.Add(new Documents.Run("MM") { FontSize = LargeSize, Background = Brushes.Blue });
        target.Inlines.Add(new Documents.Run("MM") { Background = Brushes.Green });
        Layout(target, wrapWidth);
        using var bitmap = Render(target);
        var baseline = Math.Max(small.Baseline, large.Baseline);
        var lineHeight = baseline + Math.Max(small.Height - small.Baseline, large.Height - large.Baseline);
        await AssertPixelBox(bitmap, SKColors.Red, new(0, baseline - small.Baseline, small.Width, small.Height));
        await AssertPixelBox(bitmap, SKColors.Blue, new(small.Width, baseline - large.Baseline, large.Width, large.Height));
        await AssertPixelBox(bitmap, SKColors.Green, new(0, lineHeight, small.Width, small.Height));
        await Assert.That(FindPixels(bitmap, SKColors.Black).Count).IsGreaterThan(0);
    }

    /// <summary>Replaces inherited background pixels after a live span change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveInheritedBackgroundChangesReplacePaintedPixels()
    {
        var span = new Documents.Span(new Documents.Run("MM")) { Background = Brushes.Red };
        var target = new Controls.TextBlock(span) { FontFamily = new(FontName), FontSize = FontSize };
        Layout(target);
        using var before = Render(target);
        await Assert.That(FindPixels(before, SKColors.Red).Count).IsGreaterThan(0);
        span.Background = Brushes.Blue;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        using var after = Render(target);
        await Assert.That(FindPixels(after, SKColors.Red).Count).IsEqualTo(0);
        await Assert.That(FindPixels(after, SKColors.Blue).Count).IsGreaterThan(0);
    }

    /// <summary>Creates a descriptor for independent backend geometry expectations.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="fontSize">The em size.</param>
    /// <returns>The descriptor.</returns>
    private static FormattedText Format(string text, double fontSize) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(FontName), fontSize, Brushes.Black);

    /// <summary>Measures and arranges with the bitmap's viewport.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="width">The available text width.</param>
    private static void Layout(Controls.TextBlock target, double width = Width)
    {
        target.Measure(new(width, Height));
        target.Arrange(new(0, 0, width, Height));
    }

    /// <summary>Paints the production visual tree onto a white bitmap.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Controls.TextBlock target)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Checks fully covered fill extents allowing one antialiased boundary pixel.</summary>
    /// <param name="bitmap">The rendered bitmap.</param>
    /// <param name="color">The opaque fill color.</param>
    /// <param name="expected">The expected run rectangle.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPixelBox(SKBitmap bitmap, SKColor color, Rect expected)
    {
        const double BoundaryTolerance = 1;
        var pixels = FindPixels(bitmap, color);
        await Assert.That(pixels.Count).IsGreaterThan(0);
        await Assert.That(Math.Abs(pixels.Rect.Left - expected.Left)).IsLessThanOrEqualTo(BoundaryTolerance);
        await Assert.That(Math.Abs(pixels.Rect.Top - expected.Top)).IsLessThanOrEqualTo(BoundaryTolerance);
        await Assert.That(Math.Abs(pixels.Rect.Right - expected.Right)).IsLessThanOrEqualTo(BoundaryTolerance);
        await Assert.That(Math.Abs(pixels.Rect.Bottom - expected.Bottom)).IsLessThanOrEqualTo(BoundaryTolerance);
    }

    /// <summary>Finds the actual opaque pixels belonging to a fill or foreground.</summary>
    /// <param name="bitmap">The rendered bitmap.</param>
    /// <param name="color">The exact expected color.</param>
    /// <returns>The count and exclusive-edge pixel rectangle.</returns>
    private static (int Count, Rect Rect) FindPixels(SKBitmap bitmap, SKColor color)
    {
        var count = 0;
        var left = bitmap.Width;
        var top = bitmap.Height;
        var right = 0;
        var bottom = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != color)
                {
                    continue;
                }

                count++;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x + 1);
                bottom = Math.Max(bottom, y + 1);
            }
        }

        return (count, count == 0 ? Rect.Empty : new(left, top, right - left, bottom - top));
    }
}
