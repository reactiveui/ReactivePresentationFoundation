// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks the bidirectional order of formatted text and its right-to-left placement, as in WPF.</summary>
[NotInParallel]
public sealed class FormattedTextBidiTests
{
    /// <summary>The font size, which is also the advance of every character.</summary>
    private const double Advance = 10;

    /// <summary>Two characters.</summary>
    private const int Two = 2;

    /// <summary>Three characters.</summary>
    private const int Three = 3;

    /// <summary>The paragraph width of the aligned tests.</summary>
    private const double ParagraphWidth = 200;

    /// <summary>The horizontal origin of the placement tests.</summary>
    private const double OriginX = 100;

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

    /// <summary>Orders characters as the Unicode Bidirectional Algorithm does at the level WPF implements it (cases in the format of BidiCharacterTest.txt).</summary>
    /// <param name="text">The paragraph.</param>
    /// <param name="rightToLeft">Whether the paragraph runs from right to left.</param>
    /// <param name="expected">The logical indexes from left to right.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("abc", false, "0 1 2")]
    [Arguments("אבג", false, "2 1 0")]
    [Arguments("ab אבג cd", false, "0 1 2 5 4 3 6 7 8")]
    [Arguments("אבג abc", true, "4 5 6 3 2 1 0")]
    [Arguments("אב 12", true, "3 4 2 1 0")]
    [Arguments("ب١٢", false, "1 2 0")]
    [Arguments("ب 12", false, "2 3 1 0")]
    [Arguments("א 10%", false, "2 3 4 1 0")]
    [Arguments("א $5", false, "2 3 1 0")]
    [Arguments("a!א", false, "0 1 2")]
    [Arguments("a!א", true, "2 1 0")]
    [Arguments("א(ב)ג", false, "4 3 2 1 0")]
    [Arguments("a\u202Ebc\u202C", false, "0 1 3 2 4")]
    [Arguments("abc ", true, "3 0 1 2")]
    [Arguments("א 1.5 ב", false, "6 5 2 3 4 1 0")]
    [Arguments("אְb", false, "1 0 2")]
    public async Task VisualOrderFollowsTheBidirectionalAlgorithm(string text, bool rightToLeft, string expected)
    {
        var formatted = Create(text, rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        var order = new List<int>();
        for (var index = 0; index < text.Length; index++)
        {
            order.Add(index);
        }

        order.Sort((first, second) => Left(formatted, first).CompareTo(Left(formatted, second)));
        await Assert.That(string.Join(' ', order)).IsEqualTo(expected);
    }

    /// <summary>Right-to-left text without a paragraph width ends at the origin, as WPF's FormattedText draws it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftTextEndsAtTheOrigin()
    {
        var formatted = Create("abc", FlowDirection.RightToLeft);
        var bounds = formatted.BuildHighlightGeometry(new(OriginX, 0)).Bounds;
        await Assert.That(bounds.X).IsEqualTo(OriginX - (Three * Advance));
        await Assert.That(bounds.Width).IsEqualTo(Three * Advance);
    }

    /// <summary>In a right-to-left paragraph Left is the leading (right) edge and Right the trailing (left) edge.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="expected">The expected left edge of the text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextAlignment.Left, 270.0)]
    [Arguments(TextAlignment.Right, 100.0)]
    [Arguments(TextAlignment.Center, 185.0)]
    public async Task RightToLeftAlignmentIsRelativeToTheParagraphEdges(TextAlignment alignment, double expected)
    {
        var formatted = Create("abc", FlowDirection.RightToLeft);
        formatted.MaxTextWidth = ParagraphWidth;
        formatted.TextAlignment = alignment;
        await Assert.That(formatted.BuildHighlightGeometry(new(OriginX, 0)).Bounds.X).IsEqualTo(expected);
    }

    /// <summary>A plain right-to-left text records its left edge and the direction of its single run.</summary>
    /// <param name="text">The text.</param>
    /// <param name="shapedRightToLeft">Whether the run is shaped from right to left.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("abc", false)]
    [Arguments("אבג", true)]
    public async Task PlainRightToLeftTextRecordsItsLeftEdgeAndRunDirection(string text, bool shapedRightToLeft)
    {
        using var recorder = new DrawingRecorder();
        recorder.DrawText(Create(text, FlowDirection.RightToLeft), new(OriginX, 0));
        var command = (FormattedTextDrawCommand)recorder.Commands[0];
        await Assert.That(command.Origin.X).IsEqualTo(OriginX - (Three * Advance));
        await Assert.That(command.Shaping.IsRightToLeft).IsEqualTo(shapedRightToLeft);
    }

    /// <summary>A mixed line draws one run per level, each shaped in its own direction, in visual order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedLineDrawsOneRunPerLevel()
    {
        using var recorder = new DrawingRecorder();
        recorder.DrawText(Create("ab אב", FlowDirection.LeftToRight), default);
        List<FormattedTextDrawCommand> runs = [];
        foreach (var command in recorder.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                runs.Add(text);
            }
        }

        await Assert.That(runs.Count).IsEqualTo(Two);
        await Assert.That(runs[0].Text.Text).IsEqualTo("ab ");
        await Assert.That(runs[0].Shaping.IsRightToLeft).IsFalse();
        await Assert.That(runs[1].Text.Text).IsEqualTo("אב");
        await Assert.That(runs[1].Shaping.IsRightToLeft).IsTrue();
        await Assert.That(runs[1].Origin.X).IsEqualTo(Three * Advance);
    }

    /// <summary>Left-to-right text without right-to-left characters keeps the single plain run it had before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftToRightTextStaysOnePlainRun()
    {
        var formatted = Create("abc def", FlowDirection.LeftToRight);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(formatted, default);
        await Assert.That(recorder.Commands.Count).IsEqualTo(1);
        await Assert.That(((FormattedTextDrawCommand)recorder.Commands[0]).Shaping.IsDefault).IsTrue();
    }

    /// <summary>Creates formatted text with the fixed advance.</summary>
    /// <param name="text">The text.</param>
    /// <param name="direction">The flow direction.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(string text, FlowDirection direction) =>
        new(text, CultureInfo.InvariantCulture, direction, new Typeface("Arial"), Advance, Brushes.Black);

    /// <summary>Gets the left edge of one character's highlight.</summary>
    /// <param name="formatted">The formatted text.</param>
    /// <param name="index">The character index.</param>
    /// <returns>The left edge.</returns>
    private static double Left(FormattedText formatted, int index) => formatted.BuildHighlightGeometry(default, index, 1).Bounds.X;
}
