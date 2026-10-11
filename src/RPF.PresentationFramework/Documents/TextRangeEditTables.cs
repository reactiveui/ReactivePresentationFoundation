// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <summary>Inserts and deletes tables, rows and columns, and merges and splits cells, as the table editing of the WPF text container does.</summary>
internal static partial class TextRangeEditTables
{
    /// <summary>The width of the borders of the cells of an inserted table in device independent pixels.</summary>
    private const double CellBorderThickness = 1;

    /// <summary>Inserts a table in front of the text at an offset, which splits the paragraph there.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <param name="rowCount">The number of rows.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <returns>The table, or null when the position is in a list, a hyperlink or an anchored block, where a table cannot be inserted.</returns>
    internal static Table? InsertTable(FlowDocument document, int offset, int rowCount, int columnCount)
    {
        var position = TextPointer.FromTextOffset(document, offset);
        for (var ancestor = position.Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            if (ancestor is List or Hyperlink or AnchoredBlock or InlineUIContainer)
            {
                return null;
            }
        }

        document.BeginChange();
        try
        {
            var second = position.InsertParagraphBreak().Paragraph;
            if (second?.SiblingBlocks is not { } siblings)
            {
                return null;
            }

            var table = CreateTable(rowCount, columnCount);
            siblings.InsertBefore(second, table);
            return table;
        }
        finally
        {
            document.EndChange();
        }
    }

    /// <summary>Inserts rows after or before the last or first row of a selection. A new row has the cells of that row, and the cells that span over the new rows grow.</summary>
    /// <param name="selection">The selected cells, or the cell that holds the caret.</param>
    /// <param name="rowCount">The number of rows to insert; a negative number inserts them before the first row.</param>
    /// <returns>Whether rows were inserted.</returns>
    internal static bool InsertRows(TableCellSelection selection, int rowCount)
    {
        if (rowCount == 0)
        {
            return false;
        }

        var after = rowCount > 0;
        var count = Math.Abs(rowCount);
        var rowIndex = after && selection.IsRange ? selection.Bounds.LastRow : selection.Bounds.FirstRow;
        var current = selection.Grid.Rows[rowIndex];
        var groupFirst = selection.GetGroupFirstRow();
        var lastOwner = after ? rowIndex : rowIndex - 1;
        GrowSpansAcross(selection.Grid, groupFirst, current.Group.Rows.Count, rowIndex, lastOwner, count);
        var insertionIndex = rowIndex - groupFirst + (after ? 1 : 0);
        for (var added = 0; added < count; added++)
        {
            current.Group.Rows.Insert(insertionIndex, CreateRowLike(selection.Grid, current, after));
            insertionIndex += after ? 1 : 0;
        }

        CorrectBorders(selection.Table, current.Group);
        return true;
    }

    /// <summary>Deletes the rows of a selection; the table goes with them when they are all rows of the row group.</summary>
    /// <param name="selection">The selected cells, or the cell that holds the caret.</param>
    /// <returns>Whether rows were deleted.</returns>
    internal static bool DeleteRows(TableCellSelection selection)
    {
        var group = selection.RowGroup;
        var groupFirst = selection.GetGroupFirstRow();
        var first = selection.Bounds.FirstRow - groupFirst;
        var last = (selection.IsRange ? selection.Bounds.LastRow : selection.Bounds.FirstRow) - groupFirst;
        if (last - first + 1 == group.Rows.Count)
        {
            RemoveTable(selection.Table);
            return true;
        }

        if (last < group.Rows.Count - 1)
        {
            ShrinkSpansOnDelete(selection.Grid, groupFirst, first, last);
        }

        for (var index = last; index >= first; index--)
        {
            group.Rows.RemoveAt(index);
        }

        CorrectBorders(selection.Table, group);
        return true;
    }

    /// <summary>Removes the content of every cell of a selection and leaves an empty paragraph in each.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <param name="firstOnly">Whether only the first cell is cleared.</param>
    /// <returns>The first cell, or null when none is selected.</returns>
    internal static TableCell? ClearCells(TableCellSelection selection, bool firstOnly = false)
    {
        TableCell? first = null;
        foreach (var cell in selection.Cells)
        {
            first ??= cell;
            var like = cell.Blocks.FirstBlock as Paragraph;
            cell.Blocks.Clear();
            cell.Blocks.Add(like is null ? new Paragraph() : FlowDocument.CreateEmptyParagraphLike(like));
            if (firstOnly)
            {
                break;
            }
        }

        return first;
    }

