// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text range whose ends are in different cells of a table is a table cell range as in WPF: a rectangle of cells.</summary>
[NotInParallel]
public sealed class TextRangeCellRangeParityTests
{
    /// <summary>The number of rows and of columns of the table of letters.</summary>
    private const int Size = 3;

    /// <summary>The number of columns that a spanning cell covers in the tests.</summary>
    private const int SpanOfTwo = 2;

    /// <summary>The text of the cells a, b, d and e of the table of letters.</summary>
    private const string FirstFourCells = "a\tb\td\te\t";

    /// <summary>Selects the cells from a to e of a table of three rows of three cells: the first two cells of the first two rows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTextOfACellRangeJoinsTheCellsOfTheRectangleWithTabs()
    {
        var document = CreateLetters();

        var range = new TextRange(Before(document, "a"), After(document, "e"));

        await Assert.That(range.Text).IsEqualTo(FirstFourCells);
    }

    /// <summary>The last cell of each row of a range ends with a paragraph break, as WPF writes the end of a row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTextOfTheLastColumnEndsTheRowsWithBreaks()
    {
        var document = CreateLetters();

        var range = new TextRange(Before(document, "b"), After(document, "i"));

        await Assert.That(range.Text).IsEqualTo("b\tc\r\ne\tf\r\nh\ti\r\n");
    }

    /// <summary>A cell that spans rows is part of the rectangle in the row it starts in, and the rows below see its column as taken.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARowSpanMovesTheCellsOfTheRowsBelow()
    {
        var document = CreateDocument(
            false,
            [Cell("a", rowSpan: 2), Cell("b"), Cell("c")],
            [Cell("d"), Cell("e")],
            [Cell("f"), Cell("g"), Cell("h")]);

        var range = new TextRange(Before(document, "a"), After(document, "e"));

        await Assert.That(range.Text).IsEqualTo("a\tb\tc\r\nd\te\r\n");
    }

    /// <summary>A cell that is only partly inside the columns of the rectangle is left out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACellThatIsPartlyOutsideTheColumnsIsLeftOut()
    {
        var document = CreateDocument(
            false,
            [Cell("x", columnSpan: 2), Cell("y")],
            [Cell("p"), Cell("q"), Cell("r")]);

        var range = new TextRange(Before(document, "q"), After(document, "y"));

        await Assert.That(range.Text).IsEqualTo("y\r\nq\tr\r\n");
    }

    /// <summary>A moving position at the start of a cell to the right of the anchor cell only marks the crossing of the cell, so that cell is not selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AMovingPositionAtTheStartOfACellToTheRightLeavesTheCellOut()
    {
        var document = CreateLetters();

        var range = new TextRange(Before(document, "a"), Before(document, "c"));

        await Assert.That(range.Text).IsEqualTo("a\tb\t");
    }

    /// <summary>A moving position at the start of a cell below the anchor cell selects that cell, as WPF does, and not the cells between in reading order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AMovingPositionAtTheStartOfACellBelowSelectsTheCell()
    {
        var document = CreateLetters();

        var range = new TextRange(Before(document, "a"), Before(document, "d"));

        await Assert.That(range.Text).IsEqualTo("a\td\t");
    }

    /// <summary>A moving position at the end of a row selects up to the last cell of the row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AMovingPositionAtTheEndOfARowSelectsTheLastCell()
    {
        var document = CreateLetters();
        var row = GetTable(document).RowGroups[0].Rows[0];

        var range = new TextRange(Before(document, "a"), row.ContentEnd);

        await Assert.That(range.Text).IsEqualTo("a\tb\tc\r\n");
    }

    /// <summary>The ends of a cell range are where its first segment starts and its last segment ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheEndsOfACellRangeAreTheEdgesOfItsSegments()
    {
        var document = CreateLetters();

        var range = new TextRange(After(document, "e"), Before(document, "a"));

        await Assert.That(range.Start.CompareTo(Before(document, "a"))).IsEqualTo(0);
        await Assert.That(range.End.CompareTo(Before(document, "f"))).IsEqualTo(0);
        await Assert.That(range.IsEmpty).IsFalse();
    }

