// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorTyping.cs.
namespace System.Windows.Documents;

/// <summary>Moves the selection between the cells of a table with the Tab and Shift+Tab keys.</summary>
internal static partial class TextEditorTables
{
    /// <summary>The length of the break that ends a paragraph in the text of the document.</summary>
    private const int ParagraphSeparatorLength = 2;

    /// <summary>Finds the cell that the Tab or Shift+Tab key moves the selection to.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The UTF-16 offset of the start of the selection.</param>
    /// <param name="forward">Whether the key is Tab, otherwise Shift+Tab.</param>
    /// <param name="start">Receives the first UTF-16 offset of the content of the target cell.</param>
    /// <param name="length">Receives the length of the content of the target cell.</param>
    /// <returns>Whether the selection start is inside a table cell whose target cell has content; the target is that cell when it is the first or last of its row group.</returns>
    internal static bool TryGetTabTarget(FlowDocument document, int offset, bool forward, out int start, out int length)
    {
        start = 0;
        length = 0;
        var spans = GetSpans(document);
        if (FindParagraph(spans, offset) is not { } paragraph || FindCell(paragraph) is not { } cell)
        {
            return false;
        }

        return TryGetContentRange(spans, GetNeighbour(cell, forward), out start, out length);
    }

    /// <summary>Checks whether an offset is inside a table cell.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>Whether the paragraph that holds the offset is in a cell.</returns>
    internal static bool IsInCell(FlowDocument document, int offset) =>
        FindParagraph(GetSpans(document), offset) is { } paragraph && FindCell(paragraph) is not null;

    /// <summary>Lists the paragraphs of a document with the offsets of their text.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The spans in reading order.</returns>
    internal static List<ParagraphSpan> GetSpans(FlowDocument document)
    {
        var spans = new List<ParagraphSpan>();
        var start = 0;
        foreach (var segment in document.GetSegments())
        {
            if (segment.Element is BlockUIContainer)
            {
                start = segment.Start + segment.Text.Length;
                continue;
            }

            if (!segment.IsParagraphBreak)
            {
                continue;
            }

            spans.Add(new(segment.Paragraph, start, segment.Start));
            start = segment.Start + ParagraphSeparatorLength;
        }

        return spans;
    }

    /// <summary>Finds the paragraph that holds an offset.</summary>
    /// <param name="spans">The spans.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The paragraph, or null when the document has none.</returns>
    internal static Paragraph? FindParagraph(List<ParagraphSpan> spans, int offset)
    {
        foreach (var span in spans)
        {
            if (span.End >= offset)
            {
                return span.Paragraph;
            }
        }

        return spans.Count == 0 ? null : spans[^1].Paragraph;
    }

    /// <summary>Finds the table cell that holds an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cell, or null when the element is not inside a table cell.</returns>
    internal static TableCell? FindCell(TextElement element)
    {
        TextElement? current = element;
        while (current is not null)
        {
            if (current is TableCell cell)
            {
                return cell;
            }

            current = current.Parent as TextElement;
        }

        return null;
    }

    /// <summary>Gets the range of the text of a cell, from the start of its first paragraph to the break after its last one.</summary>
    /// <param name="spans">The spans.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="start">Receives the first UTF-16 offset.</param>
    /// <param name="length">Receives the length.</param>
    /// <returns>Whether the cell holds a paragraph.</returns>
    internal static bool TryGetContentRange(List<ParagraphSpan> spans, TableCell cell, out int start, out int length)
    {
        start = 0;
        length = 0;
        var first = -1;
        var end = 0;
        foreach (var span in spans)
        {
            if (!ReferenceEquals(FindCell(span.Paragraph), cell))
            {
                continue;
            }

            first = first < 0 ? span.Start : first;
            end = span.End + ParagraphSeparatorLength;
        }

        if (first < 0)
        {
            return false;
        }

        start = first;
        length = end - first;
        return true;
    }

    /// <summary>Gets the cell that follows or precedes a cell in reading order inside its row group.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="forward">Whether to move forward.</param>
    /// <returns>The neighbour, or the cell itself when it is the first or last of its row group.</returns>
    private static TableCell GetNeighbour(TableCell cell, bool forward)
    {
        if (cell.Parent is not TableRow row || row.Parent is not TableRowGroup group)
        {
            return cell;
        }

        var cellIndex = row.Cells.IndexOf(cell);
        var rowIndex = group.Rows.IndexOf(row);
        return forward ? GetNext(cell, row, group, cellIndex, rowIndex) : GetPrevious(cell, row, group, cellIndex, rowIndex);
    }

    /// <summary>Gets the cell after a cell: the next cell of the row, or the first cell of the next row.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="row">The row of the cell.</param>
    /// <param name="group">The row group of the row.</param>
    /// <param name="cellIndex">The index of the cell in the row.</param>
    /// <param name="rowIndex">The index of the row in the row group.</param>
    /// <returns>The next cell, or the cell itself when it is the last one.</returns>
    private static TableCell GetNext(TableCell cell, TableRow row, TableRowGroup group, int cellIndex, int rowIndex)
    {
        if (cellIndex + 1 < row.Cells.Count)
        {
            return row.Cells[cellIndex + 1];
        }

        return rowIndex + 1 < group.Rows.Count && group.Rows[rowIndex + 1].Cells.Count > 0 ? group.Rows[rowIndex + 1].Cells[0] : cell;
    }

    /// <summary>Gets the cell before a cell: the previous cell of the row, or the last cell of the previous row.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="row">The row of the cell.</param>
    /// <param name="group">The row group of the row.</param>
    /// <param name="cellIndex">The index of the cell in the row.</param>
    /// <param name="rowIndex">The index of the row in the row group.</param>
    /// <returns>The previous cell, or the cell itself when it is the first one.</returns>
    private static TableCell GetPrevious(TableCell cell, TableRow row, TableRowGroup group, int cellIndex, int rowIndex)
    {
        if (cellIndex > 0)
        {
            return row.Cells[cellIndex - 1];
        }

        return rowIndex > 0 && group.Rows[rowIndex - 1].Cells.Count > 0 ? group.Rows[rowIndex - 1].Cells[^1] : cell;
    }

    /// <summary>A paragraph with the offsets of its text.</summary>
    /// <param name="Paragraph">The paragraph.</param>
    /// <param name="Start">The first UTF-16 offset of its text.</param>
    /// <param name="End">The UTF-16 offset after its text, where its break starts.</param>
    internal readonly record struct ParagraphSpan(Paragraph Paragraph, int Start, int End);
}
