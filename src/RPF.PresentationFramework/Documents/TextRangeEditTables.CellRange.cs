// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <content>Finds the table cell range that two positions select, as WPF's TextRangeEditTables.BuildTableRange does.</content>
internal static partial class TextRangeEditTables
{
    /// <summary>Finds the table cell range that two positions select, which is a rectangle of cells when both ends cross cell boundaries of one table.</summary>
    /// <param name="anchorPosition">The position where the selection starts; its cell is part of the range.</param>
    /// <param name="movingPosition">The position opposite to the anchor.</param>
    /// <param name="includeCellAtMovingPosition">Whether the cell at the moving position is part of the range even when the position is at the very start of a cell right of the anchor cell.</param>
    /// <returns>The cells, or null when the positions do not select a table cell range.</returns>
    internal static TableCellSelection? BuildCellRange(TextPointer anchorPosition, TextPointer movingPosition, bool includeCellAtMovingPosition)
    {
        if (!IsInTable(anchorPosition) || !IsInTable(movingPosition))
        {
            return null;
        }

        if (!IdentifyTableElements(anchorPosition, movingPosition, includeCellAtMovingPosition, out var anchor, out var moving))
        {
            return null;
        }

        return anchor.Cell is { } anchorCell && moving.Cell is { } movingCell ? CreateCellRange(anchorCell, movingCell) : null;
    }

    /// <summary>Builds the rectangle of cells that two cells span, as WPF's BuildCellSelection does: the rows count from the first row of the row group of each cell.</summary>
    /// <param name="anchorCell">The cell at the anchor end.</param>
    /// <param name="movingCell">The cell at the moving end.</param>
    /// <returns>The cells, or null when the cells are not in one table.</returns>
    internal static TableCellSelection? CreateCellRange(TableCell anchorCell, TableCell movingCell)
    {
        if (TextEditorTables.GetTable(anchorCell) is not { } table || !ReferenceEquals(TextEditorTables.GetTable(movingCell), table))
        {
            return null;
        }

        var grid = FlowTableGrid.Build(table);
        if (!grid.TryFindCell(anchorCell, out var anchor) || !grid.TryFindCell(movingCell, out var moving))
        {
            return null;
        }

        var group = grid.Rows[anchor.Row].Group;
        var groupFirst = FindGroupFirstRow(grid, group);
        var anchorRow = anchor.Row - groupFirst;
        var movingRow = moving.Row - FindGroupFirstRow(grid, grid.Rows[moving.Row].Group);
        var firstRow = Math.Min(anchorRow, movingRow);
        var lastRow = Math.Max(anchorRow + Math.Max(1, anchorCell.RowSpan) - 1, movingRow + Math.Max(1, movingCell.RowSpan) - 1);
        TableCellSelection.CellBounds bounds = new(
            groupFirst + firstRow,
            groupFirst + Math.Min(lastRow, group.Rows.Count - 1),
            Math.Min(anchor.Column, moving.Column),
            Math.Max(anchor.Column + anchor.ColumnSpan - 1, moving.Column + moving.ColumnSpan - 1));
        return new(table, grid, bounds, true) { AnchorCell = anchorCell, MovingCell = movingCell };
    }

    /// <summary>Finds the table elements that two positions cross, and the cells at their ends.</summary>
    /// <param name="anchorPosition">The position where the selection starts.</param>
    /// <param name="movingPosition">The position opposite to the anchor.</param>
    /// <param name="includeCellAtMovingPosition">Whether the cell at the moving position is part of the range even when the position is at the very start of a cell right of the anchor cell.</param>
    /// <param name="anchor">Receives the table elements crossed at the anchor end; the cell is the outermost cell whose boundary is crossed, and is null when a table boundary is crossed.</param>
    /// <param name="moving">Receives the table elements crossed at the moving end.</param>
    /// <returns>Whether at least one table element was found.</returns>
    internal static bool IdentifyTableElements(TextPointer anchorPosition, TextPointer movingPosition, bool includeCellAtMovingPosition, out TableElements anchor, out TableElements moving)
    {
        // A document edge before its first table is outside the table even
        // though its first insertion position is inside the first cell.
        if (anchorPosition.GetAdjacentElement(LogicalDirection.Forward) is not Table)
        {
            anchorPosition = anchorPosition.GetInsertionPosition(LogicalDirection.Forward);
        }

        if (!IsAfterLastParagraph(movingPosition) && movingPosition.GetAdjacentElement(LogicalDirection.Backward) is not Table)
        {
            movingPosition = movingPosition.GetInsertionPosition(LogicalDirection.Backward);
        }

        if (!FindTableElements(anchorPosition, movingPosition, out anchor, out moving))
        {
            return false;
        }

        if (anchor.Table is not null || moving.Table is not null || !ResolveCells(movingPosition, includeCellAtMovingPosition, ref anchor, ref moving))
        {
            // A table boundary is crossed or the ends do not select cells, so no cell range is selected.
            anchor = anchor with { Cell = null };
            moving = moving with { Cell = null };
        }

        return anchor.Any || moving.Any;
    }

