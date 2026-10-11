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

    /// <summary>Stores the text segments of the rectangle, which are found when they are first needed.</summary>
    private List<CellSegment>? _segments;

    /// <summary>Stores the first text segment, which is found when it is first needed.</summary>
    private CellSegment? _firstSegment;

    /// <summary>Stores the last text segment, which is found when it is first needed.</summary>
    private CellSegment? _lastSegment;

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

    /// <summary>Gets the cell at the anchor end of the range that made the rectangle, or null when the rectangle is the cell that holds the caret.</summary>
    internal TableCell? AnchorCell { get; init; }

    /// <summary>Gets the cell at the moving end of the range that made the rectangle, or null when the rectangle is the cell that holds the caret.</summary>
    internal TableCell? MovingCell { get; init; }

    /// <summary>Gets the row group of the rows of the rectangle.</summary>
    internal TableRowGroup RowGroup => Grid.Rows[Bounds.FirstRow].Group;

    /// <summary>Gets the cells of the rectangle in reading order: for each row the cells that start in it and lie inside the columns of the rectangle.</summary>
    internal List<TableCell> Cells => _cells ??= FindCells();

    /// <summary>Gets one text segment for each row of the rectangle that has selected cells, from the first selected cell to the start of the cell behind the last one or the end of the row.</summary>
    internal List<CellSegment> Segments => _segments ??= FindSegments();

    /// <summary>Gets the first text segment, which is found without the segments of the other rows, or null when no row has selected cells.</summary>
    internal CellSegment? FirstSegment => _firstSegment ??= FindFirstSegment();

    /// <summary>Gets the last text segment, which is found without the segments of the other rows, or null when no row has selected cells.</summary>
    internal CellSegment? LastSegment => _lastSegment ??= FindLastSegment();

    /// <summary>Checks whether a cell belongs to the rectangle.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>Whether the cell is selected.</returns>
    internal bool Contains(TableCell cell)
    {
        if (_cellSet is null)
        {
            var selected = Cells;
            _cellSet = [with(selected.Count), .. selected];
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
        var all = Grid.Cells;
        for (var index = 0; index < all.Count; index++)
        {
            if (IsSelected(all[index]))
            {
                cells.Add(all[index].Element);
            }
        }

        return cells;
    }

    /// <summary>Finds the text segments of the rows of the rectangle.</summary>
    /// <returns>The segments in the order of the rows.</returns>
    private List<CellSegment> FindSegments()
    {
        var segments = new List<CellSegment>(Bounds.LastRow - Bounds.FirstRow + 1);
        for (var rowIndex = Bounds.FirstRow; rowIndex <= Bounds.LastRow && rowIndex < Grid.Rows.Count; rowIndex++)
        {
            if (TryCreateSegment(rowIndex, out var segment))
            {
                segments.Add(segment);
            }
        }

        return segments;
    }

    /// <summary>Finds the text segment of one row of the rectangle.</summary>
    /// <param name="rowIndex">The index of the row on the grid.</param>
    /// <param name="segment">Receives the segment.</param>
    /// <returns>Whether the row has selected cells.</returns>
    private bool TryCreateSegment(int rowIndex, out CellSegment segment)
    {
        var row = Grid.Rows[rowIndex];
        var rowEnd = row.FirstCell + row.CellCount;
        var first = -1;
        var last = -1;
        for (var index = row.FirstCell; index < rowEnd; index++)
        {
            if (!IsSelected(Grid.Cells[index]))
            {
                continue;
            }

            first = first < 0 ? index : first;
            last = index;
        }

        if (first < 0)
        {
            segment = default;
            return false;
        }

        var start = Grid.Cells[first].Element.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var end = last + 1 < rowEnd
            ? Grid.Cells[last + 1].Element.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
            : row.Element.ContentEnd;
        segment = new(start, end);
        return true;
    }

    /// <summary>Finds the first segment of the rectangle, in the first row that has selected cells.</summary>
    /// <returns>The segment, or null when no row has selected cells.</returns>
    private CellSegment? FindFirstSegment()
    {
        for (var rowIndex = Bounds.FirstRow; rowIndex <= Bounds.LastRow && rowIndex < Grid.Rows.Count; rowIndex++)
        {
            if (TryCreateSegment(rowIndex, out var segment))
            {
                return segment;
            }
        }

        return null;
    }

    /// <summary>Finds the last segment of the rectangle, in the last row that has selected cells.</summary>
    /// <returns>The segment, or null when no row has selected cells.</returns>
    private CellSegment? FindLastSegment()
    {
        for (var rowIndex = Math.Min(Bounds.LastRow, Grid.Rows.Count - 1); rowIndex >= Bounds.FirstRow; rowIndex--)
        {
            if (TryCreateSegment(rowIndex, out var segment))
            {
                return segment;
            }
        }

        return null;
    }

    /// <summary>Checks whether a cell starts in a row of the rectangle and lies inside its columns.</summary>
    /// <param name="cell">The cell on the grid.</param>
    /// <returns>Whether the cell is selected.</returns>
    private bool IsSelected(in FlowGridCell cell) =>
        cell.Row >= Bounds.FirstRow && cell.Row <= Bounds.LastRow && cell.Column >= Bounds.FirstColumn && cell.Column + cell.ColumnSpan - 1 <= Bounds.LastColumn;

    /// <summary>The first and last row and column of a rectangle of cells on the grid of a table.</summary>
    /// <param name="FirstRow">The index of the first row on the grid.</param>
    /// <param name="LastRow">The index of the last row on the grid.</param>
    /// <param name="FirstColumn">The index of the first column.</param>
    /// <param name="LastColumn">The index of the last column.</param>
    internal readonly record struct CellBounds(int FirstRow, int LastRow, int FirstColumn, int LastColumn);

    /// <summary>The part of the text of a table cell range in one row.</summary>
    /// <param name="Start">The position where the first selected cell of the row starts.</param>
    /// <param name="End">The position after the last selected cell of the row: the start of the next cell, or the end of the row.</param>
    internal readonly record struct CellSegment(TextPointer Start, TextPointer End);
}
