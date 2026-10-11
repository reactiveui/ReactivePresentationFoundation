// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the line breaking of lines that hold text.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>A paragraph of three words.</summary>
    private const string Words = "AAA BBB CCC";

    /// <summary>The first two words of <see cref="Words"/> with the space that follows them.</summary>
    private const string FirstTwo = "AAA BBB ";

    /// <summary>The width of the wrapping tests, which holds two three-letter words but not three.</summary>
    private const double TwoWords = 45;

    /// <summary>A width that holds four letters.</summary>
    private const double FourLetters = 25;

    /// <summary>A long word.</summary>
    private const string LongWord = "AAAAAAAAAA";

    /// <summary>The letters that fit in <see cref="FourLetters"/>.</summary>
    private const string FitLetters = "AAAA";

    /// <summary>A width that holds one ideograph and the hyphen test words.</summary>
    private const double Tight = 13;

    /// <summary>Wrapping breaks after the space before the overflowing word and lets the trailing space hang past the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapBreaksAfterTheSpaceBeforeTheOverflowingWord()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        var paragraph = new LineParagraph();
        using var first = FormatTextLine(source, 0, TwoWords, paragraph);
        await Assert.That(first.Length).IsEqualTo(FirstTwo.Length);
        await Assert.That(first.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(first.NewlineLength).IsEqualTo(0);
        await Assert.That(first.Width).IsEqualTo(LineAdvance(FirstTwo.TrimEnd())).Within(LineTolerance);
        await Assert.That(first.WidthIncludingTrailingWhitespace).IsEqualTo(LineAdvance(FirstTwo)).Within(LineTolerance);
        await Assert.That(first.HasOverflowed).IsFalse();
        using var second = FormatTextLine(source, first.Length, TwoWords, paragraph);
        await Assert.That(second.Length).IsEqualTo(Words.Length - FirstTwo.Length + EndLength);
        await Assert.That(second.NewlineLength).IsEqualTo(EndLength);
        await Assert.That(second.Width).IsEqualTo(LineAdvance("CCC")).Within(LineTolerance);
    }

    /// <summary>A word longer than the line breaks between clusters when the paragraph wraps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapBreaksInsideAWordWhenNoOpportunityFits()
    {
        var source = new ScriptSource().Add(LongWord, new LineRun()).End();
        using var line = FormatTextLine(source, 0, FourLetters, new());
        await Assert.That(line.Length).IsEqualTo(FitLetters.Length);
        await Assert.That(line.Width).IsEqualTo(LineAdvance(FitLetters)).Within(LineTolerance);
        await Assert.That(line.HasOverflowed).IsFalse();
    }

    /// <summary>Wrapping with overflow keeps a long word whole and reports the overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapWithOverflowKeepsTheWordWhole()
    {
        var source = new ScriptSource().Add($"{LongWord} BBB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, FourLetters, new() { Wrapping = TextWrapping.WrapWithOverflow });
        await Assert.That(line.Length).IsEqualTo(LongWord.Length + 1);
        await Assert.That(line.HasOverflowed).IsTrue();
        await Assert.That(line.Width).IsEqualTo(LineAdvance(LongWord)).Within(LineTolerance);
    }

    /// <summary>A line that does not wrap holds the whole paragraph and overflows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoWrapKeepsEverythingOnOneLine()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var line = FormatTextLine(source, 0, FourLetters, new() { Wrapping = TextWrapping.NoWrap });
        await Assert.That(line.Length).IsEqualTo(Words.Length + EndLength);
        await Assert.That(line.HasOverflowed).IsTrue();
    }

    /// <summary>Every kind of mandatory break ends the line and counts as its newline.</summary>
    /// <param name="newline">The break characters.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\r\n")]
    [Arguments("\n")]
    [Arguments("\r")]
    [Arguments("\x2028")]
    [Arguments("\x2029")]
    [Arguments("\f")]
    public async Task MandatoryBreaksEndTheLine(string newline)
    {
        var source = new ScriptSource().Add($"AB{newline}CD", new LineRun()).End();
        var paragraph = new LineParagraph();
        using var first = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(first.Length).IsEqualTo("AB".Length + newline.Length);
        await Assert.That(first.NewlineLength).IsEqualTo(newline.Length);
        await Assert.That(first.TrailingWhitespaceLength).IsEqualTo(newline.Length);
        await Assert.That(first.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        using var second = FormatTextLine(source, first.Length, WideParagraph, paragraph);
        await Assert.That(second.Width).IsEqualTo(LineAdvance("CD")).Within(LineTolerance);
        await Assert.That(second.Length).IsEqualTo("CD".Length + EndLength);
    }

    /// <summary>A line breaks after a hyphen and after a zero width space.</summary>
    /// <param name="separator">The separator.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("-")]
    [Arguments("\x200B")]
    public async Task HyphensAndZeroWidthSpacesAreBreakOpportunities(string separator)
    {
        const double Narrow = 26;
        var source = new ScriptSource().Add($"AAA{separator}BBB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, Narrow, new());
        await Assert.That(line.Length).IsEqualTo("AAA".Length + separator.Length);
    }

    /// <summary>Ideographs break between any two characters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdeographsBreakBetweenCharacters()
    {
        var source = new ScriptSource().Add("\x4E00\x4E00\x4E00", new LineRun()).End();
        using var line = FormatTextLine(source, 0, Tight, new());
        await Assert.That(line.Length).IsEqualTo(1 + 1);
    }

    /// <summary>A surrogate pair stays whole when a line breaks inside a word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurrogatePairsAreNotSplit()
    {
        const string Text = "A\U0001F600\U0001F600A";
        var source = new ScriptSource().Add(Text, new LineRun()).End();
        using var line = FormatTextLine(source, 0, Tight, new());
        await Assert.That(line.Length).IsEqualTo("A\U0001F600".Length);
    }

    /// <summary>Justification widens the spaces of a wrapped line to fill the paragraph and leaves the last line alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustifyStretchesTheSpacesOfWrappedLines()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        using var first = FormatTextLine(source, 0, TwoWords, paragraph);
        await Assert.That(first.Width).IsEqualTo(TwoWords).Within(1.0 / LineIdeal);
        await Assert.That(first.Start).IsEqualTo(0.0);
        using var last = FormatTextLine(source, first.Length, TwoWords, paragraph);
        await Assert.That(last.Width).IsEqualTo(LineAdvance("CCC")).Within(LineTolerance);
    }

    /// <summary>A word that fills the paragraph exactly does not overflow it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactFitDoesNotOverflow()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, LineAdvance(Abc), new());
        await Assert.That(line.HasOverflowed).IsFalse();
        await Assert.That(line.Length).IsEqualTo(Abc.Length + EndLength);
    }

    /// <summary>Lines formatted from one run cache fetch each run from the source once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunCacheServesLaterLines()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        var paragraph = new LineParagraph();
        var cache = new TextRunCache();
        using var first = FormatTextLine(source, 0, TwoWords, paragraph, null, TextFormattingMode.Ideal, cache);
        var requests = source.RequestCount;
        using var second = FormatTextLine(source, first.Length, TwoWords, paragraph, null, TextFormattingMode.Ideal, cache);
        await Assert.That(source.RequestCount).IsEqualTo(requests);
        await Assert.That(second.Length).IsEqualTo(Words.Length - FirstTwo.Length + EndLength);
    }

    /// <summary>An ideographic space, which is in the break-after class of UAX 14, hangs past the wrapped line as a space does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapLetsAnIdeographicSpaceHangPastTheLine()
    {
        const string text = $"{FitLetters}\u3000{FitLetters}";
        var source = new ScriptSource().Add(text, new LineRun()).End();
        var paragraph = new LineParagraph();
        using var first = FormatTextLine(source, 0, FourLetters, paragraph);
        await Assert.That(first.Length).IsEqualTo(FitLetters.Length + 1);
        await Assert.That(first.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(first.Width).IsEqualTo(LineAdvance(FitLetters)).Within(LineTolerance);
        await Assert.That(first.WidthIncludingTrailingWhitespace).IsGreaterThan(first.Width);
        await Assert.That(first.HasOverflowed).IsFalse();
    }
}