    /// <summary>A range inside one cell is no cell range and keeps its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeInsideOneCellKeepsItsText()
    {
        var document = CreateDocument(false, [Cell("ab"), Cell("c")]);

        var range = new TextRange(Before(document, "ab"), After(document, "ab"));

        await Assert.That(range.Text).IsEqualTo("ab");
    }

    /// <summary>Formatting that is applied to a cell range reaches the cells of the rectangle and not the cells that lie between its ends in reading order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingReachesOnlyTheCellsOfTheRectangle()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        range.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);

        await Assert.That(WeightOf(document, "a")).IsEqualTo(FontWeights.Bold);
        await Assert.That(WeightOf(document, "b")).IsEqualTo(FontWeights.Bold);
        await Assert.That(WeightOf(document, "d")).IsEqualTo(FontWeights.Bold);
        await Assert.That(WeightOf(document, "e")).IsEqualTo(FontWeights.Bold);
        await Assert.That(WeightOf(document, "c")).IsEqualTo(FontWeights.Normal);
        await Assert.That(WeightOf(document, "f")).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>A paragraph property that is applied to a cell range reaches the paragraphs of the rectangle and leaves the cells outside it at the default of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphFormattingStopsAtTheEndOfTheRowSegment()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        range.ApplyPropertyValue(Block.TextAlignmentProperty, TextAlignment.Center);

