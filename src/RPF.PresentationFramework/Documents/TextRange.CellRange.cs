// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs.
namespace System.Windows.Documents;

/// <content>Holds the table cell range of a text range: a range whose ends cross cell boundaries of one table selects the rectangle of cells between them.</content>
public partial class TextRange
{
    /// <summary>The cell at the anchor end, retained across document changes.</summary>
    private TableCell? _cellAnchor;

    /// <summary>The cell at the moving end, retained across document changes.</summary>
    private TableCell? _cellMoving;

    /// <summary>The cells of the table cell range, which are found again when the document changes.</summary>
    private TableCellSelection? _cellRange;

    /// <summary>Gets the original table corners before expansion to complete cells or rows.</summary>
    internal (int Anchor, int Moving)? TableCorners { get; private set; }

    /// <summary>Gets whether a table selection extends back toward the start of the document.</summary>
    internal bool IsBackwardTableSelection => TableCorners is { } corners && corners.Moving < corners.Anchor;

    /// <summary>Gets whether the range selects whole cells of a table: its ends cross cell boundaries of one table.</summary>
    internal bool IsTableCellRange => GetCellRange() is not null;

    /// <summary>Gets the cells of the table cell range.</summary>
    /// <returns>The cells, or null when the range is not a table cell range.</returns>
    internal TableCellSelection? GetCellRange()
    {
        NormalizeLiveEndpoints();
        return _cellRange;
    }

