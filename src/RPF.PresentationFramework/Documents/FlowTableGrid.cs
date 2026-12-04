// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The cells of a table placed on its grid of rows and columns, with the spans of cells resolved as WPF does (RowSpanVector).</summary>
internal sealed class FlowTableGrid
{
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

    /// <summary>Places the cells of a table on a grid.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The grid.</returns>
    internal static FlowTableGrid Build(Table table)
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
            while (column < occupied.Count && occupied[column] > 0)
            {
                column++;
            }

            var columnSpan = Math.Max(1, cell.ColumnSpan);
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
