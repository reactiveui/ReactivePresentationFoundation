// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The cells of a table placed on its grid of rows and columns, with the spans of cells resolved as WPF does (RowSpanVector).</summary>
internal sealed class FlowTableGrid
{
    /// <summary>Counts the changes of the cells of tables and of their spans, so that a grid made before a change is not used again.</summary>
    private static long _version;

    /// <summary>The document the grid was made for, or null when the grid is not kept.</summary>
    private FlowDocument? _document;

    /// <summary>The layout generation of the document when the grid was made.</summary>
    private long _generation;

    /// <summary>The value of the change counter when the grid was made.</summary>
    private long _changes;

    /// <summary>The number of columns of the table when the grid was made.</summary>
    private int _columns;

    /// <summary>Initializes a new instance of the <see cref="FlowTableGrid"/> class.</summary>
    private FlowTableGrid()
    {
    }

    /// <summary>Gets the cells in document order.</summary>
    internal List<FlowGridCell> Cells { get; } = [];

    /// <summary>Gets the rows in document order.</summary>
    internal List<FlowGridRow> Rows { get; } = [];

    /// <summary>Gets the number of columns.</summary>
    internal int ColumnCount { get; private set; }

    /// <summary>Notes that the rows or cells of a table or the span of a cell changed, so that kept grids are made again.</summary>
    internal static void NoteChange() => _ = Interlocked.Increment(ref _version);

    /// <summary>Places the cells of a table on a grid, or returns the grid made for the same state of the document, which the table keeps until the document or a span changes.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The grid, which callers must not change.</returns>
    internal static FlowTableGrid Build(Table table)
    {
        var document = table.RootDocument;
        if (document is null || document.HasActiveMutation)
        {
            return Create(table);
        }

        var generation = document.LayoutGeneration;
        var changes = Volatile.Read(ref _version);
        var columns = table.Columns.Count;
        if (table.GridCache is { } cached && cached.IsCurrent(document, generation, changes, columns))
        {
            return cached;
        }

        var grid = Create(table);
        grid._document = document;
        grid._generation = generation;
        grid._changes = changes;
        grid._columns = columns;
        table.GridCache = grid;
        return grid;
    }

    /// <summary>Checks whether the grid still describes the table for a state of the document.</summary>
    /// <param name="document">The document of the table.</param>
    /// <param name="generation">The layout generation of the document.</param>
    /// <param name="changes">The value of the change counter.</param>
    /// <param name="columns">The number of columns of the table.</param>
    /// <returns>Whether the grid can be used.</returns>
    internal bool IsCurrent(FlowDocument document, long generation, long changes, int columns) =>
        ReferenceEquals(_document, document) && _generation == generation && _changes == changes && _columns == columns;

    /// <summary>Finds the grid entry of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="found">Receives the entry.</param>
    /// <returns>Whether the table has the cell.</returns>
    internal bool TryFindCell(TableCell cell, out FlowGridCell found)
    {
        foreach (var candidate in Cells)
        {
            if (ReferenceEquals(candidate.Element, cell))
            {
                found = candidate;
                return true;
            }
        }

        found = default;
        return false;
    }

    /// <summary>Places the cells of a table on a new grid.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The grid.</returns>
    private static FlowTableGrid Create(Table table)
    {
        var grid = new FlowTableGrid();
        List<int> occupied = [];
        var rowIndex = 0;
        var groupIndex = 0;
        foreach (var group in table.RowGroups)
        {
            var groupStart = rowIndex;
            occupied.Clear();
            foreach (var row in group.Rows)
            {
                grid.AddRow(row, group, groupIndex, rowIndex, group.Rows.Count - (rowIndex - groupStart), occupied);
                rowIndex++;
            }

            groupIndex++;
        }

        grid.ColumnCount = Math.Max(grid.ColumnCount, table.Columns.Count);
        return grid;
    }

    /// <summary>Finds the first column from which a cell of a span fits between the columns that spans of earlier rows keep, as WPF's RowSpanVector does.</summary>
    /// <param name="occupied">The number of remaining rows that spans of earlier rows keep each column.</param>
    /// <param name="column">The first column that may be used.</param>
    /// <param name="span">The number of columns of the cell.</param>
    /// <returns>The first column of the cell.</returns>
    private static int FindFreeRun(List<int> occupied, int column, int span)
    {
        var start = column;
        while (true)
        {
            while (start < occupied.Count && occupied[start] > 0)
            {
                start++;
            }

            var end = start;
            while (end < occupied.Count && end - start < span && occupied[end] == 0)
            {
                end++;
            }

            if (end - start == span || end == occupied.Count)
            {
                return start;
            }

            start = end;
        }
    }

    /// <summary>Places the cells of one row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="group">The row group.</param>
    /// <param name="groupIndex">The index of the row group.</param>
    /// <param name="rowIndex">The index of the row among all rows.</param>
    /// <param name="rowsLeft">The number of rows of the group from this row on.</param>
    /// <param name="occupied">The number of remaining rows that spans of earlier rows keep each column.</param>
    private void AddRow(TableRow row, TableRowGroup group, int groupIndex, int rowIndex, int rowsLeft, List<int> occupied)
    {
        var firstCell = Cells.Count;
        var column = 0;
        foreach (var cell in row.Cells)
        {
            var columnSpan = Math.Max(1, cell.ColumnSpan);
            column = FindFreeRun(occupied, column, columnSpan);
            var rowSpan = Math.Clamp(Math.Max(1, cell.RowSpan), 1, Math.Max(1, rowsLeft));
            while (occupied.Count < column + columnSpan)
            {
                occupied.Add(0);
            }

            for (var offset = 0; offset < columnSpan; offset++)
            {
                occupied[column + offset] = rowSpan;
            }

            Cells.Add(new(cell, rowIndex, column, columnSpan, rowSpan));
            column += columnSpan;
        }

        ColumnCount = Math.Max(ColumnCount, Math.Max(column, occupied.Count));
        Rows.Add(new(row, group, groupIndex, firstCell, Cells.Count - firstCell));
        for (var index = 0; index < occupied.Count; index++)
        {
            if (occupied[index] > 0)
            {
                occupied[index]--;
            }
        }
    }
}
