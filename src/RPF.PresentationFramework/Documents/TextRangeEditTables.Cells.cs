// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <content>Merges and splits cells.</content>
internal static partial class TextRangeEditTables
{
    /// <summary>Merges the cells of a table cell range into one cell that spans all of them, as WPF does, which drops the content of the other cells.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <returns>The merged cell, or null when the cells cannot be merged: the selection is no cell range, or a cell spans over its edge.</returns>
    internal static TableCell? MergeCells(TableCellSelection selection)
    {
        if (!selection.IsRange || !CanMerge(selection))
        {
            return null;
        }

        var grid = selection.Grid;
        var group = selection.RowGroup;
        var groupFirst = selection.GetGroupFirstRow();
        var bounds = selection.Bounds;
        var bottom = bounds.LastRow - groupFirst;
        TableCell? merged = null;
        for (var rowIndex = bounds.LastRow; rowIndex >= bounds.FirstRow; rowIndex--)
        {
            _ = FindBoundaryCells(grid, grid.Rows[rowIndex], bounds, out var firstCell, out var lastCell);
            if (rowIndex == bounds.FirstRow)
            {
                merged = firstCell!.Value.Element;
                MergeRow(grid.Rows[rowIndex], firstCell.Value, lastCell!.Value, bounds);
            }
            else if (firstCell is { } first && lastCell is { } last)
            {
                bottom -= RemoveMergedRow(grid, group, rowIndex - groupFirst, first, last);
            }
        }

        if (merged is not null)
        {
            SetRowSpan(merged, bottom - (bounds.FirstRow - groupFirst) + 1);
        }

        CorrectBorders(selection.Table, group);
        return merged;
    }

    /// <summary>Splits a cell that spans columns into cells of one column. A cell that spans rows is not split in that direction, as in WPF, which does not implement the vertical split.</summary>
    /// <param name="selection">The selected cells, which must be one cell or the cell that holds the caret.</param>
    /// <param name="splitCountHorizontal">The largest number of new cells to the right of the cell.</param>
    /// <returns>The cell, or null when the selection is not one cell that spans more than one column or row.</returns>
    internal static TableCell? SplitCell(TableCellSelection selection, int splitCountHorizontal)
    {
        if (selection.Cells.Count != 1)
        {
            return null;
        }

        var cell = selection.Cells[0];
        if (cell.ColumnSpan == 1 && cell.RowSpan == 1)
        {
            return null;
        }

        var count = Math.Min(splitCountHorizontal, cell.ColumnSpan - 1);
        if (cell.Parent is not TableRow row)
        {
            return null;
        }

        for (var split = 0; split < count; split++)
        {
            _ = AddCellCopy(row, cell, row.Cells.IndexOf(cell) + 1, true, false);
            cell.ColumnSpan--;
        }

        if (cell.ColumnSpan == 1)
        {
            cell.ClearValue(TableCell.ColumnSpanProperty);
        }

        CorrectBorders(selection.Table, selection.RowGroup);
        return cell;
    }

    /// <summary>Checks whether the cells of a rectangle can be merged: each row has the same number of columns, no cell above spans into the rectangle, and no cell crosses its edge.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <returns>Whether the cells can be merged.</returns>
    private static bool CanMerge(TableCellSelection selection)
    {
        var grid = selection.Grid;
        var bounds = selection.Bounds;
        var width = GetRowWidth(grid, bounds.FirstRow);
        if (width != GetRowWidth(grid, bounds.LastRow) || bounds.LastColumn >= width)
        {
            return false;
        }

        return !IsSpannedFromAbove(grid, bounds) && HasCleanEdges(grid, bounds);
    }

