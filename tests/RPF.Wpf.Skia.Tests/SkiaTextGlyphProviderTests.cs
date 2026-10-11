// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Tests the shaped glyphs and outlines the Skia measurer supplies to the XPS serializer.</summary>
public sealed class SkiaTextGlyphProviderTests
{
    /// <summary>The font size of the tests.</summary>
    private const double TextFontSize = 20;

    /// <summary>The allowed difference between two measurements of the same text.</summary>
    private const double Tolerance = 0.5;

    /// <summary>The font family of the tests.</summary>
    private const string FontName = "Segoe UI";

    /// <summary>Text whose runs are forced right to left.</summary>
    private const string Reversed = "abc";

    /// <summary>The number of characters of the reversed text.</summary>
    private const int ReversedLength = 3;

    /// <summary>The text of the tests.</summary>
    private const string Word = "Hello";

    /// <summary>Verifies the shaped glyphs add up to the measured width and name the font file the renderer loaded, which opens as a font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShapedGlyphsFollowTheMeasuredTextAndNameTheFontFile()
    {
        var measurer = new SkiaTextMeasurer();
        var typeface = new Typeface(FontName);

        var shaped = measurer.ShapeGlyphs(Word, TextFontSize, typeface, default)!;
        var width = 0.0;
        var glyphs = 0;
        foreach (var run in shaped.Runs)
        {
            glyphs += run.GlyphIndices.Count;
            foreach (var advance in run.Advances)
            {
                width += advance;
            }
        }

        await Assert.That(glyphs).IsEqualTo(Word.Length);
        await Assert.That(Math.Abs(width - measurer.Measure(Word, TextFontSize, typeface).Width)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(shaped.Baseline).IsEqualTo(((ITextBaselineProvider)measurer).MeasureBaseline(Word, TextFontSize, typeface));
        await Assert.That(shaped.Runs[0].FontFile is not null || !OperatingSystem.IsLinux()).IsTrue();
        if (shaped.Runs[0].FontFile is not { } file)
        {
            return;
        }

        var face = new GlyphTypeface(new Uri(file));
        var highest = 0;
        foreach (var glyph in shaped.Runs[0].GlyphIndices)
        {
            highest = Math.Max(highest, glyph);
        }

        await Assert.That(highest).IsLessThan(face.GlyphCount);
        await Assert.That(face.CharacterToGlyphMap[Word[0]]).IsEqualTo(shaped.Runs[0].GlyphIndices[0]);
    }

    /// <summary>Verifies a forced right-to-left run is reported as right to left, and clusters point into the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightToLeftRunIsReported()
    {
        var measurer = new SkiaTextMeasurer();

        var shaped = measurer.ShapeGlyphs(Reversed, TextFontSize, new(FontName), new(true, null))!;

        await Assert.That(shaped.Runs[0].IsRightToLeft).IsTrue();
        var inside = true;
        foreach (var cluster in shaped.Runs[0].Clusters)
        {
            inside &= cluster is >= 0 and < ReversedLength;
        }

        await Assert.That(inside).IsTrue();
    }

    /// <summary>Verifies plain text drawn without a face puts its baseline where the renderer does, above the baseline of text with a face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainTextUsesTheCapHeightBaseline()
    {
        var measurer = new SkiaTextMeasurer();

        var plain = measurer.ShapeGlyphs(Word, TextFontSize, null, default)!;
        var faced = measurer.ShapeGlyphs(Word, TextFontSize, new(FontName), default)!;

        await Assert.That(plain.Baseline).IsGreaterThan(0);
        await Assert.That(plain.Baseline).IsLessThan(faced.Baseline);
    }

    /// <summary>Verifies the outline of a letter lies on the baseline of the shaped text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutlineSitsOnTheBaseline()
    {
        var measurer = new SkiaTextMeasurer();
        var typeface = new Typeface(FontName);

        var shaped = measurer.ShapeGlyphs("H", TextFontSize, typeface, default)!;
        var outline = measurer.BuildOutline("H", TextFontSize, typeface, default)!;

        await Assert.That(outline.Bounds.IsEmpty).IsFalse();
        await Assert.That(Math.Abs(outline.Bounds.Bottom - shaped.Baseline)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(outline.Bounds.Top).IsLessThan(shaped.Baseline);
    }
}