    /// <summary>Checks whether a position is in a segment of a table cell range, at the edges of a segment included.</summary>
    /// <param name="cells">The cells.</param>
    /// <param name="offset">The symbol offset of the position.</param>
    /// <returns>Whether a segment contains the position.</returns>
    private static bool ContainsInCellRange(TableCellSelection cells, int offset)
    {
        var segments = cells.Segments;
        for (var index = 0; index < segments.Count; index++)
        {
            if (offset >= segments[index].Start.SymbolOffset && offset <= segments[index].End.SymbolOffset)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Skips table discovery for carets, plain text and ranges outside tables.</summary>
    /// <param name="first">The anchor position.</param>
    /// <param name="second">The moving position.</param>
    /// <returns>Whether the range can cross a table boundary.</returns>
    private static bool MayCrossTable(TextPointer first, TextPointer second) =>
        first.Container.Document is not null && !ReferenceEquals(first, second) &&
        (TextRangeEditTables.IsInTable(first) || TextRangeEditTables.IsInTable(second)) &&
        first.SymbolOffset != second.SymbolOffset;

    /// <summary>Resolves the selected rows or cells before creating any ordinary live range pointers.</summary>
    /// <param name="position1">The first position, the anchor of the range.</param>
    /// <param name="position2">The second position, the moving end of the range.</param>
    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_start), nameof(_end))]
    private void SetRangeEndpoints(TextPointer position1, TextPointer position2)
    {
        _cellAnchor = null;
        _cellMoving = null;
        _cellRange = null;
        TableCorners = null;
        if (!MayCrossTable(position1, position2) ||
            !TextRangeEditTables.IdentifyTableElements(position1, position2, false, out var anchor, out var moving))
        {
            (_start, _end) = NormalizeEndpoints(position1, position2);
            return;
        }

        TableCorners = (position1.SymbolOffset, position2.SymbolOffset);
        if (TrySelectCells(anchor.Cell, moving.Cell))
        {
            return;
        }

        (_start, _end) = NormalizeEndpoints(position1, position2);
        ExpandToRows(IsBackwardTableSelection ? position2 : position1, anchor.Row, moving.Row);
    }

    /// <summary>Remembers the original cells of a rectangular selection for subsequent edits.</summary>
    /// <param name="anchor">The cell at the anchor, if present.</param>
    /// <param name="moving">The cell at the moving end, if present.</param>
    /// <returns>Whether both cells belong to a valid rectangle.</returns>
    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(true, nameof(_start), nameof(_end))]
    private bool TrySelectCells(TableCell? anchor, TableCell? moving)
    {
        if (anchor is null || moving is null ||
            TextRangeEditTables.CreateCellRange(anchor, moving) is not { } cells || !AdoptCellRange(cells))
        {
            return false;
        }

        _cellAnchor = anchor;
        _cellMoving = moving;
        return true;
    }

    /// <summary>Includes each touched row in a continuous selection crossing a table boundary.</summary>
    /// <param name="start">The original ordered start.</param>
    /// <param name="anchor">The row containing the anchor, if present.</param>
    /// <param name="moving">The row containing the moving end, if present.</param>
    private void ExpandToRows(TextPointer start, TableRow? anchor, TableRow? moving)
    {
        if ((IsBackwardTableSelection ? moving : anchor) is { } startRow)
        {
            _start = startRow.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        }
        else if (start.GetAdjacentElement(LogicalDirection.Forward) is Table)
        {
            _start = start.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        }

        if ((IsBackwardTableSelection ? anchor : moving) is { } endRow)
        {
            _end = endRow.ContentEnd;
        }
    }

    /// <summary>Takes the cells of a table cell range and moves the ends of the range to the first and last of their segments.</summary>
    /// <param name="cells">The cells.</param>
    /// <returns>Whether the cells have text segments.</returns>
    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(true, nameof(_start), nameof(_end))]
    private bool AdoptCellRange(TableCellSelection cells)
    {
        if (cells.FirstSegment is not { } first || cells.LastSegment is not { } last)
        {
            return false;
        }

        _cellRange = cells;
        _start = first.Start;
        _end = last.End;
        return true;
    }

    /// <summary>Finds the cells of the range again after the document changed.</summary>
    /// <returns>Whether the range is still a table cell range, so that its ends are those of its segments.</returns>
    private bool RefreshCellRange()
    {
        if (_cellAnchor is null || _cellMoving is null)
        {
            return false;
        }

        if (ReferenceEquals(_cellAnchor.RootDocument, _start.Container.Document) &&
            TextRangeEditTables.CreateCellRange(_cellAnchor, _cellMoving) is { } cells && AdoptCellRange(cells))
        {
            return true;
        }

        _cellAnchor = null;
        _cellMoving = null;
        _cellRange = null;
        return false;
    }

    /// <summary>Reads the text of the cells of a table cell range: the text of each row segment.</summary>
    /// <param name="cells">The cells.</param>
    /// <returns>The text.</returns>
    private string ReadCellRangeText(TableCellSelection cells)
    {
        var container = Start.Container;
        var snapshot = container.GetSnapshot();
        var plainText = container.Document?.PlainText ?? snapshot.GetPlainText();
        var segments = cells.Segments;
        if (segments.Count == 1)
        {
            return ProjectRangeText(snapshot, plainText, segments[0].Start.SymbolOffset, segments[0].End.SymbolOffset);
        }

        System.Text.StringBuilder text = new();
        for (var index = 0; index < segments.Count; index++)
        {
            _ = text.Append(ProjectRangeText(snapshot, plainText, segments[index].Start.SymbolOffset, segments[index].End.SymbolOffset));
        }

        return text.ToString();
    }

    /// <summary>Applies a property to the text of each cell segment of a table cell range.</summary>
    /// <param name="cells">The cells.</param>
    /// <param name="property">The formatting property.</param>
    /// <param name="value">The value.</param>
    private void ApplyToCellRange(TableCellSelection cells, DependencyProperty property, object? value)
    {
        var document = Start.Document;
        var segments = cells.Segments;
        var ranges = new List<(int Start, int End)>(segments.Count);
        for (var index = 0; index < segments.Count; index++)
        {
            var start = segments[index].Start.Utf16Offset;
            var end = segments[index].End.Utf16Offset;
            if (end > start)
            {
                ranges.Add((start, end));
            }
        }

        document.ApplyProperty(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ranges), property, value);
    }

    /// <summary>Removes the content of the cells when the range is a table cell range that a text replaces.</summary>
    /// <param name="value">The replacement text.</param>
    /// <returns>Whether the range was a table cell range.</returns>
    private bool TryReplaceCellRange(string value)
    {
        if (GetCellRange() is not { } cells)
        {
            return false;
        }

        // Clearing the rectangle and inserting into its first cell form one editor undo unit.
        var editor = value.Length == 0 ? null : Start.Document.EditorOwner;
        editor?.BeginChange();
        try
        {
            ClearCellRange(cells);
            if (value.Length != 0)
            {
                _ = ReplaceContent(value);
            }
        }
        finally
        {
            editor?.EndChange();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Removes the content of the cells of a table cell range, as WPF does when its text is replaced, and leaves the caret in the first cell.</summary>
    /// <param name="cells">The cells.</param>
    private void ClearCellRange(TableCellSelection cells)
    {
        var document = Start.Document;
        TableCell? first;
        document.BeginChange();
        try
        {
            first = TextRangeEditTables.ClearCells(cells);
            document.NotifyDocumentChanged();
        }
        finally
        {
            document.EndChange();
        }

        _cellAnchor = null;
        _cellMoving = null;
        _cellRange = null;
        TableCorners = null;
        _start = (first?.ContentStart ?? Start).GetInsertionPosition(LogicalDirection.Forward);
        _end = _start;
        _normalizedGeneration = _start.Container.Generation;
    }
}
