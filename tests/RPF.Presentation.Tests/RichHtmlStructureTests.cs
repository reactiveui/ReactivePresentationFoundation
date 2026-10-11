// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the strict HTML reader reads back the tables and lists that the HTML writer writes.</summary>
public sealed class RichHtmlStructureTests
{
    /// <summary>The column span and row span of the spanning cells.</summary>
    private const int Span = 2;

    /// <summary>The number of rows of the table of the round trip test.</summary>
    private const int RowCount = 3;

    /// <summary>The start index of the numbered list.</summary>
    private const int StartIndex = 3;

    /// <summary>The cell spacing of the table.</summary>
    private const double Spacing = 4;

    /// <summary>The left side of the border of the formatted cell.</summary>
    private const double BorderLeft = 1;

    /// <summary>The top side of the border of the formatted cell.</summary>
    private const double BorderTop = 2;

    /// <summary>The right side of the border of the formatted cell.</summary>
    private const double BorderRight = 3;

    /// <summary>The bottom side of the border of the formatted cell.</summary>
    private const double BorderBottom = 4;

    /// <summary>The left side of the padding of the formatted cell.</summary>
    private const double PaddingLeft = 5;

    /// <summary>The top side of the padding of the formatted cell.</summary>
    private const double PaddingTop = 6;

    /// <summary>The right side of the padding of the formatted cell.</summary>
    private const double PaddingRight = 7;

    /// <summary>The bottom side of the padding of the formatted cell.</summary>
    private const double PaddingBottom = 8;

    /// <summary>The number of items of the outer list.</summary>
    private const int ItemCount = 2;

    /// <summary>A table with spanning cells keeps its rows, cells and spans and gets one column for each grid column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATableIsReadBackWithRowsCellsAndSpans()
    {
        var document = new FlowDocument(CreateSpanningTable());

        var restored = RoundTrip(document);

        var table = FindBlock<Table>(restored);
        await Assert.That(table.Columns.Count).IsEqualTo(Span);
        await Assert.That(table.RowGroups.Count).IsEqualTo(1);
        var rows = table.RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(RowCount);
        await Assert.That(rows[0].Cells[0].ColumnSpan).IsEqualTo(Span);
        await Assert.That(rows[1].Cells[0].RowSpan).IsEqualTo(Span);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(Span);
        await Assert.That(CellText(rows[0].Cells[0])).IsEqualTo("wide");
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo("right");
        await Assert.That(CellText(rows[Span].Cells[0])).IsEqualTo("end");
    }

