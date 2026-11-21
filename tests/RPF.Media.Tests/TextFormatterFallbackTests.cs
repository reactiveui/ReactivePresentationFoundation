// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that the text formatter takes an installed face for the characters its typeface lacks, as the composite font fallback of WPF does.</summary>
[NotInParallel]
public sealed class TextFormatterFallbackTests
{
    /// <summary>The em size of the formatted text.</summary>
    private const double Em = 10;

    /// <summary>The width that leaves room for every test string.</summary>
    private const double Wide = 1000;

    /// <summary>The private-use character the fallback font covers and the primary font lacks.</summary>
    private const int Covered = 0xF0042;

    /// <summary>The private-use character no fixture font covers.</summary>
    private const int Uncovered = 0xF0043;

    /// <summary>The ideal units of one device independent unit.</summary>
    private const double Ideal = 300;

    /// <summary>The number of characters of the text: a letter, a surrogate pair and a letter.</summary>
    private const int TextLength = 4;

    /// <summary>The number of glyph runs of the text: one for each face change.</summary>
    private const int RunCount = 3;

    /// <summary>The name of the family of the fallback font, which the fixture derives from its identity.</summary>
    private const string CoverFamily = "RPF Controlled OutlineCover";

    /// <summary>The name of a family that sorts before every other and covers no test character.</summary>
    private const string ExtraFamily = "A Rpf Extra";

    /// <summary>The file name of the primary font.</summary>
    private const string PrimaryFile = "alpha.ttf";

    /// <summary>The file name of the fallback font.</summary>
    private const string CoverFile = "cover.ttf";

    /// <summary>The factor that gives the middle of a distance.</summary>
    private const double Half = 0.5;

    /// <summary>The number of characters of a surrogate pair.</summary>
    private const int PairLength = 2;

    /// <summary>The number of primary letters of the test text.</summary>
    private const int PrimaryLetters = 2;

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

    /// <summary>A character the typeface lacks takes the glyph of an installed face that covers it, in a glyph run of its own, and the line measures and hit tests with that glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingCharacterTakesTheGlyphOfAnInstalledFace()
    {
        using var scope = CreateScope();
        var text = $"A{char.ConvertFromUtf32(Covered)}A";
        using var line = Format(text);
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsEqualTo(RunCount);
        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri.LocalPath.EndsWith(PrimaryFile, StringComparison.Ordinal)).IsTrue();
        await Assert.That(runs[1].GlyphRun.GlyphTypeface.FontUri.LocalPath.EndsWith(CoverFile, StringComparison.Ordinal)).IsTrue();
        await Assert.That(runs[2].GlyphRun.GlyphTypeface.FontUri.LocalPath.EndsWith(PrimaryFile, StringComparison.Ordinal)).IsTrue();
        await Assert.That(runs[1].GlyphRun.GlyphIndices[0]).IsEqualTo(runs[1].GlyphRun.GlyphTypeface.CharacterToGlyphMap[Covered]);
        await Assert.That(runs[1].TextSourceCharacterIndex).IsEqualTo(1);
        await Assert.That(runs[1].TextSourceLength).IsEqualTo(PairLength);
        await Assert.That(line.Length - line.NewlineLength).IsEqualTo(TextLength);

        var primary = Primary();
        var cover = runs[1].GlyphRun.GlyphTypeface;
        var expected = (PrimaryLetters * Advance(primary, 'A')) + Advance(cover, Covered);
        await Assert.That(line.Width).IsEqualTo(expected).Within(TextLength / Ideal);

        var fallbackStart = Advance(primary, 'A');
        var hit = line.GetCharacterHitFromDistance(fallbackStart + (Advance(cover, Covered) * Half));
        await Assert.That(hit.FirstCharacterIndex).IsEqualTo(1);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(fallbackStart).Within(TextLength / Ideal);
        var bounds = line.GetTextBounds(1, PairLength);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle.Width).IsEqualTo(Advance(cover, Covered)).Within(TextLength / Ideal);
    }

    /// <summary>A character that no installed face covers stays in the run of the typeface, as the missing glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UncoveredCharacterStaysInTheRunOfTheTypeface()
    {
        using var scope = CreateScope();
        using var line = Format($"A{char.ConvertFromUtf32(Uncovered)}A");
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());

        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(runs[0].GlyphRun.GlyphTypeface.FontUri.LocalPath.EndsWith(PrimaryFile, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Text the typeface covers keeps one glyph run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoveredTextKeepsOneGlyphRun()
    {
        using var scope = CreateScope();
        using var line = Format("AAA");

        await Assert.That(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count).IsEqualTo(1);
    }

    /// <summary>Finding a covering family does not keep every font that was opened to look for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoverageScanDoesNotRetainTheFacesItOpened()
    {
        using var scope = CreateScope();
        var other = SystemFontCatalog.Instance.FindFamily(ExtraFamily)!;
        using var line = Format($"A{char.ConvertFromUtf32(Covered)}A");

        await Assert.That(other.Faces[0].IsOpen).IsFalse();
        await Assert.That(SystemFontCatalog.Instance.FindFamily(CoverFamily)!.Faces[0].IsOpen).IsTrue();
    }

    /// <summary>Creates the font directory: the primary family, a family that covers a private-use character and a family that covers nothing else.</summary>
    /// <returns>The active scope.</returns>
    private static SystemFontScope CreateScope()
    {
        var scope = SystemFontScope.CreateEmpty();
        scope.Write(PrimaryFile, ControlledTrueTypeFont.CreateSystemFace(SystemFontScope.Alpha, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false));
        scope.Write("extra.ttf", ControlledTrueTypeFont.CreateSystemFace(ExtraFamily, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false));
        scope.Write(CoverFile, ControlledTrueTypeFont.CreateFallbackFace("Cover", false, (Covered, 1)));
        SystemFontCatalog.UseDirectories([scope.Folder]);
        return scope;
    }

    /// <summary>Gets the typeface of the primary family.</summary>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Primary() =>
        new Typeface(SystemFontScope.Alpha).TryGetGlyphTypeface(out var face) ? face : throw new InvalidOperationException("The primary family does not open.");

    /// <summary>Gets the advance of a character at the test em size, rounded as the formatter rounds.</summary>
    /// <param name="face">The face.</param>
    /// <param name="character">The code point.</param>
    /// <returns>The advance in device independent units.</returns>
    private static double Advance(GlyphTypeface face, int character) => Math.Round(face.AdvanceWidths[face.CharacterToGlyphMap[character]] * Em * Ideal) / Ideal;

    /// <summary>Formats one line of text in the primary family.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The line.</returns>
    private static TextLine Format(string text)
    {
        using var formatter = TextFormatter.Create();
        return formatter.FormatLine(new Source(text), 0, Wide, new Paragraph(), null);
    }

    /// <summary>The run properties of the tests.</summary>
    private sealed class Properties : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new(SystemFontScope.Alpha);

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
    private sealed class Paragraph : TextParagraphProperties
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
        public override TextRunProperties DefaultTextRunProperties { get; } = new Properties();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }

    /// <summary>A text source of one run of characters followed by the end of the paragraph.</summary>
    /// <param name="text">The text.</param>
    private sealed class Source(string text) : TextSource
    {
        /// <summary>The properties of the characters.</summary>
        private readonly Properties _properties = new();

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