    /// <summary>Finds the nearest cell around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The cell, or null when the position is in no cell.</returns>
    internal static TableCell? GetTableCellFromPosition(TextPointer position)
    {
        var element = position.Parent as TextElement;
        while (element is not null and not TableCell)
        {
            element = element.Parent as TextElement;
        }

        return element as TableCell;
    }

    /// <summary>Tells whether a table boundary lies between two positions (TextRangeEditTables.IsTableStructureCrossed).</summary>
    /// <param name="anchorPosition">The first position.</param>
    /// <param name="movingPosition">The second position.</param>
    /// <returns>Whether a table element is crossed.</returns>
    internal static bool IsTableStructureCrossed(TextPointer anchorPosition, TextPointer movingPosition) =>
        IdentifyTableElements(anchorPosition, movingPosition, true, out _, out _);

    /// <summary>Checks whether a position is at the end of a table row, which is a caret stop at which typing is restricted: just before the closing tag of a row that is not empty.</summary>
    /// <param name="position">The position.</param>
    /// <returns>Whether the position is at the end of a row.</returns>
    internal static bool IsAtRowEnd(TextPointer position) =>
        position.Parent is TableRow
        && position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd
        && position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.ElementStart;

    /// <summary>Checks whether a position lies inside a table, so that ranges outside tables skip the cell range search.</summary>
    /// <param name="position">The position.</param>
    /// <returns>Whether a table, row group, row or cell contains the position.</returns>
    internal static bool IsInTable(TextPointer position)
    {
        var element = position.Parent as TextElement;
        while (element is not null)
        {
            if (element is TableCell or TableRow or TableRowGroup or Table)
            {
                return true;
            }

            element = element.Parent as TextElement;
        }

        return false;
    }

    /// <summary>Decides which cells end a range when no table boundary is crossed.</summary>
    /// <param name="movingPosition">The normalized moving position.</param>
    /// <param name="includeCellAtMovingPosition">Whether the cell at the moving position counts even at its very start right of the anchor cell.</param>
    /// <param name="anchor">The elements crossed at the anchor end.</param>
    /// <param name="moving">The elements crossed at the moving end, whose cell may change.</param>
    /// <returns>Whether the ends select cells.</returns>
    private static bool ResolveCells(TextPointer movingPosition, bool includeCellAtMovingPosition, ref TableElements anchor, ref TableElements moving)
    {
        if (anchor.Cell is not { } anchorCell)
        {
            return false;
        }

        if (moving.Cell is not { } movingCell)
        {
            if (!IsAtRowEnd(movingPosition))
            {
                return false;
            }

            // The moving position is behind the last cell of a row, whose last cell then ends the range.
            moving = moving with { Cell = GetLastCell(movingPosition.Parent as TableRow) };
            return true;
        }

        if (!includeCellAtMovingPosition && movingPosition.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementStart && IsRightOf(movingCell, anchorCell))
        {
            // The position at the very start of a cell right of the anchor only marks the crossing of the cell, so the cell before it is the last one selected.
            moving = moving with { Cell = GetPreviousCell(movingCell) };
        }

        return true;
    }

    /// <summary>Checks the special position after the last block of the document, which a range may end at to include the final paragraph break.</summary>
    /// <param name="position">The position.</param>
    /// <returns>Whether the position is immediately after the last block.</returns>
    private static bool IsAfterLastParagraph(TextPointer position) =>
        position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.None
        && position.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementEnd
        && position.GetAdjacentElement(LogicalDirection.Backward) is not Inline;

