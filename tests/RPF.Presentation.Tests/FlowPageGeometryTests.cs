// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the paginator of a flow document applies the page size, size limits and padding of the document to the size the viewer offers.</summary>
[NotInParallel]
public sealed class FlowPageGeometryTests
{
    /// <summary>The width the viewer offers.</summary>
    private const double ViewerWidth = 400;

    /// <summary>The height the viewer offers.</summary>
    private const double ViewerHeight = 300;

    /// <summary>A page width the document sets.</summary>
    private const double DocumentWidth = 500;

    /// <summary>A page height the document sets.</summary>
    private const double DocumentHeight = 250;

    /// <summary>A maximum that is below what the viewer offers.</summary>
    private const double LowMaximum = 300;

    /// <summary>A maximum for the height that is below what the viewer offers.</summary>
    private const double LowMaximumHeight = 200;

    /// <summary>A minimum that is above what the viewer offers.</summary>
    private const double HighMinimum = 450;

    /// <summary>A minimum for the height that is above what the viewer offers.</summary>
    private const double HighMinimumHeight = 350;

    /// <summary>The left padding of the padding tests.</summary>
    private const double PaddingLeft = 10;

    /// <summary>The top padding of the padding tests.</summary>
    private const double PaddingTop = 20;

    /// <summary>The right padding of the padding tests.</summary>
    private const double PaddingRight = 30;

    /// <summary>The bottom padding of the padding tests.</summary>
    private const double PaddingBottom = 40;

    /// <summary>An explicit line height whose size is used by automatic padding.</summary>
    private const double TallLine = 20;

    /// <summary>The number of paragraphs of the page count test.</summary>
    private const int ParagraphCount = 10;

    /// <summary>The number of pages the ten paragraphs fill at four lines per page.</summary>
    private const int ThreePages = 3;

    /// <summary>The number of pages the long paragraph fills.</summary>
    private const int TwoPages = 2;

    /// <summary>The height of a page that holds two lines.</summary>
    private const double TwoLinePage = 28;

    /// <summary>The height of a page that padding reduces to three lines.</summary>
    private const double PaddedPage = 92;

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

    /// <summary>A document that sets no page size gets the size the viewer offers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewerSizeIsThePageSizeWhenTheDocumentSetsNone()
    {
        var paginator = Paginate(Document(TextParagraph("ab")), ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.Size.Width).IsEqualTo(ViewerWidth);
        await Assert.That(page.Size.Height).IsEqualTo(ViewerHeight);
    }

    /// <summary>The page width and height of the document win over the size the viewer offers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentPageSizeWinsOverTheViewer()
    {
        var document = Document(TextParagraph("ab"));
        document.PageWidth = DocumentWidth;
        document.PageHeight = DocumentHeight;
        var paginator = Paginate(document, ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.Size.Width).IsEqualTo(DocumentWidth);
        await Assert.That(page.Size.Height).IsEqualTo(DocumentHeight);
    }

    /// <summary>The maximum page size limits the size the viewer offers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximumPageSizeLimitsTheViewer()
    {
        var document = Document(TextParagraph("ab"));
        document.MaxPageWidth = LowMaximum;
        document.MaxPageHeight = LowMaximumHeight;
        var paginator = Paginate(document, ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.Size.Width).IsEqualTo(LowMaximum);
        await Assert.That(page.Size.Height).IsEqualTo(LowMaximumHeight);
    }

    /// <summary>The minimum page size raises the size the viewer offers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimumPageSizeRaisesTheViewer()
    {
        var document = Document(TextParagraph("ab"));
        document.MinPageWidth = HighMinimum;
        document.MinPageHeight = HighMinimumHeight;
        var paginator = Paginate(document, ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.Size.Width).IsEqualTo(HighMinimum);
        await Assert.That(page.Size.Height).IsEqualTo(HighMinimumHeight);
    }

    /// <summary>An explicit page width ignores the maximum and the minimum.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitPageWidthIgnoresTheLimits()
    {
        var document = Document(TextParagraph("ab"));
        document.PageWidth = DocumentWidth;
        document.MaxPageWidth = LowMaximum;
        var paginator = Paginate(document, ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.Size.Width).IsEqualTo(DocumentWidth);
    }

    /// <summary>The page padding is the margin of the content box of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagePaddingIsTheMarginOfTheContentBox()
    {
        var document = Document(TextParagraph("ab"));
        document.PagePadding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom);
        var paginator = Paginate(document, ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.ContentBox.X).IsEqualTo(PaddingLeft);
        await Assert.That(page.ContentBox.Y).IsEqualTo(PaddingTop);
        await Assert.That(page.ContentBox.Width).IsEqualTo(ViewerWidth - PaddingLeft - PaddingRight);
        await Assert.That(page.ContentBox.Height).IsEqualTo(ViewerHeight - PaddingTop - PaddingBottom);
    }

    /// <summary>An automatic page padding is one line high on every side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticPagePaddingIsOneLine()
    {
        var document = Document(TextParagraph("ab"));
        var paginator = PaginatorOf(document);
        paginator.PageSize = new(ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.ContentBox.X).IsEqualTo(LineHeight);
        await Assert.That(page.ContentBox.Y).IsEqualTo(LineHeight);
        await Assert.That(page.ContentBox.Width).IsEqualTo(ViewerWidth - LineHeight - LineHeight);
        await Assert.That(page.ContentBox.Height).IsEqualTo(ViewerHeight - LineHeight - LineHeight);
    }

    /// <summary>An automatic page padding follows the line height of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticPagePaddingFollowsTheLineHeightOfTheDocument()
    {
        var document = Document(TextParagraph("ab"));
        document.LineHeight = TallLine;
        var paginator = PaginatorOf(document);
        paginator.PageSize = new(ViewerWidth, ViewerHeight);

        using var page = paginator.GetPage(0);

        await Assert.That(page.ContentBox.X).IsEqualTo(TallLine);
        await Assert.That(page.ContentBox.Y).IsEqualTo(TallLine);
    }

    /// <summary>The page height decides how many lines a page holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageHeightDecidesThePageCount()
    {
        var document = Document();
        for (var index = 0; index < ParagraphCount; index++)
        {
            document.Blocks.Add(TextParagraph($"p{index}"));
        }

        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(ThreePages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("p0p1p2p3");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("p4p5p6p7");
        await Assert.That(PageText(paginator, ThreePages - TwoPages)).IsEqualTo("p4p5p6p7");
        await Assert.That(PageText(paginator, TwoPages)).IsEqualTo("p8p9");
    }

    /// <summary>The width of the content box is the width the text wraps at.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentWidthIsTheWrappingWidth()
    {
        var document = Document(LinesParagraph(ThreePages));
        var paginator = Paginate(document, HundredWide, TwoLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoPages));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(1, 'c'));
    }

    /// <summary>The padding takes room from the page, so fewer lines fit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagePaddingReducesTheRoomForText()
    {
        var document = Document(LinesParagraph(ThreePages + 1));
        document.PagePadding = new(0, PaddingTop, 0, PaddingTop);

        var paginator = PaginatorOf(document);
        paginator.PageSize = new(HundredWide, PaddedPage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(ThreePages));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(1, 'd'));
    }

    /// <summary>A new page size from the viewer repaginates the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingThePageSizeRepaginates()
    {
        var document = Document(LinesParagraph(ThreePages));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        var before = paginator.PageCount;

        paginator.PageSize = new(HundredWide, TwoLinePage);

        await Assert.That(before).IsEqualTo(1);
        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
    }
}
