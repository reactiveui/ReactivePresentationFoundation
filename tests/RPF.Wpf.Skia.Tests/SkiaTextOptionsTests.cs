// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using RPF.Media;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the language, the metrics mode and the number substitution of an element reach the shaped and drawn glyphs.</summary>
[NotInParallel]
public sealed class SkiaTextOptionsTests
{
    /// <summary>The em size of the shaping tests.</summary>
    private const double FontSize = 13;

    /// <summary>A font with localized forms for Romanian.</summary>
    private const string LocalizedFamily = "Inter";

    /// <summary>A font with Latin and Arabic-Indic digits.</summary>
    private const string DigitFamily = "DejaVu Sans";

    /// <summary>The Romanian language tag.</summary>
    private const string RomanianLanguage = "ro-RO";

    /// <summary>The Arabic language tag.</summary>
    private const string ArabicLanguage = "ar-SA";

    /// <summary>The letter s with a cedilla, whose Romanian form has a comma below.</summary>
    private const string CedillaText = "ş";

    /// <summary>The text of a sentence that has fractional advances.</summary>
    private const string Sentence = "Hello wonderful world";

    /// <summary>The bitmap size of the rendering tests.</summary>
    private const int BitmapSize = 120;

    /// <summary>The scale of a display with whole pixels per unit.</summary>
    private const double OnePixelPerUnit = 1;

    /// <summary>The tolerance of the width comparisons.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The language selects the localized glyph forms of a font that has them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageSelectsLocalizedGlyphForms()
    {
        RequireFamily(LocalizedFamily);
        var plain = Glyphs(LocalizedFamily, CedillaText, default);
        var romanian = Glyphs(LocalizedFamily, CedillaText, new() { Language = RomanianLanguage });
        var again = Glyphs(LocalizedFamily, CedillaText, default);
        await Assert.That(string.Join(',', romanian)).IsNotEqualTo(string.Join(',', plain));
        await Assert.That(string.Join(',', again)).IsEqualTo(string.Join(',', plain));
    }

    /// <summary>The language of a text block reaches the pixels the renderer draws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBlockLanguageChangesTheDrawnGlyphs()
    {
        RequireFamily(LocalizedFamily);
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var plain = Render(CedillaText, LocalizedFamily, null, NumberSubstitutionMethod.AsCulture, TextFormattingMode.Ideal);
            var romanian = Render(CedillaText, LocalizedFamily, RomanianLanguage, NumberSubstitutionMethod.AsCulture, TextFormattingMode.Ideal);
            await Assert.That(plain.AsSpan().SequenceEqual(romanian)).IsFalse();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>In display mode the run advances are whole device pixels, and in ideal mode they are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeRoundsTheShapedAdvancesToWholePixels()
    {
        RequireFamily(DigitFamily);
        var measurer = new SkiaTextMeasurer();
        var ideal = measurer.Measure(Sentence, FontSize, new(DigitFamily), default).Width;
        var display = measurer.Measure(Sentence, FontSize, new(DigitFamily), new() { DisplayPixelsPerDip = OnePixelPerUnit }).Width;
        await Assert.That(Math.Abs(ideal - Math.Round(ideal))).IsGreaterThan(Tolerance);
        await Assert.That(Math.Abs(display - Math.Round(display))).IsLessThan(Tolerance);
        var clusters = measurer.Shape(Sentence, FontSize, new(DigitFamily), new() { DisplayPixelsPerDip = OnePixelPerUnit });
        var sum = 0.0;
        foreach (var cluster in clusters)
        {
            await Assert.That(Math.Abs(cluster.Width - Math.Round(cluster.Width))).IsLessThan(Tolerance);
            sum += cluster.Width;
        }

        await Assert.That(Math.Abs(sum - display)).IsLessThan(Tolerance);
    }

    /// <summary>The traditional number substitution of the Arabic language draws other glyphs than the European digits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TraditionalNumberSubstitutionDrawsArabicIndicDigits()
    {
        RequireFamily(DigitFamily);
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var european = Render("123", DigitFamily, ArabicLanguage, NumberSubstitutionMethod.AsCulture, TextFormattingMode.Ideal);
            var traditional = Render("123", DigitFamily, ArabicLanguage, NumberSubstitutionMethod.Traditional, TextFormattingMode.Ideal);
            await Assert.That(european.AsSpan().SequenceEqual(traditional)).IsFalse();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>The metrics mode of a text block changes the pixels, because the glyphs are placed at whole pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeChangesTheDrawnPositions()
    {
        RequireFamily(DigitFamily);
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var ideal = Render(Sentence, DigitFamily, null, NumberSubstitutionMethod.AsCulture, TextFormattingMode.Ideal);
            var display = Render(Sentence, DigitFamily, null, NumberSubstitutionMethod.AsCulture, TextFormattingMode.Display);
            await Assert.That(ideal.AsSpan().SequenceEqual(display)).IsFalse();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Skips the test when a font family is not installed.</summary>
    /// <param name="family">The family.</param>
    private static void RequireFamily(string family)
    {
        using var face = SKTypeface.FromFamilyName(family);
        if (face is not null && string.Equals(face.FamilyName, family, StringComparison.Ordinal))
        {
            return;
        }

        Skip.Test($"The font family '{family}' is not installed.");
    }

    /// <summary>Shapes text and returns its glyphs.</summary>
    /// <param name="family">The family.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">The shaping options.</param>
    /// <returns>The glyph identifiers.</returns>
    private static List<uint> Glyphs(string family, string text, in TextShapingOptions options)
    {
        using var layout = SkiaTextLayout.Create(text, FontSize, new(family), options);
        return layout.GetGlyphs();
    }

    /// <summary>Renders text in a text block with the given text options.</summary>
    /// <param name="text">The text.</param>
    /// <param name="family">The font family.</param>
    /// <param name="language">The language tag, or null for the default.</param>
    /// <param name="method">The number substitution method.</param>
    /// <param name="mode">The metrics mode.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Render(string text, string family, string? language, NumberSubstitutionMethod method, TextFormattingMode mode)
    {
        var target = new Controls.TextBlock { Text = text, FontSize = FontSize, FontFamily = new(family), Foreground = Brushes.Black };
        if (language is not null)
        {
            target.Language = XmlLanguage.GetLanguage(language);
        }

        NumberSubstitution.SetCultureSource(target, NumberCultureSource.Text);
        NumberSubstitution.SetSubstitution(target, method);
        TextOptions.SetTextFormattingMode(target, mode);
        target.Measure(new(BitmapSize, BitmapSize));
        target.Arrange(new(0, 0, BitmapSize, BitmapSize));
        using var bitmap = new SKBitmap(BitmapSize, BitmapSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap.Bytes;
    }
}
