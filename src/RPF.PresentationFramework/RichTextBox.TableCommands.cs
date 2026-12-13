// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorTables.cs.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Registers and runs the table commands, which insert tables, rows and columns, delete rows and columns, and merge and split cells.</summary>
public partial class RichTextBox
{
    /// <summary>The number of rows and of columns of the table that the InsertTable command inserts.</summary>
    private const int InsertedTableSize = 4;

    /// <summary>The number of cells that the SplitCell command splits a cell into at most, which is as many as the cell spans.</summary>
    private const int SplitAll = 1000;

    /// <summary>The modifier keys of the gestures of the table commands.</summary>
    private const ModifierKeys TableGestureModifiers = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;

    /// <summary>Stores the cells that the selection selects, as they were found for the document and the selection of the next field.</summary>
    private TableCellSelection? _cellSelection;

    /// <summary>Stores the document, its layout generation and the anchor and caret offsets for which the cells of the selection were found.</summary>
    private (FlowDocument? Document, long Generation, int Anchor, int Moving) _cellSelectionKey;

    /// <summary>Names a table command.</summary>
    private enum TableCommand
    {
        /// <summary>Inserts a table.</summary>
        InsertTable,

        /// <summary>Inserts a row after the selection.</summary>
        InsertRows,

        /// <summary>Inserts a column after the selection.</summary>
        InsertColumns,

        /// <summary>Deletes the rows of the selection.</summary>
        DeleteRows,

        /// <summary>Deletes the columns of the selection.</summary>
        DeleteColumns,

        /// <summary>Merges the selected cells.</summary>
        MergeCells,

        /// <summary>Splits the selected cell.</summary>
        SplitCell,
    }

    /// <summary>Gets whether the selection holds whole cells of a table.</summary>
    private bool IsTableCellRangeSelected => GetCellSelection() is not null;

    /// <summary>Registers the table commands with the gestures that WPF gives them, and the commands CopyFormat and PasteFormat, which are registered and disabled as in WPF.</summary>
    /// <param name="type">The control class.</param>
    private static void RegisterTableCommands(Type type)
    {
        RegisterTable(type, EditingCommands.InsertTable, Key.T, TableCommand.InsertTable);
        RegisterTable(type, EditingCommands.InsertRows, Key.R, TableCommand.InsertRows);
        RegisterTable(type, EditingCommands.InsertColumns, Key.C, TableCommand.InsertColumns);
        RegisterTable(type, EditingCommands.DeleteRows, Key.None, TableCommand.DeleteRows);
        RegisterTable(type, EditingCommands.DeleteColumns, Key.D, TableCommand.DeleteColumns);
        RegisterTable(type, EditingCommands.MergeCells, Key.M, TableCommand.MergeCells);
        RegisterTable(type, EditingCommands.SplitCell, Key.S, TableCommand.SplitCell);
        RegisterDisabled(type, EditingCommands.CopyFormat, Key.C);
        RegisterDisabled(type, EditingCommands.PasteFormat, Key.V);
    }

    /// <summary>Registers a table command, which is always available and runs when the control can be edited.</summary>
    /// <param name="type">The control class.</param>
    /// <param name="command">The command.</param>
    /// <param name="key">The key of the gesture, or none when the command has no gesture.</param>
    /// <param name="table">The operation of the command.</param>
    private static void RegisterTable(Type type, RoutedCommand command, Key key, TableCommand table)
    {
        CommandManager.RegisterClassCommandBinding(
            type,
            new(command, (sender, _) => ((RichTextBox)sender).RunTableCommand(table), static (_, e) => e.CanExecute = true));
        if (key != Key.None)
        {
            CommandManager.RegisterClassInputBinding(type, new KeyBinding(command, key, TableGestureModifiers));
        }
    }

