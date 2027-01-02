// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks lines the portable text formatter builds on the shaped glyphs of the Skia renderer, and on a host that offers only a text measurer.</summary>
[NotInParallel]
public sealed class SkiaTextFormatterLineTests
{
    /// <summary>The em size of the lines.</summary>
    private const double FontSize = 20;

    /// <summary>A family with Latin, Hebrew and Arabic glyphs.</summary>
    private const string Family = "DejaVu Sans";

    /// <summary>A family with Latin glyphs only, so that Hebrew text needs another font.</summary>
    private const string LatinOnlyFamily = "Inter";

    /// <summary>The ideal units per device-independent unit of the formatter.</summary>
    private const double IdealPerDip = 300;

    /// <summary>The paragraph width of lines that do not wrap.</summary>
    private const double WideParagraph = 10_000;

    /// <summary>Latin text that is long enough to wrap.</summary>
    private const string Sentence = "The quick brown fox jumps over the lazy dog and runs away";

    /// <summary>A short Latin text.</summary>
    private const string Greeting = "Hello world";

    /// <summary>The paragraph width the wrapping test uses.</summary>
    private const double NarrowParagraph = 150;

    /// <summary>Lam followed by alef, which a right-to-left run joins into one glyph and one cluster.</summary>
    private const string LamAlef = "\x0644\x0627";

    /// <summary>A letter with a combining acute accent, which is one caret stop.</summary>
    private const string Accented = "e\x0301x";

    /// <summary>The number of characters of the letter with its accent.</summary>
    private const int AccentedCluster = 2;

    /// <summary>The number of items of a pair.</summary>
    private const int PairCount = 2;

    /// <summary>The baseline of the family that is not installed, in em.</summary>
    private const double FamilyBaseline = 0.9;

    /// <summary>The line spacing of the family that is not installed, in em.</summary>
    private const double FamilyLineSpacing = 1.2;

    /// <summary>The width of one character of the fixed measurer in em.</summary>
    private const double FixedAdvanceInEm = 0.5;

    /// <summary>The previous text measurer.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Registers the Skia text measurer.</summary>
    [Before(Test)]
    public void RegisterMeasurer()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the previous text measurer.</summary>
    [After(Test)]
    public void RestoreMeasurer() => TextServices.Measurer = _previous;

    /// <summary>The width of a line of Latin text is the sum of the shaped advances, and its glyph run carries the glyphs and the face the shaper chose.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatinLineMeasuresTheShapedAdvancesAndUsesTheShapedFace()
    {
        RequireFamily(Family);
        var typeface = new Typeface(Family);
        var shaped = new SkiaTextMeasurer().ShapeGlyphs(Greeting, FontSize, typeface, new(false, null))!;
        var expected = SumAdvances(shaped);
        using var line = Format(Greeting, Family, WideParagraph);
        await Assert.That(Math.Abs(line.Width - expected)).IsLessThanOrEqualTo(shaped.Runs[0].Advances.Count / IdealPerDip);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(shaped.Runs.Count);
        await Assert.That(new List<ushort>(runs[0].GlyphRun.GlyphIndices)).IsEquivalentTo(new List<ushort>(shaped.Runs[0].GlyphIndices));
        await Assert.That(shaped.Runs[0].FontFile is null || runs[0].GlyphRun.GlyphTypeface.FontUri.LocalPath == new Uri(shaped.Runs[0].FontFile!).LocalPath).IsTrue();
    }

