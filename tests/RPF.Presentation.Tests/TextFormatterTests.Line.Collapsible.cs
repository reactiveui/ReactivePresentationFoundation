// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lines that collapse without overflowing, and the run properties and runs that the formatter treats as WPF does.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The hinting em size that differs from the rendering size of the line tests.</summary>
    private const double OtherHintingSize = 24;

    /// <summary>The number of characters of text before and after the hidden run of the limit test.</summary>
    private const int HiddenLimitText = 9000;

    /// <summary>The length of the hidden run in the middle of the text of the limit test.</summary>
    private const int HiddenLimitLength = 1_000_000;

    /// <summary>A line of a paragraph that is always collapsible is collapsed to a narrower width although it did not overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlwaysCollapsibleLineCollapsesWithoutOverflowing()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new() { Collapsible = true });
        await Assert.That(line.HasOverflowed).IsFalse();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed).IsNotSameReferenceAs(line);
        await Assert.That(collapsed.HasCollapsed).IsTrue();
        await Assert.That(collapsed.Width).IsEqualTo(LineAdvance(CollapseCharacters) + LineAdvance(CollapseSymbol)).Within(LineTolerance);
        await Assert.That(collapsed.GetTextCollapsedRanges()![0].TextSourceCharacterIndex).IsEqualTo(CollapseCharacters.Length);
        await Assert.That(collapsed.Length).IsEqualTo(line.Length);
    }

    /// <summary>A line that is not wider than the width of the collapsing properties is returned as it is, collapsible or not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlwaysCollapsibleLineThatFitsIsReturned()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new() { Collapsible = true });
        await Assert.That(line.Collapse(Ellipsis(WideParagraph, TextCollapsingStyle.TrailingCharacter))).IsSameReferenceAs(line);
    }

    /// <summary>A line of a paragraph that is not collapsible is returned as it is when it did not overflow, however narrow the width is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineThatIsNotCollapsibleStaysWhole()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter))).IsSameReferenceAs(line);
    }

    /// <summary>A paragraph with a tab stop that has a leader keeps the state of its full lines, so they collapse without overflowing, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabLeaderStopKeepsTheLineCollapsible()
    {
        var tabbed = new ScriptSource().Add("AAA\tBBB CCC", new LineRun()).End();
        var stops = new List<TextTabProperties> { new(TextTabAlignment.Left, LineAdvance("A") * LeaderStopLetters, LeaderCharacter, 0) };
        using var line = FormatTextLine(tabbed, 0, WideParagraph, new() { Stops = stops });
        await Assert.That(line.HasOverflowed).IsFalse();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed.HasCollapsed).IsTrue();
        var plain = new List<TextTabProperties> { new(TextTabAlignment.Left, LineAdvance("A") * LeaderStopLetters, 0, 0) };
        using var withoutLeader = FormatTextLine(tabbed, 0, WideParagraph, new() { Stops = plain });
        await Assert.That(withoutLeader.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter))).IsSameReferenceAs(withoutLeader);
        var words = new ScriptSource().Add(Words, new LineRun()).End();
        using var simple = FormatTextLine(words, 0, WideParagraph, new() { Stops = stops });
        await Assert.That(simple.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter))).IsSameReferenceAs(simple);
    }

    /// <summary>The hinting size of the run properties does not change the metrics, the glyph runs or the extent of a line, as in WPF where it is not used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HintingSizeDoesNotChangeTheLine()
    {
        var plain = new ScriptSource().Add(Words, new LineRun()).End();
        var hinted = new ScriptSource().Add(Words, new LineRun { Hinting = OtherHintingSize }).End();
        using var expected = FormatTextLine(plain, 0, WideParagraph, new());
        using var actual = FormatTextLine(hinted, 0, WideParagraph, new() { Run = new LineRun { Hinting = OtherHintingSize } });
        await Assert.That(actual.Width).IsEqualTo(expected.Width);
        await Assert.That(actual.Height).IsEqualTo(expected.Height);
        await Assert.That(actual.Baseline).IsEqualTo(expected.Baseline);
        await Assert.That(actual.Extent).IsEqualTo(expected.Extent);
        var expectedRuns = new List<IndexedGlyphRun>(expected.GetIndexedGlyphRuns());
        var actualRuns = new List<IndexedGlyphRun>(actual.GetIndexedGlyphRuns());
        await Assert.That(actualRuns.Count).IsEqualTo(expectedRuns.Count);
        for (var index = 0; index < expectedRuns.Count; index++)
        {
            await Assert.That(actualRuns[index].GlyphRun.FontRenderingEmSize).IsEqualTo(expectedRuns[index].GlyphRun.FontRenderingEmSize);
            await Assert.That(actualRuns[index].GlyphRun.AdvanceWidths.Count).IsEqualTo(expectedRuns[index].GlyphRun.AdvanceWidths.Count);
        }
    }

    /// <summary>Justification only widens the spaces: a wrapped line without a space keeps its natural width, so nothing is inserted between letters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustificationDoesNotExpandBetweenLetters()
    {
        var source = new ScriptSource().Add(LongWord, new LineRun()).End();
        using var line = FormatTextLine(source, 0, FourLetters, new() { Alignment = TextAlignment.Justify });
        await Assert.That(line.Length).IsEqualTo(FitLetters.Length);
        await Assert.That(line.Width).IsEqualTo(LineAdvance(FitLetters)).Within(LineTolerance);
        await Assert.That(line.Start).IsEqualTo(0.0);
    }

    /// <summary>A hidden run in the middle of a long text does not count towards the 9600 characters of a line, and its length is part of the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenRunInsideTextDoesNotCountTowardsTheLimit()
    {
        var text = new string('A', HiddenLimitText);
        var source = new ScriptSource()
            .Add(text, new LineRun())
            .Add(new TextHidden(HiddenLimitLength))
            .Add(text, new LineRun())
            .End();
        using var line = FormatTextLine(source, 0, UnboundedParagraph, new() { Wrapping = TextWrapping.NoWrap });
        await Assert.That(line.Length).IsEqualTo(HiddenLimitLength + LineCharacterLimit);
        await Assert.That(line.Width).IsEqualTo(LineAdvance("A") * LineCharacterLimit).Within(LineTolerance);
    }
}
