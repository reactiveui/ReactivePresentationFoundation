// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <content>Finds the whole cells that a range of the text of a document selects.</content>
internal static partial class TextEditorTables
{
    /// <summary>Finds the cells that a range across table cells selects, as WPF does for a text range whose ends are in cells of one row group (TextRange.IsTableCellRange).</summary>
    /// <param name="document">The document.</param>
    /// <param name="start">The first UTF-16 offset of the range.</param>
    /// <param name="end">The UTF-16 offset after the range.</param>
    /// <param name="selection">Receives the rectangle of selected cells.</param>
    /// <returns>Whether the range is a table cell range.</returns>
    internal static bool TryGetCellRange(FlowDocument document, int start, int end, out TableCellSelection? selection)
    {
        selection = TryGetCellRange(GetSpans(document), start, end);
        return selection is not null;
    }

    /// <summary>Finds the cells that a range across table cells selects.</summary>
    /// <param name="spans">The paragraphs of the document with the offsets of their text.</param>
    /// <param name="start">The first UTF-16 offset of the range.</param>
    /// <param name="end">The UTF-16 offset after the range.</param>
    /// <returns>The selected cells, or null when the range is not a table cell range.</returns>
    internal static TableCellSelection? TryGetCellRange(List<ParagraphSpan> spans, int start, int end)
    {
        if (end <= start || spans.Count == 0)
        {
            return null;
        }

        var first = IndexOfSpan(spans, start);
        var last = IndexOfSpan(spans, end);
        if (last > first && spans[last].Start == end)
        {
            // The end of the range is where a paragraph starts, so the range does not include that paragraph.
            last--;
        }

        return FromChains(spans, GetCellChain(spans[first].Paragraph), GetCellChain(spans[last].Paragraph), start, end);
    }

    /// <summary>Finds the cells that a selection selects, or the cell that holds the caret or the selection.</summary>
    /// <param name="spans">The paragraphs of the document with the offsets of their text.</param>
    /// <param name="start">The first UTF-16 offset of the selection.</param>
    /// <param name="end">The UTF-16 offset after the selection.</param>
    /// <returns>The cells of a table cell range, the cell that holds both ends, or null when the selection is in no cell.</returns>
    internal static TableCellSelection? Resolve(List<ParagraphSpan> spans, int start, int end)
    {
        if (spans.Count == 0)
        {
            return null;
        }

        if (TryGetCellRange(spans, start, end) is { } range)
        {
            return range;
        }

        var anchorChain = GetCellChain(spans[IndexOfSpan(spans, start)].Paragraph);
        var movingChain = GetCellChain(spans[IndexOfSpan(spans, end)].Paragraph);
        if (anchorChain.Count == 0 || anchorChain.Count != movingChain.Count || !ReferenceEquals(anchorChain[^1], movingChain[^1]))
        {
            return null;
        }

        var cell = anchorChain[^1];
        var table = GetTable(cell);
        return table is null ? null : CreateSelection(table, cell, cell, false);
    }

    /// <summary>Gets the table cells that hold an element, from the outermost to the innermost.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cells, which are none when the element is not in a table cell.</returns>
    internal static List<TableCell> GetCellChain(TextElement element)
    {
        var chain = new List<TableCell>();
        for (TextElement? current = element; current is not null; current = current.Parent as TextElement)
        {
            if (current is TableCell cell)
            {
                chain.Add(cell);
            }
        }

        chain.Reverse();
        return chain;
    }

    /// <summary>Gets the table that holds a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The table, or null when the cell is not in a row of a row group of a table.</returns>
    internal static Table? GetTable(TableCell cell) => (cell.Parent as TableRow)?.Parent is TableRowGroup { Parent: Table table } ? table : null;

    /// <summary>Gets the row group that holds a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The row group, or null when the cell is not in a row of a row group.</returns>
    internal static TableRowGroup? GetRowGroup(TableCell cell) => (cell.Parent as TableRow)?.Parent as TableRowGroup;

