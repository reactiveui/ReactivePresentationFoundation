// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the number, width and position of the columns of a page, the flow of text between them, the rule between columns and positions inside columns.</summary>
[NotInParallel]
public sealed class FlowColumnTests
{
    /// <summary>The width of the pages of the column tests: room for two columns of one hundred pixels.</summary>
    private const double PageWidth = 300;

    /// <summary>The preferred width of a column.</summary>
    private const double Preferred = 100;

    /// <summary>The space between two columns.</summary>
    private const double Gap = 10;

    /// <summary>The width of a column that shares the free space of the page: 100 plus half of 90.</summary>
    private const double SharedWidth = 145;

    /// <summary>The left edge of the second column when the columns share the free space.</summary>
    private const double SharedLeft = SharedWidth + Gap;

    /// <summary>The left edge of the second column when the columns keep their width.</summary>
    private const double FixedLeft = Preferred + Gap;

    /// <summary>The width of a page that holds three automatic columns.</summary>
    private const double WidePage = 700;

    /// <summary>The number of columns of the wide page.</summary>
    private const int ThreeColumns = 3;

    /// <summary>The divisor that gives half.</summary>
    private const double Halves = 2;

    /// <summary>The number of columns of the narrow page.</summary>
    private const int TwoColumns = 2;

    /// <summary>The number of paragraphs that fill one column and a half.</summary>
    private const int SixParagraphs = 6;

    /// <summary>The number of paragraphs that fill the three columns of the wide page.</summary>
    private const int TwelveParagraphs = 12;

    /// <summary>The number of lines of a column.</summary>
    private const int FourLines = 4;

    /// <summary>The thickness of the column rule.</summary>
    private const double RuleWidth = 2;

    /// <summary>The offset of the first character of the fifth paragraph.</summary>
    private const int FifthParagraph = 16;

    /// <summary>The distance of the point that is hit from the top of the second column.</summary>
    private const double HitOffset = 2;

    /// <summary>The height of two lines.</summary>
    private const double TwoLineHeight = 28;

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

    /// <summary>The number of columns is as many of the preferred width and gap as fit, and flexible columns share the free space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlexibleColumnsShareTheFreeSpace()
    {
        var document = Columns(SixParagraphs);
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(paginator.PageCount).IsEqualTo(1);
        await Assert.That(columns.Count).IsEqualTo(TwoColumns);
        await Assert.That(Canvas.GetLeft(columns[0])).IsEqualTo(0);
        await Assert.That(columns[0].Width).IsEqualTo(SharedWidth);
        await Assert.That(Canvas.GetLeft(columns[1])).IsEqualTo(SharedLeft);
        await Assert.That(columns[1].Width).IsEqualTo(SharedWidth);
    }

    /// <summary>Columns of a fixed width keep their width and leave the free space at the right of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedColumnsKeepTheirWidth()
    {
        var document = Columns(SixParagraphs);
        document.IsColumnWidthFlexible = false;
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(columns.Count).IsEqualTo(TwoColumns);
        await Assert.That(columns[0].Width).IsEqualTo(Preferred);
        await Assert.That(Canvas.GetLeft(columns[1])).IsEqualTo(FixedLeft);
        await Assert.That(columns[1].Width).IsEqualTo(Preferred);
    }

    /// <summary>The text fills a column to the bottom of the page, then continues at the top of the next column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextFlowsFromColumnToColumn()
    {
        var document = Columns(SixParagraphs);
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(ColumnText(columns[0])).IsEqualTo("p0p1p2p3");
        await Assert.That(ColumnText(columns[1])).IsEqualTo("p4p5");
        await Assert.That(columns[1].Height).IsEqualTo(TwoLineHeight);
    }

    /// <summary>When every column of a page is full, the text continues on the next page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextContinuesOnTheNextPage()
    {
        var document = Columns(TwelveParagraphs);
        var paginator = Paginate(document, PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoColumns);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("p0p1p2p3p4p5p6p7");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("p8p9p10p11");
    }

