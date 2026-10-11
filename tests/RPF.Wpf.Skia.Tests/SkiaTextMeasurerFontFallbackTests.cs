// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies installed fallback fonts agree across shaping and drawing.</summary>
public sealed class SkiaTextMeasurerFontFallbackTests
{
    /// <summary>The primary family without CJK coverage.</summary>
    private const string PrimaryFamily = "Arial";

    /// <summary>The Japanese sample requiring a fallback font.</summary>
    private const string CjkText = "日本語";

    /// <summary>The size used for native reference glyphs.</summary>
    private const int FontSize = 24;

    /// <summary>The tolerance for native floating point advances.</summary>
    private const double AdvanceTolerance = 0.001;

    /// <summary>Retains the emoji modifier and joiner within one fallback grapheme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmojiJoinerAndModifierUseOneCompleteFallbackCluster()
    {
        const string Emoji = "👩🏽‍🚀";
        using var fallback = LoadEmojiFace();
        using var font = new SKFont(fallback, FontSize);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(fallback);
        var expectedWidth = shaper.Shape(Emoji, font).Width;
        var measurer = new SkiaTextMeasurer();
        var request = new Typeface(PrimaryFamily);
        var clusters = measurer.Shape(Emoji, FontSize, request);
        await Assert.That(Math.Abs(measurer.Measure(Emoji, FontSize, request).Width - expectedWidth)).IsLessThan(AdvanceTolerance);
        await Assert.That(clusters.Count).IsEqualTo(1);
        await Assert.That(clusters[0].Start).IsEqualTo(0);
        await Assert.That(clusters[0].Length).IsEqualTo(Emoji.Length);
    }

    /// <summary>Keeps Arabic joining and logical offsets when the run also needs CJK fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ArabicJoiningSurvivesAdjacentCjkFallback()
    {
        const string Arabic = "سلام";
        const string Text = Arabic + CjkText;
        using var primary = LoadPrimaryFace();
        using var fallback = LoadCjkFace(primary);
        using var primaryFont = new SKFont(primary, FontSize);
        using var fallbackFont = new SKFont(fallback, FontSize);
        using var primaryShaper = new SkiaSharp.HarfBuzz.SKShaper(primary);
        using var fallbackShaper = new SkiaSharp.HarfBuzz.SKShaper(fallback);
        var expectedWidth = primaryShaper.Shape(Arabic, primaryFont).Width + fallbackShaper.Shape(CjkText, fallbackFont).Width;
        var measurer = new SkiaTextMeasurer();
        var request = new Typeface(PrimaryFamily);
        var arabic = measurer.Shape(Arabic, FontSize, request);
        var mixed = measurer.Shape(Text, FontSize, request);
        await Assert.That(Math.Abs(measurer.Measure(Text, FontSize, request).Width - expectedWidth)).IsLessThan(AdvanceTolerance);
        await Assert.That(arabic.Count).IsLessThan(Arabic.Length);
        await Assert.That(mixed.Count).IsEqualTo(arabic.Count + CjkText.Length);
        await Assert.That(mixed[0].IsRightToLeft).IsTrue();
        await Assert.That(mixed[0].X).IsGreaterThan(mixed[^1].X);
        for (var index = 0; index < arabic.Count; index++)
        {
            await Assert.That(mixed[index].Start).IsEqualTo(arabic[index].Start);
            await Assert.That(mixed[index].Length).IsEqualTo(arabic[index].Length);
        }

        await Assert.That(mixed[^1].Start + mixed[^1].Length).IsEqualTo(Text.Length);
    }

    /// <summary>Measures and positions mixed Latin/CJK text with the installed fallback advances.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MixedLatinCjkUsesFallbackGlyphAdvances()
    {
        const string Prefix = "A";
        const string Suffix = "Z";
        const string Text = Prefix + CjkText + Suffix;
        using var primary = LoadPrimaryFace();
        using var fallback = LoadCjkFace(primary);
        using var primaryFont = new SKFont(primary, FontSize);
        using var fallbackFont = new SKFont(fallback, FontSize);
        using var primaryShaper = new SkiaSharp.HarfBuzz.SKShaper(primary);
        using var fallbackShaper = new SkiaSharp.HarfBuzz.SKShaper(fallback);
        var prefixWidth = primaryShaper.Shape(Prefix, primaryFont).Width;
        var cjkWidth = fallbackShaper.Shape(CjkText, fallbackFont).Width;
        var suffixWidth = primaryShaper.Shape(Suffix, primaryFont).Width;
        var expectedWidth = prefixWidth + cjkWidth + suffixWidth;
        var measurer = new SkiaTextMeasurer();
        var face = new Typeface(PrimaryFamily);
        var measured = measurer.Measure(Text, FontSize, face);
        var clusters = measurer.Shape(Text, FontSize, face);
        await Assert.That(Math.Abs(measured.Width - expectedWidth)).IsLessThan(AdvanceTolerance);
        await Assert.That(clusters.Count).IsEqualTo(Text.Length);
        await Assert.That(Math.Abs(clusters[Prefix.Length].X - prefixWidth)).IsLessThan(AdvanceTolerance);
        await Assert.That(Math.Abs(clusters[^1].X - prefixWidth - cjkWidth)).IsLessThan(AdvanceTolerance);
        await Assert.That(Math.Abs(clusters[^1].X + clusters[^1].Width - measured.Width)).IsLessThan(AdvanceTolerance);
        for (var index = 0; index < clusters.Count; index++)
        {
            await Assert.That(clusters[index].Start).IsEqualTo(index);
            await Assert.That(clusters[index].Length).IsEqualTo(1);
        }
    }

