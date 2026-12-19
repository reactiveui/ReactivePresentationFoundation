// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks decorated TextBlock pixels through production font metrics and retained rendering.</summary>
[NotInParallel]
public sealed class TextBlockDecorationRenderingTests
{
    /// <summary>The bitmap viewport width.</summary>
    private const int Width = 240;

    /// <summary>The bitmap viewport height.</summary>
    private const int Height = 120;

    /// <summary>The rendering em size.</summary>
    private const double FontSize = 40;

    /// <summary>Divides stroke thickness evenly around its centerline.</summary>
    private const double CenterDivisor = 2;

    /// <summary>The face shared by independent metric expectations and rendering.</summary>
    private const string FontName = "Arial";

    /// <summary>Spaces isolate decoration pixels from glyph ink; the decorations span them although FormattedText.Width leaves trailing white space out.</summary>
    private const string Source = "    ";

    /// <summary>The previous process-wide measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the production measurement and font metric backend.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the previous backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Paints all four canonical line positions using actual backend font metrics.</summary>
    /// <param name="location">The requested decoration location.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextDecorationLocation.Underline)]
    [Arguments(TextDecorationLocation.OverLine)]
    [Arguments(TextDecorationLocation.Strikethrough)]
    [Arguments(TextDecorationLocation.Baseline)]
    public async Task DefaultDecorationPixelsUseRealFontMetrics(TextDecorationLocation location)
    {
        var target = new Controls.TextBlock
        {
            Text = Source,
            FontFamily = new(FontName),
            FontSize = FontSize,
            Foreground = Brushes.Red,
            TextDecorations = [new TextDecoration { Location = location }],
        };
        Layout(target);
        using var bitmap = Render(target);
        var text = Format(Source);
        var metrics = ReadMetrics();
        var center = location switch
        {
            TextDecorationLocation.Underline => text.Baseline + metrics.UnderlinePosition,
            TextDecorationLocation.Strikethrough => text.Baseline + metrics.StrikethroughPosition,
            TextDecorationLocation.OverLine => metrics.StrikethroughThickness,
            _ => text.Baseline,
        };
        var thickness = location == TextDecorationLocation.Underline ? metrics.UnderlineThickness : metrics.StrikethroughThickness;
        await AssertPixelBox(bitmap, SKColors.Red, new(0, center - (thickness / CenterDivisor), text.WidthIncludingTrailingWhitespace, thickness));
    }

    /// <summary>Preserves distinct same-location decorations and each defining scope's foreground.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedSameLocationScopesPaintAllForegroundBands()
    {
        const double BandSpacing = 8;
        const double ThirdBandOffsetMultiplier = 2;
        var run = new Documents.Run(Source)
        {
            Foreground = Brushes.Green,
            TextDecorations =
            [
                new TextDecoration
                {
                    PenOffset = BandSpacing * ThirdBandOffsetMultiplier,
                    PenOffsetUnit = TextDecorationUnit.Pixel,
                },
            ],
        };
        var span = new Documents.Span(run) { Foreground = Brushes.Blue, TextDecorations = [new TextDecoration { PenOffset = BandSpacing, PenOffsetUnit = TextDecorationUnit.Pixel }] };
        var target = new Controls.TextBlock(span) { FontFamily = new(FontName), FontSize = FontSize, Foreground = Brushes.Red, TextDecorations = [new TextDecoration()] };
        Layout(target);
        using var bitmap = Render(target);
        var text = Format(Source);
        var metrics = ReadMetrics();
        await Assert.That(run.FontFamily.Source).IsEqualTo(FontName);
        await Assert.That(run.FontSize).IsEqualTo(FontSize);
        var top = text.Baseline + metrics.UnderlinePosition - (metrics.UnderlineThickness / CenterDivisor);
        await AssertPixelBox(bitmap, SKColors.Red, new(0, top, text.WidthIncludingTrailingWhitespace, metrics.UnderlineThickness));
        await AssertPixelBox(bitmap, SKColors.Blue, new(0, top + BandSpacing, text.WidthIncludingTrailingWhitespace, metrics.UnderlineThickness));
        await AssertPixelBox(bitmap, SKColors.Green, new(0, top + (BandSpacing * ThirdBandOffsetMultiplier), text.WidthIncludingTrailingWhitespace, metrics.UnderlineThickness));
    }

