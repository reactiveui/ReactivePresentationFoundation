// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies which page shows the text of the cells of a table row that the page break cuts.</summary>
[NotInParallel]
public sealed class FlowTableCutRowTests
{
    /// <summary>The width of a cell: five characters per line.</summary>
    private const double CellWidth = 50;

    /// <summary>The number of lines of the first paragraph of the tall cell, which fill the first page.</summary>
    private const int UpperLines = 4;

    /// <summary>The number of lines of the second paragraph of the tall cell, which go on the second page.</summary>
    private const int LowerLines = 2;

    /// <summary>The number of lines of the short cell.</summary>
    private const int ShortLines = 2;

    /// <summary>The number of characters of a line of a cell.</summary>
    private const int LineLength = 5;

    /// <summary>The number of pages of the tests.</summary>
    private const int TwoPages = 2;

    /// <summary>The number of lines that make the tall cell fill a third page.</summary>
    private const int ExtraLines = 4;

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

    /// <summary>The text of a cell that lies between the text of the parts of another cell is shown by the page that draws it, not by the page of the lines below the cut.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageNumberFollowsTheLinesOfACutRow()
    {
        var document = MakeRowDocument(out var upper, out var lower, out var beside);
        var paginator = (DynamicDocumentPaginator)Paginate(document, CellWidth + CellWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(upper))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(beside))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(lower))).IsEqualTo(1);
    }

    /// <summary>The pages show the lines on their side of the cut, as before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagesShowTheLinesOnTheirSideOfTheCut()
    {
        var document = MakeRowDocument(out _, out _, out _);
        var paginator = Paginate(document, CellWidth + CellWidth, FourLinePage);

        await Assert.That(PageText(paginator, 1)).IsEqualTo(Text(LowerLines, 'e'));
    }

    /// <summary>The text of a row that is cut twice is shown by the page that draws each line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageNumberFollowsARowThatIsCutTwice()
    {
        var table = MakeRow(out var upper, out var lower, out var beside, ExtraLines);
        var document = Document(table);
        var paginator = (DynamicDocumentPaginator)Paginate(document, CellWidth + CellWidth, FourLinePage);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages + 1);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(beside))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(upper))).IsEqualTo(0);
        await Assert.That(paginator.GetPageNumber(paginator.GetObjectPosition(lower))).IsEqualTo(1);
    }

    /// <summary>Makes the text of lines of five characters: the first line is made of the letter given, the second of the next letter and so on.</summary>
    /// <param name="lines">The number of lines.</param>
    /// <param name="first">The letter of the first line.</param>
    /// <returns>The text.</returns>
    private static string Text(int lines, char first)
    {
        var builder = new System.Text.StringBuilder();
        for (var line = 0; line < lines; line++)
        {
            _ = builder.Append((char)(first + line), LineLength);
        }

        return builder.ToString();
    }

    /// <summary>Makes a document with one table row of two cells, and a tall cell that is cut by the page.</summary>
    /// <param name="upper">Receives the paragraph of the tall cell that is above the cut.</param>
    /// <param name="lower">Receives the paragraph of the tall cell that is below the cut.</param>
    /// <param name="beside">Receives the paragraph of the short cell.</param>
    /// <returns>The document.</returns>
    private static FlowDocument MakeRowDocument(out Paragraph upper, out Paragraph lower, out Paragraph beside) => Document(MakeRow(out upper, out lower, out beside, 0));

    /// <summary>Makes a table with one row of two cells.</summary>
    /// <param name="upper">Receives the paragraph of the tall cell that is above the cut.</param>
    /// <param name="lower">Receives the paragraph of the tall cell that is below the cut.</param>
    /// <param name="beside">Receives the paragraph of the short cell.</param>
    /// <param name="extraLines">The number of lines that the tall cell has in addition to the lines of the two pages.</param>
    /// <returns>The table.</returns>
    private static Table MakeRow(out Paragraph upper, out Paragraph lower, out Paragraph beside, int extraLines)
    {
        upper = TextParagraph(Text(UpperLines, 'a'));
        lower = TextParagraph(Text(LowerLines + extraLines, 'e'));
        beside = TextParagraph(Text(ShortLines, 'x'));
        var tall = new TableCell(upper);
        tall.Blocks.Add(lower);
        var row = new TableRow();
        row.Cells.Add(tall);
        row.Cells.Add(new(beside));
        var group = new TableRowGroup();
        group.Rows.Add(row);
        var table = new Table { CellSpacing = 0, Margin = default };
        table.Columns.Add(new() { Width = new(CellWidth, GridUnitType.Pixel) });
        table.Columns.Add(new() { Width = new(CellWidth, GridUnitType.Pixel) });
        table.RowGroups.Add(group);
        return table;
    }
}