    /// <summary>Checks whether a cell above the rectangle spans into its columns.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>Whether such a cell exists.</returns>
    private static bool IsSpannedFromAbove(FlowTableGrid grid, TableCellSelection.CellBounds bounds)
    {
        foreach (var cell in grid.Cells)
        {
            if (cell.Row < bounds.FirstRow && cell.Row + cell.RowSpan > bounds.FirstRow && cell.Column <= bounds.LastColumn && cell.Column + cell.ColumnSpan > bounds.FirstColumn)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether the cells of each row of the rectangle lie inside its columns, and the first row has a cell at its first column.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>Whether the edges of the rectangle cut no cell.</returns>
    private static bool HasCleanEdges(FlowTableGrid grid, TableCellSelection.CellBounds bounds)
    {
        for (var rowIndex = bounds.FirstRow; rowIndex <= bounds.LastRow; rowIndex++)
        {
            var boundary = FindBoundaryCells(grid, grid.Rows[rowIndex], bounds, out var firstCell, out _);
            if (!boundary || (rowIndex == bounds.FirstRow && firstCell?.Column != bounds.FirstColumn))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the number of columns a row covers, with the cells of rows above that span over it.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="rowIndex">The index of the row.</param>
    /// <returns>The number of columns.</returns>
    private static int GetRowWidth(FlowTableGrid grid, int rowIndex)
    {
        var width = 0;
        foreach (var cell in grid.Cells)
        {
            if (cell.Row <= rowIndex && cell.Row + cell.RowSpan > rowIndex)
            {
                width = Math.Max(width, cell.Column + cell.ColumnSpan);
            }
        }

        return width;
    }

    /// <summary>Finds the first and last cell of a row that touch the columns of a rectangle.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The row.</param>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="firstCell">Receives the first cell, or null when the row has none there.</param>
    /// <param name="lastCell">Receives the last cell, or null when the row has none there.</param>
    /// <returns>Whether the cells lie inside the columns of the rectangle and none goes on below its last row.</returns>
    private static bool FindBoundaryCells(FlowTableGrid grid, in FlowGridRow row, TableCellSelection.CellBounds bounds, out FlowGridCell? firstCell, out FlowGridCell? lastCell)
    {
        firstCell = null;
        lastCell = null;
        var crossesBottom = false;
        for (var index = row.FirstCell; index < row.FirstCell + row.CellCount; index++)
        {
            var cell = grid.Cells[index];
            if (cell.Column > bounds.LastColumn || cell.Column + cell.ColumnSpan - 1 < bounds.FirstColumn)
            {
                continue;
            }

            crossesBottom |= cell.Row + cell.RowSpan - 1 > bounds.LastRow;
            firstCell ??= cell;
            lastCell = cell;
        }

        return !crossesBottom && IsInside(firstCell, bounds) && IsInside(lastCell, bounds);
    }

    /// <summary>Checks whether a cell lies inside the columns of a rectangle.</summary>
    /// <param name="cell">The cell, or null.</param>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>Whether the cell is null or inside.</returns>
    private static bool IsInside(FlowGridCell? cell, TableCellSelection.CellBounds bounds) =>
        cell is not { } value || (value.Column >= bounds.FirstColumn && value.Column + value.ColumnSpan - 1 <= bounds.LastColumn);

    /// <summary>Turns the cells of the first row of a merge into one cell: it spans the columns, and the cells after it in the rectangle go.</summary>
    /// <param name="row">The row.</param>
    /// <param name="first">The first cell.</param>
    /// <param name="last">The last cell.</param>
    /// <param name="bounds">The rectangle.</param>
    private static void MergeRow(in FlowGridRow row, FlowGridCell first, FlowGridCell last, TableCellSelection.CellBounds bounds)
    {
        first.Element.ColumnSpan = bounds.LastColumn - bounds.FirstColumn + 1;
        var cells = row.Element.Cells;
        var firstIndex = cells.IndexOf(first.Element);
        var lastIndex = cells.IndexOf(last.Element);
        for (var index = lastIndex; index > firstIndex; index--)
        {
            cells.RemoveAt(index);
        }
    }

    /// <summary>Removes the cells of a row that a merge takes up; a row that is left with no cell goes, and the cells that span over it become shorter.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="group">The row group.</param>
    /// <param name="rowIndex">The index of the row in the row group.</param>
    /// <param name="first">The first cell that goes.</param>
    /// <param name="last">The last cell that goes.</param>
    /// <returns>The number of rows that were removed.</returns>
    private static int RemoveMergedRow(FlowTableGrid grid, TableRowGroup group, int rowIndex, FlowGridCell first, FlowGridCell last)
    {
        var row = group.Rows[rowIndex];
        var firstIndex = row.Cells.IndexOf(first.Element);
        var lastIndex = row.Cells.IndexOf(last.Element);
        if (firstIndex != 0 || lastIndex != row.Cells.Count - 1)
        {
            for (var index = lastIndex; index >= firstIndex; index--)
            {
                row.Cells.RemoveAt(index);
            }

            return 0;
        }

        foreach (var cell in grid.Cells)
        {
            if (cell.Row < first.Row && cell.Row + cell.RowSpan > first.Row && (cell.Column < first.Column || cell.Column > last.Column))
            {
                SetRowSpan(cell.Element, cell.Element.RowSpan - 1);
            }
        }

        group.Rows.RemoveAt(rowIndex);
        return 1;
    }
}