    /// <summary>Corrects the borders of the cells of a row group of a table with no cell spacing, so that a border between two cells is not drawn twice.</summary>
    /// <param name="table">The table.</param>
    /// <param name="group">The row group.</param>
    internal static void CorrectBorders(Table table, TableRowGroup group)
    {
        if (table.CellSpacing > 0)
        {
            return;
        }

        var grid = FlowTableGrid.Build(table);
        var groupFirst = FindGroupFirstRow(grid, group);
        var rowCount = group.Rows.Count;
        foreach (var cell in grid.Cells)
        {
            var rowIndex = cell.Row - groupFirst;
            if (rowIndex < 0 || rowIndex >= rowCount)
            {
                continue;
            }

            var border = cell.Element.BorderThickness;
            var right = cell.Column + cell.ColumnSpan < grid.ColumnCount ? 0 : border.Left;
            var bottom = rowIndex + cell.RowSpan < rowCount ? 0 : border.Top;
            Thickness corrected = new(border.Left, border.Top, right, bottom);
            if (border != corrected)
            {
                cell.Element.BorderThickness = corrected;
            }
        }
    }

    /// <summary>Creates a cell as a copy of another cell: its formatting, its box properties, and an empty paragraph like the first paragraph of the cell.</summary>
    /// <param name="row">The row that receives the cell.</param>
    /// <param name="source">The cell to copy.</param>
    /// <param name="index">The index in the row, or a negative number to append the cell.</param>
    /// <param name="copyRowSpan">Whether the row span is copied.</param>
    /// <param name="copyColumnSpan">Whether the column span is copied.</param>
    /// <returns>The new cell.</returns>
    internal static TableCell AddCellCopy(TableRow row, TableCell source, int index, bool copyRowSpan, bool copyColumnSpan)
    {
        var cell = new TableCell();
        if (index < 0)
        {
            row.Cells.Add(cell);
        }
        else
        {
            row.Cells.Insert(index, cell);
        }

        FlowDocument.CopyTableCellProperties(source, cell, copyRowSpan, copyColumnSpan);
        cell.Blocks.Add(source.Blocks.FirstBlock is Paragraph paragraph ? FlowDocument.CreateEmptyParagraphLike(paragraph) : new Paragraph());
        return cell;
    }

    /// <summary>Sets the row span of a cell, which a span of one clears.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="span">The number of rows.</param>
    internal static void SetRowSpan(TableCell cell, int span)
    {
        if (span <= 1)
        {
            cell.ClearValue(TableCell.RowSpanProperty);
        }
        else
        {
            cell.RowSpan = span;
        }
    }

    /// <summary>Finds the index of the first row of a row group on a grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="group">The row group.</param>
    /// <returns>The index, or zero when the grid has no row of the group.</returns>
    internal static int FindGroupFirstRow(FlowTableGrid grid, TableRowGroup group)
    {
        for (var index = 0; index < grid.Rows.Count; index++)
        {
            if (ReferenceEquals(grid.Rows[index].Group, group))
            {
                return index;
            }
        }

        return 0;
    }

