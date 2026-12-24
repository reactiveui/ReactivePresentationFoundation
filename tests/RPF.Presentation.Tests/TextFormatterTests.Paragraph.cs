// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the dependent length of lines, total-fit paragraph breaking and the re-creation of lines with a given length.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>
    /// The paragraph the total-fit tests break, with en spaces because the space of the test font is half as wide as a letter
    /// and an en space is as wide as a letter. The lengths of the lines of greedy breaking are 9, 8 and 5.
    /// </summary>
    private const string FitParagraph = "aa\x2002bb\x2002cc\x2002dd\x2002eeee\x2002fffff";

    /// <summary>The number of letters of the lines of the total-fit tests.</summary>
    private const int ParagraphLineLetters = 10;

    /// <summary>The length of the first line when the paragraph is broken greedily: the words aa, bb and cc and the space after them.</summary>
    private const int GreedyFirstLine = 9;

    /// <summary>The width of the lines of the dependent length test, in letters.</summary>
    private const int DependentLineLetters = 6;

    /// <summary>The number of characters of the first line of the dependent length test: the word and the space.</summary>
    private const int DependentLineLength = 5;

    /// <summary>The width of a line that breaks a word of eight letters, in letters.</summary>
    private const int EmergencyLineLetters = 3;

    /// <summary>The lengths of the lines of the total-fit paragraph, including the end of the paragraph.</summary>
    private static readonly int[] FitLengths = [6, 11, 6];

    /// <summary>The lengths of the lines of the paragraph that holds a line break after the first hard line.</summary>
    private static readonly int[] HardLineLengths = [6, 11, 6, 6];

    /// <summary>A line that ends at a break opportunity depends on the characters through the first overflowing letter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineEndedAtABreakDependsThroughTheFirstNonFittingLetter()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("AAAA BBBB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, letter * DependentLineLetters, new());
        await Assert.That(line.Length).IsEqualTo(DependentLineLength);
        await Assert.That(line.DependentLength).IsEqualTo(PairLength);
    }

    /// <summary>An emergency break depends on the overflowing character. A completed line has no dependency.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmergencyBreakDependsOnTheOverflowingCharacter()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("AAAAAAAA", new LineRun()).End();
        using var emergency = FormatTextLine(source, 0, letter * EmergencyLineLetters, new());
        using var last = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(emergency.DependentLength).IsEqualTo(1);
        await Assert.That(emergency.IsTruncated).IsTrue();
        await Assert.That(last.IsTruncated).IsFalse();
        await Assert.That(last.DependentLength).IsEqualTo(0);
    }

    /// <summary>The line lengths of total-fit breaking differ from greedy breaking where that leaves a very loose line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TotalFitBreakingAvoidsALooseLine()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add(FitParagraph, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph();
        var cache = CreateParagraphCache(formatter, source, letter * ParagraphLineLetters, paragraph);
        using var greedy = formatter.FormatLine(source, 0, letter * ParagraphLineLetters, paragraph, null);
        await Assert.That(greedy.Length).IsEqualTo(GreedyFirstLine);
        await Assert.That(GetLineLengths(cache)).IsEquivalentTo(FitLengths);
    }

    /// <summary>Lines re-created with the lengths of total-fit breaking have exactly those lengths and cover the whole paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecreatedLinesHaveTheRequestedLengths()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add(FitParagraph, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph();
        var lengths = GetLineLengths(CreateParagraphCache(formatter, source, letter * ParagraphLineLetters, paragraph));
        var start = 0;
        var recreated = new List<int>();
        TextLineBreak? lineBreak = null;
        foreach (var length in lengths)
        {
            using var line = RecreateLine(formatter, source, (start, length), letter * ParagraphLineLetters, paragraph, lineBreak);
            recreated.Add(line.Length);
            lineBreak = line.GetTextLineBreak();
            start += line.Length;
            await Assert.That(line.HasOverflowed).IsFalse();
        }

        await Assert.That(recreated).IsEquivalentTo(lengths);
        await Assert.That(start).IsEqualTo(FitParagraph.Length + EndLength);
    }

    /// <summary>A paragraph that fits on one line is one line, and one without a width limit as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AParagraphThatFitsIsOneLine()
    {
        var source = new ScriptSource().Add(FitParagraph, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var lengths = GetLineLengths(CreateParagraphCache(formatter, source, WideParagraph, new LineParagraph()));
        await Assert.That(lengths.Length).IsEqualTo(1);
        await Assert.That(lengths[0]).IsEqualTo(FitParagraph.Length + EndLength);
    }

    /// <summary>A line break in the middle of a paragraph starts a new hard line that is broken on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HardLinesAreBrokenSeparately()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add(FitParagraph, new LineRun()).Add(new TextEndOfLine(1)).Add("aa\x2002bb", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var lengths = GetLineLengths(CreateParagraphCache(formatter, source, letter * ParagraphLineLetters, new LineParagraph()));
        await Assert.That(lengths).IsEquivalentTo(HardLineLengths);
    }

    /// <summary>Total-fit reconstruction expands emergency letter boundaries to fill a justified line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecreatedEmergencyJustificationExpandsLetterBoundaries()
    {
        var advance = LineAdvance("A");
        const double widthInLetters = 3.5;
        const double tolerance = 0.01;
        var width = advance * widthInLetters;
        var source = new ScriptSource().Add("AAAAAAAA", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        using var line = RecreateLine(formatter, source, (0, EmergencyLineLetters), width, paragraph, null);
        await Assert.That(Math.Abs(line.Width - width)).IsLessThan(tolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsGreaterThan(advance);
        await Assert.That(line.Length).IsEqualTo(EmergencyLineLetters);
    }

    /// <summary>Emergency expansion carries fractional ideal units across character and run boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecreatedEmergencyLineDistributesRemainderAtCaretBoundaries()
    {
        const int length = 7;
        const int extra = 303;
        var advance = LineAdvance("A");
        var width = (advance * length) + (extra / LineIdeal);
        var source = new ScriptSource().Add("AAA", new LineRun()).Add("AAAAAA", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        using var line = RecreateLine(formatter, source, (0, length), width, paragraph, null);
        for (var index = 1; index < length; index++)
        {
            var offset = extra * index / (length - 1);
            var expected = (index * advance) + (offset / LineIdeal);
            await Assert.That(line.GetDistanceFromCharacterHit(new(index, 0))).IsEqualTo(expected).Within(LineTolerance);
        }

        await Assert.That(line.Width).IsEqualTo(width).Within(LineTolerance);
    }

    /// <summary>Single letters and right-to-left runs have no expandable letter boundaries.</summary>
    /// <param name="text">The unbroken text.</param>
    /// <param name="length">The forced line length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("AAAA", 1)]
    [Arguments("אבגדהוזח", 3)]
    public async Task RecreatedLineKeepsUnexpandableRunsAtNaturalWidth(string text, int length)
    {
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        var source = new ScriptSource().Add(text, new LineRun()).End();
        using var natural = FormatTextLine(new ScriptSource().Add(text[..length], new LineRun()).End(), 0, WideParagraph, new());
        using var line = RecreateLine(formatter, source, (0, length), natural.Width + 1, paragraph, null);
        await Assert.That(line.Width).IsEqualTo(natural.Width).Within(LineTolerance);
    }

    /// <summary>A terminal combining sequence can absorb emergency space before its final code unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecreatedLineExpandsFinalCombiningSequence()
    {
        const string cluster = "A\u0301";
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        var source = new ScriptSource().Add($"{cluster}BBBB", new LineRun()).End();
        using var natural = FormatTextLine(new ScriptSource().Add(cluster, new LineRun()).End(), 0, WideParagraph, new());
        var width = natural.Width + 1;
        using var line = RecreateLine(formatter, source, (0, cluster.Length), width, paragraph, null);
        await Assert.That(line.Width).IsEqualTo(width).Within(LineTolerance);
    }

    /// <summary>A final total-fit line keeps its natural letter spacing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecreatedFinalJustificationKeepsLetterSpacing()
    {
        const double tolerance = 0.01;
        var source = new ScriptSource().Add("AAA", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { Alignment = TextAlignment.Justify };
        using var line = RecreateLine(formatter, source, (0, EmergencyLineLetters + EndLength), WideParagraph, paragraph, null);
        await Assert.That(Math.Abs(line.Width - LineAdvance("AAA"))).IsLessThan(tolerance);
    }

    /// <summary>Creates the paragraph cache through the internal method of the formatter.</summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="source">The text source.</param>
    /// <param name="width">The paragraph width.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <returns>The cache.</returns>
    private static object CreateParagraphCache(TextFormatter formatter, TextSource source, double width, TextParagraphProperties paragraph)
    {
        var method = typeof(TextFormatter).GetMethod(nameof(CreateParagraphCache), BindingFlags.NonPublic | BindingFlags.Instance)!;
        return method.Invoke(formatter, [source, 0, width, paragraph, null, new TextRunCache()])!;
    }

    /// <summary>Gets the line lengths a paragraph cache holds.</summary>
    /// <param name="cache">The cache.</param>
    /// <returns>The lengths.</returns>
    private static int[] GetLineLengths(object cache)
    {
        var lengths = (IReadOnlyList<int>)cache.GetType().GetProperty("LineLengths", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cache)!;
        return [.. lengths];
    }

    /// <summary>Re-creates a line of a given length through the internal method of the formatter.</summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="source">The text source.</param>
    /// <param name="range">The first index and the length of the line.</param>
    /// <param name="width">The paragraph width.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="lineBreak">The break of the previous line.</param>
    /// <returns>The line.</returns>
    private static TextLine RecreateLine(TextFormatter formatter, TextSource source, (int Start, int Length) range, double width, TextParagraphProperties paragraph, TextLineBreak? lineBreak)
    {
        var method = typeof(TextFormatter).GetMethod(nameof(RecreateLine), BindingFlags.NonPublic | BindingFlags.Instance)!;
        return (TextLine)method.Invoke(formatter, [source, range.Start, range.Length, width, paragraph, lineBreak, new TextRunCache()])!;
    }
}
