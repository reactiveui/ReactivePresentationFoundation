// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a block container inside a floater or a figure shows its real element, in the editor and on the pages of a paginated document.</summary>
[NotInParallel]
public sealed class FlowAnchoredElementTests
{
    /// <summary>The width of the element of the block container.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element of the block container.</summary>
    private const double ElementHeight = 20;

    /// <summary>The width of the floaters and figures.</summary>
    private const double BlockWidth = 40;

    /// <summary>The offset of the first character of the paragraph that holds the floater, after the embedded object position of the container.</summary>
    private const int AfterEmbeddedPosition = 1;

    /// <summary>The width of the pages of the tests: room for one column of twenty characters.</summary>
    private const double PageWidth = 200;

    /// <summary>The size of the element of the block container.</summary>
    private static readonly Size ElementSize = new(ElementWidth, ElementHeight);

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

    /// <summary>The element of a block container in a floater is attached to the editor and drawn at the place of the floater.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorShowsTheElementOfAFloater()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var editor = Create(Document(Anchored(MakeFloater(element), "xy")));

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
        await Assert.That(element.RenderSize).IsEqualTo(ElementSize);
        var origin = element.TransformToAncestor(editor)!.Transform(default);
        var text = editor.GetCharacterRect(AfterEmbeddedPosition);
        await Assert.That(origin.X + BlockWidth).IsEqualTo(text.X);
        await Assert.That(origin.Y).IsEqualTo(text.Y);
    }

    /// <summary>The element of a block container in a figure is attached to the editor and drawn at the place of the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorShowsTheElementOfAFigure()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var editor = Create(Document(Anchored(MakeFigure(element), "xy")));

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
        await Assert.That(element.RenderSize).IsEqualTo(ElementSize);
        var origin = element.TransformToAncestor(editor)!.Transform(default);
        var text = editor.GetCharacterRect(AfterEmbeddedPosition);
        await Assert.That(origin.X + BlockWidth).IsEqualTo(text.X);
        await Assert.That(origin.Y).IsEqualTo(text.Y);
    }

    /// <summary>A floater element that the document holds in a list item or a table cell is shown as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorShowsTheElementOfAFloaterInAListItem()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var list = new List(new ListItem(Anchored(MakeFloater(element), "xy")));
        _ = Create(Document(list));

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
    }

    /// <summary>The element of a floater leaves the editor when the floater is removed from the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorReleasesTheElementWhenTheFloaterIsRemoved()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var paragraph = Anchored(MakeFloater(element), "xy");
        var document = Document(paragraph);
        var editor = Create(document);
        var attached = VisualTreeHelper.GetParent(element) is not null;

        document.Blocks.Clear();
        document.Blocks.Add(TextParagraph("xy"));
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));

        await Assert.That(attached).IsTrue();
        await Assert.That(VisualTreeHelper.GetParent(element)).IsNull();
    }

    /// <summary>The element of a block container in a floater is shown on the page, in the editor of its column, as the real element and not as a stand-in.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageShowsTheElementOfAFloater()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var paginator = Paginate(Document(Anchored(MakeFloater(element), "xy")), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await AssertShownAtTheAnchor(element, HostOf(ColumnsOf(page)[0]));
    }

    /// <summary>The element of a block container in a figure is shown on the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageShowsTheElementOfAFigure()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var paginator = Paginate(Document(Anchored(MakeFigure(element), "xy")), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await AssertShownAtTheAnchor(element, HostOf(ColumnsOf(page)[0]));
    }

    /// <summary>A document that holds an element inside its text keeps one editor for each column, and the block container of a floater still shows its element there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageWithInlineElementsShowsTheElementOfAFloater()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var anchored = Anchored(MakeFloater(element), "xy");
        anchored.Inlines.Add(new InlineUIContainer(new SizedChild(new(ElementHeight, ElementHeight))));
        var paginator = Paginate(Document(anchored), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await AssertShownAtTheAnchor(element, HostOf(ColumnsOf(page)[0]));
    }

    /// <summary>A block container at the top level of a document that holds an element inside its text shows its element on the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageWithInlineElementsShowsTheElementOfABlockContainer()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var first = TextParagraph("xy");
        first.Inlines.Add(new InlineUIContainer(new SizedChild(new(ElementHeight, ElementHeight))));
        var paginator = Paginate(Document(first, new BlockUIContainer(element) { Margin = default }), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
        await Assert.That(element.RenderSize).IsEqualTo(ElementSize);
    }

    /// <summary>Checks that an element sits at the place of the floater or figure that holds it, with the text of the paragraph flowing beside it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="host">The editor of the column.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertShownAtTheAnchor(SizedChild element, RichTextBox host)
    {
        DependencyObject? ancestor = element;
        while (ancestor is not null && !ReferenceEquals(ancestor, host))
        {
            ancestor = VisualTreeHelper.GetParent(ancestor);
        }

        await Assert.That(ancestor).IsEqualTo(host);
        await Assert.That(element.RenderSize).IsEqualTo(ElementSize);
        var origin = element.TransformToAncestor(host)!.Transform(default);
        var text = host.GetCharacterRect(AfterEmbeddedPosition);
        await Assert.That(origin.X + BlockWidth).IsEqualTo(text.X);
        await Assert.That(origin.Y).IsEqualTo(text.Y);
    }

    /// <summary>Creates a floater without margin and padding that holds a block container.</summary>
    /// <param name="element">The element of the block container.</param>
    /// <returns>The floater.</returns>
    private static Floater MakeFloater(UIElement element)
    {
        var floater = new Floater { Width = BlockWidth, HorizontalAlignment = HorizontalAlignment.Left, Margin = default, Padding = default };
        floater.Blocks.Add(new BlockUIContainer(element) { Margin = default });
        return floater;
    }

    /// <summary>Creates a figure without margin and padding that holds a block container.</summary>
    /// <param name="element">The element of the block container.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(UIElement element)
    {
        var figure = new Figure { Width = new(BlockWidth), HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft, Margin = default, Padding = default };
        figure.Blocks.Add(new BlockUIContainer(element) { Margin = default });
        return figure;
    }

    /// <summary>Creates a paragraph that starts with an anchored block and goes on with a text.</summary>
    /// <param name="block">The figure or floater.</param>
    /// <param name="text">The text that follows the anchor.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Anchored(AnchoredBlock block, string text)
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(block);
        paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }
}