    /// <summary>The border, padding, colour, alignment and spacing of a table survive, and the CSS lengths list the top side first as CSS does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CellFormattingIsReadBackInCssOrder()
    {
        var cell = new TableCell(new Paragraph(new Run("x")))
        {
            BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom),
            Padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom),
            BorderBrush = new SolidColorBrush(Colors.Red),
            TextAlignment = TextAlignment.Right,
        };
        var table = new Table { CellSpacing = Spacing };
        table.Columns.Add(new());
        table.RowGroups.Add(new());
        table.RowGroups[0].Rows.Add(new());
        table.RowGroups[0].Rows[0].Cells.Add(cell);
        var document = new FlowDocument(table);

        var html = Save(document);
        var restored = RoundTrip(document);

        await Assert.That(html).Contains("border-width:2px 3px 4px 1px");
        await Assert.That(html).Contains("padding:6px 7px 8px 5px");
        var restoredTable = FindBlock<Table>(restored);
        var restoredCell = restoredTable.RowGroups[0].Rows[0].Cells[0];
        await Assert.That(restoredTable.CellSpacing).IsEqualTo(Spacing);
        Thickness border = new(BorderLeft, BorderTop, BorderRight, BorderBottom);
        await Assert.That(restoredCell.BorderThickness).IsEqualTo(border);
        Thickness padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom);
        await Assert.That(restoredCell.Padding).IsEqualTo(padding);
        await Assert.That(((SolidColorBrush)restoredCell.BorderBrush!).Color).IsEqualTo(Colors.Red);
        await Assert.That(restoredCell.TextAlignment).IsEqualTo(TextAlignment.Right);
    }

    /// <summary>A table inside a cell is read back inside the cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANestedTableIsReadBack()
    {
        var inner = new Table();
        inner.Columns.Add(new());
        inner.RowGroups.Add(new());
        inner.RowGroups[0].Rows.Add(new());
        inner.RowGroups[0].Rows[0].Cells.Add(new(new Paragraph(new Run("inner"))));
        var outerCell = new TableCell(new Paragraph(new Run("outer")));
        outerCell.Blocks.Add(inner);
        var outer = new Table();
        outer.Columns.Add(new());
        outer.RowGroups.Add(new());
        outer.RowGroups[0].Rows.Add(new());
        outer.RowGroups[0].Rows[0].Cells.Add(outerCell);

        var restored = RoundTrip(new(outer));

        var cell = FindBlock<Table>(restored).RowGroups[0].Rows[0].Cells[0];
        await Assert.That(cell.Blocks.Count).IsEqualTo(Span);
        await Assert.That(cell.Blocks.LastBlock).IsTypeOf<Table>();
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("outer\r\ninner\r\n");
    }

    /// <summary>An ordered list keeps its marker style and start index, and an unordered one its marker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListsAreReadBackWithMarkersAndNesting()
    {
        var item = new ListItem(new Paragraph(new Run("one")));
        item.Blocks.Add(new Paragraph(new Run("one b")));
        item.Blocks.Add(new List(new ListItem(new Paragraph(new Run("nested")))) { MarkerStyle = TextMarkerStyle.Square });
        var outer = new List(item) { MarkerStyle = TextMarkerStyle.LowerRoman, StartIndex = StartIndex };
        outer.ListItems.Add(new(new Paragraph(new Run("two"))));

        var restored = RoundTrip(new(outer));

        var list = FindBlock<List>(restored);
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.LowerRoman);
        await Assert.That(list.StartIndex).IsEqualTo(StartIndex);
        await Assert.That(list.ListItems.Count).IsEqualTo(ItemCount);
        var first = list.ListItems.FirstListItem!;
        await Assert.That(first.Blocks.Count).IsEqualTo(StartIndex);
        var nested = (List)first.Blocks.LastBlock!;
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.Square);
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("one\r\none b\r\nnested\r\ntwo\r\n");
    }

    /// <summary>A list without a list style type is a disc list, and an ordered one a numbered list, as in HTML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListsWithoutAStyleUseTheHtmlDefaults()
    {
        var bullets = Load("<ul><li><p>a</p></li><li><p>b</p></li></ul>");
        var numbers = Load("<ol><li><p>a</p></li></ol>");

        await Assert.That(FindBlock<List>(bullets).MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        await Assert.That(FindBlock<List>(bullets).ListItems.Count).IsEqualTo(Span);
        await Assert.That(FindBlock<List>(numbers).MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
    }

    /// <summary>A plain table without attributes gets one column for each cell of its widest row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APlainTableGetsColumnsFromItsCells()
    {
        var document = Load("<table><tr><td>a</td><td>b</td></tr><tr><td>c</td></tr></table>");

        var table = FindBlock<Table>(document);

        await Assert.That(table.Columns.Count).IsEqualTo(Span);
        await Assert.That(table.RowGroups[0].Rows.Count).IsEqualTo(Span);
    }

    /// <summary>A fragment that ends with a table keeps its trailing paragraph boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATableAtTheEndKeepsTheTrailingParagraphBoundary()
    {
        var document = Load("<p>x</p><table><tr><td><p>y</p></td></tr></table>");

        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("x\r\ny\r\n");
    }

    /// <summary>Table and list markup that the writer does not write is rejected as the strict reader rejects other unsupported markup.</summary>
    /// <param name="html">The unsupported fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<table border='1'><tr><td>x</td></tr></table>")]
    [Arguments("<table><tr><th>x</th></tr></table>")]
    [Arguments("<table><tr><td colspan='0'>x</td></tr></table>")]
    [Arguments("<table><tr><td style='color:red'>x</td></tr></table>")]
    [Arguments("<table><caption>x</caption><tr><td>x</td></tr></table>")]
    [Arguments("<ul><li style='color:red'>x</li></ul>")]
    [Arguments("<ol start='x'><li>x</li></ol>")]
    [Arguments("<ul style='list-style-type:armenian'><li>x</li></ul>")]
    public async Task UnsupportedStructureIsRejected(string html)
    {
        await Assert.That(() => Load(html)).ThrowsException();
    }

    /// <summary>Creates a table with a cell that spans two columns and a cell that spans two rows.</summary>
    /// <returns>The table.</returns>
    private static Table CreateSpanningTable()
    {
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        var first = new TableRow();
        first.Cells.Add(new(new Paragraph(new Run("wide"))) { ColumnSpan = Span });
        var second = new TableRow();
        second.Cells.Add(new(new Paragraph(new Run("tall"))) { RowSpan = Span });
        second.Cells.Add(new(new Paragraph(new Run("right"))));
        var third = new TableRow();
        third.Cells.Add(new(new Paragraph(new Run("end"))));
        group.Rows.Add(first);
        group.Rows.Add(second);
        group.Rows.Add(third);
        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Gets the text of the first paragraph of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The text.</returns>
    private static string CellText(TableCell cell) => new TextRange(cell.ContentStart, cell.ContentEnd).Text.TrimEnd('\r', '\n');

    /// <summary>Finds the first top-level block of a type.</summary>
    /// <typeparam name="T">The block type.</typeparam>
    /// <param name="document">The document.</param>
    /// <returns>The block.</returns>
    private static T FindBlock<T>(FlowDocument document)
        where T : Block
    {
        foreach (var block in document.Blocks)
        {
            if (block is T match)
            {
                return match;
            }
        }

        throw new InvalidOperationException($"The document has no {typeof(T).Name}.");
    }

    /// <summary>Writes a document as HTML and reads it back with the strict reader.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The restored document.</returns>
    private static FlowDocument RoundTrip(FlowDocument document) => Load(Save(document));

    /// <summary>Writes a whole document as HTML.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The HTML.</returns>
    private static string Save(FlowDocument document)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Html);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Loads an HTML representation through the strict reader.</summary>
    /// <param name="html">The fragment.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Load(string html)
    {
        var document = new FlowDocument();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(html));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Html);
        return document;
    }
}