    /// <summary>Builds a table of empty cells with borders that do not double between neighbours.</summary>
    /// <param name="rowCount">The number of rows.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <returns>The table.</returns>
    private static Table CreateTable(int rowCount, int columnCount)
    {
        var table = new Table { CellSpacing = 0 };
        var group = new TableRowGroup();
        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            var row = new TableRow();
            for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                row.Cells.Add(new(new Paragraph())
                {
                    BorderThickness = GetCellBorder(rowIndex, columnIndex, rowCount, columnCount),
                    BorderBrush = Brushes.Black,
                });
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Gets the border of a cell: left and top always, right and bottom only at the edge of the table.</summary>
    /// <param name="rowIndex">The index of the row.</param>
    /// <param name="columnIndex">The index of the column.</param>
    /// <param name="rowCount">The number of rows.</param>
    /// <param name="columnCount">The number of columns.</param>
    /// <returns>The border thickness.</returns>
    private static Thickness GetCellBorder(int rowIndex, int columnIndex, int rowCount, int columnCount) => new(
        CellBorderThickness,
        CellBorderThickness,
        columnIndex + 1 < columnCount ? 0 : CellBorderThickness,
        rowIndex + 1 < rowCount ? 0 : CellBorderThickness);

    /// <summary>Makes the cells that span the row of the insertion span the new rows, as WPF does with the spanned cells of the row; a cell that ends there grows too.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="groupFirst">The index of the first row of the row group.</param>
    /// <param name="groupRows">The number of rows of the row group.</param>
    /// <param name="covered">The index of the row that the cells have to span.</param>
    /// <param name="lastOwner">The index of the last row that a growing cell may start in: the covered row when rows are added after it, the row above it when rows are added before it.</param>
    /// <param name="count">The number of rows that are inserted.</param>
    private static void GrowSpansAcross(FlowTableGrid grid, int groupFirst, int groupRows, int covered, int lastOwner, int count)
    {
        foreach (var cell in grid.Cells)
        {
            if (cell.Row >= groupFirst && cell.Row < groupFirst + groupRows && cell.Row <= lastOwner && cell.RowSpan > 1 && cell.Row + cell.RowSpan - 1 >= covered)
            {
                cell.Element.RowSpan = cell.RowSpan + count;
            }
        }
    }

    /// <summary>Creates a row like another row, with copies of its cells.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="source">The row to copy.</param>
    /// <param name="skipSpanning">Whether the cells that span more than one row are left out, because the cells of the rows above span over the new row.</param>
    /// <returns>The row.</returns>
    private static TableRow CreateRowLike(FlowTableGrid grid, in FlowGridRow source, bool skipSpanning)
    {
        var row = new TableRow();
        source.Element.CopyLocalFormattingTo(row);
        for (var index = source.FirstCell; index < source.FirstCell + source.CellCount; index++)
        {
            var cell = grid.Cells[index];
            if (!skipSpanning || cell.RowSpan == 1)
            {
                _ = AddCellCopy(row, cell.Element, -1, false, true);
            }
        }

        return row;
    }

    /// <summary>Shortens the cells above rows that are deleted, and carries the cells that start in the deleted rows and go on below them to the next row.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="groupFirst">The index of the first row of the row group.</param>
    /// <param name="first">The index of the first deleted row in the row group.</param>
    /// <param name="last">The index of the last deleted row in the row group.</param>
    private static void ShrinkSpansOnDelete(FlowTableGrid grid, int groupFirst, int first, int last)
    {
        var firstRow = groupFirst + first;
        var lastRow = groupFirst + last;
        var carried = new List<FlowGridCell>();
        foreach (var cell in grid.Cells)
        {
            var end = cell.Row + cell.RowSpan - 1;
            if (cell.Row < firstRow && end >= firstRow)
            {
                SetRowSpan(cell.Element, cell.RowSpan - (Math.Min(end, lastRow) - firstRow + 1));
            }
            else if (cell.Row >= firstRow && cell.Row <= lastRow && end > lastRow)
            {
                carried.Add(cell);
            }
        }

        CarryCells(grid, lastRow + 1, carried);
    }

    /// <summary>Creates copies of cells in the row after deleted rows, which hold the rest of their spans.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="targetRow">The index of the row after the deleted rows.</param>
    /// <param name="carried">The cells that start in the deleted rows and end below them.</param>
    private static void CarryCells(FlowTableGrid grid, int targetRow, List<FlowGridCell> carried)
    {
        carried.Sort(static (left, right) => left.Column.CompareTo(right.Column));
        var target = grid.Rows[targetRow];
        var inserted = 0;
        foreach (var cell in carried)
        {
            var index = inserted;
            for (var candidate = target.FirstCell; candidate < target.FirstCell + target.CellCount; candidate++)
            {
                index += grid.Cells[candidate].Column < cell.Column ? 1 : 0;
            }

            var copy = AddCellCopy(target.Element, cell.Element, index, false, true);
            SetRowSpan(copy, cell.Row + cell.RowSpan - targetRow);
            inserted++;
        }
    }

    /// <summary>Removes a table from the blocks that hold it, and leaves an empty paragraph where it was the only block.</summary>
    /// <param name="table">The table.</param>
    private static void RemoveTable(Table table)
    {
        if (table.SiblingBlocks is not { } siblings)
        {
            return;
        }

        _ = siblings.Remove(table);
        if (siblings.Count == 0)
        {
            siblings.Add(new Paragraph());
        }
    }
}
