// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that the metrics of FormattedText are those of the lines of the managed text formatter, as WPF computes them.</summary>
[NotInParallel]
public sealed class FormattedTextFormatterMetricsTests
{
    /// <summary>The em size of the text.</summary>
    private const double Em = 20;

    /// <summary>The tolerance of one ideal unit.</summary>
    private const double Tolerance = 1.0 / 300;

    /// <summary>The sentence of the wrapping tests.</summary>
    private const string Sentence = "aaa aaa aaa aaa aaa aaa";

    /// <summary>The number of words that fit a narrow paragraph.</summary>
    private const double NarrowWords = 4;

    /// <summary>The number of words that fit a wide paragraph.</summary>
    private const double WideWords = 8;

    /// <summary>Two words.</summary>
    private const string TwoWordsText = "aaa aaa";

    /// <summary>The first word of the sentence.</summary>
    private const string Word = "aaa";

    /// <summary>The number of lines of the wrapped sentence at the paragraph width of two words.</summary>
    private const int WrappedLineCount = 3;

    /// <summary>The factor of the larger font size.</summary>
    private const double Larger = 2;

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

    /// <summary>The size metrics of a single line are those of the formatter line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleLineSizesAreThoseOfTheFormatterLine()
    {
        using var scope = CreateScope();
        var text = Create(TwoWordsText);
        using var line = FormatLine(TwoWordsText, 0, 0);

        await Assert.That(text.Width).IsEqualTo(line.Width).Within(Tolerance);
        await Assert.That(text.WidthIncludingTrailingWhitespace).IsEqualTo(line.WidthIncludingTrailingWhitespace).Within(Tolerance);
        await Assert.That(text.Height).IsEqualTo(line.Height).Within(Tolerance);
        await Assert.That(text.Baseline).IsEqualTo(line.Baseline).Within(Tolerance);
    }

    /// <summary>The extent and the overhangs of a single line are derived from the ink of its glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkMetricsAreThoseOfTheFormatterLine()
    {
        using var scope = CreateScope();
        var text = Create(TwoWordsText);
        using var line = FormatLine(TwoWordsText, 0, 0);

        await Assert.That(text.Extent).IsEqualTo(line.Extent).Within(Tolerance);
        await Assert.That(text.OverhangLeading).IsEqualTo(line.OverhangLeading - line.Start).Within(Tolerance);
        await Assert.That(text.OverhangTrailing).IsEqualTo(line.OverhangTrailing).Within(Tolerance);
        await Assert.That(text.OverhangAfter).IsEqualTo(line.OverhangAfter).Within(Tolerance);
        await Assert.That(text.Extent).IsGreaterThan(0.0);
    }

    /// <summary>Wrapping at a paragraph width gives the lines of the formatter, whose heights add up.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedLinesAddUpTheirHeights()
    {
        using var scope = CreateScope();
        var text = Create(Sentence);
        using var pair = FormatLine(TwoWordsText, 0, 0);
        var width = pair.Width + (AdvanceOfWord() / Larger);
        text.MaxTextWidth = width;
        using var first = FormatLine(Sentence, 0, width);

        await Assert.That(text.Height).IsEqualTo(first.Height * WrappedLineCount).Within(Tolerance * WrappedLineCount);
        await Assert.That(text.Width).IsLessThanOrEqualTo(width + Tolerance);
    }

    /// <summary>MaxLineCount keeps the lines it allows and trims the last of them with an ellipsis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaxLineCountKeepsTheAllowedLines()
    {
        using var scope = CreateScope();
        var text = Create(Sentence);
        text.MaxTextWidth = NarrowWords * AdvanceOfWord();
        text.MaxLineCount = 1;
        using var first = FormatLine(Sentence, 0, text.MaxTextWidth);

        await Assert.That(text.Height).IsEqualTo(first.Height).Within(Tolerance);
        await Assert.That(text.Width).IsLessThanOrEqualTo(text.MaxTextWidth + Tolerance);
    }

    /// <summary>MaxTextHeight stops the text after the lines that fit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaxTextHeightStopsAfterTheLinesThatFit()
    {
        using var scope = CreateScope();
        var text = Create(Sentence);
        text.MaxTextWidth = NarrowWords * AdvanceOfWord();
        using var first = FormatLine(Sentence, 0, text.MaxTextWidth);
        text.MaxTextHeight = (first.Height * Larger) + Tolerance;

        await Assert.That(text.Height).IsEqualTo(first.Height * Larger).Within(Tolerance * Larger);
    }

