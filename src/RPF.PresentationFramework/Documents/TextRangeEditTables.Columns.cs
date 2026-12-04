// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <content>Inserts and deletes columns.</content>
internal static partial class TextRangeEditTables
{
    /// <summary>Inserts columns after or before the last or first column of a selection.</summary>
    /// <param name="selection">The selected cells, or the cell that holds the caret.</param>
    /// <param name="columnCount">The number of columns to insert; a negative number inserts them before the first column.</param>
    /// <returns>Whether columns were inserted.</returns>
    internal static bool InsertColumns(TableCellSelection selection, int columnCount)
    {
        var count = Math.Abs(columnCount);
        if (count == 0)
        {
            return false;
        }

        var index = columnCount > 0 ? selection.Bounds.LastColumn : selection.Bounds.FirstColumn - 1;
        for (var added = 0; added < count; added++)
        {
            InsertColumn(index, selection.Table);
        }

        return true;
    }

    /// <summary>Deletes the columns of a table cell range, unless it holds all the columns of the table.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <returns>Whether columns were deleted.</returns>
    internal static bool DeleteColumns(TableCellSelection selection)
    {
        if (!selection.IsRange)
        {
            return false;
        }

        var count = selection.Bounds.LastColumn - selection.Bounds.FirstColumn + 1;
        if (count <= 0 || count >= selection.Grid.ColumnCount)
        {
            return false;
        }

        for (var deleted = 0; deleted < count; deleted++)
        {
            DeleteColumn(selection.Bounds.FirstColumn, selection.Table);
        }

        return true;
    }

    /// <summary>Inserts one column after a column in every row, or in front of the first column when the index is minus one.</summary>
    /// <param name="columnIndex">The index of the column after which the new column goes.</param>
    /// <param name="table">The table.</param>
    private static void InsertColumn(int columnIndex, Table table)
    {
        var grid = FlowTableGrid.Build(table);
        foreach (var row in grid.Rows)
        {
            InsertColumnInRow(grid, row, columnIndex);
        }

        CorrectAllBorders(table);
    }

    /// <summary>Inserts the cell of one row that belongs to a new column: a copy after the cell that holds the column, or a wider cell when that cell spans columns.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The row.</param>
    /// <param name="columnIndex">The index of the column after which the new column goes.</param>
    private static void InsertColumnInRow(FlowTableGrid grid, in FlowGridRow row, int columnIndex)
    {
        if (row.CellCount == 0)
        {
            return;
        }

        if (columnIndex < 0)
        {
            var first = grid.Cells[row.FirstCell];
            if (first.Column == 0)
            {
                _ = AddCellCopy(row.Element, first.Element, 0, true, false);
            }

            return;
        }

        if (!TryFindColumnCell(grid, row, columnIndex, out var cell))
        {
            return;
        }

        if (cell.ColumnSpan == 1)
        {
            _ = AddCellCopy(row.Element, cell.Element, row.Element.Cells.IndexOf(cell.Element) + 1, true, true);
        }
        else
        {
            cell.Element.ColumnSpan = cell.ColumnSpan + 1;
        }
    }

    /// <summary>Deletes one column from every row.</summary>
    /// <param name="columnIndex">The index of the column.</param>
    /// <param name="table">The table.</param>
    private static void DeleteColumn(int columnIndex, Table table)
    {
        var grid = FlowTableGrid.Build(table);
        foreach (var row in grid.Rows)
        {
            if (!TryFindColumnCell(grid, row, columnIndex, out var cell))
            {
                continue;
            }

            if (cell.ColumnSpan == 1)
            {
                _ = row.Element.Cells.Remove(cell.Element);
            }
            else
            {
                cell.Element.ColumnSpan = cell.ColumnSpan - 1;
            }
        }

        CorrectAllBorders(table);
    }

    /// <summary>Finds the cell of a row that covers a column.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="row">The row.</param>
    /// <param name="columnIndex">The index of the column.</param>
    /// <param name="cell">Receives the cell.</param>
    /// <returns>Whether a cell that starts in the row covers the column; a column that a cell of a row above spans over has none.</returns>
    private static bool TryFindColumnCell(FlowTableGrid grid, in FlowGridRow row, int columnIndex, out FlowGridCell cell)
    {
        for (var index = row.FirstCell; index < row.FirstCell + row.CellCount; index++)
        {
            cell = grid.Cells[index];
            if (cell.Column + cell.ColumnSpan > columnIndex)
            {
                return cell.Column <= columnIndex;
            }
        }

        cell = default;
        return false;
    }

    /// <summary>Corrects the borders of the cells of every row group of a table.</summary>
    /// <param name="table">The table.</param>
    private static void CorrectAllBorders(Table table)
    {
        foreach (var group in table.RowGroups)
        {
            CorrectBorders(table, group);
        }
    }
}
