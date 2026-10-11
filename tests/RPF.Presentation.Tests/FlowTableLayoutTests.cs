// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout of tables: the widths of pixel, automatic and star columns, cell spacing, spans, row heights, cell padding, borders, backgrounds and right to left tables.</summary>
[NotInParallel]
public sealed class FlowTableLayoutTests
{
    /// <summary>The width of the first column in most tests.</summary>
    private const double FirstColumn = 50;

    /// <summary>The width of the second column in most tests.</summary>
    private const double SecondColumn = 100;

    /// <summary>The cell spacing of the test with spacing.</summary>
    private const double Spacing = 4;

    /// <summary>The share of the spacing on each side of a cell at the edge of a table.</summary>
    private const double SpacingEdge = Spacing / 2;

    /// <summary>The width of the pixel column that shares the table with an automatic column.</summary>
    private const double PixelColumn = 60;

    /// <summary>The width of a quarter of the table: the first of two star columns of the weights one and three.</summary>
    private const double Quarter = ContentWidth / 4;

    /// <summary>The padding of the cells of the padding test.</summary>
    private const double CellPadding = 5;

    /// <summary>The top margin of the table in the margin test.</summary>
    private const double TableTop = 10;

    /// <summary>The bottom margin of the table in the margin test.</summary>
    private const double TableBottom = 20;

    /// <summary>The thickness of the border of a cell.</summary>
    private const double Hairline = 1;

    /// <summary>The height of a cell with a border: the line and the border on top and bottom.</summary>
    private const double BorderedCell = LineHeight + Hairline + Hairline;

    /// <summary>The offset of the first character of the second row when the first cell of the first row holds two paragraphs.</summary>
    private const int SecondRowAfterTwoParagraphs = 12;

    /// <summary>The offset of the first character of the second row of two cells.</summary>
    private const int SecondRow = PairLength + PairLength;

    /// <summary>The offset of the cell that is moved right by a row span.</summary>
    private const int MovedCell = PairLength + PairLength;

    /// <summary>The offset of the first cell of the third row after the stretched span.</summary>
    private const int ThirdRow = 21;

    /// <summary>The height of the rows when the span cell stretches the last of its rows: four lines.</summary>
    private const double FourLines = TwoLines + TwoLines;

    /// <summary>The number of rows or columns a spanning cell covers.</summary>
    private const int SpanOfTwo = 2;

    /// <summary>The weight of the first star column.</summary>
    private const double WeightOne = 1;

    /// <summary>The weight of the second star column.</summary>
    private const double WeightThree = 3;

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

    /// <summary>Pixel columns place the cells of a row side by side.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelColumnsPlaceCellsSideBySide()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"]);
        var editor = Create(Document(table));

        var first = editor.GetCharacterRect(0);
        var second = editor.GetCharacterRect(PairLength);

