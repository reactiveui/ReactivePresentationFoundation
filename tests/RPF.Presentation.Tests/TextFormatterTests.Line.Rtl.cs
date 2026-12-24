// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the coordinates of right-to-left paragraphs, which are measured from the start edge of the paragraph in the direction of the text flow.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Three Hebrew letters, which the test font does not map: each takes the advance of a mapped letter.</summary>
    private const string Hebrew = "\x05D0\x05D1\x05D2";

    /// <summary>A Hebrew word, a Latin word and a Hebrew word.</summary>
    private const string BidiMixed = "\x05D0\x05D1AB\x05D2\x05D3";

    /// <summary>Two Latin letters that have glyphs without composite outlines.</summary>
    private const string Latin = "AB";

    /// <summary>The width of the right-to-left paragraph tests.</summary>
    private const double RtlParagraph = 100;

    /// <summary>The number of Latin letters in <see cref="BidiMixed"/>.</summary>
    private const int LatinLetters = 2;

    /// <summary>Distances, the start and the width of a right-to-left line are measured from the start edge of the paragraph in the direction of the text flow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftLineIsMeasuredInTheDirectionOfTheFlow()
    {
        var source = new ScriptSource().Add(Hebrew, new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph());
        var letter = LineAdvance("A");
        await Assert.That(line.Start).IsEqualTo(0.0);
        await Assert.That(line.Width).IsEqualTo(letter * Hebrew.Length).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(0.0).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(letter).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(Hebrew.Length - 1, 1))).IsEqualTo(letter * Hebrew.Length).Within(LineTolerance);
        await Assert.That(line.GetCharacterHitFromDistance(letter * Quarter)).IsEqualTo(new(0, 0));
        await Assert.That(line.GetCharacterHitFromDistance(letter * (1 + Quarter))).IsEqualTo(new(1, 0));
        await Assert.That(line.GetCharacterHitFromDistance(letter * (1 + ThreeQuarters))).IsEqualTo(new(1, 1));
        var bounds = line.GetTextBounds(0, 1);
        await Assert.That(bounds[0].Rectangle.X).IsEqualTo(0.0).Within(LineTolerance);
        await Assert.That(bounds[0].Rectangle.Width).IsEqualTo(letter).Within(LineTolerance);
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
    }

    /// <summary>Left alignment of a right-to-left paragraph puts the line at its start edge and right alignment at its end edge: the alignments do not swap.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="fraction">The fraction of the free width before the line, measured from the start edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextAlignment.Left, 0.0)]
    [Arguments(TextAlignment.Right, 1.0)]
    [Arguments(TextAlignment.Center, 0.5)]
    public async Task AlignmentsDoNotSwapInRightToLeftParagraphs(TextAlignment alignment, double fraction)
    {
        var source = new ScriptSource().Add(Hebrew, new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph(alignment));
        var free = RtlParagraph - (LineAdvance("A") * Hebrew.Length);
        await Assert.That(line.Start).IsEqualTo(free * fraction).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(free * fraction).Within(LineTolerance);
    }

    /// <summary>Left-to-right text in a right-to-left paragraph is placed from the right edge of the paragraph, and the alignments do not swap when drawing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatinTextInARightToLeftParagraphIsDrawnFromTheRightEdge()
    {
        var source = new ScriptSource().Add(Latin, new LineRun()).End();
        var width = LineAdvance(Latin);
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph());
        var glyphs = DrawnGlyphs(line);
        await Assert.That(glyphs.Count).IsEqualTo(1);
        await AssertInside(glyphs[0], OriginX + RtlParagraph - width, OriginX + RtlParagraph);
        var inked = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(inked[0].GlyphRun.BaselineOrigin.X).IsEqualTo(RtlParagraph - width).Within(GeometryTolerance);
        using var right = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph(TextAlignment.Right));
        await AssertInside(DrawnGlyphs(right)[0], OriginX, OriginX + width);
        await Assert.That(right.Start).IsEqualTo(RtlParagraph - width).Within(LineTolerance);
    }

    /// <summary>Latin text inside a right-to-left paragraph keeps its own direction: carets move against the flow inside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatinRunInARightToLeftParagraphIsReversedInTheFlow()
    {
        var source = new ScriptSource().Add(BidiMixed, new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph());
        var letter = LineAdvance("A");
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairLength, 0))).IsEqualTo((letter * (PairLength + LatinLetters)) - (1 / LineIdeal)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairLength, 1))).IsEqualTo((letter * (PairLength + 1)) - (1 / LineIdeal)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairLength + 1, 0))).IsEqualTo((letter * (PairLength + 1)) - (1 / LineIdeal)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(PairLength + 1, 1))).IsEqualTo((letter * PairLength) - (1 / LineIdeal)).Within(LineTolerance);
        var bounds = line.GetTextBounds(PairLength, LatinLetters);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle.X).IsEqualTo(letter * PairLength).Within(LineTolerance);
        await Assert.That(bounds[0].Rectangle.Width).IsEqualTo(letter * LatinLetters).Within(LineTolerance);
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(line.GetCharacterHitFromDistance((letter * PairLength) + (letter * Quarter))).IsEqualTo(new(PairLength + 1, 1));
    }

    /// <summary>The trailing white space of a right-to-left line is at the end of the flow and does not count in the width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrailingSpacesOfARightToLeftLineAreAtTheEndOfTheFlow()
    {
        var source = new ScriptSource().Add($"{Hebrew}  ", new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph());
        var letter = LineAdvance("A");
        await Assert.That(line.Width).IsEqualTo(letter * Hebrew.Length).Within(LineTolerance);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo((letter * Hebrew.Length) + LineAdvance("  ")).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(Hebrew.Length, 0))).IsEqualTo(letter * Hebrew.Length).Within(LineTolerance);
    }

    /// <summary>A collapsed right-to-left line puts the symbol at the end of the flow, which is the left side of the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapsedRightToLeftLineEndsWithTheSymbol()
    {
        var source = new ScriptSource().Add($"{Latin}{Latin}", new LineRun()).End();
        var paragraph = new LineParagraph { Direction = FlowDirection.RightToLeft, Wrapping = TextWrapping.NoWrap };
        using var line = FormatTextLine(source, 0, LineAdvance(Latin), paragraph);
        await Assert.That(line.HasOverflowed).IsTrue();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(Latin), TextCollapsingStyle.TrailingCharacter));
        var content = LineAdvance(Latin);
        var symbol = LineAdvance(CollapseSymbol);
        await Assert.That(collapsed.Width).IsEqualTo(content + symbol).Within(LineTolerance);
        var glyphs = DrawnGlyphs(collapsed);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        await AssertInside(glyphs[0], OriginX, OriginX + content);
        await AssertInside(glyphs[1], OriginX - symbol, OriginX);
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(Latin.Length, 0))).IsEqualTo(content).Within(LineTolerance);
        await Assert.That(collapsed.GetTextBounds(0, Latin.Length * PairLength)[^1].FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(symbol).IsGreaterThan(0.0);
    }

    /// <summary>Overhangs of a right-to-left line are computed from the end edges of the line in the flow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverhangsOfARightToLeftLineAreRelativeToTheFlow()
    {
        var source = new ScriptSource().Add(Latin, new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, RightToLeftParagraph());
        await Assert.That(line.Extent).IsGreaterThan(0.0);
        await Assert.That(line.OverhangLeading + line.OverhangTrailing).IsLessThan(line.Width);
        await Assert.That(line.OverhangLeading).IsGreaterThanOrEqualTo(-GeometryTolerance);
    }

    /// <summary>WPF offsets both edges of runs opposing the paragraph flow by one ideal unit.</summary>
    /// <param name="direction">The paragraph flow.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FlowDirection.LeftToRight)]
    [Arguments(FlowDirection.RightToLeft)]
    public async Task ReverseRunDistancesPrecedeTheirVisualEdges(FlowDirection direction)
    {
        var reverse = direction == FlowDirection.LeftToRight ? Hebrew : Latin;
        var forward = direction == FlowDirection.LeftToRight ? Latin : Hebrew;
        var text = forward + reverse + forward;
        var source = new ScriptSource().Add(text, new LineRun()).End();
        using var line = FormatTextLine(source, 0, RtlParagraph, new LineParagraph { Direction = direction });
        var start = forward.Length * LineAdvance("A");
        var end = start + (reverse.Length * LineAdvance("A"));
        for (var index = 0; index < reverse.Length; index++)
        {
            await Assert.That(line.GetDistanceFromCharacterHit(new(forward.Length + index, 0)))
                .IsEqualTo(end - (index * LineAdvance("A")) - (1 / LineIdeal)).Within(LineTolerance);
            await Assert.That(line.GetDistanceFromCharacterHit(new(forward.Length + index, 1)))
                .IsEqualTo(end - ((index + 1) * LineAdvance("A")) - (1 / LineIdeal)).Within(LineTolerance);
        }

        await Assert.That(line.GetDistanceFromCharacterHit(new(text.Length, 0)))
            .IsEqualTo(line.Width).Within(LineTolerance);
    }

    /// <summary>Creates a right-to-left paragraph.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The paragraph properties.</returns>
    private static LineParagraph RightToLeftParagraph(TextAlignment alignment = TextAlignment.Left) => new() { Direction = FlowDirection.RightToLeft, Alignment = alignment };
}
