// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the origin of the glyph runs of a line: WPF puts them at the top left of a simple text line and at their position on every other line.</summary>
[NotInParallel]
public sealed class TextLineIndexedGlyphRunTests
{
    /// <summary>The tolerance of one ideal unit.</summary>
    private const double Tolerance = 1.0 / 300;

    /// <summary>The text of the lines.</summary>
    private const string Sentence = "aaa aaa aaa";

    /// <summary>The text of a line whose characters all have a glyph in the font, which maps only some capital letters and no space.</summary>
    private const string Letters = "ABABABAB";

    /// <summary>The paragraph width that breaks the sentence after its second word, as a fraction of the sentence.</summary>
    private const double NarrowFraction = 0.75;

    /// <summary>The Unicode range of the first map of the composite family.</summary>
    private const string LatinRange = "0000-00FF";

    /// <summary>The file of the symbol face.</summary>
    private const string SymbolFile = "symbol.ttf";

    /// <summary>The Windows symbol subtable format of the symbol face.</summary>
    private const int SymbolFormat = 4;

    /// <summary>The symbol area code of the letter A.</summary>
    private const int SymbolA = 0xF041;

    /// <summary>The symbol area code of the letter B.</summary>
    private const int SymbolB = 0xF042;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Removes the registered measurer, so that the managed font file shaper is used.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = null;
    }

    /// <summary>Restores the registered measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A left aligned line of plain Latin text is a simple text line: its glyph runs are at the origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASimpleLineHasItsGlyphRunsAtTheOrigin()
    {
        using var scope = CreateScope();
        using var line = Format(TextAlignment.Left, 0, Letters);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsGreaterThan(0);
        for (var index = 0; index < runs.Count; index++)
        {
            await Assert.That(runs[index].GlyphRun.BaselineOrigin).IsEqualTo(default(Point));
        }
    }

    /// <summary>A line with a character the font has no glyph for is not a simple text line, as in Typeface.CheckFastPathNominalGlyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineWithAMissingGlyphKeepsTheBaselinePositionOfItsGlyphRuns()
    {
        using var scope = CreateScope();
        using var line = Format(TextAlignment.Left, 0);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsGreaterThan(0);
        await Assert.That(runs[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(line.Baseline).Within(Tolerance);
    }

    /// <summary>A justified line is not a simple text line: its glyph runs keep their position on the baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AJustifiedLineKeepsTheBaselinePositionOfItsGlyphRuns()
    {
        using var scope = CreateScope();
        using var wide = Format(TextAlignment.Left, 0);
        using var line = Format(TextAlignment.Justify, wide.Width * NarrowFraction);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsGreaterThan(0);
        await Assert.That(runs[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(line.Baseline).Within(Tolerance);
    }

    /// <summary>Text with a combining mark needs shaping, so the line is not a simple text line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineWithCombiningMarksKeepsTheBaselinePositionOfItsGlyphRuns()
    {
        using var scope = CreateScope();
        using var formatter = TextFormatter.Create();
        Paragraph paragraph = new(TextAlignment.Left);
        using var line = formatter.FormatLine(new Source("aaa\x0301"), 0, 0, paragraph, null);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsGreaterThan(0);
        await Assert.That(runs[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(line.Baseline).Within(Tolerance);
    }

    /// <summary>
    /// A symbol face shows complex characters on a simple text line, as WPF clears the complex mask of <c>CheckFastPathNominalGlyphs</c> for symbol
    /// faces (genuine WPF 11 formats Wingdings text with a no-break space or a Hebrew letter as a <c>SimpleTextLine</c>).
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASymbolFaceShowsComplexCharactersOnASimpleLine()
    {
        using var scope = CreateScope();
        scope.Write(SymbolFile, ControlledTrueTypeFont.CreateSymbolCharacterMap((SymbolFormat, [(SymbolA, 1), (SymbolB, 1)])));
        var uri = new Uri(Path.Combine(scope.Folder, SymbolFile));
        GlyphTypeface face = new(uri);
        FontFamily family = new(uri, $"./#{face.FamilyNames?[CultureInfo.GetCultureInfo("en-US")]}");
        Typeface typeface = new(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new Source("A\u00A0B\u05D0", new Properties(typeface)), 0, 0, new Paragraph(TextAlignment.Left), null);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsGreaterThan(0);
        await Assert.That(runs[0].GlyphRun.BaselineOrigin).IsEqualTo(default(Point));
    }

    /// <summary>
    /// A composite font (here one of two family maps) has no glyph typeface of its own, so its text is never on a simple text line, as in WPF (a family
    /// of one map takes the glyph typeface of its target there too).
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACompositeFontIsNeverOnASimpleLine()
    {
        using var scope = CreateScope();
        FontFamily composite = new();
        composite.FamilyMaps.Add(new() { Target = SystemFontScope.Alpha, Unicode = LatinRange });
        composite.FamilyMaps.Add(new() { Target = SystemFontScope.Alpha });
        Typeface typeface = new(composite, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new Source(Letters, new Properties(typeface)), 0, 0, new Paragraph(TextAlignment.Left), null);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(typeface.TryGetGlyphTypeface(out _)).IsFalse();
        await Assert.That(runs.Count).IsGreaterThan(0);
        await Assert.That(runs[0].GlyphRun.BaselineOrigin.Y).IsEqualTo(line.Baseline).Within(Tolerance);
    }

    /// <summary>Creates the font directory with the primary family.</summary>
    /// <returns>The active scope.</returns>
    private static SystemFontScope CreateScope()
    {
        var scope = SystemFontScope.CreateEmpty();
        scope.Write("alpha.ttf", ControlledTrueTypeFont.CreateSystemFace(SystemFontScope.Alpha, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false));
        SystemFontCatalog.UseDirectories([scope.Folder]);
        return scope;
    }

    /// <summary>Formats the first line of the sentence.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="width">The paragraph width, where zero is unlimited.</param>
    /// <param name="text">The text.</param>
    /// <returns>The line.</returns>
    private static TextLine Format(TextAlignment alignment, double width, string text = Sentence)
    {
        using var formatter = TextFormatter.Create();
        Paragraph paragraph = new(alignment);
        return formatter.FormatLine(new Source(text), 0, width, paragraph, null);
    }

    /// <summary>The run properties of the tests.</summary>
    /// <param name="typeface">The typeface, or null for the primary family of the tests.</param>
    private sealed class Properties(Typeface? typeface = null) : TextRunProperties
    {
        /// <summary>The em size of the text.</summary>
        private const double Em = 20;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = typeface ?? new(SystemFontScope.Alpha);

        /// <inheritdoc/>
        public override double FontRenderingEmSize => Em;

        /// <inheritdoc/>
        public override double FontHintingEmSize => Em;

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

    /// <summary>The paragraph properties of the tests.</summary>
    /// <param name="alignment">The alignment.</param>
    private sealed class Paragraph(TextAlignment alignment) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => alignment;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => false;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties { get; } = new Properties();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.WrapWithOverflow;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }

    /// <summary>A text source of one run of characters followed by the end of the paragraph.</summary>
    /// <param name="text">The text.</param>
    /// <param name="properties">The properties of the characters, or null for those of the primary family.</param>
    private sealed class Source(string text, Properties? properties = null) : TextSource
    {
        /// <summary>The properties of the characters.</summary>
        private readonly Properties _properties = properties ?? new();

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => textSourceCharacterIndex < text.Length
            ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, _properties)
            : new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