    /// <summary>Registers a command that WPF registers and leaves unavailable and without effect.</summary>
    /// <param name="type">The control class.</param>
    /// <param name="command">The command.</param>
    /// <param name="key">The key of the gesture, which is used with Control and Shift.</param>
    private static void RegisterDisabled(Type type, RoutedCommand command, Key key)
    {
        CommandManager.RegisterClassCommandBinding(type, new(command, static (_, _) => { }, static (_, e) => e.CanExecute = false));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(command, key, ModifierKeys.Control | ModifierKeys.Shift));
    }

    /// <summary>Changes the table for a command.</summary>
    /// <param name="command">The command.</param>
    /// <param name="document">The document.</param>
    /// <param name="start">The first offset of the selection.</param>
    /// <param name="target">The cells of the selection, which is null for InsertTable when the selection is in no cell.</param>
    /// <param name="cell">Receives the cell that the caret goes to, or null to keep the selection.</param>
    /// <returns>Whether the command changed the document.</returns>
    private static bool ApplyTableCommand(TableCommand command, FlowDocument document, int start, TableCellSelection? target, out TableCell? cell)
    {
        cell = null;
        if (command == TableCommand.InsertTable)
        {
            var table = TextRangeEditTables.InsertTable(document, start, InsertedTableSize, InsertedTableSize);
            cell = table?.RowGroups[0].Rows[0].Cells[0];
            return table is not null;
        }

        if (target is null)
        {
            return false;
        }

        return command switch
        {
            TableCommand.InsertRows => TextRangeEditTables.InsertRows(target, 1),
            TableCommand.InsertColumns => TextRangeEditTables.InsertColumns(target, 1),
            TableCommand.DeleteRows => TextRangeEditTables.DeleteRows(target),
            TableCommand.DeleteColumns => DeleteColumns(target, out cell),
            TableCommand.MergeCells => (cell = TextRangeEditTables.MergeCells(target)) is not null,
            _ => (cell = TextRangeEditTables.SplitCell(target, SplitAll)) is not null,
        };
    }

    /// <summary>Deletes the columns of a table cell range and finds the cell that takes the place of the first deleted one.</summary>
    /// <param name="target">The selected cells.</param>
    /// <param name="cell">Receives the cell that the caret goes to.</param>
    /// <returns>Whether columns were deleted.</returns>
    private static bool DeleteColumns(TableCellSelection target, out TableCell? cell)
    {
        cell = null;
        if (!TextRangeEditTables.DeleteColumns(target))
        {
            return false;
        }

        cell = TextEditorTables.FindCellCovering(target.Table, target.Bounds.FirstRow, target.Bounds.FirstColumn);
        return true;
    }

    /// <summary>Checks whether an element is one of the cells that the selection selects.</summary>
    /// <param name="source">The element of a box.</param>
    /// <returns>Whether the element is a selected cell.</returns>
    private bool IsCellSelected(DependencyObject? source) => source is TableCell cell && GetCellSelection()?.Contains(cell) == true;

    /// <summary>Gets the cells that the selection selects as a table cell range, as they were found for the current document and selection.</summary>
    /// <returns>The cells, or null when the selection is not a table cell range.</returns>
    private TableCellSelection? GetCellSelection()
    {
        var length = SelectedLength;
        if (length <= 0)
        {
            return null;
        }

        var document = Document;
        GetSelectionEnds(out var anchor, out var moving);
        var key = (document, document.LayoutGeneration, anchor, moving);
        if (_cellSelectionKey != key)
        {
            _cellSelectionKey = key;
            _ = TextEditorTables.TryGetCellRange(document, anchor, moving, out _cellSelection);
        }

        return _cellSelection;
    }

    /// <summary>Gets the offsets of the two ends of the selection, the end that the selection grew from first.</summary>
    /// <param name="anchor">Receives the anchor offset.</param>
    /// <param name="moving">Receives the offset of the end that moves.</param>
    private void GetSelectionEnds(out int anchor, out int moving)
    {
        var start = SelectedStart;
        var end = start + SelectedLength;
        var backwards = _anchor == end && _anchor != start;
        anchor = backwards ? end : start;
        moving = backwards ? start : end;
    }

    /// <summary>Runs a table command as one edit that can be undone.</summary>
    /// <param name="command">The command.</param>
    private void RunTableCommand(TableCommand command)
    {
        VerifyAccess();
        if (!IsEnabled || IsReadOnly || !SelectionEnabled)
        {
            return;
        }

        var document = Document;
        var spans = TextEditorTables.GetSpans(document);
        GetSelectionEnds(out var anchorEnd, out var movingEnd);
        var start = SelectedStart;
        var target = TextEditorTables.Resolve(document, spans, anchorEnd, movingEnd);
        if (command != TableCommand.InsertTable && target is null)
        {
            return;
        }

        var anchor = TextEditorTables.Locate(spans, _anchor);
        var caret = TextEditorTables.Locate(spans, CaretOffset);
        var after = command == TableCommand.DeleteRows ? TextEditorTables.FindPlaceAfterRows(spans, target!) : null;
        _previous = Capture();
        TableCell? cell;
        var applied = false;
        document.BeginChange();
        try
        {
            applied = ApplyTableCommand(command, document, start, target, out cell);
            if (applied)
            {
                document.NotifyDocumentChanged();
            }
        }
        finally
        {
            document.EndChange();
        }

        if (applied)
        {
            PlaceSelectionAfterTableEdit(cell, after, (anchor, caret));
        }
    }

    /// <summary>Puts the selection where it belongs after a table command: in a cell, after deleted rows, or on the text it was on.</summary>
    /// <param name="cell">The cell that the caret goes to, or null.</param>
    /// <param name="after">The place that the caret goes to after deleted rows, or null.</param>
    /// <param name="ends">The places of the two ends of the selection before the change.</param>
    private void PlaceSelectionAfterTableEdit(TableCell? cell, TextEditorTables.TextPlace? after, (TextEditorTables.TextPlace? Anchor, TextEditorTables.TextPlace? Caret) ends)
    {
        var spans = TextEditorTables.GetSpans(Document);
        if (cell is not null && TextEditorTables.TryGetContentRange(spans, cell, out var start, out _))
        {
            SelectOffsets(start, 0);
        }
        else if (after is not null)
        {
            SelectOffsets(TextEditorTables.FindOffset(spans, after, 0), 0);
        }
        else
        {
            _anchor = TextEditorTables.FindOffset(spans, ends.Anchor, _anchor);
            _caret = TextEditorTables.FindOffset(spans, ends.Caret, _caret);
            UpdateSelection();
            InvalidateContent();
        }

        _previous = Capture();
    }

    /// <summary>Handles a replacement of a selection of whole cells: it clears the cells, and typed text clears the first cell and is inserted there, as one change.</summary>
    /// <param name="text">The replacement text.</param>
    /// <returns>Whether the replacement was done.</returns>
    private bool TryReplaceCellRange(string text)
    {
        if (GetCellSelection() is not { Cells.Count: > 0 } cells)
        {
            return false;
        }

        if (text.Length == 0)
        {
            ClearSelectedCells(cells, false);
            return true;
        }

        using var changeBlock = DeclareChangeBlock();
        ClearSelectedCells(cells, true);
        ReplaceSelection(text);
        return true;
    }

    /// <summary>Removes the content of the selected cells as one edit, and puts the caret in the first of them.</summary>
    /// <param name="cells">The selected cells.</param>
    /// <param name="firstOnly">Whether only the first cell is cleared.</param>
    private void ClearSelectedCells(TableCellSelection cells, bool firstOnly)
    {
        _previous = Capture();
        var document = Document;
        TableCell? first;
        document.BeginChange();
        try
        {
            first = TextRangeEditTables.ClearCells(cells, firstOnly);
            document.NotifyDocumentChanged();
        }
        finally
        {
            document.EndChange();
        }

        if (first is not null && TextEditorTables.TryGetContentRange(TextEditorTables.GetSpans(document), first, out var start, out _))
        {
            SelectOffsets(start, 0);
        }
        else
        {
            SelectOffsets(SelectedStart, 0);
        }

        _previous = Capture();
    }

    /// <summary>Collapses a selection of whole cells to the start of the content of its first cell, which is what Tab does there.</summary>
    /// <returns>Whether the selection held whole cells.</returns>
    private bool CollapseCellRange()
    {
        if (GetCellSelection() is not { Cells.Count: > 0 } cells || !TextEditorTables.TryGetContentRange(TextEditorTables.GetSpans(Document), cells.Cells[0], out var start, out _))
        {
            return false;
        }

        SelectOffsets(start, 0);
        return true;
    }
}
