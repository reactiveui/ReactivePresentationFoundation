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

    /// <summary>A line that ends at a break opportunity depends on the first character of the next line, which the line breaking rules looked at.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineEndedAtABreakDependsOnTheNextCharacter()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("AAAA BBBB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, letter * DependentLineLetters, new());
        await Assert.That(line.Length).IsEqualTo(DependentLineLength);
        await Assert.That(line.DependentLength).IsEqualTo(1);
    }

    /// <summary>A line that ends at the end of the text, at a terminator or at an emergency break depends on nothing after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinesWithoutABreakOpportunityDependOnNothing()
    {
        var letter = LineAdvance("A");
        var source = new ScriptSource().Add("AAAAAAAA", new LineRun()).End();
        using var emergency = FormatTextLine(source, 0, letter * EmergencyLineLetters, new());
        using var last = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(emergency.DependentLength).IsEqualTo(0);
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
