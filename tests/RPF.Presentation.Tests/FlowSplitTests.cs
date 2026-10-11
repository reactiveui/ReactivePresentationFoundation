// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the pieces of the pagination of floaters, figures and embedded elements.</summary>
[NotInParallel]
public sealed class FlowSplitTests
{
    /// <summary>The width of the pages of the tests: room for one column of twenty characters.</summary>
    private const double PageWidth = 200;

    /// <summary>The width of the figures.</summary>
    private const double FigureWidth = 60;

    /// <summary>The height of the figures: two lines.</summary>
    private const double TwoLineFigure = LineHeight * 2;

    /// <summary>The top of a figure of two lines at the bottom of a page of four lines.</summary>
    private const double BottomTop = FourLinePage - TwoLineFigure;

    /// <summary>The top of a figure of two lines in the middle of a page of four lines.</summary>
    private const double CenterTop = BottomTop / 2;

    /// <summary>The bottom padding of the page of the page anchor test.</summary>
    private const double BottomPadding = LineHeight;

    /// <summary>The number of characters of one line of the page.</summary>
    private const int LineLength = 20;

    /// <summary>The number of characters of three lines of the page.</summary>
    private const int ThreeLines = LineLength * 3;

    /// <summary>The number of characters of two lines of the page.</summary>
    private const int TwoLines = LineLength * 2;

    /// <summary>The number of characters of five lines of the page.</summary>
    private const int FiveLines = LineLength * 5;

    /// <summary>The length of the break that ends a paragraph.</summary>
    private const int BreakLength = 2;

    /// <summary>The number of pages of the tests that cut once.</summary>
    private const int TwoPages = 2;

    /// <summary>The width of the floaters of the tests.</summary>
    private const double NarrowFloater = 40;

    /// <summary>The number of paragraphs of the floater that is taller than a page.</summary>
    private const int TallFloaterParagraphs = 6;

    /// <summary>The width of the column of the list test.</summary>
    private const double ListWidth = 100;

    /// <summary>The height of the element of the block container tests.</summary>
    private const double ElementHeight = 50;

    /// <summary>The page padding of the rich text box that leaves the caret room.</summary>
    private const double CaretPadding = 5;

    /// <summary>The number of items of the list that does not fit one page.</summary>
    private const int ItemCount = 6;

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