    /// <summary>Applies an explicit pen's pixel dimensions and responds to live nested pen changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitPenPixelThicknessAndLiveOffsetChangesReplacePixels()
    {
        const double Thickness = 4;
        const double InitialOffset = 4;
        const double ChangedOffset = 16;
        var pen = new Pen(Brushes.Blue, Thickness);
        var decoration = new TextDecoration(TextDecorationLocation.Underline, pen, InitialOffset, TextDecorationUnit.Pixel, TextDecorationUnit.Pixel);
        var target = new Controls.TextBlock { Text = Source, FontFamily = new(FontName), FontSize = FontSize, TextDecorations = [decoration] };
        Layout(target);
        var text = Format(Source);
        var center = text.Baseline + ReadMetrics().UnderlinePosition;
        using var before = Render(target);
        await AssertPixelBox(before, SKColors.Blue, new(0, center + InitialOffset - (Thickness / CenterDivisor), text.WidthIncludingTrailingWhitespace, Thickness));
        decoration.PenOffset = ChangedOffset;
        pen.Brush = Brushes.Red;
        Layout(target);
        using var after = Render(target);
        await Assert.That(FindPixels(after, SKColors.Blue).Count).IsEqualTo(0);
        await AssertPixelBox(after, SKColors.Red, new(0, center + ChangedOffset - (Thickness / CenterDivisor), text.WidthIncludingTrailingWhitespace, Thickness));
        await Assert.That(pen.Thickness).IsEqualTo(Thickness);
    }

    /// <summary>Rejects neighboring strokes whose antialiased fringes differ by only one channel byte.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearWhiteFringesRetainTheirForegroundIdentity()
    {
        const byte FringeChannel = byte.MaxValue - 1;
        SKColor redFringe = new(byte.MaxValue, FringeChannel, FringeChannel);
        SKColor blueFringe = new(FringeChannel, FringeChannel, byte.MaxValue);
        SKColor greenFringe = new(FringeChannel, byte.MaxValue, FringeChannel);
        await Assert.That(GetColorCoverage(redFringe, SKColors.Red)).IsGreaterThan(0);
        await Assert.That(GetColorCoverage(blueFringe, SKColors.Blue)).IsGreaterThan(0);
        await Assert.That(GetColorCoverage(greenFringe, SKColors.Green)).IsGreaterThan(0);
        await Assert.That(GetColorCoverage(blueFringe, SKColors.Red)).IsEqualTo(0);
        await Assert.That(GetColorCoverage(greenFringe, SKColors.Red)).IsEqualTo(0);
        await Assert.That(GetColorCoverage(redFringe, SKColors.Blue)).IsEqualTo(0);
        await Assert.That(GetColorCoverage(greenFringe, SKColors.Blue)).IsEqualTo(0);
        await Assert.That(GetColorCoverage(redFringe, SKColors.Green)).IsEqualTo(0);
        await Assert.That(GetColorCoverage(blueFringe, SKColors.Green)).IsEqualTo(0);
    }