    /// <summary>Finds the index of the paragraph that holds an offset.</summary>
    /// <param name="spans">The paragraphs with the offsets of their text.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The index of the first paragraph whose text ends at or after the offset, or of the last paragraph.</returns>
    internal static int IndexOfSpan(List<ParagraphSpan> spans, int offset)
    {
        for (var index = 0; index < spans.Count; index++)
        {
            if (spans[index].End >= offset)
            {
                return index;
            }
        }

        return spans.Count - 1;
    }

    /// <summary>Notes where an offset is, as a paragraph and the distance from the start of its text, so that the place can be found again after the structure of the document changed.</summary>
    /// <param name="spans">The paragraphs of the document with the offsets of their text.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The place, or null when the document has no paragraph.</returns>
    internal static TextPlace? Locate(List<ParagraphSpan> spans, int offset)
    {
        if (spans.Count == 0)
        {
            return null;
        }

        var index = IndexOfSpan(spans, offset);
        return new(spans[index].Paragraph, Math.Max(0, offset - spans[index].Start));
    }

    /// <summary>Finds a place again in a document whose structure changed.</summary>
    /// <param name="spans">The paragraphs of the document with the offsets of their text.</param>
    /// <param name="place">The place, or null.</param>
    /// <param name="fallback">The offset that is returned when the paragraph of the place is no longer in the document.</param>
    /// <returns>The offset.</returns>
    internal static int FindOffset(List<ParagraphSpan> spans, TextPlace? place, int fallback)
    {
        if (place is not { } found)
        {
            return fallback;
        }

        foreach (var span in spans)
        {
            if (ReferenceEquals(span.Paragraph, found.Paragraph))
            {
                return Math.Min(span.Start + found.Distance, span.End);
            }
        }

        return fallback;
    }

    /// <summary>Finds the place where the caret goes after rows were deleted: the start of the paragraph after the rows, or the end of the paragraph before them when nothing follows.</summary>
    /// <param name="spans">The paragraphs of the document with the offsets of their text.</param>
    /// <param name="selection">The cells whose rows are deleted.</param>
    /// <returns>The place, or null when the document has no other paragraph.</returns>
    internal static TextPlace? FindPlaceAfterRows(List<ParagraphSpan> spans, TableCellSelection selection)
    {
        var rows = new HashSet<TableRow>();
        var last = selection.IsRange ? selection.Bounds.LastRow : selection.Bounds.FirstRow;
        for (var index = selection.Bounds.FirstRow; index <= last; index++)
        {
            _ = rows.Add(selection.Grid.Rows[index].Element);
        }

        var first = -1;
        var end = -1;
        for (var index = 0; index < spans.Count; index++)
        {
            if (!IsInRows(spans[index].Paragraph, rows))
            {
                continue;
            }

            first = first < 0 ? index : first;
            end = index;
        }

        if (end >= 0 && end + 1 < spans.Count)
        {
            return new(spans[end + 1].Paragraph, 0);
        }

        return first > 0 ? new(spans[first - 1].Paragraph, int.MaxValue) : null;
    }

    /// <summary>Finds the cell that covers a position of the grid of a table, or the nearest one when the column is beyond the last.</summary>
    /// <param name="table">The table.</param>
    /// <param name="row">The index of the row on the grid.</param>
    /// <param name="column">The index of the column.</param>
    /// <returns>The cell, or null when the table has none.</returns>
    internal static TableCell? FindCellCovering(Table table, int row, int column)
    {
        var grid = FlowTableGrid.Build(table);
        TableCell? nearest = null;
        foreach (var cell in grid.Cells)
        {
            if (cell.Row > row || cell.Row + cell.RowSpan <= row)
            {
                continue;
            }

            nearest = cell.Column <= column ? cell.Element : nearest ?? cell.Element;
            if (cell.Column <= column && column < cell.Column + cell.ColumnSpan)
            {
                return cell.Element;
            }
        }

        return nearest ?? (grid.Cells.Count == 0 ? null : grid.Cells[0].Element);
    }

