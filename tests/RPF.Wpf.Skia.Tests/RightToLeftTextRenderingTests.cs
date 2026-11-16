// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that text in right-to-left elements is drawn readable, at the leading edge, by itself and inside a right-to-left parent.</summary>
[NotInParallel]
public sealed class RightToLeftTextRenderingTests
{
    /// <summary>The bitmap width.</summary>
    private const int Width = 120;

    /// <summary>The bitmap height.</summary>
    private const int Height = 40;

    /// <summary>The em size.</summary>
    private const double FontSize = 24;

    /// <summary>The largest share of ink pixels that may differ between the two renderings.</summary>
    private const double Tolerance = 0.1;

    /// <summary>The red channel below which a pixel counts as ink.</summary>
    private const byte InkThreshold = 128;

    /// <summary>A right-to-left text block in a right-to-left parent draws the same glyphs as a right-aligned left-to-right one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRightToLeftTextBlockIsNotDrawnReversed()
    {
        var reference = Render(new Controls.Border { Child = Block(TextAlignment.Right) });
        var nested = Render(new Controls.Border { FlowDirection = FlowDirection.RightToLeft, Child = Block(TextAlignment.Left) });
        await Assert.That(Difference(reference, nested)).IsLessThan(Tolerance);
    }

    /// <summary>A right-to-left text box draws its text readable at the leading edge, like a right-aligned left-to-right one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftTextBoxIsNotDrawnReversed()
    {
        var reference = Render(Box(FlowDirection.LeftToRight, TextAlignment.Right));
        var mirrored = Render(Box(FlowDirection.RightToLeft, TextAlignment.Left));
        await Assert.That(Difference(reference, mirrored)).IsLessThan(Tolerance);
    }

    /// <summary>Creates a text block with an asymmetric glyph.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The text block.</returns>
    private static Controls.TextBlock Block(TextAlignment alignment) =>
        new() { Text = "LF", FontSize = FontSize, FontFamily = new("DejaVu Sans"), Foreground = Brushes.Black, TextAlignment = alignment };

    /// <summary>Creates a text box with an asymmetric glyph.</summary>
    /// <param name="direction">The flow direction.</param>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The text box.</returns>
    private static Controls.TextBox Box(FlowDirection direction, TextAlignment alignment) => new()
    {
        Text = "LF",
        FontSize = FontSize,
        FlowDirection = direction,
        TextAlignment = alignment,
        BorderThickness = default,
        Padding = default,
        Foreground = Brushes.Black,
        Background = Brushes.White,
    };

    /// <summary>Renders an element with the Skia text measurer.</summary>
    /// <param name="target">The element.</param>
    /// <returns>Whether each pixel is dark.</returns>
    private static bool[] Render(FrameworkElement target)
    {
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            target.Measure(new(Width, Height));
            target.Arrange(new(0, 0, Width, Height));
            using var bitmap = new SKBitmap(Width, Height);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);
            new SkiaVisualRenderer().Render(target, canvas);
            var ink = new bool[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    ink[(y * Width) + x] = bitmap.GetPixel(x, y).Red < InkThreshold;
                }
            }

            return ink;
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Gets the share of ink pixels that are in only one of two renderings.</summary>
    /// <param name="first">The first rendering.</param>
    /// <param name="second">The second rendering.</param>
    /// <returns>The differing pixels divided by the ink pixels of the first rendering.</returns>
    private static double Difference(bool[] first, bool[] second)
    {
        var ink = 0;
        var different = 0;
        for (var index = 0; index < first.Length; index++)
        {
            ink += first[index] ? 1 : 0;
            different += first[index] != second[index] ? 1 : 0;
        }

        return ink == 0 ? 1 : (double)different / ink;
    }
}
