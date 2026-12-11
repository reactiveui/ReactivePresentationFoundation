// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a block container takes one embedded object position in the text of a flow document, and that a page takes the element from the page that showed it before.</summary>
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

    /// <summary>The number of blocks of the document without the container.</summary>
    private const int TwoBlocks = 2;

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
