// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorLists.cs.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Runs the list and indentation commands on the paragraphs of the selection of a rich text box.</summary>
public partial class RichTextBox
{
    /// <summary>Defines the length of a paragraph break in the plain text of the document.</summary>
    private const int ParagraphBreakLength = 2;

    /// <summary>Names a list or indentation command.</summary>
    private enum ListCommand
    {
        /// <summary>Switches bullets.</summary>
        ToggleBullets,

        /// <summary>Switches numbering.</summary>
        ToggleNumbering,

        /// <summary>Indents by one step.</summary>
        IncreaseIndentation,

        /// <summary>Outdents by one step.</summary>
        DecreaseIndentation,

        /// <summary>Takes the selected list items out of their lists and leaves their paragraphs.</summary>
        RemoveListMarkers,
    }

    /// <summary>Registers the list and indentation commands.</summary>
    /// <param name="type">The control class.</param>
    private static void RegisterListCommands(Type type)
    {
        RegisterFormatting(type, EditingCommands.ToggleBullets, static box => box.RunListCommand(ListCommand.ToggleBullets));
        RegisterFormatting(type, EditingCommands.ToggleNumbering, static box => box.RunListCommand(ListCommand.ToggleNumbering));
        RegisterFormatting(type, EditingCommands.RemoveListMarkers, static box => box.RunListCommand(ListCommand.RemoveListMarkers));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.RemoveListMarkers, Key.R, ModifierKeys.Control | ModifierKeys.Shift));
        RegisterIndentation(type, EditingCommands.IncreaseIndentation, ListCommand.IncreaseIndentation);
        RegisterIndentation(type, EditingCommands.DecreaseIndentation, ListCommand.DecreaseIndentation);
    }

    /// <summary>Registers an indentation command, which is available while the control is enabled, editable and accepts tabs.</summary>
    /// <param name="type">The control class.</param>
    /// <param name="command">The command.</param>
    /// <param name="listCommand">The operation of the command.</param>
    private static void RegisterIndentation(Type type, RoutedCommand command, ListCommand listCommand) =>
        CommandManager.RegisterClassCommandBinding(
            type,
            new(command, (sender, _) => RunFormatting((RichTextBox)sender, box => box.RunListCommand(listCommand)), static (sender, e) => e.CanExecute = CanIndent((RichTextBox)sender)));

    /// <summary>Gets whether the indentation commands can run.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>Whether the control is enabled, editable and accepts tabs.</returns>
    private static bool CanIndent(RichTextBox box) => box.IsEnabled && !box.IsReadOnly && box.AcceptsTab;

    /// <summary>Applies a list command to the paragraphs of a range.</summary>
    /// <param name="document">The document.</param>
    /// <param name="paragraphs">The paragraphs.</param>
    /// <param name="isEmpty">Whether the selection is empty.</param>
    /// <param name="command">The command.</param>
    private static void ApplyListCommand(FlowDocument document, TextEditorLists.ParagraphRange paragraphs, bool isEmpty, ListCommand command)
    {
        if (command == ListCommand.ToggleBullets)
        {
            TextEditorLists.ToggleMarker(paragraphs, TextMarkerStyle.Disc);
        }
        else if (command == ListCommand.ToggleNumbering)
        {
            TextEditorLists.ToggleMarker(paragraphs, TextMarkerStyle.Decimal);
        }
        else if (command == ListCommand.RemoveListMarkers)
        {
            TextEditorLists.RemoveListMarkers(paragraphs);
        }
        else if (command == ListCommand.IncreaseIndentation)
        {
            TextEditorLists.IncreaseIndentation(document, paragraphs, isEmpty);
        }
        else
        {
            TextEditorLists.DecreaseIndentation(document, paragraphs, isEmpty);
        }
    }

    /// <summary>Runs a list command as one edit.</summary>
    /// <param name="command">The command.</param>
    private void RunListCommand(ListCommand command)
    {
        var range = CurrentParagraphs();
        if (range is not { } paragraphs || !TextEditorLists.IsApplicable(paragraphs))
        {
            return;
        }

        var isEmpty = SelectedLength == 0;
        EditStructure(document => ApplyListCommand(document, paragraphs, isEmpty, command));
    }

    /// <summary>Finds the paragraphs of the selection.</summary>
    /// <returns>The first and last paragraph, or null when there is none.</returns>
    private TextEditorLists.ParagraphRange? CurrentParagraphs() => TextEditorLists.FindParagraphs(Document, SelectedStart, SelectedStart + SelectedLength);

    /// <summary>Changes the structure of the document as one undo unit and keeps the selection, which a change of structure does not move.</summary>
    /// <param name="edit">The change.</param>
    private void EditStructure(Action<FlowDocument> edit)
    {
        VerifyAccess();
        var anchor = _anchor;
        var caret = CaretOffset;
        _previous = Capture();
        Document.BeginChange();
        try
        {
            edit(Document);
        }
        finally
        {
            Document.EndChange();
        }

        _anchor = anchor;
        _caret = caret;
        UpdateSelection();
        InvalidateContent();
    }

    /// <summary>Indents or outdents for the tab key when the caret is at the start of a paragraph or text is selected.</summary>
    /// <param name="forward">Whether the key is Tab, otherwise Shift+Tab.</param>
    /// <returns>Whether the key indented, otherwise it enters a tab.</returns>
    private bool TryIndentOnTab(bool forward)
    {
        if (CanIndent(this) && CollapseCellRange())
        {
            return true;
        }

        if (CanIndent(this) && TextEditorTables.TryGetTabTarget(Document, SelectedStart, forward, out var start, out var length))
        {
            // A trailing paragraph edge shares an offset with the row boundary.
            // Tab selects only the content of the destination cell.
            var first = TextEditorTables.ResolvePosition(Document, start, false);
            var last = length == 0 ? first : TextEditorTables.ResolvePosition(Document, start + length, true);
            Selection.TypingFormatting.Clear();
            Selection.Select(first, last);
            return true;
        }

        if (!CanIndent(this) || (SelectedLength == 0 && !TextEditorLists.IsAtParagraphStart(Document, CaretOffset)))
        {
            return false;
        }

        RunListCommand(forward ? ListCommand.IncreaseIndentation : ListCommand.DecreaseIndentation);
        return true;
    }

    /// <summary>Replaces the selection with a paragraph break, which splits a list item into two items when the caret is in its first paragraph.</summary>
    private void EnterParagraphBreakCore()
    {
        VerifyAccess();
        if (IsTableCellRangeSelected)
        {
            return;
        }

        var holder = CurrentParagraphs() is { } range ? TextEditorLists.StartsListItem(range.First) : null;
        var blocks = holder?.Blocks.Count ?? 0;
        var after = SelectedStart + ParagraphBreakLength;

        // UTF-16 offsets alone cannot distinguish a block edge from the next insertion position.
        _previous = Capture(preserveSymbols: true);
        _editingSelection = true;
        try
        {
            var scoped = holder is null;
            if (scoped)
            {
                Document.BeginBlockEdit(Selection.Start, Selection.End);
            }

            try
            {
                Document.BeginChange();
                try
                {
                    Selection.Text = "\r\n";
                    if (holder is not null && holder.Blocks.Count > blocks)
                    {
                        TextEditorLists.MoveTrailingBlocks(holder, TextEditorLists.CreateItemAfter(holder));
                    }
                }
                finally
                {
                    Document.EndChange();
                }
            }
            finally
            {
                if (scoped)
                {
                    Document.EndBlockEdit();
                }
            }

            SelectOffsets(after, 0, true, Documents.LogicalDirection.Forward);
        }
        finally
        {
            _editingSelection = false;
        }

        _previous = Capture();
    }

    /// <summary>Outdents or ends the list when a paragraph break is entered in an empty list item.</summary>
    /// <returns>Whether the break was taken by the list.</returns>
    private bool TryLeaveEmptyListItem()
    {
        if (SelectedLength != 0 || CurrentParagraphs() is not { } range || !TextEditorLists.IsEmptyListItemChild(range.First))
        {
            return false;
        }

        RunListCommand(ListCommand.DecreaseIndentation);
        return true;
    }

    /// <summary>Removes the marker of the list item at the caret, or outdents the paragraph there, when Backspace is pressed at the start of it.</summary>
    /// <returns>Whether Backspace was taken by the structure.</returns>
    private bool TryBackspaceStructure()
    {
        if (SelectedLength != 0 || !TextEditorLists.TryFindAtParagraphStart(Document, SelectedStart, CaretOffset, out var range))
        {
            return false;
        }

        var paragraph = range.First;
        if (TextEditorLists.IsListItemStart(paragraph))
        {
            return RemoveMarkerOf(range);
        }

        if (!TextEditorLists.IsListItemChild(paragraph) && !TextEditorLists.IsIndented(paragraph))
        {
            return false;
        }

        RunListCommand(ListCommand.DecreaseIndentation);
        return true;
    }

    /// <summary>Removes the marker of the list item that a range starts.</summary>
    /// <param name="range">The paragraphs.</param>
    /// <returns>Always true.</returns>
    private bool RemoveMarkerOf(TextEditorLists.ParagraphRange range)
    {
        EditStructure(_ => TextEditorLists.RemoveListMarkers(range));
        return true;
    }
}