    /// <summary>Without a column width, a column is twenty times the font size wide, so a narrow page has one column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticColumnWidthIsTwentyFontSizes()
    {
        var document = Columns(SixParagraphs);
        document.ColumnWidth = double.NaN;
        var narrow = Paginate(document, PageWidth, FourLinePage);

        await Assert.That(CountColumns(narrow)).IsEqualTo(1);
        await Assert.That(narrow.PageCount).IsEqualTo(TwoColumns);

        var wide = Paginate(Columns(TwelveParagraphs, double.NaN), WidePage, FourLinePage);

        await Assert.That(CountColumns(wide)).IsEqualTo(ThreeColumns);
        await Assert.That(wide.PageCount).IsEqualTo(1);
    }

    /// <summary>A rule is drawn in the middle of the gap between two columns when the document has a rule width and brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuleIsDrawnInTheMiddleOfTheGap()
    {
        var document = Columns(SixParagraphs);
        document.ColumnRuleBrush = Brushes.Red;
        document.ColumnRuleWidth = RuleWidth;
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var rules = RulesOf(page);
        var rule = rules[0];

        await Assert.That(rules.Count).IsEqualTo(1);
        await Assert.That(rule.X1).IsEqualTo(SharedLeft - (Gap / Halves));
        await Assert.That(rule.X2).IsEqualTo(rule.X1);
        await Assert.That(rule.Y1).IsEqualTo(0);
        await Assert.That(rule.Y2).IsEqualTo(FourLinePage);
        await Assert.That(rule.StrokeThickness).IsEqualTo(RuleWidth);
        await Assert.That(rule.Stroke).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>No rule is drawn when the rule width is zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoRuleWithoutAWidth()
    {
        var document = Columns(SixParagraphs);
        document.ColumnRuleBrush = Brushes.Red;
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);

        await Assert.That(RulesOf(page).Count).IsEqualTo(0);
    }

    /// <summary>A block that breaks the column before it starts the next column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreakColumnBeforeStartsTheNextColumn()
    {
        var document = Columns(SixParagraphs);
        ParagraphAt(document, TwoColumns).BreakColumnBefore = true;
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var columns = ColumnsOf(page);

        await Assert.That(ColumnText(columns[0])).IsEqualTo("p0p1");
        await Assert.That(ColumnText(columns[1])).IsEqualTo("p2p3p4p5");
    }

    /// <summary>A column break in the last column moves the block to the next page, and a page break ends the page whatever columns are left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreaksCanEndAPage()
    {
        var document = Columns(SixParagraphs);
        ParagraphAt(document, 1).BreakPageBefore = true;
        var paginator = Paginate(document, PageWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoColumns);
        await Assert.That(CountColumns(paginator)).IsEqualTo(1);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("p0");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("p1p2p3p4p5");
    }

    /// <summary>The editor of a column resolves positions: a character rectangle and a point inside the second column map to the text of that column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsResolveInsideAColumn()
    {
        var document = Columns(SixParagraphs);
        var paginator = Paginate(document, PageWidth, FourLinePage);

        using var page = paginator.GetPage(0);
        var column = ColumnsOf(page)[1];
        var host = HostOf(column);

        await Assert.That(Canvas.GetLeft(column)).IsEqualTo(SharedLeft);
        await Assert.That(column.Width).IsEqualTo(SharedWidth);
        await Assert.That(Canvas.GetTop(host)).IsEqualTo(-FourLinePage);
        await Assert.That(host.GetCharacterRect(FifthParagraph).Y).IsEqualTo(FourLinePage);
        await Assert.That(host.HitTestPosition(new(HitOffset, FourLinePage + HitOffset))).IsEqualTo(FifthParagraph);
    }

    /// <summary>Counts the columns of the first page.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The number of columns.</returns>
    private static int CountColumns(DocumentPaginator paginator)
    {
        using var page = paginator.GetPage(0);
        return ColumnsOf(page).Count;
    }

    /// <summary>Creates a document of one line paragraphs with a column width of one hundred pixels and a gap of ten.</summary>
    /// <param name="paragraphs">The number of paragraphs: p0, p1 and so on.</param>
    /// <param name="width">The column width.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Columns(int paragraphs, double width = Preferred)
    {
        var document = Document();
        for (var index = 0; index < paragraphs; index++)
        {
            document.Blocks.Add(TextParagraph($"p{index}"));
        }

        document.ColumnWidth = width;
        document.ColumnGap = Gap;
        return document;
    }
}
