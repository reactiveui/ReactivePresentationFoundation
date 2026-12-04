// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <summary>A rectangle of whole cells of one row group of a table: the cells that a selection across cells covers, or the cell that holds the caret.</summary>
internal sealed class TableCellSelection
{
    /// <summary>Stores the cells of the rectangle, which is filled when they are first needed.</summary>
    private List<TableCell>? _cells;

    /// <summary>Stores the set of the cells of the rectangle, which is filled when it is first needed.</summary>
    private HashSet<TableCell>? _cellSet;

    /// <summary>Initializes a new instance of the <see cref="TableCellSelection"/> class.</summary>
    /// <param name="table">The table.</param>
    /// <param name="grid">The grid of the table.</param>
    /// <param name="bounds">The first and last row and column of the rectangle on the grid.</param>
    /// <param name="isRange">Whether the cells are a selection across cell boundaries, which WPF calls a table cell range.</param>
    internal TableCellSelection(Table table, FlowTableGrid grid, CellBounds bounds, bool isRange)
    {
        Table = table;
        Grid = grid;
        Bounds = bounds;
        IsRange = isRange;
    }

    /// <summary>Gets the table.</summary>
    internal Table Table { get; }

    /// <summary>Gets the grid of the table as it was when the selection was made.</summary>
    internal FlowTableGrid Grid { get; }

    /// <summary>Gets the first and last row and column of the rectangle.</summary>
    internal CellBounds Bounds { get; }

    /// <summary>Gets whether the cells are a selection across cell boundaries.</summary>
    internal bool IsRange { get; }

    /// <summary>Gets the row group of the rows of the rectangle.</summary>
    internal TableRowGroup RowGroup => Grid.Rows[Bounds.FirstRow].Group;

    /// <summary>Gets the cells of the rectangle in reading order: for each row the cells that start in it and lie inside the columns of the rectangle.</summary>
    internal List<TableCell> Cells => _cells ??= FindCells();

    /// <summary>Checks whether a cell belongs to the rectangle.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether the cell is selected.</returns>
    internal bool Contains(TableCell cell)
    {
        if (_cellSet is null)
        {
            _cellSet = [];
            foreach (var selected in Cells)
            {
                _ = _cellSet.Add(selected);
            }
        }

        return _cellSet.Contains(cell);
    }

    /// <summary>Gets the index of the first row of the row group on the grid.</summary>
    /// <returns>The index.</returns>
    internal int GetGroupFirstRow()
    {
        var group = RowGroup;
        var row = Bounds.FirstRow;
        while (row > 0 && ReferenceEquals(Grid.Rows[row - 1].Group, group))
        {
            row--;
        }

        return row;
    }

    /// <summary>Finds the grid entry of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="found">Receives the entry.</param>
    /// <returns>Whether the table has the cell.</returns>
    internal bool TryFindCell(TableCell cell, out FlowGridCell found) => Grid.TryFindCell(cell, out found);

    /// <summary>Collects the cells of the rectangle.</summary>
    /// <returns>The cells.</returns>
    private List<TableCell> FindCells()
    {
        var cells = new List<TableCell>();
        foreach (var cell in Grid.Cells)
        {
            if (cell.Row >= Bounds.FirstRow && cell.Row <= Bounds.LastRow && cell.Column >= Bounds.FirstColumn && cell.Column + cell.ColumnSpan - 1 <= Bounds.LastColumn)
            {
                cells.Add(cell.Element);
            }
        }

        return cells;
    }

    /// <summary>The first and last row and column of a rectangle of cells on the grid of a table.</summary>
    /// <param name="FirstRow">The index of the first row on the grid.</param>
    /// <param name="LastRow">The index of the last row on the grid.</param>
    /// <param name="FirstColumn">The index of the first column.</param>
    /// <param name="LastColumn">The index of the last column.</param>
    internal readonly record struct CellBounds(int FirstRow, int LastRow, int FirstColumn, int LastColumn);
}