    /// <summary>Draws CJK characters with the matched font rather than missing-glyph boxes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormattedCjkMatchesNativeFallbackRaster()
    {
        const int SurfaceWidth = 160;
        const int SurfaceHeight = 80;
        const int Inset = 8;
        using var primary = LoadPrimaryFace();
        using var fallback = LoadCjkFace(primary);
        using var primaryFont = new SKFont(primary, FontSize);
        using var fallbackFont = new SKFont(fallback, FontSize);
        using var expected = new SKBitmap(SurfaceWidth, SurfaceHeight);
        using var expectedCanvas = new SKCanvas(expected);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        expectedCanvas.Clear(SKColors.White);
        var baseline = Inset + Math.Max(-primaryFont.Metrics.Ascent, -fallbackFont.Metrics.Ascent);
        SkiaSharp.HarfBuzz.CanvasExtensions.DrawShapedText(expectedCanvas, CjkText, Inset, baseline, SKTextAlign.Left, fallbackFont, paint);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            var formatted = new FormattedText(CjkText, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new(PrimaryFamily), FontSize, Brushes.Black);
            drawing.DrawText(formatted, new(Inset, Inset));
        }

        using var actual = new SKBitmap(SurfaceWidth, SurfaceHeight);
        using var actualCanvas = new SKCanvas(actual);
        actualCanvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, actualCanvas);
        var pixelsMatch = true;
        var inkPixels = 0;
        for (var y = 0; y < SurfaceHeight; y++)
        {
            for (var x = 0; x < SurfaceWidth; x++)
            {
                var expectedPixel = expected.GetPixel(x, y);
                pixelsMatch &= expectedPixel == actual.GetPixel(x, y);
                if (expectedPixel != SKColors.White)
                {
                    inkPixels++;
                }
            }
        }

        await Assert.That(inkPixels).IsGreaterThan(0);
        await Assert.That(pixelsMatch).IsTrue();
    }

    /// <summary>Loads the reference primary face using the configured portable font policy.</summary>
    /// <returns>An owned native font face.</returns>
    private static SKTypeface LoadPrimaryFace()
    {
        var configured = Environment.GetEnvironmentVariable("RPF_FONT_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return SKTypeface.FromFile(configured) ?? throw new InvalidOperationException("The configured primary test font is unreadable.");
        }

        return OperatingSystem.IsLinux()
            ? (SKTypeface.FromFile("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf")
                ?? SKTypeface.FromFile("/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf")) ?? throw new InvalidOperationException("Install DejaVu Sans for the native reference.")
            : SKTypeface.FromFamilyName(PrimaryFamily) ?? throw new InvalidOperationException("The primary native reference font is unavailable.");
    }

    /// <summary>Independently matches an installed font covering the complete CJK sample.</summary>
    /// <param name="primary">The requested primary face.</param>
    /// <returns>An owned CJK font face.</returns>
    private static SKTypeface LoadCjkFace(SKTypeface primary)
    {
        using var primaryFont = new SKFont(primary, FontSize);
        if (primaryFont.ContainsGlyphs(CjkText))
        {
            throw new InvalidOperationException("The configured primary font already covers CJK; this fixture requires a primary font without CJK coverage.");
        }

        using var style = new SKFontStyle();
        var fallback = OperatingSystem.IsLinux()
            ? SKTypeface.FromFile("/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc")
                ?? SKTypeface.FromFile("/usr/share/fonts/google-noto-sans-cjk-fonts/NotoSansCJK-Regular.ttc")
            : SKFontManager.Default.MatchCharacter(PrimaryFamily, style, null, CjkText[0]);
        if (fallback is { } candidate)
        {
            using var candidateFont = new SKFont(candidate, FontSize);
            if (candidateFont.ContainsGlyphs(CjkText))
            {
                return candidate;
            }
        }

        fallback?.Dispose();
        if (string.Equals(Environment.GetEnvironmentVariable("RPF_REQUIRE_FALLBACK_FONTS"), "1", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Required CJK test fonts are unavailable. Install fonts-noto-cjk on Linux.");
        }

        Skip.Test("No installed CJK font covers the reference sample. Install fonts-noto-cjk on Linux.");
        throw new InvalidOperationException("The native CJK reference is unavailable.");
    }

    /// <summary>Matches an installed emoji face covering the astronaut's visible scalars.</summary>
    /// <returns>An owned emoji face.</returns>
    private static SKTypeface LoadEmojiFace()
    {
        const int Woman = 0x1F469;
        const int SkinTone = 0x1F3FD;
        const int Rocket = 0x1F680;
        using var style = new SKFontStyle();
        var fallback = OperatingSystem.IsLinux()
            ? SKTypeface.FromFile("/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf")
                ?? SKTypeface.FromFile("/usr/share/fonts/google-noto-color-emoji-fonts/NotoColorEmoji.ttf")
                ?? SKTypeface.FromFile("/usr/share/fonts/google-noto-color-emoji-fonts/Noto-COLRv1.ttf")
            : SKFontManager.Default.MatchCharacter(PrimaryFamily, style, null, Woman);
        if (fallback is { } candidate)
        {
            using var font = new SKFont(candidate, FontSize);
            if (font.ContainsGlyph(Woman) && font.ContainsGlyph(SkinTone) && font.ContainsGlyph(Rocket))
            {
                return candidate;
            }
        }

        fallback?.Dispose();
        if (string.Equals(Environment.GetEnvironmentVariable("RPF_REQUIRE_FALLBACK_FONTS"), "1", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Required emoji test fonts are unavailable. Install fonts-noto-color-emoji on Linux.");
        }

        Skip.Test("No installed emoji font covers the astronaut sample. Install fonts-noto-color-emoji on Linux.");
        throw new InvalidOperationException("The native emoji reference is unavailable.");
    }
}
