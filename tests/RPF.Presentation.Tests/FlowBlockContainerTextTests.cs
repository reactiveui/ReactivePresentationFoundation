// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the text positions of a block container: three symbols, insertion positions inside it, caret and keyboard selection, and the page of its element.</summary>
[NotInParallel]
public sealed class FlowBlockContainerTextTests
{
    /// <summary>The width of the element of the container.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element of the container.</summary>
    private const double ElementHeight = 20;

    /// <summary>The offset of the embedded object position after the paragraph "ab".</summary>
    private const int ContainerOffset = PairLength;

    /// <summary>The offset after the embedded object position.</summary>
    private const int AfterContainer = ContainerOffset + 1;

    /// <summary>The number of symbols of a container in the public text positions: its start, its object and its end.</summary>
    private const int ThreeSymbols = 3;

    /// <summary>The number of blocks of the document without the container.</summary>
    private const int TwoBlocks = 2;

    /// <summary>The number of blocks of a document with a paragraph, a container and a paragraph.</summary>
    private const int ThreeBlocks = 3;

    /// <summary>The number of blocks of the document after a paragraph was added in front of the container.</summary>
    private const int FourBlocks = 4;

    /// <summary>The width of the pages of the tests.</summary>
    private const double PageWidth = 200;

    /// <summary>The height of the pages of the tests: room for the paragraph and the element.</summary>
    private const double PageHeight = 100;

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