    /// <summary>Creates an independent formatted descriptor for expected advances and baseline.</summary>
    /// <param name="text">The source text.</param>
    /// <returns>The descriptor.</returns>
    private static FormattedText Format(string text) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new(FontName), FontSize, Brushes.Black);

    /// <summary>Reads actual requested-face metrics from the registered provider.</summary>
    /// <returns>The current metrics.</returns>
    private static RPF.Media.TextDecorationMetrics ReadMetrics() => ((RPF.Media.ITextDecorationMetricsProvider)TextServices.Measurer!).MeasureDecorationMetrics(FontSize, new(FontName));

    /// <summary>Measures and arranges with the output viewport.</summary>
    /// <param name="target">The text block.</param>
    private static void Layout(Controls.TextBlock target)
    {
        target.Measure(new(Width, Height));
        target.Arrange(new(0, 0, Width, Height));
    }

    /// <summary>Renders the production visual tree onto white.</summary>
    /// <param name="target">The arranged text block.</param>
    /// <returns>The output bitmap.</returns>
    private static SKBitmap Render(Controls.TextBlock target)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Checks antialiased color coverage, area and the single-pixel raster boundary.</summary>
    /// <param name="bitmap">The rendered pixels.</param>
    /// <param name="color">The decoration color.</param>
    /// <param name="expected">The expected floating-point stroke box.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPixelBox(SKBitmap bitmap, SKColor color, Rect expected)
    {
        const double Tolerance = 1;
        var actual = FindPixels(bitmap, color);
        await Assert.That(actual.Count).IsGreaterThan(0);
        await Assert.That(Math.Abs(actual.Bounds.Left - expected.Left))
            .IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(actual.Bounds.Top - expected.Top)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(actual.Bounds.Right - expected.Right))
            .IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(actual.Bounds.Bottom - expected.Bottom)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(actual.Coverage - (expected.Width * expected.Height))).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>Finds decoration coverage composited over the known white background.</summary>
    /// <param name="bitmap">The rendered pixels.</param>
    /// <param name="color">The opaque foreground color.</param>
    /// <returns>The matching count, bounds and accumulated fractional coverage.</returns>
    private static (int Count, Rect Bounds, double Coverage) FindPixels(SKBitmap bitmap, SKColor color)
    {
        var count = 0;
        var coverage = 0.0;
        var left = bitmap.Width;
        var top = bitmap.Height;
        var right = 0;
        var bottom = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var pixelCoverage = GetColorCoverage(bitmap.GetPixel(x, y), color);
                if (pixelCoverage <= 0)
                {
                    continue;
                }

                count++;
                coverage += pixelCoverage;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x + 1);
                bottom = Math.Max(bottom, y + 1);
            }
        }

        return (count, count == 0 ? Rect.Empty : new(left, top, right - left, bottom - top), coverage);
    }

    /// <summary>Solves white-to-foreground blending and rejects colors from a different stroke.</summary>
    /// <param name="pixel">The composited output pixel.</param>
    /// <param name="color">The expected opaque foreground.</param>
    /// <returns>The fractional coverage, or zero for unrelated/background pixels.</returns>
    private static double GetColorCoverage(SKColor pixel, SKColor color)
    {
        var darkest = Math.Min(color.Red, Math.Min(color.Green, color.Blue));
        if (darkest == byte.MaxValue || pixel.Alpha != byte.MaxValue || !MatchesInvariantChannels(pixel, color))
        {
            return 0;
        }

        var observed = pixel.Blue;
        if (color.Red == darkest)
        {
            observed = pixel.Red;
        }
        else if (color.Green == darkest)
        {
            observed = pixel.Green;
        }

        var coverage = (byte.MaxValue - observed) / (double)(byte.MaxValue - darkest);
        return coverage > 0 && MatchesColorChannel(pixel.Red, color.Red, coverage)
            && MatchesColorChannel(pixel.Green, color.Green, coverage) && MatchesColorChannel(pixel.Blue, color.Blue, coverage)
            ? coverage
            : 0;
    }

    /// <summary>Requires equal foreground channels to remain equal after white compositing.</summary>
    /// <param name="pixel">The composited pixel.</param>
    /// <param name="color">The expected foreground.</param>
    /// <returns>Whether all equal-channel invariants hold.</returns>
    private static bool MatchesInvariantChannels(SKColor pixel, SKColor color) =>
        (color.Red != color.Green || pixel.Red == pixel.Green)
        && (color.Red != color.Blue || pixel.Red == pixel.Blue)
        && (color.Green != color.Blue || pixel.Green == pixel.Blue);

    /// <summary>Preserves invariant white channels and allows byte rounding only in varying channels.</summary>
    /// <param name="actual">The measured channel.</param>
    /// <param name="foreground">The stroke's channel.</param>
    /// <param name="coverage">The recovered coverage.</param>
    /// <returns>Whether the channel matches the same foreground blend.</returns>
    private static bool MatchesColorChannel(byte actual, byte foreground, double coverage) =>
        foreground == byte.MaxValue
            ? actual == byte.MaxValue
            : Math.Abs(actual - (byte.MaxValue - ((byte.MaxValue - foreground) * coverage))) <= 1;
}
