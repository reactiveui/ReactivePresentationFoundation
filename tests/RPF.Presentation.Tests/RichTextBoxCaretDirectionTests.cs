// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the gravity of the caret of a rich text box, as <c>TextPointer.LogicalDirection</c> of WPF 11.0.0 gives it, and the run that typed text goes into at a run boundary.</summary>
[NotInParallel]
public sealed class RichTextBoxCaretDirectionTests
{
    /// <summary>The structure after a character was typed into the run on the left.</summary>
    private const string TypedLeft = "Bold(abX)R(cd)";

    /// <summary>The text of the bold run.</summary>
    private const string Left = "ab";

    /// <summary>The text of the plain run.</summary>
    private const string Right = "cd";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A new caret is in the first run of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewCaretIsInTheFirstRunOfTheDocument()
    {
        var box = CreateBoundary();

        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(Left);
    }

    /// <summary>A selection that is not empty gravitates outward: its start faces backward and its end faces forward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASelectionGravitatesOutward()
    {
        var box = CreateBoundary();
        box.Selection.Select(Paragraph(box).ContentStart.GetInsertionPosition(LogicalDirection.Forward), Paragraph(box).ContentEnd.GetInsertionPosition(LogicalDirection.Backward));

        await Assert.That(box.Selection.Start.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(box.Selection.End.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
    }

    /// <summary>Right moves the caret to the end of the bold run and the caret stays attached to the text it passed, so typing joins the bold run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAfterRightJoinsTheRunOnTheLeft()
    {
        var box = CreateBoundary();
        PlaceAtStart(box);
        Press(box, Key.Right);
        Press(box, Key.Right);
        Insert(box, "X");

        await Assert.That(Runs(box)).IsEqualTo(TypedLeft);
    }

    /// <summary>Right passes a run boundary and leaves a backward caret in the run behind it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightLeavesABackwardCaretInTheRunOnTheLeft()
    {
        var box = CreateBoundary();
        PlaceAtStart(box);
        Press(box, Key.Right);
        Press(box, Key.Right);
        var caret = box.CaretPosition;

        await Assert.That(caret.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(caret.Parent is Run { Text: Left }).IsTrue();
        await Assert.That(caret.GetTextInRun(LogicalDirection.Backward)).IsEqualTo(Left);
        await Assert.That(caret.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(string.Empty);
    }

    /// <summary>Left passes a run boundary and leaves a forward caret in the run in front of it, so typing goes into that run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftLeavesAForwardCaretInTheRunOnTheRight()
    {
        var box = CreateBoundary();
        PlaceAtEnd(box);
        Press(box, Key.Left);
        Press(box, Key.Left);
        var caret = box.CaretPosition;
        var parent = caret.Parent is Run run ? run.Text : string.Empty;
        Insert(box, "X");

        await Assert.That(caret.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(parent).IsEqualTo(Right);
        await Assert.That(Runs(box)).IsEqualTo("Bold(ab)R(Xcd)");
    }

    /// <summary>Typing leaves a backward caret, which keeps the formatting of the character just typed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingLeavesABackwardCaret()
    {
        var box = CreateBoundary();
        PlaceAtEnd(box);
        Insert(box, "X");

        await Assert.That(box.CaretPosition.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("cdX");
    }

    /// <summary>Backspace leaves a backward caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceLeavesABackwardCaret()
    {
        var box = CreateBoundary();
        PlaceAtEnd(box);
        Press(box, Key.Back);

        await Assert.That(box.CaretPosition.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(Runs(box)).IsEqualTo("Bold(ab)R(c)");
    }

    /// <summary>Enter leaves a forward caret at the start of the new paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterLeavesAForwardCaretAtTheStartOfTheNewParagraph()
    {
        var box = CreateBoundary();
        PlaceAtEnd(box);
        Press(box, Key.Left);
        Press(box, Key.Return);
        var caret = box.CaretPosition;

        await Assert.That(caret.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(caret.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(ReferenceEquals(caret.Paragraph, box.Document.Blocks.LastBlock)).IsTrue();
    }

    /// <summary>Home leaves a forward caret and End a backward caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HomeFacesForwardAndEndFacesBackward()
    {
        var box = CreateBoundary();
        PlaceAtEnd(box);
        Press(box, Key.Home);
        var home = box.CaretPosition.LogicalDirection;
        Press(box, Key.End);
        var end = box.CaretPosition.LogicalDirection;

        await Assert.That(home).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(end).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Extending the selection to the right leaves a backward moving end, and extending it to the left a forward one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtendingTheSelectionTurnsTheMovingEndTowardsTheSelection()
    {
        var box = CreateBoundary();
        PlaceAtStart(box);
        Press(box, Key.Right, ModifierKeys.Shift);
        var right = box.CaretPosition.LogicalDirection;
        PlaceAtEnd(box);
        Press(box, Key.Left, ModifierKeys.Shift);
        var left = box.CaretPosition.LogicalDirection;

        await Assert.That(right).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(left).IsEqualTo(LogicalDirection.Forward);
    }

    /// <summary>Assigning a caret keeps the direction of the position, and the run that holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssigningTheCaretKeepsItsDirection()
    {
        var box = CreateBoundary();
        var inRight = Paragraph(box).Inlines.LastInline.ContentStart.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var inLeft = ((Span)Paragraph(box).Inlines.FirstInline).Inlines.FirstInline.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Backward)!;

        box.CaretPosition = inRight;
        var first = box.CaretPosition;
        box.CaretPosition = inLeft;
        var second = box.CaretPosition;

        await Assert.That(first.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(first.Parent is Run { Text: Right }).IsTrue();
        await Assert.That(second.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(second.Parent is Run { Text: Left }).IsTrue();
    }

    /// <summary>A collapsed selection that is set through the selection keeps the direction of its pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACollapsedSelectionKeepsTheDirectionOfItsPointer()
    {
        var box = CreateBoundary();
        var inLeft = ((Span)Paragraph(box).Inlines.FirstInline).Inlines.FirstInline.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var inRight = Paragraph(box).Inlines.LastInline.ContentStart.GetPositionAtOffset(0, LogicalDirection.Forward)!;

        box.Selection.Select(inLeft, inLeft);
        var backward = box.CaretPosition.LogicalDirection;
        Insert(box, "X");
        var afterLeft = Runs(box);
        box.Selection.Select(inRight, inRight);
        var forward = box.CaretPosition.LogicalDirection;

        await Assert.That(backward).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(afterLeft).IsEqualTo(TypedLeft);
        await Assert.That(forward).IsEqualTo(LogicalDirection.Forward);
    }

    /// <summary>Text typed at a run boundary goes into the run on the side the caret faces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingFollowsTheDirectionOfTheCaret()
    {
        var backward = CreateBoundary();
        var forward = CreateBoundary();
        var boundary = Paragraph(backward).Inlines.LastInline.ContentStart;
        backward.Selection.Select(boundary.GetPositionAtOffset(0, LogicalDirection.Backward)!, boundary.GetPositionAtOffset(0, LogicalDirection.Backward)!);
        Insert(backward, "X");
        var other = Paragraph(forward).Inlines.LastInline.ContentStart;
        forward.Selection.Select(other.GetPositionAtOffset(0, LogicalDirection.Forward)!, other.GetPositionAtOffset(0, LogicalDirection.Forward)!);
        Insert(forward, "X");

        await Assert.That(Runs(backward)).IsEqualTo(TypedLeft);
        await Assert.That(Runs(forward)).IsEqualTo("Bold(ab)R(Xcd)");
    }

    /// <summary>A paste leaves a backward caret at the end of the pasted content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasteLeavesABackwardCaret()
    {
        var box = CreateBoundary();
        Clipboard.SetText("Z");
        PlaceAtEnd(box);
        box.Paste();

        await Assert.That(box.CaretPosition.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(Runs(box)).Contains("Z");
    }

    /// <summary>Creates a paragraph with a bold run and a plain run that meet at a run boundary.</summary>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox CreateBoundary()
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(new Bold(new Run(Left)));
        paragraph.Inlines.Add(new Run(Right));
        return Create(Document(paragraph));
    }

    /// <summary>Gets the paragraph of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The first block.</returns>
    private static Paragraph Paragraph(RichTextBox box) => (Paragraph)box.Document.Blocks.FirstBlock;

    /// <summary>Puts the caret in front of the first character.</summary>
    /// <param name="box">The editor.</param>
    private static void PlaceAtStart(RichTextBox box)
    {
        var start = Paragraph(box).ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        box.Selection.Select(start, start);
    }

    /// <summary>Puts the caret behind the last character.</summary>
    /// <param name="box">The editor.</param>
    private static void PlaceAtEnd(RichTextBox box)
    {
        var end = Paragraph(box).ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        box.Selection.Select(end, end);
    }

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(RichTextBox box, Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        box.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Types text into the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Insert(RichTextBox box, string text) =>
        box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Describes the inlines of the first paragraph: runs with their text, bold spans with the text of their runs.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    private static string Runs(RichTextBox box)
    {
        var builder = new StringBuilder();
        foreach (var inline in Paragraph(box).Inlines)
        {
            if (inline is Run run)
            {
                _ = builder.Append("R(").Append(run.Text).Append(')');
            }
            else if (inline is Bold bold)
            {
                _ = builder.Append("Bold(");
                foreach (var nested in bold.Inlines)
                {
                    _ = builder.Append(((Run)nested).Text);
                }

                _ = builder.Append(')');
            }
        }

        return builder.ToString();
    }
}
