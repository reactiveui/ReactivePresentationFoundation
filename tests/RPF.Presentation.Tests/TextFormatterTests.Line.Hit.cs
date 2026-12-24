// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks hit testing, caret navigation, text bounds and glyph runs of lines that hold text.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Text with a right-to-left run between two left-to-right letters.</summary>
    private const string Mixed = "A\x05D0\x05D1B";

    /// <summary>A quarter of an advance.</summary>
    private const double Quarter = 0.25;

    /// <summary>Three quarters of an advance.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>One and a quarter advances.</summary>
    private const double FiveQuarters = 1.25;

    /// <summary>The index of the third letter of <see cref="Abc"/>.</summary>
    private const int ThirdLetter = 2;

    /// <summary>The number of characters of a surrogate pair.</summary>
    private const int PairLength = 2;

    /// <summary>Hit testing returns the nearest edge of the character under a distance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingReturnsTheNearestCharacterEdge()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var advance = LineAdvance("A");
        await Assert.That(line.GetCharacterHitFromDistance(-1)).IsEqualTo(new(0, 0));
        await Assert.That(line.GetCharacterHitFromDistance(advance * Quarter)).IsEqualTo(new(0, 0));
        await Assert.That(line.GetCharacterHitFromDistance(advance * ThreeQuarters)).IsEqualTo(new(0, 1));
        await Assert.That(line.GetCharacterHitFromDistance(advance * FiveQuarters)).IsEqualTo(new(1, 0));
        await Assert.That(line.GetCharacterHitFromDistance(WideParagraph)).IsEqualTo(new(ThirdLetter, 1));
    }

    /// <summary>Distances follow the leading and trailing edges of characters, and the end of the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistancesFollowCharacterEdges()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var advance = LineAdvance("A");
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(0.0);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 1))).IsEqualTo(advance).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(advance).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(ThirdLetter, 1))).IsEqualTo(LineAdvance(Abc)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(Abc.Length, 0))).IsEqualTo(LineAdvance(Abc)).Within(LineTolerance);
    }

    /// <summary>Caret navigation moves between the edges of characters and stops before the newline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretNavigationStepsThroughCharacters()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(1, 1));
        await Assert.That(line.GetNextCaretCharacterHit(new(ThirdLetter, 1))).IsEqualTo(new(ThirdLetter, 1));
        await Assert.That(line.GetPreviousCaretCharacterHit(new(ThirdLetter, 1))).IsEqualTo(new(ThirdLetter, 0));
        await Assert.That(line.GetPreviousCaretCharacterHit(new(1, 0))).IsEqualTo(new(0, 0));
        await Assert.That(line.GetPreviousCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 0));
        await Assert.That(line.GetBackspaceCaretCharacterHit(new(1, 0))).IsEqualTo(new(0, 0));
        await Assert.That(line.GetPreviousCaretCharacterHit(new(Abc.Length, 0))).IsEqualTo(new(ThirdLetter, 0));
    }

    /// <summary>A caret hit outside the line and an empty range are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutOfRangeArgumentsAreRejected()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(() => line.GetDistanceFromCharacterHit(new(-1, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => line.GetDistanceFromCharacterHit(new(Abc.Length + EndLength + 1, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => line.GetTextBounds(0, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A hidden run has no width and the caret skips it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretSkipsHiddenRuns()
    {
        var source = new ScriptSource().Add("A", new LineRun()).Add(new TextHidden(HiddenLength)).Add("B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        const int afterHidden = 1 + HiddenLength;
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(afterHidden, 1));
        await Assert.That(line.GetPreviousCaretCharacterHit(new(afterHidden, 0))).IsEqualTo(new(0, 0));
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(afterHidden, 0))).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
    }

    /// <summary>A surrogate pair is one caret stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurrogatePairsAreOneCaretStop()
    {
        var source = new ScriptSource().Add("A\U0001F600B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(1, PairLength));
        await Assert.That(line.GetNextCaretCharacterHit(new(1, PairLength))).IsEqualTo(new(1 + PairLength, 1));
        await Assert.That(line.GetCharacterHitFromDistance(LineAdvance("A") + 1)).IsEqualTo(new(1, 0));
    }

    /// <summary>Interior continuation characters follow the advance of the base without creating another caret stop.</summary>
    /// <param name="cluster">The source cluster containing the hit.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("A\u0301")]
    [Arguments("A\u0301\u0302")]
    [Arguments("\U0001F600")]
    [Arguments("A\u200C")]
    public async Task ClusterContinuationUsesTrailingDistance(string cluster)
    {
        var source = new ScriptSource().Add($"{cluster}B", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var edge = line.GetDistanceFromCharacterHit(new(0, cluster.Length));
        for (var index = 1; index < cluster.Length; index++)
        {
            await Assert.That(line.GetDistanceFromCharacterHit(new(index, 0))).IsEqualTo(edge);
        }
    }

    /// <summary>A paragraph terminator follows the visual line even when the last run is reversed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphEndAfterReversedRunUsesLineWidth()
    {
        var source = new ScriptSource().Add(Hebrew, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.GetDistanceFromCharacterHit(new(Hebrew.Length, 0))).IsEqualTo(line.Width);
        await Assert.That(line.GetDistanceFromCharacterHit(new(Hebrew.Length, 1))).IsEqualTo(line.Width);
    }

    /// <summary>Text bounds cover the range and report the runs inside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoundsCoverTheRange()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var bounds = line.GetTextBounds(1, PairLength);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle.X).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
        await Assert.That(bounds[0].Rectangle.Width).IsEqualTo(LineAdvance("BC")).Within(LineTolerance);
        await Assert.That(bounds[0].Rectangle.Height).IsEqualTo(line.Height).Within(LineTolerance);
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(bounds[0].TextRunBounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].TextRunBounds[0].TextSourceCharacterIndex).IsEqualTo(1);
        await Assert.That(bounds[0].TextRunBounds[0].Length).IsEqualTo(PairLength);
        var reversed = line.GetTextBounds(ThirdLetter + 1, -PairLength - 1);
        await Assert.That(reversed[0].Rectangle.Width).IsEqualTo(LineAdvance(Abc)).Within(LineTolerance);
    }

    /// <summary>A right-to-left run is reordered: its bounds are reported right to left and its edges swap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftRunsAreReorderedForHitTestingAndBounds()
    {
        var source = new ScriptSource().Add(Mixed, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var letter = LineAdvance("A");
        var run = letter * PairLength;
        var bounds = line.GetTextBounds(1, PairLength);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(bounds[0].Rectangle.X).IsEqualTo(letter).Within(LineTolerance);
        await Assert.That(bounds[0].Rectangle.Width).IsEqualTo(run).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(letter + run - (1 / LineIdeal)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairLength, 1))).IsEqualTo(letter - (1 / LineIdeal)).Within(LineTolerance);
        await Assert.That(line.GetCharacterHitFromDistance(letter + (letter * Quarter))).IsEqualTo(new(PairLength, 1));
        var split = line.GetTextBounds(0, PairLength);
        await Assert.That(split.Count).IsEqualTo(PairLength);
    }

    /// <summary>One indexed glyph run is produced for each shaped text segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexedGlyphRunsFollowTheSegments()
    {
        var source = new ScriptSource().Add("AB", new LineRun()).Add("CD", new LineRun { Size = ModifiedEm }).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs.Count).IsEqualTo(PairLength);
        await Assert.That(runs[0].TextSourceCharacterIndex).IsEqualTo(0);
        await Assert.That(runs[1].TextSourceCharacterIndex).IsEqualTo(PairLength);
        await Assert.That(runs[1].TextSourceLength).IsEqualTo(PairLength);
        await Assert.That(runs[1].GlyphRun.FontRenderingEmSize).IsEqualTo(ModifiedEm);
        await Assert.That(runs[0].GlyphRun.GlyphIndices.Count).IsEqualTo(PairLength);
        await Assert.That(runs[0].GlyphRun.AdvanceWidths[0]).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
    }

    /// <summary>A disposed line rejects further queries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposedLinesRejectQueries()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        var line = FormatTextLine(source, 0, WideParagraph, new());
        line.Dispose();
        await Assert.That(() => line.GetCharacterHitFromDistance(0)).Throws<ObjectDisposedException>();
    }
}
