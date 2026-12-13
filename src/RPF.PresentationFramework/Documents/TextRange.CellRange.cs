// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs.
namespace System.Windows.Documents;

/// <content>Holds the table cell range of a text range: a range whose ends cross cell boundaries of one table selects the rectangle of cells between them.</content>
public partial class TextRange
{
    /// <summary>The cell at the anchor end of a table cell range of a range that is not an editor selection, which the range keeps when the document changes.</summary>
    private TableCell? _cellAnchor;

    /// <summary>The cell at the moving end of a table cell range of a range that is not an editor selection.</summary>
    private TableCell? _cellMoving;

    /// <summary>The cells of the table cell range, which are found again when the document changes.</summary>
    private TableCellSelection? _cellRange;

    /// <summary>The document generation, and for an editor selection the symbol offsets of its ends, for which <see cref="_cellRange"/> was found.</summary>
    private (long Generation, int Start, int End) _cellRangeKey = (-1, -1, -1);

    /// <summary>Gets whether the range selects whole cells of a table: its ends cross cell boundaries of one table.</summary>
    internal bool IsTableCellRange => GetCellRange() is not null;

    /// <summary>Gets the cells of the table cell range.</summary>
    /// <returns>The cells, or null when the range is not a table cell range.</returns>
    internal TableCellSelection? GetCellRange()
    {
        if (!_isEditorSelection)
        {
            // The cells are kept up to date when the endpoints are normalized.
            NormalizeLiveEndpoints();
            return _cellRange;
        }

        var container = _start.Container;
        if (container.Document is not { } document)
        {
            return null;
        }

        var start = Start;
        var end = End;
        var key = (container.Generation, start.SymbolOffset, end.SymbolOffset);
        if (_cellRangeKey != key)
        {
            _cellRangeKey = key;
            _ = TextEditorTables.TryGetCellRange(document, start.Utf16Offset, end.Utf16Offset, out _cellRange);
        }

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

    /// <summary>Selects the cells between two positions when their ends cross cell boundaries of one table, as WPF does when a range is built or moved.</summary>
    /// <param name="position1">The first position, the anchor of the range.</param>
    /// <param name="position2">The second position, the moving end of the range.</param>
    private void EnterCellRange(TextPointer position1, TextPointer position2)
    {
        _cellAnchor = null;
        _cellMoving = null;
        _cellRange = null;
        if (_isEditorSelection || position1.Container.Document is null)
        {
            return;
        }

        if (TextRangeEditTables.BuildCellRange(position1, position2, false) is { } cells && AdoptCellRange(cells))
        {
            _cellAnchor = cells.AnchorCell;
            _cellMoving = cells.MovingCell;
        }
    }

    /// <summary>Takes the cells of a table cell range and moves the ends of the range to the first and last of their segments.</summary>
    /// <param name="cells">The cells.</param>
    /// <returns>Whether the cells have text segments.</returns>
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

        if (TextRangeEditTables.CreateCellRange(_cellAnchor, _cellMoving) is { } cells && AdoptCellRange(cells))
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
    /// <returns>Whether the replacement is complete because the text is empty; false when the range is no cell range or the text still has to be inserted at the caret in the first cell.</returns>
    private bool TryClearCellRange(string value)
    {
        if (GetCellRange() is not { } cells)
        {
            return false;
        }

        ClearCellRange(cells);
        if (value.Length != 0)
        {
            return false;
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
        _cellRangeKey = (-1, -1, -1);
        _start = (first?.ContentStart ?? Start).GetInsertionPosition(LogicalDirection.Forward);
        _end = _start;
        _normalizedGeneration = _start.Container.Generation;
    }
}