    /// <summary>The minimum width is the width of the widest word, from the formatter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinWidthIsTheWidestWord()
    {
        using var scope = CreateScope();
        var text = Create("aa aaaa a");
        using var formatter = TextFormatter.Create();
        var source = new Source(text.Text);
        var expected = formatter.FormatMinMaxParagraphWidth(source, 0, new Paragraph(TextAlignment.Left)).MinWidth;

        await Assert.That(text.MinWidth).IsEqualTo(expected).Within(Tolerance);
        await Assert.That(text.MinWidth).IsGreaterThan(0.0);
    }

    /// <summary>Justified text is as wide as the paragraph, except for the last line of the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustifiedTextFillsTheParagraphWidth()
    {
        using var scope = CreateScope();
        var text = Create(Sentence);
        var width = NarrowWords * AdvanceOfWord();
        text.MaxTextWidth = width;
        text.TextAlignment = TextAlignment.Justify;
        using var line = FormatLine(Sentence, 0, width, TextAlignment.Justify);

        await Assert.That(text.Width).IsEqualTo(line.Width).Within(Tolerance);
        await Assert.That(text.Width).IsEqualTo(width).Within(Tolerance * Em);
    }

    /// <summary>Right aligned text takes the width of the formatter lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAlignedTextTakesTheWidthOfTheFormatterLines()
    {
        using var scope = CreateScope();
        var text = Create("aaa");
        var width = WideWords * AdvanceOfWord();
        text.MaxTextWidth = width;
        text.TextAlignment = TextAlignment.Right;
        using var line = FormatLine("aaa", 0, width, TextAlignment.Right);

        await Assert.That(text.Width).IsEqualTo(line.Width).Within(Tolerance);
        await Assert.That(text.WidthIncludingTrailingWhitespace).IsEqualTo(line.WidthIncludingTrailingWhitespace).Within(Tolerance);
    }

    /// <summary>A range with a larger font size makes the line taller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeFontSizeChangesTheHeight()
    {
        using var scope = CreateScope();
        var plain = Create(TwoWordsText);
        var ranged = Create(TwoWordsText);
        ranged.SetFontSize(Em * Larger, 0, Word.Length);

        await Assert.That(ranged.Height).IsGreaterThan(plain.Height);
        await Assert.That(ranged.Width).IsGreaterThan(plain.Width);
    }

    /// <summary>A line height replaces the height of the lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineHeightReplacesTheHeightOfTheLines()
    {
        using var scope = CreateScope();
        var text = Create("aaa");
        var height = text.Height * Larger;
        text.LineHeight = height;

        await Assert.That(text.Height).IsEqualTo(height).Within(Tolerance);
    }

    /// <summary>Text of white space only has no ink, so it has no extent and no overhangs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhiteSpaceTextHasNoInk()
    {
        using var scope = CreateScope();
        var text = Create("   ");
        using var line = FormatLine("   ", 0, 0);

        await Assert.That(text.Extent).IsEqualTo(0.0);
        await Assert.That(text.OverhangLeading).IsEqualTo(0.0).Within(Tolerance);
        await Assert.That(text.OverhangTrailing).IsEqualTo(0.0).Within(Tolerance);
        await Assert.That(text.OverhangAfter).IsEqualTo(-text.Height).Within(Tolerance);
        await Assert.That(line.OverhangTrailing).IsEqualTo(0.0).Within(Tolerance);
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

    /// <summary>Creates a formatted text in the primary family.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(string text) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new(SystemFontScope.Alpha), Em, Brushes.Black);

    /// <summary>Gets the advance of a word of the primary family.</summary>
    /// <returns>The advance in device independent units.</returns>
    private static double AdvanceOfWord()
    {
        using var line = FormatLine(Word, 0, 0);
        return line.Width;
    }

    /// <summary>Formats one line of text in the primary family.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The first character.</param>
    /// <param name="width">The paragraph width, where zero is unlimited.</param>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The line.</returns>
    private static TextLine FormatLine(string text, int position, double width, TextAlignment alignment = TextAlignment.Left)
    {
        using var formatter = TextFormatter.Create();
        return formatter.FormatLine(new Source(text), position, width, new Paragraph(alignment), null);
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
