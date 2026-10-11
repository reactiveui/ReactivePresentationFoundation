// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks complete Skia rasters against independently positioned line drawings.</summary>
[NotInParallel]
public sealed class TextBlockLineHeightPixelTests
{
    /// <summary>The output surface width.</summary>
    private const int Width = 200;

    /// <summary>The output surface height.</summary>
    private const int Height = 140;

    /// <summary>The ordinary em height.</summary>
    private const double FontSize = 32;

    /// <summary>The mixed-size first line's em height.</summary>
    private const double LargeFontSize = 48;

    /// <summary>The intentionally overlapping line advance.</summary>
    private const double SmallAdvance = 8;

    /// <summary>The intentionally separated line advance.</summary>
    private const double LargeAdvance = 60;

    /// <summary>The shared requested face.</summary>
    private const string FontName = "Arial";

    /// <summary>The glyph string rendered on each line.</summary>
    private const string Glyphs = "MW";

    /// <summary>The previous measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs real Skia font metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the original backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Overlapping and separated glyphs keep their original size without being clipped to line boxes.</summary>
    /// <param name="strategy">The stacking rule.</param>
    /// <param name="height">The configured line height.</param>
    /// <param name="expectedAdvance">The independent advance, or NaN to use measured natural height.</param>
    /// <returns>The pixel assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.BlockLineHeight, SmallAdvance, SmallAdvance)]
    [Arguments(LineStackingStrategy.MaxHeight, SmallAdvance, double.NaN)]
    [Arguments(LineStackingStrategy.BlockLineHeight, LargeAdvance, LargeAdvance)]
    [Arguments(LineStackingStrategy.MaxHeight, LargeAdvance, LargeAdvance)]
    [Arguments(LineStackingStrategy.BlockLineHeight, double.NaN, double.NaN)]
    [Arguments(LineStackingStrategy.MaxHeight, double.NaN, double.NaN)]
    public async Task BothStrategiesMatchIndependentWholeBitmapDrawings(LineStackingStrategy strategy, double height, double expectedAdvance)
    {
        var target = CreateTarget(height, strategy);
        target.Inlines.Add(new Documents.Run(Glyphs) { Foreground = Brushes.Red });
        target.Inlines.Add(new Documents.LineBreak());
        target.Inlines.Add(new Documents.Run(Glyphs) { Foreground = Brushes.Blue });
        Layout(target);
        var advance = double.IsNaN(expectedAdvance) ? Format(FontSize, Brushes.Red).Height : expectedAdvance;
        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawText(Format(FontSize, Brushes.Red), new(0, 0));
            drawing.DrawText(Format(FontSize, Brushes.Blue), new(0, advance));
        });

        await AssertBitmapsEqual(actual, expected);
        const int LineCount = 2;
        await Assert.That(target.DesiredSize.Height).IsEqualTo(advance * LineCount);
    }

    /// <summary>Mixed-size lines retain their own glyph heights when the stack follows the chosen strategy.</summary>
    /// <param name="strategy">The stacking rule.</param>
    /// <returns>The pixel assertions.</returns>
    [Test]
    [Arguments(LineStackingStrategy.BlockLineHeight)]
    [Arguments(LineStackingStrategy.MaxHeight)]
    public async Task MixedFontsKeepNaturalInkAndPerLineAdvances(LineStackingStrategy strategy)
    {
        var target = CreateTarget(SmallAdvance, strategy);
        target.Inlines.Add(new Documents.Run(Glyphs) { FontSize = LargeFontSize, Foreground = Brushes.Red });
        target.Inlines.Add(new Documents.LineBreak());
        target.Inlines.Add(new Documents.Run(Glyphs) { Foreground = Brushes.Blue });
        Layout(target);
        var expectedAdvance = strategy == LineStackingStrategy.BlockLineHeight ? SmallAdvance : Format(LargeFontSize, Brushes.Red).Height;
        using var actual = Render(target);
        using var expected = RenderExpected(drawing =>
        {
            drawing.DrawText(Format(LargeFontSize, Brushes.Red), new(0, 0));
            drawing.DrawText(Format(FontSize, Brushes.Blue), new(0, expectedAdvance));
        });

        await AssertBitmapsEqual(actual, expected);
    }

    /// <summary>A tall inline child paints beyond a deliberately smaller arranged line stack.</summary>
    /// <returns>The pixel assertions.</returns>
    [Test]
    public async Task SmallBlockHeightDoesNotClipTheInlineChild()
    {
        const double ChildWidth = 20;
        const double ChildHeight = 40;
        var target = CreateTarget(SmallAdvance, LineStackingStrategy.BlockLineHeight);
        target.Inlines.Add(new Documents.InlineUIContainer(new Controls.Border
        {
            Width = ChildWidth,
            Height = ChildHeight,
            Background = Brushes.Green,
        }));
        target.Inlines.Add(new Documents.LineBreak());
        target.Inlines.Add(new Documents.Run(Glyphs) { Foreground = Brushes.Blue });
        Layout(target);
        using var actual = Render(target);
        using var expected = RenderExpected(static drawing =>
        {
            drawing.DrawText(Format(FontSize, Brushes.Blue), new(0, SmallAdvance));
            drawing.DrawRectangle(Brushes.Green, null, new(0, 0, ChildWidth, ChildHeight));
        });

        await AssertBitmapsEqual(actual, expected);
        await Assert.That(target.RenderSize.Height).IsLessThan(ChildHeight);
    }

    /// <summary>Creates common actual formatting without precomputing layout output.</summary>
    /// <param name="height">The configured height.</param>
    /// <param name="strategy">The stack rule.</param>
    /// <returns>The block.</returns>
    private static Controls.TextBlock CreateTarget(double height, LineStackingStrategy strategy) => new()
    {
        FontFamily = new(FontName),
        FontSize = FontSize,
        LineHeight = height,
        LineStackingStrategy = strategy,
    };

    /// <summary>Creates an independent glyph descriptor.</summary>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The glyph brush.</param>
    /// <returns>The descriptor.</returns>
    private static FormattedText Format(double fontSize, Brush foreground) =>
        new(Glyphs, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(FontName), fontSize, foreground);

    /// <summary>Arranges to the desired stack height so overflow is tested explicitly.</summary>
    /// <param name="target">The block.</param>
    private static void Layout(Controls.TextBlock target)
    {
        target.Measure(new(Width, Height));
        target.Arrange(new(0, 0, Width, target.DesiredSize.Height));
    }

    /// <summary>Renders the actual production visual.</summary>
    /// <param name="target">The block.</param>
    /// <returns>The bitmap.</returns>
    private static SKBitmap Render(Visual target)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Records expected glyph and child positions independently in a DrawingVisual.</summary>
    /// <param name="record">The manual expected commands.</param>
    /// <returns>The expected bitmap.</returns>
    private static SKBitmap RenderExpected(Action<DrawingContext> record)
    {
        DrawingVisual visual = new();
        using (var drawing = visual.RenderOpen())
        {
            record(drawing);
        }

        return Render(visual);
    }

    /// <summary>Compares every pixel and rejects a vacuous all-background match.</summary>
    /// <param name="actual">The actual bitmap.</param>
    /// <param name="expected">The expected bitmap.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertBitmapsEqual(SKBitmap actual, SKBitmap expected)
    {
        var different = 0;
        var painted = 0;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var actualPixel = actual.GetPixel(x, y);
                if (actualPixel != expected.GetPixel(x, y))
                {
                    different++;
                }

                if (actualPixel != SKColors.White)
                {
                    painted++;
                }
            }
        }

        await Assert.That(different).IsEqualTo(0);
        await Assert.That(painted).IsGreaterThan(0);
    }
}