    /// <summary>A container adds the space of its element and the paragraph break after it to the text of the document, and one embedded object position to the text of the editor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerAddsOneEmbeddedObjectPositionToTheText()
    {
        var with = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))), TextParagraph("cd"));
        var without = Document(TextParagraph("ab"), TextParagraph("cd"));

        var withText = new TextRange(with.ContentStart, with.ContentEnd).Text;
        var withoutText = new TextRange(without.ContentStart, without.ContentEnd).Text;

        await Assert.That(withText.Length).IsEqualTo(withoutText.Length + 1 + "\r\n".Length);
        await Assert.That(withText).Contains("\r\n \r\ncd");
    }

    /// <summary>The character rectangle of the embedded object position is the area of the element, and the text after it follows below.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCharacterRectangleOfTheContainerIsTheAreaOfItsElement()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var editor = Create(Document(TextParagraph("ab"), new BlockUIContainer(element) { Margin = default }, TextParagraph("cd")));

        var rectangle = editor.GetCharacterRect(ContainerOffset);
        var origin = element.TransformToAncestor(editor)!.Transform(default);

        await Assert.That(rectangle.Height).IsEqualTo(ElementHeight);
        await Assert.That(rectangle.X).IsEqualTo(origin.X);
        await Assert.That(rectangle.Y).IsEqualTo(origin.Y);
        await Assert.That(editor.GetCharacterRect(AfterContainer).Y).IsEqualTo(rectangle.Y + ElementHeight);
    }

    /// <summary>A range that holds the embedded object position removes the container when its text is deleted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingTheRangeOfAContainerRemovesIt()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))), TextParagraph("cd"));
        _ = Create(document);

        new TextRange(DocumentTextPositions.AtTextOffset(document, ContainerOffset), DocumentTextPositions.AtTextOffset(document, AfterContainer)).Text = string.Empty;

        await Assert.That(document.Blocks.Count).IsEqualTo(TwoBlocks);
        await Assert.That(document.Blocks[0]).IsTypeOf<Paragraph>();
        await Assert.That(document.Blocks[1]).IsTypeOf<Paragraph>();
    }

    /// <summary>Text typed in front of a container goes into a new paragraph, because a container takes no text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextTypedInFrontOfAContainerGoesIntoANewParagraph()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))), TextParagraph("cd"));
        _ = Create(document);
        var position = DocumentTextPositions.AtTextOffset(document, ContainerOffset);

        new TextRange(position, position).Text = "x";

        await Assert.That(document.Blocks.Count).IsEqualTo(FourBlocks);
        await Assert.That(document.Blocks[1]).IsTypeOf<Paragraph>();
        await Assert.That(new TextRange(document.Blocks[1].ContentStart, document.Blocks[1].ContentEnd).Text).IsEqualTo("x");
        await Assert.That(document.Blocks[2]).IsTypeOf<BlockUIContainer>();
    }

    /// <summary>A container in a floater has its position inside the text of the floater, and the text of the paragraph around the floater is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerInAFloaterKeepsTheTextOfItsParagraph()
    {
        var floater = new Floater { Width = ElementWidth + ElementWidth, HorizontalAlignment = HorizontalAlignment.Left };
        floater.Blocks.Add(new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))) { Margin = default });
        var paragraph = TextParagraph("xy");
        paragraph.Inlines.InsertBefore(paragraph.Inlines.FirstInline, floater);
        var editor = Create(Document(paragraph));

        var container = editor.GetCharacterRect(0);
        var text = editor.GetCharacterRect(1);

        await Assert.That(container.Height).IsEqualTo(ElementHeight);
        await Assert.That(text.X).IsGreaterThan(container.X);
    }

    /// <summary>A page takes the element of a container from the page that showed it before, as UIElementParaClient does in WPF, so only the page built last holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APageTakesTheElementFromThePageThatShowedItBefore()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var paginator = Paginate(Document(TextParagraph("ab"), new BlockUIContainer(element) { Margin = default }), PageWidth, PageHeight);
        using var first = paginator.GetPage(0);
        var firstParent = VisualTreeHelper.GetParent(element);
        using var second = paginator.GetPage(0);

        await Assert.That(firstParent).IsNotNull();
        await Assert.That(IsUnder(element, second.Visual)).IsTrue();
        await Assert.That(ReferenceEquals(first.Visual, second.Visual) || !IsUnder(element, first.Visual)).IsTrue();
    }

    /// <summary>A container counts three symbols for the public positions, as WPF does: its start, its object and its end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerCountsThreeSymbolsInTextPointerOffsets()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var container = new BlockUIContainer(element);
        _ = Document(TextParagraph("ab"), container, TextParagraph("cd"));

        var inside = container.ContentStart;

        await Assert.That(container.ElementStart.GetOffsetToPosition(container.ElementEnd)).IsEqualTo(ThreeSymbols);
        await Assert.That(inside.GetOffsetToPosition(container.ContentEnd)).IsEqualTo(1);
        await Assert.That(container.ElementStart.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.ElementStart);
        await Assert.That(inside.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.EmbeddedElement);
        await Assert.That(inside.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(element);
        await Assert.That(container.ContentEnd.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.ElementEnd);
    }

    /// <summary>The two positions inside a container, before and after its object, are insertion positions, and its outer edges are not (<c>TextPointerBase.IsAtSpecialCaretStop</c> in WPF).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePositionsInsideAContainerAreInsertionPositions()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        _ = Document(TextParagraph("ab"), container, TextParagraph("cd"));

        await Assert.That(container.ContentStart.IsAtInsertionPosition).IsTrue();
        await Assert.That(container.ContentEnd.IsAtInsertionPosition).IsTrue();
        await Assert.That(container.ElementStart.IsAtInsertionPosition).IsFalse();
        await Assert.That(container.ElementEnd.IsAtInsertionPosition).IsFalse();
    }

    /// <summary>A container without an element has one insertion position, between its start and its end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerWithoutAnElementHasOneInsertionPosition()
    {
        var container = new BlockUIContainer();
        _ = Document(TextParagraph("ab"), container, TextParagraph("cd"));

        await Assert.That(container.ContentStart.CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(container.ContentStart.IsAtInsertionPosition).IsTrue();
        await Assert.That(container.ContentStart.GetNextInsertionPosition(LogicalDirection.Backward)!.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("ab");
        await Assert.That(container.ContentStart.GetNextInsertionPosition(LogicalDirection.Forward)!.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
    }

    /// <summary>The next insertion position leaves the text before a container for the position in front of its object, then for the one behind it, then for the text after it, and back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheNextInsertionPositionStopsAtBothSidesOfTheObject()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        var document = Document(TextParagraph("ab"), container, TextParagraph("cd"));
        var endOfFirst = document.Blocks.FirstBlock.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);

        var front = endOfFirst.GetNextInsertionPosition(LogicalDirection.Forward)!;
        var behind = front.GetNextInsertionPosition(LogicalDirection.Forward)!;
        var text = behind.GetNextInsertionPosition(LogicalDirection.Forward)!;

        await Assert.That(front.CompareTo(container.ContentStart)).IsEqualTo(0);
        await Assert.That(behind.CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(text.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
        await Assert.That(text.GetNextInsertionPosition(LogicalDirection.Backward)!.CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(behind.GetNextInsertionPosition(LogicalDirection.Backward)!.CompareTo(container.ContentStart)).IsEqualTo(0);
        await Assert.That(front.GetNextInsertionPosition(LogicalDirection.Backward)!.CompareTo(endOfFirst)).IsEqualTo(0);
    }

    /// <summary>An outer edge of a container normalizes into the container in the direction of the container, and away from it in the other direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnOuterEdgeOfAContainerNormalizesIntoIt()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        _ = Document(TextParagraph("ab"), container, TextParagraph("cd"));

        await Assert.That(container.ElementStart.GetInsertionPosition(LogicalDirection.Forward).CompareTo(container.ContentStart)).IsEqualTo(0);
        await Assert.That(container.ElementEnd.GetInsertionPosition(LogicalDirection.Backward).CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(container.ElementStart.GetInsertionPosition(LogicalDirection.Backward).GetTextInRun(LogicalDirection.Backward)).IsEqualTo("ab");
        await Assert.That(container.ElementEnd.GetInsertionPosition(LogicalDirection.Forward).GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
    }

    /// <summary>A range from the position in front of the object to the one behind it holds exactly the object, as <c>TextRangeBase.GetUIElementSelected</c> expects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeAcrossTheObjectKeepsItsTwoInsertionPositions()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var container = new BlockUIContainer(element);
        _ = Document(TextParagraph("ab"), container, TextParagraph("cd"));

        var range = new TextRange(container.ContentStart, container.ContentEnd);

        await Assert.That(range.Start.CompareTo(container.ContentStart)).IsEqualTo(0);
        await Assert.That(range.End.CompareTo(container.ContentEnd)).IsEqualTo(0);
        await Assert.That(range.Start.GetOffsetToPosition(range.End)).IsEqualTo(1);
        await Assert.That(range.Start.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(element);
        await Assert.That(range.Text).IsEqualTo(" ");
    }

    /// <summary>The right arrow moves the caret from the end of the text before a container onto the container, in front of its object, and on to the text after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheRightArrowMovesTheCaretOntoTheContainer()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        var document = Document(TextParagraph("ab"), container, TextParagraph("cd"));
        var editor = Create(document);
        PlaceAtEndOfFirstParagraph(editor, document);

        EditingCommands.MoveRightByCharacter.Execute(null, editor);
        var onContainer = editor.CaretPosition;
        EditingCommands.MoveRightByCharacter.Execute(null, editor);
        await Assert.That(editor.CaretPosition.CompareTo(container.ContentEnd)).IsEqualTo(0);
        EditingCommands.MoveRightByCharacter.Execute(null, editor);
        EditingCommands.MoveRightByCharacter.Execute(null, editor);

        await Assert.That(onContainer.Parent).IsSameReferenceAs(container);
        await Assert.That(onContainer.GetPointerContext(LogicalDirection.Forward)).IsEqualTo(TextPointerContext.EmbeddedElement);
        await Assert.That(editor.CaretPosition.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("c");
        await Assert.That(editor.CaretPosition.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
    }

    /// <summary>The left arrow moves the caret from the text after a container behind its object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheLeftArrowMovesTheCaretOntoTheContainer()
    {
        var container = new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight)));
        var document = Document(TextParagraph("ab"), container, TextParagraph("cd"));
        var editor = Create(document);
        var start = document.Blocks.LastBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        editor.Selection.Select(start, start);

        EditingCommands.MoveLeftByCharacter.Execute(null, editor);

        await Assert.That(editor.CaretPosition.Parent).IsSameReferenceAs(container);
        await Assert.That(editor.CaretPosition.CompareTo(container.ContentEnd)).IsEqualTo(0);
    }

    /// <summary>Selecting right from in front of the object selects the container as an embedded object: the selection holds the object and nothing else.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectingRightFromTheCaretOnTheContainerSelectsTheObject()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var container = new BlockUIContainer(element);
        var document = Document(TextParagraph("ab"), container, TextParagraph("cd"));
        var editor = Create(document);
        PlaceAtEndOfFirstParagraph(editor, document);
        EditingCommands.MoveRightByCharacter.Execute(null, editor);

        EditingCommands.SelectRightByCharacter.Execute(null, editor);

        await Assert.That(editor.Selection.IsEmpty).IsFalse();
        await Assert.That(editor.Selection.Start.GetOffsetToPosition(editor.Selection.End)).IsEqualTo(1);
        await Assert.That(editor.Selection.Start.GetAdjacentElement(LogicalDirection.Forward)).IsSameReferenceAs(element);
        await Assert.That(editor.Selection.End.GetAdjacentElement(LogicalDirection.Backward)).IsSameReferenceAs(element);
        await Assert.That(editor.Selection.Text).IsEqualTo(" ");
    }

    /// <summary>Selecting left from the text after a container selects the object, and a Delete then removes the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectingLeftFromTheTextAfterTheContainerSelectsTheObjectAndDeleteRemovesIt()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var document = Document(TextParagraph("ab"), new BlockUIContainer(element), TextParagraph("cd"));
        var editor = Create(document);
        var start = document.Blocks.LastBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        editor.Selection.Select(start, start);

        EditingCommands.MoveLeftByCharacter.Execute(null, editor);
        EditingCommands.SelectLeftByCharacter.Execute(null, editor);
        var selectedObject = editor.Selection.Start.GetAdjacentElement(LogicalDirection.Forward);
        var selectedLength = editor.Selection.Start.GetOffsetToPosition(editor.Selection.End);
        EditingCommands.Delete.Execute(null, editor);

        await Assert.That(selectedObject).IsSameReferenceAs(element);
        await Assert.That(selectedLength).IsEqualTo(1);
        await Assert.That(document.Blocks.Count).IsEqualTo(TwoBlocks);
        await Assert.That(document.Blocks[0]).IsTypeOf<Paragraph>();
        await Assert.That(document.Blocks[1]).IsTypeOf<Paragraph>();
    }

    /// <summary>Text appended to a document that ends with a container goes into a paragraph after the container, which keeps its place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppendedTextAfterATrailingContainerGoesIntoANewParagraph()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))));
        var editor = Create(document);

        editor.AppendText("x");

        await Assert.That(document.Blocks.Count).IsEqualTo(ThreeBlocks);
        await Assert.That(document.Blocks[1]).IsTypeOf<BlockUIContainer>();
        await Assert.That(new TextRange(document.Blocks[0].ContentStart, document.Blocks[0].ContentEnd).Text).IsEqualTo("ab");
        await Assert.That(new TextRange(document.Blocks[2].ContentStart, document.Blocks[2].ContentEnd).Text).IsEqualTo("x");
    }

    /// <summary>Puts the caret at the end of the first paragraph of a document.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="document">The document of the editor.</param>
    private static void PlaceAtEndOfFirstParagraph(RichTextBox editor, FlowDocument document)
    {
        var end = document.Blocks.FirstBlock.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        editor.Selection.Select(end, end);
    }

    /// <summary>Checks whether a visual lies below another one.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="ancestor">The possible ancestor.</param>
    /// <returns>Whether the ancestor is on the path from the visual to the root.</returns>
    private static bool IsUnder(DependencyObject visual, DependencyObject ancestor)
    {
        for (var current = visual; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }
}