    /// <summary>Text that needs another font is shaped into runs with the faces the shaper chose, and the width is the sum of the advances of all runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackTextCarriesTheFacesTheShaperChose()
    {
        RequireFamily(LatinOnlyFamily);
        const string Text = "Hello \x05D0\x05D1";
        var shaped = new SkiaTextMeasurer().ShapeGlyphs(Text, FontSize, new(LatinOnlyFamily), new(false, null))!;
        if (shaped.Runs.Count < PairCount || HasUnopenableFace(shaped))
        {
            Skip.Test("The installed fallback font for Hebrew is missing or is a font collection, which a glyph typeface cannot open.");
        }

        using var line = Format(Text, LatinOnlyFamily, WideParagraph);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(shaped.Runs.Count);
        await Assert.That(Math.Abs(line.Width - SumAdvances(shaped))).IsLessThanOrEqualTo(Text.Length / IdealPerDip);
        for (var index = 0; index < runs.Count; index++)
        {
            await Assert.That(runs[index].TextSourceCharacterIndex).IsEqualTo(shaped.Runs[index].Start);
            await Assert.That(runs[index].TextSourceLength).IsEqualTo(shaped.Runs[index].Length);
            if (shaped.Runs[index].FontFile is { } file)
            {
                await Assert.That(runs[index].GlyphRun.GlyphTypeface.FontUri.LocalPath).IsEqualTo(new Uri(file).LocalPath);
            }
        }

        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri).IsNotEqualTo(runs[^1].GlyphRun.GlyphTypeface.FontUri);
    }

    /// <summary>A ligature is one caret stop: distances inside it equal the distance of its start, and navigation and hit testing move over it whole.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LigatureIsOneCaretStop()
    {
        RequireFamily(Family);
        using var line = Format(LamAlef, Family, WideParagraph);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(runs[0].GlyphRun.BidiLevel % PairCount).IsEqualTo(1);
        await Assert.That(runs[0].GlyphRun.GlyphIndices.Count).IsLessThan(LamAlef.Length);
        var start = line.GetDistanceFromCharacterHit(new(0, 0));
        var end = line.GetDistanceFromCharacterHit(new(0, LamAlef.Length));
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(start).Within(1 / IdealPerDip);
        await Assert.That(end).IsNotEqualTo(start);
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, LamAlef.Length));
        var inside = line.GetCharacterHitFromDistance((start + end) / PairCount);
        await Assert.That(inside.FirstCharacterIndex).IsEqualTo(0);
    }

    /// <summary>A base letter with a combining mark is one caret stop, and the position of the mark has the trailing edge of the letter, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CombiningMarkStaysWithItsBase()
    {
        RequireFamily(Family);
        using var line = Format(Accented, Family, WideParagraph);
        var first = line.GetNextCaretCharacterHit(new(0, 0));
        await Assert.That(first).IsEqualTo(new(0, AccentedCluster));
        await Assert.That(line.GetNextCaretCharacterHit(first)).IsEqualTo(new(AccentedCluster, 1));
        var trailing = line.GetDistanceFromCharacterHit(new(AccentedCluster, 0));
        await Assert.That(trailing).IsGreaterThan(line.GetDistanceFromCharacterHit(new(0, 0)));
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(trailing).Within(1 / IdealPerDip);
        await Assert.That(line.GetPreviousCaretCharacterHit(new(AccentedCluster, 0))).IsEqualTo(new(0, 0));
    }

    /// <summary>Formatting the same text twice wraps at the same positions, and the lines together hold all the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappingIsRepeatable()
    {
        RequireFamily(Family);
        var first = WrapLengths();
        var second = WrapLengths();
        await Assert.That(first.Count).IsGreaterThan(1);
        await Assert.That(second).IsEquivalentTo(first);
        var total = 0;
        foreach (var length in first)
        {
            total += length;
        }

        await Assert.That(total).IsEqualTo(Sentence.Length + 1);
    }

    /// <summary>Drawing a line produces one glyph drawing for each glyph run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingProducesGlyphRunDrawings()
    {
        RequireFamily(Family);
        using var line = Format("Hello \x05D0\x05D1", Family, WideParagraph);
        DrawingGroup drawing = new();
        using (var context = drawing.Open())
        {
            line.Draw(context, new(0, 0), InvertAxes.None);
        }

        List<GlyphRunDrawing> glyphs = [];
        Collect(drawing, glyphs);
        await Assert.That(glyphs.Count).IsEqualTo(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count);
        await Assert.That(glyphs.Count).IsGreaterThan(1);
        foreach (var glyph in glyphs)
        {
            await Assert.That(glyph.Bounds.IsEmpty).IsFalse();
        }
    }

    /// <summary>A host that offers only a text measurer still gets widths and hit testing from the measured clusters, and no glyph runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasurerOnlyHostMeasuresThroughTheMeasurer()
    {
        TextServices.Measurer = new FixedMeasurer();
        const string Text = "Measured";
        var missing = new Typeface(new FontFamily { Baseline = FamilyBaseline, LineSpacing = FamilyLineSpacing }, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        using var line = Format(Text, missing, WideParagraph);
        const double advance = FontSize * FixedAdvanceInEm;
        await Assert.That(line.Width).IsEqualTo(advance * Text.Length).Within(1 / IdealPerDip);
        await Assert.That(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count).IsEqualTo(0);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairCount, 0))).IsEqualTo(advance * PairCount).Within(1 / IdealPerDip);
        await Assert.That(line.GetCharacterHitFromDistance((advance * PairCount) + (advance / PairCount) + 1)).IsEqualTo(new(PairCount, 1));
    }

    /// <summary>Formats the first line of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="family">The font family.</param>
    /// <param name="width">The paragraph width.</param>
    /// <returns>The line.</returns>
    private static TextLine Format(string text, string family, double width) => Format(text, new Typeface(family), width);

    /// <summary>Formats the first line of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="typeface">The typeface.</param>
    /// <param name="width">The paragraph width.</param>
    /// <returns>The line.</returns>
    private static TextLine Format(string text, Typeface typeface, double width)
    {
        using var formatter = TextFormatter.Create();
        return formatter.FormatLine(new LineSource(text, new LineRun(typeface)), 0, width, new LineParagraph(new LineRun(typeface)), null);
    }

    /// <summary>Formats the sentence in a narrow paragraph and lists the lengths of the lines.</summary>
    /// <returns>The lengths of the lines in order.</returns>
    private static List<int> WrapLengths()
    {
        using var formatter = TextFormatter.Create();
        var source = new LineSource(Sentence, new LineRun(new Typeface(Family)));
        var paragraph = new LineParagraph(new LineRun(new Typeface(Family)));
        List<int> lengths = [];
        var index = 0;
        TextLineBreak? previous = null;
        while (index < Sentence.Length)
        {
            using var line = formatter.FormatLine(source, index, NarrowParagraph, paragraph, previous);
            lengths.Add(line.Length);
            index += line.Length;
            previous = line.GetTextLineBreak();
        }

        return lengths;
    }

    /// <summary>Checks whether a run of a shaped text has no font file or one that a glyph typeface cannot open because it is a font collection.</summary>
    /// <param name="shaped">The shaped text.</param>
    /// <returns>Whether a face cannot be opened.</returns>
    private static bool HasUnopenableFace(ShapedText shaped)
    {
        foreach (var run in shaped.Runs)
        {
            if (run.FontFile is not { } file || file.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds up the advances of the runs of a shaped text.</summary>
    /// <param name="shaped">The shaped text.</param>
    /// <returns>The width.</returns>
    private static double SumAdvances(ShapedText shaped)
    {
        var width = 0.0;
        foreach (var run in shaped.Runs)
        {
            foreach (var advance in run.Advances)
            {
                width += advance;
            }
        }

        return width;
    }

    /// <summary>Collects the glyph run drawings of a drawing tree.</summary>
    /// <param name="drawing">The root of the tree.</param>
    /// <param name="found">Receives the drawings in drawing order.</param>
    private static void Collect(Drawing drawing, List<GlyphRunDrawing> found)
    {
        if (drawing is GlyphRunDrawing { ForegroundBrush: not null } glyphs)
        {
            found.Add(glyphs);
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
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

    /// <summary>A text measurer that gives every character the same width.</summary>
    private sealed class FixedMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * FixedAdvanceInEm, fontSize);
    }

    /// <summary>A text source with one run of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="properties">The run properties.</param>
    private sealed class LineSource(string text, TextRunProperties properties) : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) =>
            textSourceCharacterIndex < text.Length
                ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, properties)
                : new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Run properties with a typeface and the size of the tests.</summary>
    /// <param name="typeface">The typeface.</param>
    private sealed class LineRun(Typeface typeface) : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface => typeface;

        /// <inheritdoc/>
        public override double FontRenderingEmSize => FontSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => FontSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => null!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }

    /// <summary>Paragraph properties of left aligned wrapping text.</summary>
    /// <param name="run">The default run properties.</param>
    private sealed class LineParagraph(TextRunProperties run) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => run;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }
}