        await Assert.That(AlignmentOf(document, "b")).IsEqualTo(TextAlignment.Center);
        await Assert.That(AlignmentOf(document, "e")).IsEqualTo(TextAlignment.Center);
        await Assert.That(AlignmentOf(document, "c")).IsEqualTo(TextAlignment.Justify);
        await Assert.That(AlignmentOf(document, "f")).IsEqualTo(TextAlignment.Justify);
    }

    /// <summary>The value of a property of a cell range is read from the cells of the rectangle, so a cell between the ends that differs does not make the value mixed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingAPropertyIgnoresTheCellsOutsideTheRectangle()
    {
        var document = CreateLetters();
        new TextRange(Before(document, "c"), After(document, "c")).ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        var weight = range.GetPropertyValue(TextElement.FontWeightProperty);

        await Assert.That(weight).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>A position in a cell of the row that is not part of the rectangle is not in the range, though it lies between its ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeDoesNotContainTheCellsOutsideTheRectangle()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        await Assert.That(range.Contains(Before(document, "d"))).IsTrue();
        await Assert.That(range.Contains(After(document, "c"))).IsFalse();
    }

    /// <summary>Saving a cell range as text writes the text of the range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SavingACellRangeAsTextWritesTheTextOfTheCells()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));
        await using MemoryStream stream = new();

        range.Save(stream, DataFormats.Text);

        await Assert.That(Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo(FirstFourCells);
    }

    /// <summary>Saving a cell range as XAML writes the selected cells as a table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SavingACellRangeAsXamlWritesTheSelectedCellsAsATable()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));
        await using MemoryStream stream = new();

        range.Save(stream, DataFormats.Xaml);

        var xaml = Encoding.UTF8.GetString(stream.ToArray());
        await Assert.That(xaml).Contains("<Table");
        await Assert.That(xaml).Contains(">d<");
        await Assert.That(xaml).DoesNotContain(">c<");
        await Assert.That(xaml).DoesNotContain(">f<");
    }

    /// <summary>Loading markup into a cell range does nothing, as WPF leaves a table selection alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadingXamlIntoACellRangeLeavesTheCells()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));
        var before = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await using MemoryStream stream = new("<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Paragraph>zzz</Paragraph></Section>"u8.ToArray());

        range.Load(stream, DataFormats.Xaml);

        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(before);
    }

    /// <summary>Replacing the text of a cell range with nothing empties the cells of the rectangle and keeps every cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheTextOfACellRangeEmptiesTheCells()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        range.Text = string.Empty;

        var rows = GetTable(document).RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Size);
        await Assert.That(rows[0].Cells.Count).IsEqualTo(Size);
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[1].Cells[0])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[0].Cells[2])).IsEqualTo("c");
        await Assert.That(CellText(rows[1].Cells[2])).IsEqualTo("f");
        await Assert.That(CellText(rows[2].Cells[0])).IsEqualTo("g");
    }

    /// <summary>Replacing the text of a cell range with text empties the cells of the rectangle and puts the text in the first cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheTextOfACellRangePutsTheTextInTheFirstCell()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        range.Text = "z";

        var rows = GetTable(document).RowGroups[0].Rows;
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("z");
        await Assert.That(CellText(rows[0].Cells[1])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo(string.Empty);
        await Assert.That(CellText(rows[0].Cells[2])).IsEqualTo("c");
    }

    /// <summary>A range that is not a cell range writes the cells of a table with tabs between the cells of a row and a break at the end of the row, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTextOfARangeOverATableSeparatesTheCellsWithTabs()
    {
        var document = CreateLetters(true);

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).IsEqualTo("x\r\na\tb\tc\r\nd\te\tf\r\ng\th\ti\r\n");
    }

    /// <summary>A cell that holds two paragraphs is written with the breaks of its paragraphs and not with a tab.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACellOfTwoParagraphsIsWrittenWithBreaks()
    {
        var document = CreateDocument(false, [Cell("a"), Cell("b")]);
        var cell = GetTable(document).RowGroups[0].Rows[0].Cells[0];
        cell.Blocks.Add(new Paragraph(new Run("a2")));

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).IsEqualTo("a\r\na2\r\nb\r\n");
    }

    /// <summary>A span that changes after a range was made is seen by the ranges made later, so the cells of the table are not taken from an outdated grid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AChangedSpanIsSeenByTheNextRange()
    {
        var document = CreateLetters();
        var before = new TextRange(Before(document, "a"), After(document, "e")).Text;
        GetTable(document).RowGroups[0].Rows[0].Cells[1].ColumnSpan = SpanOfTwo;

        var range = new TextRange(Before(document, "a"), After(document, "e"));

        await Assert.That(before).IsEqualTo(FirstFourCells);
        await Assert.That(range.Text).IsEqualTo("a\td\te\t");
    }

    /// <summary>A row that is added after a range was made is seen by the ranges made later.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnAddedRowIsSeenByTheNextRange()
    {
        var document = CreateLetters();
        _ = new TextRange(Before(document, "a"), After(document, "e")).Text;
        var group = GetTable(document).RowGroups[0];
        var row = new TableRow();
        row.Cells.Add(new(new Paragraph(new Run("x"))));
        row.Cells.Add(new(new Paragraph(new Run("y"))));
        row.Cells.Add(new(new Paragraph(new Run("z"))));
        group.Rows.Insert(0, row);
        document.Blocks.Add(new Paragraph(new Run("t")));

        var range = new TextRange(row.Cells[0].ContentStart.GetInsertionPosition(LogicalDirection.Forward), After(document, "e"));

        await Assert.That(range.Text).IsEqualTo("x\ty\ta\tb\td\te\t");
    }

    /// <summary>A range that was made keeps its cells when the text of another cell changes, and formats the same cells afterwards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeKeepsItsCellsWhenItIsFormattedTwice()
    {
        var document = CreateLetters();
        var range = new TextRange(Before(document, "a"), After(document, "e"));

        range.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        range.ApplyPropertyValue(TextElement.FontStyleProperty, FontStyles.Italic);

        await Assert.That(range.Text).IsEqualTo(FirstFourCells);
        await Assert.That(WeightOf(document, "e")).IsEqualTo(FontWeights.Bold);
        await Assert.That(WeightOf(document, "c")).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>The text of the document that the editor reads and writes keeps its paragraph breaks between the cells, so the offsets of the document do not change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheEditorTextOfTheDocumentKeepsTheBreaksBetweenCells()
    {
        var document = CreateLetters();

        var plainText = (string)typeof(FlowDocument).GetProperty("PlainText", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(document)!;

        await Assert.That(plainText).IsEqualTo("a\r\nb\r\nc\r\nd\r\ne\r\nf\r\ng\r\nh\r\ni\r\n");
    }

    /// <summary>Describes a cell of a test table.</summary>
    /// <param name="text">The text of the cell.</param>
    /// <param name="rowSpan">The number of rows.</param>
    /// <param name="columnSpan">The number of columns.</param>
    /// <returns>The description.</returns>
    private static CellSpec Cell(string text, int rowSpan = 1, int columnSpan = 1) => new(text, rowSpan, columnSpan);

    /// <summary>Creates a document with a table of three rows of three cells that hold the letters a to i.</summary>
    /// <param name="leadingParagraph">Whether a paragraph with the letter x comes before the table.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateLetters(bool leadingParagraph = false) => CreateDocument(
        leadingParagraph,
        [Cell("a"), Cell("b"), Cell("c")],
        [Cell("d"), Cell("e"), Cell("f")],
        [Cell("g"), Cell("h"), Cell("i")]);

    /// <summary>Creates a document with a table.</summary>
    /// <param name="leadingParagraph">Whether a paragraph with the letter x comes before the table.</param>
    /// <param name="rows">The cells of each row.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument(bool leadingParagraph, params CellSpec[][] rows)
    {
        var document = new FlowDocument();
        if (leadingParagraph)
        {
            document.Blocks.Add(new Paragraph(new Run("x")));
        }

        Table table = new();
        var group = new TableRowGroup();
        var columns = 0;
        foreach (var specs in rows)
        {
            var row = new TableRow();
            foreach (var spec in specs)
            {
                var cell = new TableCell(new Paragraph(new Run(spec.Text)));
                if (spec.RowSpan > 1)
                {
                    cell.RowSpan = spec.RowSpan;
                }

                if (spec.ColumnSpan > 1)
                {
                    cell.ColumnSpan = spec.ColumnSpan;
                }

                row.Cells.Add(cell);
            }

            columns = Math.Max(columns, specs.Length);
            group.Rows.Add(row);
        }

        for (var column = 0; column < columns; column++)
        {
            table.Columns.Add(new());
        }

        table.RowGroups.Add(group);
        document.Blocks.Add(table);
        return document;
    }

    /// <summary>Gets the table of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The first table.</returns>
    private static Table GetTable(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is Table table)
            {
                return table;
            }
        }

        throw new InvalidOperationException("The document has no table.");
    }

    /// <summary>Gets the text of the first paragraph of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The text.</returns>
    private static string CellText(TableCell cell) =>
        cell.Blocks.FirstBlock is Paragraph paragraph ? new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text : string.Empty;

    /// <summary>Reads the font weight at the start of the cell that holds a text.</summary>
    /// <param name="document">The document.</param>
    /// <param name="letter">The text of the cell.</param>
    /// <returns>The weight.</returns>
    private static object? WeightOf(FlowDocument document, string letter) =>
        new TextRange(Before(document, letter), After(document, letter)).GetPropertyValue(TextElement.FontWeightProperty);

    /// <summary>Reads the text alignment of the paragraph that holds a text.</summary>
    /// <param name="document">The document.</param>
    /// <param name="letter">The text of the paragraph.</param>
    /// <returns>The alignment.</returns>
    private static TextAlignment AlignmentOf(FlowDocument document, string letter) =>
        (TextAlignment)Before(document, letter).Paragraph!.GetValue(Block.TextAlignmentProperty);

    /// <summary>Finds the position in front of a text of the document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="text">The text, which starts a run.</param>
    /// <returns>The position.</returns>
    private static TextPointer Before(FlowDocument document, string text)
    {
        TextPointer? position = document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(text, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        return position ?? throw new InvalidOperationException("The document has no such text.");
    }

    /// <summary>Finds the position behind a text of the document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="text">The text, which is a whole run.</param>
    /// <returns>The position.</returns>
    private static TextPointer After(FlowDocument document, string text)
    {
        var start = Before(document, text);
        return start.GetPositionAtOffset(text.Length) ?? throw new InvalidOperationException("The text has no end.");
    }

    /// <summary>Describes a cell of a test table.</summary>
    /// <param name="Text">The text of the cell.</param>
    /// <param name="RowSpan">The number of rows.</param>
    /// <param name="ColumnSpan">The number of columns.</param>
    private readonly record struct CellSpec(string Text, int RowSpan, int ColumnSpan);
}
