// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the collapsing of overflowing lines.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The symbol the collapsing tests use, a character the test font has.</summary>
    private const string CollapseSymbol = "B";

    /// <summary>The characters of the first word and the start of the second word of <see cref="Words"/>.</summary>
    private const string CollapseCharacters = "AAA BB";

    /// <summary>The first word of <see cref="Words"/>, which is what a word ellipsis keeps.</summary>
    private const string CollapseWord = "AAA";

    /// <summary>The first word of <see cref="Words"/> with the space that follows it.</summary>
    private const string CollapseWordAndSpace = "AAA ";

    /// <summary>The fraction of the symbol width that is left of its middle.</summary>
    private const double CollapseHalf = 0.5;

    /// <summary>The fraction of the symbol width that is a quarter of it.</summary>
    private const double CollapseQuarter = 0.25;

    /// <summary>The indent of the collapsing test with an indented first line.</summary>
    private const double CollapseIndent = 4;

    /// <summary>A line that fits its paragraph is returned as it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapseReturnsTheSameLineWhenItDoesNotOverflow()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var collapsed = line.Collapse(Ellipsis(1, TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed).IsSameReferenceAs(line);
        await Assert.That(collapsed.HasCollapsed).IsFalse();
        await Assert.That(collapsed.GetTextCollapsedRanges()).IsNull();
    }

    /// <summary>A line that is not wider than the requested width is returned as it is, and an empty list is refused only when collapsing is needed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapseReturnsTheSameLineWhenTheWidthIsLargeEnough()
    {
        using var line = FormatOverflowingWords();
        await Assert.That(line.HasOverflowed).IsTrue();
        var collapsed = line.Collapse(Ellipsis(WideParagraph, TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed).IsSameReferenceAs(line);
        await Assert.That(() => line.Collapse()).Throws<ArgumentNullException>();
        await Assert.That(() => line.Collapse(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A character ellipsis keeps as many characters as fit before the symbol and reports the rest as one collapsed range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterEllipsisKeepsTheCharactersThatFit()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        var symbol = LineAdvance(CollapseSymbol);
        await Assert.That(collapsed).IsNotSameReferenceAs(line);
        await Assert.That(collapsed.HasCollapsed).IsTrue();
        await Assert.That(collapsed.HasOverflowed).IsFalse();
        await Assert.That(collapsed.Width).IsEqualTo(LineAdvance(CollapseCharacters) + symbol).Within(LineTolerance);
        await Assert.That(collapsed.Length).IsEqualTo(line.Length);
        await Assert.That(collapsed.NewlineLength).IsEqualTo(0);
        await Assert.That(collapsed.Height).IsEqualTo(line.Height).Within(LineTolerance);
        await Assert.That(collapsed.Baseline).IsEqualTo(line.Baseline).Within(LineTolerance);
        await Assert.That(collapsed.GetTextLineBreak()).IsNull();
        var ranges = collapsed.GetTextCollapsedRanges()!;
        await Assert.That(ranges.Count).IsEqualTo(1);
        await Assert.That(ranges[0].TextSourceCharacterIndex).IsEqualTo(CollapseCharacters.Length);
        await Assert.That(ranges[0].Length).IsEqualTo(line.Length - CollapseCharacters.Length);
        await Assert.That(ranges[0].Width).IsEqualTo(line.Width - collapsed.Width).Within(LineTolerance);
        await Assert.That(line.HasCollapsed).IsFalse();
    }

    /// <summary>A word ellipsis keeps whole words and lets the space after the last one hang under the symbol.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordEllipsisKeepsWholeWords()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingWord));
        await Assert.That(collapsed.HasCollapsed).IsTrue();
        await Assert.That(collapsed.Width).IsEqualTo(CollapseWidthFor(CollapseWord)).Within(LineTolerance);
        await Assert.That(collapsed.WidthIncludingTrailingWhitespace).IsEqualTo(CollapseWidthFor(CollapseWord) + LineAdvance(" ")).Within(LineTolerance);
        await Assert.That(collapsed.TrailingWhitespaceLength).IsEqualTo(1);
        var range = collapsed.GetTextCollapsedRanges()![0];
        await Assert.That(range.TextSourceCharacterIndex).IsEqualTo(CollapseWordAndSpace.Length);
        await Assert.That(range.Length).IsEqualTo(line.Length - CollapseWordAndSpace.Length);
        await Assert.That(collapsed.Length).IsEqualTo(line.Length);
    }

    /// <summary>A custom symbol and a symbol-less collapse behave like the ellipsis: the symbol width is taken from the constraint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomCollapsingPropertiesUseTheirSymbolAndStyle()
    {
        using var line = FormatOverflowingWords();
        using var withSymbol = line.Collapse(new CollapseProperties(CollapseWidthFor(CollapseWord), new TextCharacters("DD", new LineRun()), TextCollapsingStyle.TrailingCharacter));
        var dots = LineAdvance("DD");
        var kept = (int)Math.Floor(((CollapseWidthFor(CollapseWord) - dots) / LineAdvance("A")) + LineTolerance);
        await Assert.That(withSymbol.Width).IsEqualTo(LineAdvance(Words[..kept]) + dots).Within(LineTolerance);
        using var withoutSymbol = line.Collapse(new CollapseProperties(LineAdvance(CollapseWord), null, TextCollapsingStyle.TrailingCharacter));
        await Assert.That(withoutSymbol.HasCollapsed).IsTrue();
        await Assert.That(withoutSymbol.Width).IsEqualTo(LineAdvance(CollapseWord)).Within(LineTolerance);
        await Assert.That(withoutSymbol.GetTextCollapsedRanges()![0].TextSourceCharacterIndex).IsEqualTo(CollapseWordAndSpace.Length);
    }

    /// <summary>When the symbol leaves no room, the collapsed line holds only the symbol and answers hit tests with its first position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapsedLineWithoutRoomHoldsOnlyTheSymbol()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(LineAdvance(CollapseSymbol) * CollapseHalf, TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed.HasCollapsed).IsTrue();
        await Assert.That(collapsed.Width).IsEqualTo(LineAdvance(CollapseSymbol)).Within(LineTolerance);
        await Assert.That(collapsed.Start).IsEqualTo(0.0);
        await Assert.That(collapsed.Length).IsEqualTo(line.Length);
        var range = collapsed.GetTextCollapsedRanges()![0];
        await Assert.That(range.TextSourceCharacterIndex).IsEqualTo(0);
        await Assert.That(range.Length).IsEqualTo(line.Length);
        await Assert.That(collapsed.GetCharacterHitFromDistance(WideParagraph)).IsEqualTo(new(0, 0));
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(0, line.Length))).IsEqualTo(0.0);
        var glyphs = DrawnGlyphs(collapsed);
        await Assert.That(glyphs.Count).IsEqualTo(1);
        await AssertInside(glyphs[0], OriginX, OriginX + LineAdvance(CollapseSymbol));
    }

    /// <summary>Hit testing treats the symbol as the collapsed range: its left part is the start of the range and its right part the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingMapsTheSymbolToTheCollapsedRange()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        var range = collapsed.GetTextCollapsedRanges()![0];
        var symbol = LineAdvance(CollapseSymbol);
        var start = LineAdvance(CollapseCharacters);
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(range.TextSourceCharacterIndex, 0))).IsEqualTo(start).Within(LineTolerance);
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(range.TextSourceCharacterIndex, range.Length))).IsEqualTo(start + symbol).Within(LineTolerance);
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(range.TextSourceCharacterIndex + 1, 0))).IsEqualTo(start).Within(LineTolerance);
        await Assert.That(collapsed.GetDistanceFromCharacterHit(new(range.TextSourceCharacterIndex + range.Length, 0))).IsEqualTo(start + symbol).Within(LineTolerance);
        await Assert.That(collapsed.GetCharacterHitFromDistance(start + (symbol * CollapseQuarter))).IsEqualTo(new(range.TextSourceCharacterIndex, 0));
        await Assert.That(collapsed.GetCharacterHitFromDistance(start + (symbol * (1 - CollapseQuarter)))).IsEqualTo(new(range.TextSourceCharacterIndex, range.Length));
        await Assert.That(collapsed.GetCharacterHitFromDistance(WideParagraph)).IsEqualTo(new(range.TextSourceCharacterIndex, range.Length));
        await Assert.That(collapsed.GetCharacterHitFromDistance(LineAdvance("A") * CollapseQuarter)).IsEqualTo(new(0, 0));
    }

    /// <summary>Caret navigation moves over the collapsed range as one caret stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretNavigationTreatsTheCollapsedRangeAsOneStop()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        var range = collapsed.GetTextCollapsedRanges()![0];
        var last = range.TextSourceCharacterIndex - 1;
        var onRange = collapsed.GetNextCaretCharacterHit(new(last, 0));
        await Assert.That(onRange).IsEqualTo(new(last, 1));
        var atEnd = collapsed.GetNextCaretCharacterHit(onRange);
        await Assert.That(atEnd).IsEqualTo(new(range.TextSourceCharacterIndex, range.Length));
        await Assert.That(collapsed.GetNextCaretCharacterHit(atEnd)).IsEqualTo(atEnd);
        await Assert.That(collapsed.GetPreviousCaretCharacterHit(atEnd)).IsEqualTo(new(range.TextSourceCharacterIndex, 0));
        await Assert.That(collapsed.GetBackspaceCaretCharacterHit(new(range.TextSourceCharacterIndex, 0))).IsEqualTo(new(last, 0));
    }

    /// <summary>Text bounds exclude the collapsed text and add the symbol when more than half of the range is selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoundsAddTheSymbolForASelectedRange()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        var symbol = LineAdvance(CollapseSymbol);
        var start = LineAdvance(CollapseCharacters);
        var all = collapsed.GetTextBounds(0, line.Length);
        await Assert.That(all.Count).IsEqualTo(PairLength);
        await Assert.That(all[0].Rectangle.Width).IsEqualTo(start).Within(LineTolerance);
        await Assert.That(all[1].Rectangle.X).IsEqualTo(start).Within(LineTolerance);
        await Assert.That(all[1].Rectangle.Width).IsEqualTo(symbol).Within(LineTolerance);
        await Assert.That(all[1].Rectangle.Height).IsEqualTo(collapsed.Height).Within(LineTolerance);
        await Assert.That(all[1].TextRunBounds).IsNull();
        var kept = collapsed.GetTextBounds(0, CollapseCharacters.Length);
        await Assert.That(kept.Count).IsEqualTo(1);
    }

    /// <summary>The collapsed line draws its content and then the symbol right after the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingPlacesTheSymbolAfterTheContent()
    {
        using var line = FormatOverflowingWords();
        using var collapsed = line.Collapse(Ellipsis(CollapseWidthFor(CollapseCharacters), TextCollapsingStyle.TrailingCharacter));
        var glyphs = DrawnGlyphs(collapsed);
        var content = LineAdvance(CollapseCharacters);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        await AssertInside(glyphs[0], OriginX, OriginX + content);
        await AssertInside(glyphs[1], OriginX + content, OriginX + content + LineAdvance(CollapseSymbol));
        await Assert.That(glyphs[1].Geometry!.Bounds.Bottom).IsLessThanOrEqualTo(OriginY + collapsed.Baseline + GeometryTolerance);
    }

    /// <summary>Alignment and indentation apply to the collapsed width, and the symbol width counts in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapsedLineIsAlignedWithItsSymbol()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        var paragraph = new LineParagraph { Wrapping = TextWrapping.NoWrap, Alignment = TextAlignment.Right, FirstIndent = CollapseIndent };
        using var line = FormatTextLine(source, 0, TwoWords, paragraph);
        var constraint = CollapseIndent + CollapseWidthFor(CollapseCharacters);
        using var collapsed = line.Collapse(Ellipsis(constraint, TextCollapsingStyle.TrailingCharacter));
        await Assert.That(collapsed.Width).IsEqualTo(constraint).Within(LineTolerance);
        await Assert.That(collapsed.Start).IsEqualTo(TwoWords - collapsed.Width).Within(LineTolerance);
    }

    /// <summary>The ellipsis classes of the framework collapse an overflowing line and report one collapsed range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkEllipsisClassesCollapseOverflowingLines()
    {
        using var line = FormatOverflowingWords();
        using var character = line.Collapse(new TextTrailingCharacterEllipsis(LineAdvance(CollapseCharacters), new LineRun()));
        using var word = line.Collapse(new TextTrailingWordEllipsis(LineAdvance(CollapseCharacters), new LineRun()));
        foreach (var collapsed in new[] { character, word })
        {
            await Assert.That(collapsed.HasCollapsed).IsTrue();
            await Assert.That(collapsed.HasOverflowed).IsFalse();
            await Assert.That(collapsed.Width).IsLessThan(line.Width);
            await Assert.That(collapsed.GetTextCollapsedRanges()!.Count).IsEqualTo(1);
            await Assert.That(collapsed.Length).IsEqualTo(line.Length);
        }
    }

    /// <summary>Formats the three words of <see cref="Words"/> in one line that does not wrap and so overflows.</summary>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <returns>The overflowing line.</returns>
    private static TextLine FormatOverflowingWords(LineParagraph? paragraph = null)
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        return FormatTextLine(source, 0, TwoWords, paragraph ?? new() { Wrapping = TextWrapping.NoWrap });
    }

    /// <summary>Gets the width a collapsed line needs for some text and the ellipsis symbol.</summary>
    /// <param name="text">The text that is kept.</param>
    /// <returns>The collapsing width.</returns>
    private static double CollapseWidthFor(string text) => LineAdvance(text) + LineAdvance(CollapseSymbol);

    /// <summary>Creates collapsing properties with the symbol of the tests.</summary>
    /// <param name="width">The width.</param>
    /// <param name="style">The style.</param>
    /// <returns>The collapsing properties.</returns>
    private static CollapseProperties Ellipsis(double width, TextCollapsingStyle style) => new(width, new TextCharacters(CollapseSymbol, new LineRun()), style);

    /// <summary>Collapsing properties of the tests.</summary>
    /// <param name="width">The width.</param>
    /// <param name="symbol">The symbol, or null.</param>
    /// <param name="style">The style.</param>
    private sealed class CollapseProperties(double width, TextRun? symbol, TextCollapsingStyle style) : TextCollapsingProperties
    {
        /// <inheritdoc/>
        public override double Width => width;

        /// <inheritdoc/>
        public override TextRun Symbol => symbol!;

        /// <inheritdoc/>
        public override TextCollapsingStyle Style => style;
    }
}
