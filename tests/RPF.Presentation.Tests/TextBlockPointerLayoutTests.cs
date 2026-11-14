// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the positions inside a text block answer line queries from the lines the text block laid out.</summary>
[NotInParallel]
public sealed class TextBlockPointerLayoutTests
{
    /// <summary>The font size, which is also the width and the height of every character.</summary>
    private const double FontSize = 10;

    /// <summary>A width that fits one word of the wrapped text, but not two.</summary>
    private const double OneWordWidth = 50;

    /// <summary>The width of one word of the wrapped text.</summary>
    private const double WordWidth = 30;

    /// <summary>Three words that wrap into three lines.</summary>
    private const string ThreeWords = "aaa bbb ccc";

    /// <summary>The distance to the next line.</summary>
    private const int OneLine = 1;

    /// <summary>The distance between the first and the last of three lines.</summary>
    private const int TwoLines = 2;

    /// <summary>A distance no text of these tests has lines for.</summary>
    private const int BeyondLines = 10;

    /// <summary>The padding on the left of the padded text block.</summary>
    private const double LeftPadding = 5;

    /// <summary>The padding above the padded text block.</summary>
    private const double TopPadding = 7;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies positions of a text block that was not arranged have no geometry and move to no line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutLayoutPositionsHaveNoLines()
    {
        var block = new TextBlock { Text = ThreeWords, FontSize = FontSize, TextWrapping = TextWrapping.WrapWithOverflow };
        var start = block.ContentStart;

        var result = start.GetLineStartPosition(0, out var actualCount);

        await Assert.That(start.HasValidLayout).IsFalse();
        await Assert.That(start.IsAtLineStartPosition).IsFalse();
        await Assert.That(start.GetCharacterRect(LogicalDirection.Forward)).IsEqualTo(Rect.Empty);
        await Assert.That(actualCount).IsEqualTo(0);
        await Assert.That(start.GetOffsetToPosition(result)).IsEqualTo(0);
        await Assert.That(start.GetLineStartPosition(OneLine)).IsNull();
    }

    /// <summary>Verifies the starts of the lines a paragraph was wrapped into are found, and that movement stops at the first and the last line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedLinesReportTheirStarts()
    {
        var block = CreateArranged(new() { Text = ThreeWords, FontSize = FontSize, TextWrapping = TextWrapping.WrapWithOverflow });
        var start = block.ContentStart;

        var second = start.GetLineStartPosition(OneLine)!;
        var last = start.GetLineStartPosition(BeyondLines, out var forwardCount);
        var first = last.GetLineStartPosition(-BeyondLines, out var backwardCount);
        var interior = second.GetPositionAtOffset(OneLine)!;

        await Assert.That(start.HasValidLayout).IsTrue();
        await Assert.That(second.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("aaa ");
        await Assert.That(second.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("bbb ccc");
        await Assert.That(second.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(forwardCount).IsEqualTo(TwoLines);
        await Assert.That(last.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("ccc");
        await Assert.That(backwardCount).IsEqualTo(-TwoLines);
        await Assert.That(first.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(ThreeWords);
        await Assert.That(start.GetLineStartPosition(BeyondLines)).IsNull();
        await Assert.That(second.IsAtLineStartPosition).IsTrue();
        await Assert.That(interior.IsAtLineStartPosition).IsFalse();
        await Assert.That(second.GetOffsetToPosition(interior.GetLineStartPosition(0)!)).IsEqualTo(0);
        await Assert.That(interior.GetLineStartPosition(-OneLine)!.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(ThreeWords);
    }

    /// <summary>Verifies the rectangle of a position is the edge of its character, on the line its direction points at where the text was wrapped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterRectanglesFollowTheLines()
    {
        var block = CreateArranged(new() { Text = ThreeWords, FontSize = FontSize, TextWrapping = TextWrapping.WrapWithOverflow });
        var second = block.ContentStart.GetLineStartPosition(OneLine)!;

        var firstEdge = block.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var secondEdge = second.GetCharacterRect(LogicalDirection.Forward);
        var firstLineEnd = second.GetCharacterRect(LogicalDirection.Backward);
        var interiorEdge = second.GetPositionAtOffset(OneLine)!.GetCharacterRect(LogicalDirection.Forward);
        var textEnd = block.ContentEnd.GetCharacterRect(LogicalDirection.Backward);

        await Assert.That(firstEdge.X).IsEqualTo(0);
        await Assert.That(firstEdge.Y).IsEqualTo(0);
        await Assert.That(firstEdge.Width).IsEqualTo(0);
        await Assert.That(firstEdge.Height).IsGreaterThan(0);
        await Assert.That(secondEdge.X).IsEqualTo(0);
        await Assert.That(secondEdge.Y).IsEqualTo(firstEdge.Height);
        await Assert.That(firstLineEnd.X).IsEqualTo(WordWidth);
        await Assert.That(firstLineEnd.Y).IsEqualTo(0);
        await Assert.That(interiorEdge.X).IsEqualTo(FontSize);
        await Assert.That(interiorEdge.Y).IsEqualTo(secondEdge.Y);
        await Assert.That(textEnd.X).IsEqualTo(WordWidth);
        await Assert.That(textEnd.Y).IsEqualTo(secondEdge.Y + secondEdge.Height);
    }

    /// <summary>
    /// Verifies a line break starts a line whose start belongs to that line whatever the direction of the position, and that rectangles are
    /// relative to the text block, so they include its padding.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreaksStartLinesInsideThePadding()
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var block = new TextBlock { FontSize = FontSize, Padding = new(LeftPadding, TopPadding, 0, 0) };
        block.Inlines.Add(first);
        block.Inlines.Add(new LineBreak());
        block.Inlines.Add(second);
        _ = CreateArranged(block);

        var next = block.ContentStart.GetLineStartPosition(OneLine)!;
        var firstEdge = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var backward = second.ContentStart.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var backwardEdge = backward.GetCharacterRect(LogicalDirection.Backward);

        await Assert.That(next.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
        await Assert.That(second.ContentStart.GetOffsetToPosition(next)).IsEqualTo(0);
        await Assert.That(first.ContentEnd.GetLineStartPosition(BeyondLines, out var count).GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
        await Assert.That(count).IsEqualTo(OneLine);
        await Assert.That(firstEdge.X).IsEqualTo(LeftPadding);
        await Assert.That(firstEdge.Y).IsEqualTo(TopPadding);
        await Assert.That(backward.IsAtLineStartPosition).IsTrue();
        await Assert.That(backwardEdge.X).IsEqualTo(LeftPadding);
        await Assert.That(backwardEdge.Y).IsEqualTo(TopPadding + firstEdge.Height);
    }

    /// <summary>Measures and arranges a text block in a width that fits one word of the wrapped text.</summary>
    /// <param name="block">The text block to lay out.</param>
    /// <returns>The same text block, arranged.</returns>
    private static TextBlock CreateArranged(TextBlock block)
    {
        block.Measure(new(OneWordWidth, double.PositiveInfinity));
        block.Arrange(new(0, 0, OneWordWidth, block.DesiredSize.Height));
        return block;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