    /// <summary>Finds the cells that a range selects from the cells around the paragraphs at its two ends.</summary>
    /// <param name="spans">The paragraphs with the offsets of their text.</param>
    /// <param name="anchorChain">The cells around the paragraph at the start, from the outermost.</param>
    /// <param name="movingChain">The cells around the paragraph at the end, from the outermost.</param>
    /// <param name="start">The first UTF-16 offset of the range.</param>
    /// <param name="end">The UTF-16 offset after the range.</param>
    /// <returns>The selected cells, or null when the range is not a table cell range.</returns>
    private static TableCellSelection? FromChains(List<ParagraphSpan> spans, List<TableCell> anchorChain, List<TableCell> movingChain, int start, int end)
    {
        var common = CountCommon(anchorChain, movingChain);
        if (common < anchorChain.Count && common < movingChain.Count)
        {
            return CreateRange(anchorChain[common], movingChain[common]);
        }

        return common == anchorChain.Count && common == movingChain.Count && common > 0 && CoversCell(spans, anchorChain[common - 1], start, end)
            ? CreateRange(anchorChain[common - 1], anchorChain[common - 1])
            : null;
    }

    /// <summary>Builds the rectangle of cells between two cells.</summary>
    /// <param name="anchor">The cell at the start of the range.</param>
    /// <param name="moving">The cell at the end of the range.</param>
    /// <returns>The cells, or null when the two cells are not in the same row group.</returns>
    private static TableCellSelection? CreateRange(TableCell anchor, TableCell moving)
    {
        var group = GetRowGroup(anchor);
        return group is not null && ReferenceEquals(group, GetRowGroup(moving)) && GetTable(anchor) is { } table
            ? CreateSelection(table, anchor, moving, true)
            : null;
    }

    /// <summary>Builds the rectangle of cells that two cells of a table span.</summary>
    /// <param name="table">The table.</param>
    /// <param name="anchor">The first cell.</param>
    /// <param name="moving">The second cell.</param>
    /// <param name="isRange">Whether the cells are a selection across cell boundaries.</param>
    /// <returns>The cells, or null when the table does not hold both cells.</returns>
    private static TableCellSelection? CreateSelection(Table table, TableCell anchor, TableCell moving, bool isRange)
    {
        var grid = FlowTableGrid.Build(table);
        if (!grid.TryFindCell(anchor, out var first) || !grid.TryFindCell(moving, out var second))
        {
            return null;
        }

        var bounds = new TableCellSelection.CellBounds(
            Math.Min(first.Row, second.Row),
            Math.Max(first.Row + first.RowSpan - 1, second.Row + second.RowSpan - 1),
            Math.Min(first.Column, second.Column),
            Math.Max(first.Column + first.ColumnSpan - 1, second.Column + second.ColumnSpan - 1));
        return new(table, grid, bounds, isRange);
    }

    /// <summary>Counts the cells that two chains of cells have in common from the outside.</summary>
    /// <param name="first">The first chain.</param>
    /// <param name="second">The second chain.</param>
    /// <returns>The number of leading cells that are the same.</returns>
    private static int CountCommon(List<TableCell> first, List<TableCell> second)
    {
        var count = 0;
        while (count < first.Count && count < second.Count && ReferenceEquals(first[count], second[count]))
        {
            count++;
        }

        return count;
    }

    /// <summary>Checks whether a range holds the whole content of a cell with its closing paragraph break.</summary>
    /// <param name="spans">The paragraphs with the offsets of their text.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="start">The first UTF-16 offset of the range.</param>
    /// <param name="end">The UTF-16 offset after the range.</param>
    /// <returns>Whether the range covers the cell.</returns>
    private static bool CoversCell(List<ParagraphSpan> spans, TableCell cell, int start, int end)
    {
        if (!TryGetContentRange(spans, cell, out var cellStart, out var length))
        {
            return false;
        }

        return start <= cellStart && end >= Math.Min(cellStart + length, spans[^1].End);
    }

    /// <summary>Checks whether a paragraph is in a cell of one of the rows.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>Whether a cell around the paragraph is in one of the rows.</returns>
    private static bool IsInRows(Paragraph paragraph, HashSet<TableRow> rows)
    {
        foreach (var cell in GetCellChain(paragraph))
        {
            if (cell.Parent is TableRow row && rows.Contains(row))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A place in the text of a paragraph.</summary>
    /// <param name="Paragraph">The paragraph.</param>
    /// <param name="Distance">The number of UTF-16 units from the start of the text of the paragraph.</param>
    internal readonly record struct TextPlace(Paragraph Paragraph, int Distance);
}