        await Assert.That(first.X).IsEqualTo(Inset);
        await Assert.That(first.Y).IsEqualTo(Inset);
        await Assert.That(second.X).IsEqualTo(Inset + FirstColumn);
        await Assert.That(second.Y).IsEqualTo(Inset);
    }

    /// <summary>Cell spacing is half a spacing at the edge of the table and a whole spacing between two cells.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CellSpacingSeparatesTheCells()
    {
        var table = Grid(Spacing, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"]);
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + SpacingEdge);
        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset + SpacingEdge);
        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(Inset + SpacingEdge + FirstColumn + Spacing);
    }

    /// <summary>Automatic columns share the available width equally, as the autofit of WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticColumnsShareTheWidth()
    {
        var table = Grid(0, [GridLength.Auto, GridLength.Auto], ["ab", "cd"]);
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(Inset + (ContentWidth / SpanOfTwo));
    }

    /// <summary>Star columns divide the width by their weights.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarColumnsDivideTheWidthByWeight()
    {
        var table = Grid(0, [new(WeightOne, GridUnitType.Star), new(WeightThree, GridUnitType.Star)], ["ab", "cd"]);
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(Inset + Quarter);
    }

    /// <summary>An automatic column takes what a pixel column leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticColumnTakesTheRestOfAPixelColumn()
    {
        var table = Grid(0, [Pixels(PixelColumn), GridLength.Auto], ["ab", "cd"]);
        table.RowGroups[0].Rows[0].Cells[1].TextAlignment = TextAlignment.Right;
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(Inset + ContentWidth - PairWidth);
    }

    /// <summary>A row is as tall as its tallest cell, and the next row starts below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowHeightIsTheTallestCell()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"], ["ef", "gh"]);
        table.RowGroups[0].Rows[0].Cells[0].Blocks.Add(TextParagraph("xy"));
        var editor = Create(Document(table));

        var secondRow = editor.GetCharacterRect(SecondRowAfterTwoParagraphs);

        await Assert.That(secondRow.Y).IsEqualTo(Inset + TwoLines);
    }

    /// <summary>Cell padding insets the content and adds to the height of the row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CellPaddingInsetsTheContent()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"], ["ef", "gh"]);
        foreach (var cell in table.RowGroups[0].Rows[0].Cells)
        {
            cell.Padding = new(CellPadding);
        }

        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + CellPadding);
        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset + CellPadding);
        await Assert.That(editor.GetCharacterRect(SecondRow).Y).IsEqualTo(Inset + LineHeight + CellPadding + CellPadding);
    }

    /// <summary>A cell that spans rows leaves the column free for the cells of the rows below, which move to the next column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RowSpanReservesTheColumnInTheNextRow()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"], ["ef"]);
        table.RowGroups[0].Rows[0].Cells[0].RowSpan = SpanOfTwo;
        var editor = Create(Document(table));

        var spanned = editor.GetCharacterRect(MovedCell);

        await Assert.That(spanned.X).IsEqualTo(Inset + FirstColumn);
        await Assert.That(spanned.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A cell that spans rows makes the last row taller when its content is taller than the rows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TallRowSpanCellStretchesTheLastRow()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"], ["ef"], ["gh", "ij"]);
        var first = table.RowGroups[0].Rows[0].Cells[0];
        first.RowSpan = SpanOfTwo;
        first.Blocks.Add(TextParagraph("1"));
        first.Blocks.Add(TextParagraph("2"));
        first.Blocks.Add(TextParagraph("3"));
        var editor = Create(Document(table));

        var third = editor.GetCharacterRect(ThirdRow);

        await Assert.That(third.Y).IsEqualTo(Inset + FourLines);
    }

    /// <summary>A cell that spans two columns moves behind a column that a row span of the row above keeps, as WPF places it, and does not overlap that cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnSpanMovesBehindAColumnKeptByARowSpan()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(FirstColumn), Pixels(FirstColumn), Pixels(FirstColumn)], ["ab", "cd"], ["ef"]);
        table.RowGroups[0].Rows[0].Cells[1].RowSpan = SpanOfTwo;
        table.RowGroups[0].Rows[1].Cells[0].ColumnSpan = SpanOfTwo;
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(SecondRow).X).IsEqualTo(Inset + FirstColumn + FirstColumn);
    }

    /// <summary>A cell that spans columns is as wide as the columns and the spacing between them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColumnSpanCoversTheColumns()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab"], ["cd", "ef"]);
        var wide = table.RowGroups[0].Rows[0].Cells[0];
        wide.ColumnSpan = SpanOfTwo;
        wide.TextAlignment = TextAlignment.Right;
        var editor = Create(Document(table));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + FirstColumn + SecondColumn - PairWidth);
    }

    /// <summary>The margin of a table pushes it away from the text above and below.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableMarginSeparatesItFromTheParagraphs()
    {
        var table = Grid(0, [Pixels(FirstColumn)], ["ab"]);
        table.Margin = new(0, TableTop, 0, TableBottom);
        var editor = Create(Document(TextParagraph("xy"), table, TextParagraph("zz")));

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight + TableTop);
        await Assert.That(editor.GetCharacterRect(SecondRow).Y).IsEqualTo(Inset + LineHeight + TableTop + LineHeight + TableBottom);
    }

    /// <summary>The background of the table is drawn first, then the column, row group, row and cell, and the border of a cell over them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackgroundsAreDrawnFromTheTableToTheCell()
    {
        var table = Grid(0, [Pixels(FirstColumn)], ["ab"]);
        table.Background = Brushes.LightGray;
        table.Columns[0].Background = Brushes.Pink;
        table.RowGroups[0].Background = Brushes.Orange;
        var row = table.RowGroups[0].Rows[0];
        row.Background = Brushes.Yellow;
        row.Cells[0].Background = Brushes.Green;
        row.Cells[0].BorderBrush = Brushes.Red;
        row.Cells[0].BorderThickness = new(Hairline);
        var editor = Create(Document(table));

        var drawn = DrawnRectangles(editor);

        Brush[] order = [Brushes.LightGray, Brushes.Pink, Brushes.Orange, Brushes.Yellow, Brushes.Green, Brushes.Red];
        var last = -1;
        foreach (var brush in order)
        {
            var index = IndexOf(drawn, brush);
            await Assert.That(index).IsGreaterThan(last);
            last = index;
        }

        await Assert.That(HasRectangle(drawn, Brushes.Green, Inset, Inset, FirstColumn, BorderedCell)).IsTrue();
        await Assert.That(HasRectangle(drawn, Brushes.Red, Inset, Inset, FirstColumn, Hairline)).IsTrue();
    }

    /// <summary>The first column of a right to left table is at the right edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftTablePlacesTheFirstColumnAtTheRight()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"]);
        table.FlowDirection = FlowDirection.RightToLeft;
        foreach (var cell in table.RowGroups[0].Rows[0].Cells)
        {
            ((Paragraph)cell.Blocks.FirstBlock!).FlowDirection = FlowDirection.LeftToRight;
        }

        var editor = Create(Document(table));

        const double tableRight = Inset + ContentWidth;
        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(tableRight - FirstColumn);
        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(tableRight - FirstColumn - SecondColumn);
    }

    /// <summary>Clicking in a cell finds the text of that cell, also where another cell has a line at the same height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingFindsTheCellUnderThePoint()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"]);
        var editor = Create(Document(table));

        var offset = editor.HitTestPosition(new(Inset + FirstColumn + 1, Inset + HalfLine));

        await Assert.That(offset).IsEqualTo(PairLength);
    }

    /// <summary>The text of the cells is part of the text of the document, one paragraph after the other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CellTextIsPartOfTheDocumentText()
    {
        var table = Grid(0, [Pixels(FirstColumn), Pixels(SecondColumn)], ["ab", "cd"]);
        var document = Document(table);

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).Contains("ab");
        await Assert.That(text).Contains("cd");
    }

    /// <summary>Creates a table with the given column widths and rows of cells that hold one paragraph each.</summary>
    /// <param name="spacing">The cell spacing.</param>
    /// <param name="widths">The column widths.</param>
    /// <param name="rows">The texts of the cells of each row.</param>
    /// <returns>The table.</returns>
    private static Table Grid(double spacing, GridLength[] widths, params string[][] rows)
    {
        var table = new Table { CellSpacing = spacing, Margin = default };
        foreach (var width in widths)
        {
            table.Columns.Add(new() { Width = width });
        }

        var group = new TableRowGroup();
        foreach (var texts in rows)
        {
            var row = new TableRow();
            foreach (var text in texts)
            {
                row.Cells.Add(new(TextParagraph(text)));
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Makes the width of a column that is a fixed number of device independent pixels wide.</summary>
    /// <param name="value">The number of pixels.</param>
    /// <returns>The column width.</returns>
    private static GridLength Pixels(double value) => new(value, GridUnitType.Pixel);
}