    /// <summary>Checks whether a cell starts to the right of the columns of another cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="other">The other cell.</param>
    /// <returns>Whether the first column of the cell is behind the last column of the other cell.</returns>
    private static bool IsRightOf(TableCell cell, TableCell other)
    {
        if (TextEditorTables.GetTable(cell) is not { } table || cell.Parent is not TableRow row || row.Cells.IndexOf(cell) <= 0)
        {
            return false;
        }

        var grid = FlowTableGrid.Build(table);
        return grid.TryFindCell(cell, out var found) && grid.TryFindCell(other, out var anchor) && found.Column > anchor.Column + anchor.ColumnSpan - 1;
    }

    /// <summary>Gets the last cell of a row.</summary>
    /// <param name="row">The row, or null.</param>
    /// <returns>The last cell, or null when the row has none.</returns>
    private static TableCell? GetLastCell(TableRow? row) => row is { Cells.Count: > 0 } ? row.Cells[row.Cells.Count - 1] : null;

    /// <summary>Gets the cell before a cell in its row.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The previous cell.</returns>
    private static TableCell? GetPreviousCell(TableCell cell)
    {
        if (cell.Parent is not TableRow row)
        {
            return null;
        }

        var index = row.Cells.IndexOf(cell);
        return index > 0 ? row.Cells[index - 1] : null;
    }

    /// <summary>Walks up from the two ends of a range to their common ancestor and notes the table elements that are crossed on the way.</summary>
    /// <param name="anchorPosition">The anchor position.</param>
    /// <param name="movingPosition">The moving position.</param>
    /// <param name="anchor">Receives the elements crossed at the anchor end.</param>
    /// <param name="moving">Receives the elements crossed at the moving end.</param>
    /// <returns>Whether a table element was found.</returns>
    private static bool FindTableElements(TextPointer anchorPosition, TextPointer movingPosition, out TableElements anchor, out TableElements moving)
    {
        anchor = default;
        moving = default;
        if (ReferenceEquals(anchorPosition.Parent, movingPosition.Parent))
        {
            return false;
        }

        var commonAncestor = anchorPosition.Parent as TextElement;
        while (commonAncestor is not null && !Contains(commonAncestor, movingPosition))
        {
            commonAncestor = commonAncestor.Parent as TextElement;
        }

        anchor = FindTableElements(commonAncestor, anchorPosition);
        moving = FindTableElements(commonAncestor, movingPosition);
        return anchor.Any || moving.Any;
    }

    /// <summary>Notes the table elements that lie between a position and an ancestor.</summary>
    /// <param name="commonAncestor">The ancestor, or null for the document.</param>
    /// <param name="position">The position.</param>
    /// <returns>The outermost cell, row, row group and table below the ancestor.</returns>
    private static TableElements FindTableElements(TextElement? commonAncestor, TextPointer position)
    {
        TableCell? cell = null;
        TableRow? row = null;
        TableRowGroup? rowGroup = null;
        Table? table = null;
        var element = position.Parent as TextElement;
        while (element is not null && !ReferenceEquals(element, commonAncestor))
        {
            if (element is TableCell foundCell)
            {
                cell = foundCell;
                row = null;
                rowGroup = null;
                table = null;
            }
            else if (element is TableRow foundRow)
            {
                row = foundRow;
                rowGroup = null;
                table = null;
            }
            else if (element is TableRowGroup foundGroup)
            {
                rowGroup = foundGroup;
                table = null;
            }
            else if (element is Table foundTable)
            {
                table = foundTable;
            }

            element = element.Parent as TextElement;
        }

        return new(cell, row, rowGroup, table);
    }

    /// <summary>Checks whether a position belongs to the inner part of an element, with its content start and end included.</summary>
    /// <param name="element">The element.</param>
    /// <param name="position">The position.</param>
    /// <returns>Whether the position is in the element.</returns>
    private static bool Contains(TextElement element, TextPointer position) =>
        element.ContentStart.CompareTo(position) <= 0 && element.ContentEnd.CompareTo(position) >= 0;

    /// <summary>The table elements that one end of a range crosses on the way up to the common ancestor of both ends.</summary>
    /// <param name="Cell">The outermost cell crossed.</param>
    /// <param name="Row">The outermost row crossed above the cell.</param>
    /// <param name="RowGroup">The outermost row group crossed above the row.</param>
    /// <param name="Table">The table crossed.</param>
    internal readonly record struct TableElements(TableCell? Cell, TableRow? Row, TableRowGroup? RowGroup, Table? Table)
    {
        /// <summary>Gets whether any element was found.</summary>
        internal bool Any => Cell is not null || Row is not null || RowGroup is not null || Table is not null;
    }
}
