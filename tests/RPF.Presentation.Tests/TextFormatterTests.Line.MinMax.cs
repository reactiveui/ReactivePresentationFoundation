// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the paragraph measurement of paragraphs that hold text, and the run cache change notification.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>A word with a hyphen that allows a break after it.</summary>
    private const string HyphenatedWord = "AAAA-BB";

    /// <summary>Three ideographs, between which a line may break.</summary>
    private const string Ideographs = "\x4E00\x4E8C\x4E09";

    /// <summary>The number of source positions of the first run of the change tests.</summary>
    private const int ChangeFirstLength = 3;

    /// <summary>The number of runs the change test source holds: two character runs and the paragraph end.</summary>
    private const int ChangeRunCount = 3;

    /// <summary>The number of runs from the second one on.</summary>
    private const int ChangeLaterRuns = 2;

    /// <summary>The minimum is the widest unbreakable word and the maximum is the width of the paragraph on one line without trailing white space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxMeasuresTheWidestWordAndTheWholeParagraph()
    {
        var source = new ScriptSource().Add($"{Words}  ", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph { Wrapping = TextWrapping.Wrap });
        await Assert.That(widths.MinWidth).IsEqualTo(LineAdvance("AAA")).Within(LineTolerance);
        await Assert.That(widths.MaxWidth).IsEqualTo(LineAdvance(Words)).Within(LineTolerance);
        var cached = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph { Wrapping = TextWrapping.NoWrap }, new());
        await Assert.That(cached).IsEqualTo(widths);
    }

    /// <summary>Native paragraph measurement stops at the first hard line.</summary>
    /// <param name="separator">The hard line separator.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    public async Task MinMaxStopsAtFirstHardLine(string separator)
    {
        using var formatter = TextFormatter.Create();
        var source = new ScriptSource().Add($"AA{separator}AAAAAA", new LineRun()).End();
        var expected = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add("AA", new LineRun()).End(), 0, new LineParagraph());
        var actual = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph());
        await Assert.That(actual.MinWidth).IsEqualTo(expected.MinWidth).Within(LineTolerance);
        await Assert.That(actual.MaxWidth).IsEqualTo(expected.MaxWidth).Within(LineTolerance);
    }

    /// <summary>The first line indent counts in both widths, whether or not the line starts the paragraph, and the paragraph indent does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxIncludesTheIndent()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var indented = new LineParagraph { FirstIndent = FirstLineIndent, ParagraphIndentation = Hanging };
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, indented);
        await Assert.That(widths.MinWidth).IsEqualTo(FirstLineIndent + LineAdvance("AAA")).Within(LineTolerance);
        await Assert.That(widths.MaxWidth).IsEqualTo(FirstLineIndent + LineAdvance(Words)).Within(LineTolerance);
        var later = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph { FirstIndent = FirstLineIndent, First = false });
        await Assert.That(later.MinWidth).IsEqualTo(widths.MinWidth);
        await Assert.That(later.MaxWidth).IsEqualTo(widths.MaxWidth);
    }

    /// <summary>A hyphen followed by a letter and ideographs offer break opportunities that make the minimum smaller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxBreaksAfterHyphensAndBetweenIdeographs()
    {
        using var formatter = TextFormatter.Create();
        var hyphen = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add("-", new LineRun()).End(), 0, new LineParagraph()).MaxWidth;
        var ideograph = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add("\x4E00", new LineRun()).End(), 0, new LineParagraph()).MaxWidth;
        var hyphenated = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(HyphenatedWord, new LineRun()).End(), 0, new LineParagraph());
        await Assert.That(hyphenated.MinWidth).IsEqualTo(LineAdvance("AAAA") + hyphen).Within(LineTolerance);
        await Assert.That(hyphenated.MaxWidth).IsEqualTo(LineAdvance("AAAABB") + hyphen).Within(LineTolerance);
        var ideographs = formatter.FormatMinMaxParagraphWidth(new ScriptSource().Add(Ideographs, new LineRun()).End(), 0, new LineParagraph());
        await Assert.That(ideographs.MinWidth).IsEqualTo(ideograph).Within(LineTolerance);
        await Assert.That(ideographs.MaxWidth).IsEqualTo(ideograph * Ideographs.Length).Within(LineTolerance);
    }

    /// <summary>An embedded object is measured without a width limit and may break around it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxMeasuresEmbeddedObjects()
    {
        var box = new BoxObject(ObjectWidth, ObjectHeight, ObjectBaseline);
        var source = new ScriptSource().Add("A", new LineRun()).Add(box).Add("B", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph());
        await Assert.That(widths.MinWidth).IsEqualTo(Math.Max(ObjectWidth, LineAdvance("A"))).Within(LineTolerance);
        await Assert.That(widths.MaxWidth).IsEqualTo(ObjectWidth + (LineAdvance("A") * PairLength)).Within(LineTolerance);
    }

    /// <summary>Paragraph measurement does not depend on the flow direction, the alignment or the wrapping of the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxIgnoresFlowDirectionAlignmentAndLineHeight()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var expected = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph());
        var other = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph { Direction = FlowDirection.RightToLeft, Alignment = TextAlignment.Justify, Height = WideParagraph });
        await Assert.That(other).IsEqualTo(expected);
    }

    /// <summary>Repeated measurements through one cache fetch each run once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxUsesTheRunCache()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var cache = new TextRunCache();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph(), cache);
        var requests = source.RequestCount;
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph(), cache);
        await Assert.That(source.RequestCount).IsEqualTo(requests);
        cache.Invalidate();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, new LineParagraph(), cache);
        await Assert.That(source.RequestCount).IsEqualTo(requests * PairLength);
    }

    /// <summary>A change notification drops the cached runs from the run that holds the change to the end, so only those are fetched again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunCacheChangeRefetchesFromTheChangedRun()
    {
        var source = new ScriptSource().Add("AAA", new LineRun()).Add("BBB", new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var cache = new TextRunCache();
        FormatOnce(formatter, source, cache);

        var initial = source.RequestCount;
        await Assert.That(initial).IsEqualTo(ChangeRunCount);
        FormatOnce(formatter, source, cache);

        await Assert.That(source.RequestCount).IsEqualTo(initial);
        cache.Change(ChangeFirstLength + 1, 1, 1);
        FormatOnce(formatter, source, cache);

        await Assert.That(source.RequestCount).IsEqualTo(initial + ChangeLaterRuns);
        cache.Change(0, 1, 0);
        FormatOnce(formatter, source, cache);

        await Assert.That(source.RequestCount).IsEqualTo(initial + ChangeLaterRuns + ChangeRunCount);
        cache.Change(int.MaxValue, 1, 1);
        cache.Change(-1, 1, 1);
        FormatOnce(formatter, source, cache);

        await Assert.That(source.RequestCount).IsEqualTo(initial + ChangeLaterRuns + ChangeRunCount);
    }

    /// <summary>Formats the first line of a source once and disposes it.</summary>
    /// <param name="formatter">The formatter.</param>
    /// <param name="source">The text source.</param>
    /// <param name="cache">The run cache.</param>
    private static void FormatOnce(TextFormatter formatter, TextSource source, TextRunCache cache)
    {
        using var line = formatter.FormatLine(source, 0, WideParagraph, new LineParagraph(), null, cache);
    }
}
