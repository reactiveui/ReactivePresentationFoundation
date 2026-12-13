// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures creating, reading and formatting a text range whose ends are in different cells of a large table with row and column spans.</summary>
public class TableCellRangeBenchmarks
{
    /// <summary>The number of rows of the table.</summary>
    private const int RowCount = 50;

    /// <summary>The number of columns of the table.</summary>
    private const int ColumnCount = 20;

    /// <summary>The distance in rows and columns between cells that carry a span.</summary>
    private const int SpanInterval = 7;

    /// <summary>The first row of the range.</summary>
    private const int FirstRow = 5;

    /// <summary>The first column of the range.</summary>
    private const int FirstColumn = 3;

    /// <summary>The number of rows between the ends of the range.</summary>
    private const int RowDistance = 20;

    /// <summary>The number of columns between the ends of the range.</summary>
    private const int ColumnDistance = 8;

    /// <summary>The number of rows or columns of a cell that spans.</summary>
    private const int SpanSize = 2;

    /// <summary>The first position, in the first cell of the range.</summary>
    private TextPointer? _first;

    /// <summary>The position in the last cell of the range.</summary>
    private TextPointer? _last;

    /// <summary>The range over many cells.</summary>
    private TextRange? _range;

    /// <summary>The cell in the last row whose span changes in one benchmark.</summary>
    private TableCell? _toggled;

    /// <summary>Builds a table of fifty rows of twenty cells with some cells that span rows or columns.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var document = new FlowDocument();
        var table = new Table();
        for (var column = 0; column < ColumnCount; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        var rows = CreateRows(group);
        table.RowGroups.Add(group);
        document.Blocks.Add(table);
        _toggled = rows[RowCount - 1].Cells[^1];
        _first = rows[FirstRow].Cells[FirstColumn].ContentStart;
        _last = rows[FirstRow + RowDistance].Cells[FirstColumn + ColumnDistance].ContentEnd;
        _range = new(_first, _last);
        _ = _range.Text;
    }

    /// <summary>Creates the range over many cells.</summary>
    /// <returns>Whether the range holds content.</returns>
    [Benchmark]
    public bool CreateRange() => !new TextRange(_first!, _last!).IsEmpty;

    /// <summary>Changes a span in the table and then creates the range, so that the cells of the table are placed on the grid again.</summary>
    /// <returns>Whether the range holds content.</returns>
    [Benchmark]
    public bool CreateRangeAfterSpanChange()
    {
        _toggled!.ColumnSpan = _toggled.ColumnSpan == 1 ? SpanSize : 1;
        return !new TextRange(_first!, _last!).IsEmpty;
    }

    /// <summary>Reads the text of the range.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int ReadText() => _range!.Text.Length;

    /// <summary>Applies a property to the cells of the range.</summary>
    [Benchmark]
    public void ApplyFormatting() => _range!.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);

    /// <summary>Creates the rows of the table and fills them with cells, some of which span two rows and two columns.</summary>
    /// <param name="group">The row group that receives the rows.</param>
    /// <returns>The rows.</returns>
    private static TableRow[] CreateRows(TableRowGroup group)
    {
        var rows = new TableRow[RowCount];
        for (var row = 0; row < RowCount; row++)
        {
            rows[row] = new();
            group.Rows.Add(rows[row]);
        }

        var carried = new int[ColumnCount];
        for (var row = 0; row < RowCount; row++)
        {
            for (var column = 0; column < ColumnCount; column++)
            {
                if (carried[column] > 0)
                {
                    carried[column]--;
                    continue;
                }

                TableCell cell = new(new Paragraph(new Run($"c{row}x{column}")));
                if (StartsSpan(row, column) && carried[column + 1] == 0)
                {
                    cell.RowSpan = SpanSize;
                    cell.ColumnSpan = SpanSize;
                    carried[column] = 1;
                    carried[column + 1] = 1;
                    column++;
                }

                rows[row].Cells.Add(cell);
            }
        }

        return rows;
    }

    /// <summary>Checks whether the cell at a place is one that spans two rows and two columns.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <returns>Whether the cell spans and fits in the table.</returns>
    private static bool StartsSpan(int row, int column) =>
        (uint)row % SpanInterval == 1 && (uint)column % SpanInterval == 1 && row + 1 < RowCount && column + 1 < ColumnCount;
}
