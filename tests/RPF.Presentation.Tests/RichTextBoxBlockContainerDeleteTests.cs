// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies Delete and Backspace at the boundary of a block container as WPF 11.0.0 does: the caret crosses it and the object is deleted only from inside the container.</summary>
[NotInParallel]
public sealed class RichTextBoxBlockContainerDeleteTests
{
    /// <summary>The width of the element of the container.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element of the container.</summary>
    private const double ElementHeight = 20;

    /// <summary>The description of the document with the container between two paragraphs.</summary>
    private const string Whole = "p(ab),BlockUIContainer,p(cd)";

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

    /// <summary>Delete at the end of the text in front of a container moves the caret onto the container, in front of its object, and deletes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInFrontOfAContainerMovesTheCaretOntoIt()
    {
        var (box, container) = Build();
        Place(box, box.Document.Blocks.FirstBlock.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo(Whole);
        await Assert.That(box.CaretPosition.Parent).IsSameReferenceAs(container);
        await Assert.That(box.CaretPosition.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.EmbeddedElement);
    }

    /// <summary>Delete a second time, with the caret on the container, removes the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteOnTheContainerRemovesIt()
    {
        var (box, _) = Build();
        Place(box, box.Document.Blocks.FirstBlock.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("p(ab),p(cd)");
    }

    /// <summary>Backspace at the start of the text behind a container moves the caret behind the object of the container and deletes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceBehindAContainerMovesTheCaretBehindItsObject()
    {
        var (box, container) = Build();
        Place(box, box.Document.Blocks.LastBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo(Whole);
        await Assert.That(box.CaretPosition.Parent).IsSameReferenceAs(container);
        await Assert.That(box.CaretPosition.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(box.CaretPosition.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.EmbeddedElement);
    }

    /// <summary>A second Backspace, with the caret behind the object, selects the object and removes the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceBehindTheObjectRemovesTheContainer()
    {
        var (box, _) = Build();
        Place(box, box.Document.Blocks.LastBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Back);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("p(ab),p(cd)");
    }

    /// <summary>Backspace with the caret in front of the object moves the caret to the end of the text before the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceInFrontOfTheObjectMovesToTheEndOfThePreviousText()
    {
        var (box, container) = Build();
        Place(box, container.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo(Whole);
        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("ab");
        await Assert.That(box.CaretPosition.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Delete with the caret behind the object moves the caret to the start of the text after the container and deletes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteBehindTheObjectMovesToTheStartOfTheNextText()
    {
        var (box, container) = Build();
        Place(box, container.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Backward)!.GetInsertionPosition(LogicalDirection.Backward));
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo(Whole);
        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
    }

    /// <summary>Delete in an empty paragraph in front of a container removes the paragraph and puts the caret on the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInAnEmptyParagraphInFrontOfAContainerRemovesTheParagraph()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        var empty = new Paragraph { Margin = default };
        var box = Create(Document(empty, container, TextParagraph("cd")));
        Place(box, empty.ContentStart);
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("BlockUIContainer,p(cd)");
        await Assert.That(box.CaretPosition.Parent).IsSameReferenceAs(container);
    }

    /// <summary>Backspace in an empty paragraph behind a container removes the paragraph and puts the caret behind the object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackspaceInAnEmptyParagraphBehindAContainerRemovesTheParagraph()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        var empty = new Paragraph { Margin = default };
        var box = Create(Document(TextParagraph("ab"), container, empty));
        Place(box, empty.ContentStart);
        Press(box, Key.Back);

        await Assert.That(Describe(box)).IsEqualTo("p(ab),BlockUIContainer");
        await Assert.That(box.CaretPosition.Parent).IsSameReferenceAs(container);
        await Assert.That(box.CaretPosition.GetPointerContext(LogicalDirection.Backward)).IsEqualTo(TextPointerContext.EmbeddedElement);
    }

    /// <summary>Delete in the middle of the text next to a container still deletes a character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeleteInsideTheTextStillDeletesACharacter()
    {
        var (box, _) = Build();
        Place(box, box.Document.Blocks.FirstBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        Press(box, Key.Delete);

        await Assert.That(Describe(box)).IsEqualTo("p(b),BlockUIContainer,p(cd)");
    }

    /// <summary>Creates an editor with a container between two paragraphs.</summary>
    /// <returns>The editor and the container.</returns>
    private static (RichTextBox Box, BlockUIContainer Container) Build()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        return (Create(Document(TextParagraph("ab"), container, TextParagraph("cd"))), container);
    }

    /// <summary>Puts the caret at a position.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="position">The position.</param>
    private static void Place(RichTextBox box, TextPointer position) => box.Selection.Select(position, position);

    /// <summary>Dispatches a physical key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    private static void Press(RichTextBox box, Key key) =>
        box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Describes the blocks of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The structure.</returns>
    private static string Describe(RichTextBox box)
    {
        var builder = new StringBuilder();
        foreach (var block in box.Document.Blocks)
        {
            if (builder.Length != 0)
            {
                _ = builder.Append(',');
            }

            _ = block is Paragraph paragraph
                ? builder.Append("p(").Append(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).Append(')')
                : builder.Append(block.GetType().Name);
        }

        return builder.ToString();
    }
}
