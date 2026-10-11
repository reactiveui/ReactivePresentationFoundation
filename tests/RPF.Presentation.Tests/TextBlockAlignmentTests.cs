// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks that text block lines follow TextAlignment and the paragraph direction, for drawing, carets and hit testing.</summary>
[NotInParallel]
public sealed class TextBlockAlignmentTests
{
    /// <summary>The font size, which is also the advance of every character.</summary>
    private const double Advance = 10;

    /// <summary>Two characters.</summary>
    private const int Two = 2;

    /// <summary>Three characters.</summary>
    private const int Three = 3;

    /// <summary>Four characters.</summary>
    private const int Four = 4;

    /// <summary>Five characters.</summary>
    private const int Five = 5;

    /// <summary>A position past the middle of the second character, in characters.</summary>
    private const double NearSecondEnd = 1.6;

    /// <summary>The arranged width.</summary>
    private const double Width = 100;

    /// <summary>The arranged height.</summary>
    private const double Height = 80;

    /// <summary>The width of the justified tests.</summary>
    private const double JustifiedWidth = 70;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs fixed advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Places a line at the offset its alignment gives within the content width.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="expected">The expected left edge of the line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextAlignment.Left, 0.0)]
    [Arguments(TextAlignment.Right, 80.0)]
    [Arguments(TextAlignment.Center, 40.0)]
    [Arguments(TextAlignment.Justify, 0.0)]
    public async Task LineOffsetFollowsTextAlignment(TextAlignment alignment, double expected)
    {
        var run = new Run("AB");
        var target = new TextBlock { FontSize = Advance, TextAlignment = alignment };
        target.Inlines.Add(run);
        Layout(target, Width);
        var text = Texts(target);
        await Assert.That(text.Count).IsEqualTo(1);
        await Assert.That(text[0].Origin.X).IsEqualTo(expected);
        await Assert.That(Caret(run, 0)).IsEqualTo(expected);
        await Assert.That(Caret(run, Two)).IsEqualTo(expected + (Two * Advance));
        await Assert.That(OffsetAt(target, run, expected + 1)).IsEqualTo(0);
        await Assert.That(OffsetAt(target, run, expected + (NearSecondEnd * Advance))).IsEqualTo(Two);
    }

    /// <summary>Justification widens the interior spaces of every line but the last of a paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustifyWidensInteriorSpacesOfWrappedLines()
    {
        var run = new Run("AA BB CC");
        var target = new TextBlock { FontSize = Advance, TextAlignment = TextAlignment.Justify, TextWrapping = TextWrapping.Wrap };
        target.Inlines.Add(run);
        Layout(target, JustifiedWidth);
        var text = Texts(target);
        await Assert.That(Find(text, "BB").Origin.X).IsEqualTo(JustifiedWidth - (Two * Advance));
        await Assert.That(Find(text, "CC").Origin.X).IsEqualTo(0);
        await Assert.That(Caret(run, Three)).IsEqualTo(JustifiedWidth - (Two * Advance));
    }

    /// <summary>Right alignment also applies to every wrapped line, with trailing spaces of wrapped lines excluded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAlignmentAppliesToWrappedLines()
    {
        var target = new TextBlock { Text = "AA BB CC", FontSize = Advance, TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap };
        Layout(target, JustifiedWidth);
        var text = Texts(target);
        await Assert.That(text[0].Origin.X).IsEqualTo(JustifiedWidth - (Five * Advance));
        await Assert.That(Find(text, "CC").Origin.X).IsEqualTo(JustifiedWidth - (Two * Advance));
    }

    /// <summary>Trimmed text is aligned with its ellipsis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmedLineIsAlignedWithItsEllipsis()
    {
        var target = new TextBlock { Text = "ABCDEFGHIJKL", FontSize = Advance, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        Layout(target, Width);
        var text = Texts(target);
        var ellipsis = Find(text, "…");
        await Assert.That(ellipsis.Origin.X + Advance).IsLessThanOrEqualTo(Width);
        await Assert.That(text[0].Origin.X).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>In a right-to-left text block positions run from the leading edge, which the mirror shows on the right: a left-to-right run starts at its far end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftBlockMeasuresCaretsFromTheLeadingEdge()
    {
        var run = new Run("AB");
        var target = new TextBlock { FontSize = Advance, FlowDirection = FlowDirection.RightToLeft };
        target.Inlines.Add(run);
        Layout(target, Width);
        await Assert.That(Texts(target)[0].Origin.X).IsEqualTo(0);
        await Assert.That(Caret(run, 0)).IsEqualTo(Two * Advance);
        await Assert.That(Caret(run, Two)).IsEqualTo(0);
        await Assert.That(OffsetAt(target, run, (Two * Advance) - 1)).IsEqualTo(0);
    }

    /// <summary>A right-to-left run in a left-to-right line is reversed: its logical start is at its right edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HebrewRunInLeftToRightLineHasReversedCarets()
    {
        var run = new Run("ab אב");
        var target = new TextBlock { FontSize = Advance };
        target.Inlines.Add(run);
        Layout(target, Width);
        var text = Texts(target);
        await Assert.That(text.Count).IsEqualTo(Two);
        await Assert.That(Find(text, "אב").Origin.X).IsEqualTo(Three * Advance);
        await Assert.That(Caret(run, Three)).IsEqualTo(Five * Advance);
        await Assert.That(Caret(run, Four)).IsEqualTo(Four * Advance);
        await Assert.That(Caret(run, Five)).IsEqualTo(Three * Advance);
        await Assert.That(OffsetAt(target, run, (Four * Advance) + Two)).IsEqualTo(Four);
    }

    /// <summary>A right-to-left paragraph places its runs from the leading edge in reversed visual order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftParagraphPlacesRunsFromTheLeadingEdge()
    {
        var run = new Run("אב ab");
        var target = new TextBlock { FontSize = Advance, FlowDirection = FlowDirection.RightToLeft };
        target.Inlines.Add(run);
        Layout(target, Width);
        var text = Texts(target);
        await Assert.That(Find(text, "אב ").Origin.X).IsEqualTo(0);
        await Assert.That(Find(text, "ab").Origin.X).IsEqualTo(Three * Advance);
        await Assert.That(Caret(run, 0)).IsEqualTo(0);
        await Assert.That(Caret(run, Three)).IsEqualTo(Five * Advance);
    }

    /// <summary>Arranges a text block.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="width">The width.</param>
    private static void Layout(TextBlock target, double width)
    {
        target.Measure(new(width, Height));
        target.Arrange(new(0, 0, width, Height));
    }

    /// <summary>Records the text runs of a text block.</summary>
    /// <param name="target">The text block.</param>
    /// <returns>The text commands in drawing order.</returns>
    private static List<FormattedTextDrawCommand> Texts(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        List<FormattedTextDrawCommand> result = [];
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                result.Add(text);
            }
        }

        return result;
    }

    /// <summary>Finds the command that draws a text.</summary>
    /// <param name="commands">The commands.</param>
    /// <param name="text">The text.</param>
    /// <returns>The command.</returns>
    private static FormattedTextDrawCommand Find(List<FormattedTextDrawCommand> commands, string text) =>
        commands.Find(command => string.Equals(command.Text.Text, text, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"No run draws '{text}'.");

    /// <summary>Gets the caret position at an offset of a run.</summary>
    /// <param name="run">The run.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The horizontal caret position.</returns>
    private static double Caret(Run run, int offset) => run.ContentStart.GetPositionAtOffset(offset)!.GetCharacterRect(LogicalDirection.Forward).X;

    /// <summary>Gets the offset of the position a point hits.</summary>
    /// <param name="target">The text block.</param>
    /// <param name="run">The run.</param>
    /// <param name="x">The horizontal point.</param>
    /// <returns>The offset from the start of the run.</returns>
    private static int OffsetAt(TextBlock target, Run run, double x) => run.ContentStart.GetOffsetToPosition(target.GetPositionFromPoint(new(x, 1), true)!);
}
