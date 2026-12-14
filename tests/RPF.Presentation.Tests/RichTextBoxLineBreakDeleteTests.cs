// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a <see cref="LineBreak"/> is removed by <see cref="TextRange.Text"/>, Delete and Backspace in the places where an element can stand.</summary>
[NotInParallel]
public sealed class RichTextBoxLineBreakDeleteTests
{
    /// <summary>The description of a paragraph with the line break between two runs.</summary>
    private const string Broken = "R(ab)LB R(cd)";

    /// <summary>The structure after the line break was removed.</summary>
    private const string Joined = "R(ab)R(cd)";

    /// <summary>The most inlines that a span holds after its line break was removed and its texts joined.</summary>
    private const int MaximumInlines = 2;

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

    /// <summary>A range that holds only the line break has the text of a line break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeOverTheLineBreakReadsAsALineBreak()
    {
        var (_, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        var range = new TextRange(paragraph.Inlines.FirstInline.NextInline.ElementStart, paragraph.Inlines.FirstInline.NextInline.ElementEnd);

        await Assert.That(range.Text).IsEqualTo("\r\n");
    }

    /// <summary>Setting the text of a range that holds only the line break to an empty string removes the line break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyingARangeOverTheLineBreakRemovesIt()
    {
        var (_, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        var range = new TextRange(paragraph.Inlines.FirstInline.NextInline.ElementStart, paragraph.Inlines.FirstInline.NextInline.ElementEnd);
        range.Text = string.Empty;

        await Assert.That(Inlines(paragraph)).IsEqualTo(Joined);
    }

    /// <summary>Replacing a range that holds only the line break replaces it with the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingARangeOverTheLineBreakReplacesIt()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        var range = new TextRange(paragraph.Inlines.FirstInline.NextInline.ElementStart, paragraph.Inlines.FirstInline.NextInline.ElementEnd);
        range.Text = "x";

        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("abxcd");
        await Assert.That(Inlines(paragraph)).DoesNotContain("LB");
        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>A range from inside a run across the line break into the next run removes the text and the line break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyingARangeAcrossTheLineBreakRemovesItWithTheText()
    {
        var (_, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        var start = paragraph.Inlines.FirstInline.ContentStart.GetPositionAtOffset(1)!;
        var end = paragraph.Inlines.LastInline.ContentStart.GetPositionAtOffset(1)!;
        new TextRange(start, end).Text = string.Empty;

        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("ad");
        await Assert.That(Inlines(paragraph)).DoesNotContain("LB");
    }

    /// <summary>Delete in front of the line break removes it and joins the lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInFrontOfTheLineBreakRemovesIt()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);

        await Assert.That(Inlines(paragraph)).IsEqualTo(Joined);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("abcd");
    }

    /// <summary>Backspace behind the line break removes it and joins the lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceBehindTheLineBreakRemovesIt()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.LastInline.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Back);

        await Assert.That(Inlines(paragraph)).IsEqualTo(Joined);
    }

    /// <summary>Selecting the line break with the keyboard and deleting it removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingTheSelectedLineBreakRemovesIt()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Right, ModifierKeys.Shift);
        var selected = box.Selection.Text;
        Press(box, Key.Delete);

        await Assert.That(selected).IsEqualTo("\r\n");
        await Assert.That(Inlines(paragraph)).IsEqualTo(Joined);
    }

    /// <summary>Delete in front of a line break that ends the paragraph removes the line break and keeps the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInFrontOfATrailingLineBreakRemovesIt()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak());
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);

        await Assert.That(Inlines(paragraph)).IsEqualTo("R(ab)");
        await Assert.That(box.Document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Backspace behind a line break that starts the paragraph removes the line break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceBehindALeadingLineBreakRemovesIt()
    {
        var (box, paragraph) = Build(new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.LastInline.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Back);

        await Assert.That(Inlines(paragraph)).IsEqualTo("R(cd)");
    }

    /// <summary>Two line breaks in a row are removed one at a time.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConsecutiveLineBreaksAreRemovedOneAtATime()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);
        var one = Inlines(paragraph);
        Press(box, Key.Delete);

        await Assert.That(one).IsEqualTo(Broken);
        await Assert.That(Inlines(paragraph)).IsEqualTo(Joined);
    }

    /// <summary>A line break inside a formatting span is removed by Delete.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineBreakInsideASpanIsRemoved()
    {
        var bold = new Bold();
        bold.Inlines.Add(new Run("ab"));
        bold.Inlines.Add(new LineBreak());
        bold.Inlines.Add(new Run("cd"));
        var (box, paragraph) = Build(bold);
        Place(box, bold.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);

        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("abcd");
        await Assert.That(bold.Inlines.Count).IsLessThanOrEqualTo(MaximumInlines);
    }

    /// <summary>The caret rests between the two joined texts after the line break was deleted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCaretRestsBetweenTheJoinedTexts()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);
        var caret = box.CaretPosition;

        await Assert.That(new TextRange(paragraph.ContentStart, caret).Text).IsEqualTo("ab");
    }

    /// <summary>Undo puts the line break back, and redo removes it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoRestoresTheLineBreak()
    {
        var (box, paragraph) = Build(new Run("ab"), new LineBreak(), new Run("cd"));
        Place(box, paragraph.Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);
        var undone = box.Undo();
        var restored = Inlines((Paragraph)box.Document.Blocks.FirstBlock);
        var redone = box.Redo();

        await Assert.That(undone).IsTrue();
        await Assert.That(restored).IsEqualTo(Broken);
        await Assert.That(redone).IsTrue();
        await Assert.That(Inlines((Paragraph)box.Document.Blocks.FirstBlock)).IsEqualTo(Joined);
    }

    /// <summary>Creates an editor with a paragraph of the inlines.</summary>
    /// <param name="inlines">The inlines.</param>
    /// <returns>The editor and the paragraph.</returns>
    private static (RichTextBox Box, Paragraph Paragraph) Build(params Inline[] inlines)
    {
        var paragraph = new Paragraph { Margin = default };
        foreach (var inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        return (FlowLayoutTestSupport.Create(Document(paragraph)), paragraph);
    }

    /// <summary>Puts the caret at a position.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="position">The position.</param>
    private static void Place(RichTextBox box, TextPointer position) => box.Selection.Select(position, position);

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void Press(RichTextBox box, Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        box.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Describes the inlines of a paragraph: runs with their text and line breaks as LB.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The description.</returns>
    private static string Inlines(Paragraph paragraph)
    {
        var builder = new StringBuilder();
        foreach (var inline in paragraph.Inlines)
        {
            _ = inline switch
            {
                Run run => builder.Append("R(").Append(run.Text).Append(')'),
                LineBreak => builder.Append("LB "),
                _ => builder.Append(inline.GetType().Name),
            };
        }

        return builder.ToString().TrimEnd();
    }
}