    /// <summary>A figure anchored to the bottom of the content sits at the bottom of the content area, with the text flowing above it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentBottomFigureSitsAtTheBottomOfTheContent()
    {
        var paginator = Paginate(Document(Anchored(MakeFigure(FigureVerticalAnchor.ContentBottom, true), "xy")), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await Assert.That(HostOf(ColumnsOf(page)[0]).GetCharacterRect(0).Y).IsEqualTo(BottomTop);
    }

    /// <summary>A figure anchored to the center of the content sits in the middle of the content area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentCenterFigureIsCentered()
    {
        var paginator = Paginate(Document(Anchored(MakeFigure(FigureVerticalAnchor.ContentCenter, true), "xy")), PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await Assert.That(HostOf(ColumnsOf(page)[0]).GetCharacterRect(0).Y).IsEqualTo(CenterTop);
    }

    /// <summary>A figure anchored to the bottom of the page reaches the bottom edge of the page, below the content area, and the content anchor stops at the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageBottomFigureReachesTheEdgeOfThePage()
    {
        var pageAnchored = Document(Anchored(MakeFigure(FigureVerticalAnchor.PageBottom, true), "xy"));
        pageAnchored.PagePadding = new(0, 0, 0, BottomPadding);
        var contentAnchored = Document(Anchored(MakeFigure(FigureVerticalAnchor.ContentBottom, true), "xy"));
        contentAnchored.PagePadding = new(0, 0, 0, BottomPadding);
        using var first = Paginate(pageAnchored, PageWidth, FourLinePage).GetPage(0);
        using var second = Paginate(contentAnchored, PageWidth, FourLinePage).GetPage(0);

        await Assert.That(HostOf(ColumnsOf(first)[0]).GetCharacterRect(0).Y).IsEqualTo(BottomTop);
        await Assert.That(HostOf(ColumnsOf(second)[0]).GetCharacterRect(0).Y).IsEqualTo(BottomTop - BottomPadding);
    }

    /// <summary>A figure anchored to the top of the content stays at its anchor line when text came before it on the page, because the text of the page is already formatted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentTopFigureBelowTextStaysAtItsAnchorLine()
    {
        var document = Document(TextParagraph(new('a', TwoLines)), Anchored(MakeFigure(FigureVerticalAnchor.ContentTop, true), "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await Assert.That(HostOf(ColumnsOf(page)[0]).GetCharacterRect(TwoLines + BreakLength).Y).IsEqualTo(TwoLineFigure);
    }

    /// <summary>A figure that is aligned to the bottom but does not fit below its anchor line moves to the bottom of the next page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BottomFigureThatDoesNotFitMovesToTheNextPage()
    {
        var document = Document(TextParagraph(new('a', ThreeLines)), Anchored(MakeFigure(FigureVerticalAnchor.ContentBottom, true), "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(0);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(HostOf(ColumnsOf(page)[0]).GetCharacterRect(ThreeLines + BreakLength).Y).IsEqualTo(FourLinePage + BottomTop);
    }

    /// <summary>A figure on the second page is aligned in the content area of the second page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureIsAlignedInThePageOfItsAnchor()
    {
        var document = Document(TextParagraph(new('a', FiveLines)), Anchored(MakeFigure(FigureVerticalAnchor.ContentBottom, true), "xy"));
        var paginator = Paginate(document, PageWidth, FourLinePage);
        using var page = paginator.GetPage(1);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(HostOf(ColumnsOf(page)[0]).GetCharacterRect(FiveLines + BreakLength).Y).IsEqualTo(FourLinePage + BottomTop);
        await Assert.That(ColumnsOf(page)[0].Height).IsEqualTo(FourLinePage);
    }

    /// <summary>A floater that does not fit the rest of the page continues at the top of the next page, and the text beside it stays where it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterThatDoesNotFitContinuesOnTheNextPage()
    {
        var paginator = Paginate(MakeSplitDocument(out _, out _), HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("p0p1p2f1xy");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("f2f3zz");
    }

    /// <summary>A floater that is taller than a page continues on as many pages as it needs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterTallerThanAPageContinuesOnTheNextPage()
    {
        var texts = new string[TallFloaterParagraphs];
        for (var index = 0; index < texts.Length; index++)
        {
            texts[index] = $"f{index + 1}";
        }

        var paginator = Paginate(Document(Anchored(MakeFloater(texts), "xy")), HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("f1f2f3f4xy");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("f5f6");
    }

    /// <summary>The page of an offset is the page that shows it, also when a floater that lies before the offset in the text continues on the next page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageNumberFollowsTheTextOfASplitFloater()
    {
        var document = MakeSplitDocument(out var lastFloaterParagraph, out var anchorText);
        var paginator = (DynamicDocumentPaginator)Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(anchorText))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(lastFloaterParagraph))).IsEqualTo(1);
    }

    /// <summary>The element of a block container is shown on the page that holds the container, as the real element and not as a stand-in.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockContainerShowsItsElementOnThePage()
    {
        var element = new SizedChild(new(HundredWide, ElementHeight));
        var document = Document(LinesParagraph(1), new BlockUIContainer(element) { Margin = default });
        var paginator = Paginate(document, HundredWide, FourLinePage);
        using var first = paginator.GetPage(0);

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNull();
        var second = paginator.GetPage(1);

        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
        await Assert.That(element.RenderSize.Height).IsEqualTo(ElementHeight);
        second.Dispose();
        await Assert.That(VisualTreeHelper.GetParent(element)).IsNull();
    }

    /// <summary>An element has one visual parent: the page that is built last takes it from the page that showed it before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementMovesToTheLatestPage()
    {
        var element = new SizedChild(new(HundredWide, ElementHeight));
        var document = Document(LinesParagraph(1), new BlockUIContainer(element) { Margin = default });
        var paginator = Paginate(document, HundredWide, FourLinePage);
        using var first = paginator.GetPage(1);
        using var second = paginator.GetPage(1);
        var host = HostOf(ColumnsOf(second)[0]);
        DependencyObject? ancestor = element;
        while (ancestor is not null && !ReferenceEquals(ancestor, host))
        {
            ancestor = VisualTreeHelper.GetParent(ancestor);
        }

        await Assert.That(ancestor).IsEqualTo(host);
    }

    /// <summary>The items of a list are paginated with the rest of the text: a page ends at an item boundary and the next page goes on with the next items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListItemsArePaginatedWithTheirText()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = default };
        for (var index = 0; index < ItemCount; index++)
        {
            list.ListItems.Add(new(TextParagraph($"i{index}")));
        }

        var paginator = Paginate(Document(list), ListWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("i0i1i2i3");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("i4i5");
    }

    /// <summary>The rich text box gives its document a page padding that leaves the caret room at the left and right edges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxSetsThePagePaddingOfItsDocument()
    {
        var document = Document(TextParagraph("ab"));

        _ = Create(document);

        var expected = new Thickness(CaretPadding, 0, CaretPadding, 0);

        await Assert.That(document.PagePadding).IsEqualTo(expected);
    }

    /// <summary>Creates a document of three paragraphs, a paragraph that holds a floater of three lines and an anchor text, and a last paragraph.</summary>
    /// <param name="lastFloaterParagraph">Receives the last paragraph of the floater.</param>
    /// <param name="anchorText">Receives the run that follows the anchor.</param>
    /// <returns>The document.</returns>
    private static FlowDocument MakeSplitDocument(out Paragraph lastFloaterParagraph, out Run anchorText)
    {
        var floater = MakeFloater("f1", "f2", "f3");
        lastFloaterParagraph = (Paragraph)floater.Blocks.LastBlock;
        anchorText = new("xy");
        var anchored = new Paragraph { Margin = default };
        anchored.Inlines.Add(floater);
        anchored.Inlines.Add(anchorText);
        return Document(TextParagraph("p0"), TextParagraph("p1"), TextParagraph("p2"), anchored, TextParagraph("zz"));
    }

    /// <summary>Creates a figure of two lines without margin, border and padding.</summary>
    /// <param name="anchor">The vertical anchor.</param>
    /// <param name="canDelay">Whether the figure may move to the next column.</param>
    /// <returns>The figure.</returns>
    private static Figure MakeFigure(FigureVerticalAnchor anchor, bool canDelay)
    {
        var figure = new Figure
        {
            Width = new(FigureWidth),
            Height = new(TwoLineFigure),
            Margin = default,
            Padding = default,
            VerticalAnchor = anchor,
            CanDelayPlacement = canDelay,
        };
        figure.Blocks.Add(TextParagraph("ab"));
        return figure;
    }

    /// <summary>Creates a floater that holds one paragraph for each text.</summary>
    /// <param name="texts">The texts of the paragraphs.</param>
    /// <returns>The floater.</returns>
    private static Floater MakeFloater(params string[] texts)
    {
        var floater = new Floater { Width = NarrowFloater, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var text in texts)
        {
            floater.Blocks.Add(TextParagraph(text));
        }

        return floater;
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
