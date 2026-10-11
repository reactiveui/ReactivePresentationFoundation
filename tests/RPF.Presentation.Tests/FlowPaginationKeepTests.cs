// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies page breaks, keeps, widows and orphans, and that rows and block containers are not split across pages.</summary>
[NotInParallel]
public sealed class FlowPaginationKeepTests
{
    /// <summary>The number of lines of a paragraph that needs a second page when it follows two lines.</summary>
    private const int ThreeLines = 3;

    /// <summary>The number of lines of a paragraph that does not fit one page.</summary>
    private const int SixLines = 6;

    /// <summary>The number of lines of the paragraph of the widow test.</summary>
    private const int FiveLines = 5;

    /// <summary>The number of lines of the cell that does not fit one page.</summary>
    private const int TallCellLines = 6;

    /// <summary>The number of pages of a document that is cut once.</summary>
    private const int TwoPages = 2;

    /// <summary>The height of a page that holds three lines.</summary>
    private const double ThreeLinePage = 42;

    /// <summary>The height of the element of the block container test.</summary>
    private const double ElementHeight = 50;

    /// <summary>The number of widow lines the test asks for.</summary>
    private const int TwoLines = 2;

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

    /// <summary>A block that breaks the page before it starts a new page although the previous page has room.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreakPageBeforeStartsANewPage()
    {
        var second = LinesParagraph(1, 'b');
        second.BreakPageBefore = true;
        var document = Document(LinesParagraph(1), second, LinesParagraph(1, 'c'));
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(1));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoPages, 'b'));
    }

    /// <summary>Without keeps, a paragraph is cut where the page is full.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphsAreCutAtLineBoundariesByDefault()
    {
        var document = Document(LinesParagraph(TwoLines), LinesParagraph(ThreeLines, 'c'));
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoPages + TwoLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(1, 'e'));
    }

    /// <summary>A paragraph that is kept together moves to the next page when it does not fit the rest of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepTogetherMovesTheWholeParagraph()
    {
        var kept = LinesParagraph(ThreeLines, 'c');
        kept.KeepTogether = true;
        var document = Document(LinesParagraph(TwoLines), kept);
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(ThreeLines, 'c'));
    }

    /// <summary>A paragraph that is kept together but is longer than a page is cut anyway.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepTogetherIsIgnoredWhenTheParagraphCannotFit()
    {
        var kept = LinesParagraph(SixLines);
        kept.KeepTogether = true;
        var paginator = Paginate(Document(kept), HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoPages + TwoLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLines, 'e'));
    }

    /// <summary>Widow lines are moved to the next page together with enough lines before them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinWidowLinesMovesLinesToTheNextPage()
    {
        var paragraph = LinesParagraph(FiveLines);
        paragraph.MinWidowLines = TwoLines;
        var paginator = Paginate(Document(paragraph), HundredWide, FourLinePage);

        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(ThreeLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLines, 'd'));
    }

    /// <summary>A paragraph that would leave too few lines at the end of a page moves to the next page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinOrphanLinesMovesTheParagraph()
    {
        var paragraph = LinesParagraph(ThreeLines, 'd');
        paragraph.MinOrphanLines = TwoLines;
        var document = Document(LinesParagraph(ThreeLines), paragraph);
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(ThreeLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(ThreeLines, 'd'));
    }

    /// <summary>A paragraph that is kept with the next one does not stay alone at the end of a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepWithNextMovesTheParagraphWithItsSuccessor()
    {
        var heading = LinesParagraph(1, 'd');
        heading.KeepWithNext = true;
        var document = Document(LinesParagraph(ThreeLines), heading, LinesParagraph(TwoLines, 'e'));
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(ThreeLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(1, 'd') + Lines(TwoLines, 'e'));
    }

    /// <summary>A table row that does not fit the rest of the page moves to the next page as a whole.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableRowIsNotSplitWhenItFitsAPage()
    {
        var table = Rows(Lines(TwoLines), Lines(TwoLines, 'c'));
        var paginator = Paginate(Document(table), HundredWide, ThreeLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLines, 'c'));
    }

    /// <summary>A table row that is taller than a page is split at a line boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableRowTallerThanAPageIsSplitAtALine()
    {
        var table = Rows(Lines(TallCellLines));
        var paginator = Paginate(Document(table), HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(TwoLines + TwoLines));
        await Assert.That(PageText(paginator, 1)).IsEqualTo(Lines(TwoLines, 'e'));
    }

    /// <summary>A block container is not split: it moves to the next page when it does not fit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockContainerMovesToTheNextPageAsAWhole()
    {
        var container = new BlockUIContainer(new SizedChild(new(HundredWide, ElementHeight))) { Margin = default };
        var document = Document(LinesParagraph(1), container);
        var paginator = Paginate(document, HundredWide, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(Lines(1));
        using var second = paginator.GetPage(1);

        await Assert.That(ColumnsOf(second)[0].Height).IsEqualTo(ElementHeight);
    }

    /// <summary>Creates a table of one column whose rows hold one paragraph each.</summary>
    /// <param name="rows">The text of the cell of each row.</param>
    /// <returns>The table.</returns>
    private static Table Rows(params string[] rows)
    {
        var table = new Table { CellSpacing = 0, Margin = default };
        table.Columns.Add(new() { Width = new(HundredWide, GridUnitType.Pixel) });
        var group = new TableRowGroup();
        foreach (var text in rows)
        {
            var row = new TableRow();
            row.Cells.Add(new(TextParagraph(text)));
            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }
}
