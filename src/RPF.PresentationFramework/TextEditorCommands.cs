// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorSelection.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Documents;

/// <summary>Registers and runs the caret movement, selection and typing commands of the text editing controls.</summary>
internal static partial class TextEditorCommands
{
    /// <summary>Registers the caret movement, selection, deletion and typing commands for a control class.</summary>
    /// <param name="controlType">The control class.</param>
    internal static void RegisterCaretCommands(Type controlType)
    {
        RegisterSelectionCommands(controlType);
        RegisterDeletions(controlType);
        RegisterBreaksAndTabs(controlType);
    }

    /// <summary>Registers the commands that select text, which a viewer of a document that cannot be edited handles.</summary>
    /// <param name="controlType">The control class.</param>
    internal static void RegisterSelectionCommands(Type controlType)
    {
        CommandManager.RegisterClassCommandBinding(controlType, new(ApplicationCommands.SelectAll, OnSelectAll, OnQueryKeyboardSelection));
        RegisterMoves(controlType);
    }

    /// <summary>Gets the editing surface of a text control.</summary>
    /// <param name="sender">The element that handles the command.</param>
    /// <returns>The surface, or null when the element is no text control.</returns>
    internal static ITextEditSurface? SurfaceOf(object sender) => sender switch
    {
        TextBoxBase textBox => textBox.EditSurface,
        PasswordBox passwordBox => passwordBox.EditSurface,
        FlowDocumentPageViewer pageViewer => pageViewer.SelectionController.Surface,
        DocumentViewer documentViewer => documentViewer.FlowSelection?.Surface,
        _ => null,
    };

    /// <summary>Registers one command with its handlers.</summary>
    /// <param name="controlType">The control class.</param>
    /// <param name="command">The command.</param>
    /// <param name="executed">The handler that runs the command.</param>
    /// <param name="canExecute">The handler that reports whether the command can run.</param>
    private static void Register(Type controlType, RoutedCommand command, ExecutedRoutedEventHandler executed, CanExecuteRoutedEventHandler canExecute) =>
        CommandManager.RegisterClassCommandBinding(controlType, new(command, executed, canExecute));

    /// <summary>Registers the movement commands and the commands that extend the selection.</summary>
    /// <param name="controlType">The control class.</param>
    private static void RegisterMoves(Type controlType)
    {
        RegisterMove(controlType, EditingCommands.MoveRightByCharacter, EditingCommands.SelectRightByCharacter, new(Unit.Character, true, false, true));
        RegisterMove(controlType, EditingCommands.MoveLeftByCharacter, EditingCommands.SelectLeftByCharacter, new(Unit.Character, false, false, true));
        RegisterMove(controlType, EditingCommands.MoveRightByWord, EditingCommands.SelectRightByWord, new(Unit.Word, true, false, true));
        RegisterMove(controlType, EditingCommands.MoveLeftByWord, EditingCommands.SelectLeftByWord, new(Unit.Word, false, false, true));
        RegisterMove(controlType, EditingCommands.MoveDownByLine, EditingCommands.SelectDownByLine, new(Unit.Line, true, false, false));
        RegisterMove(controlType, EditingCommands.MoveUpByLine, EditingCommands.SelectUpByLine, new(Unit.Line, false, false, false));
        RegisterMove(controlType, EditingCommands.MoveDownByParagraph, EditingCommands.SelectDownByParagraph, new(Unit.Paragraph, true, false, false));
        RegisterMove(controlType, EditingCommands.MoveUpByParagraph, EditingCommands.SelectUpByParagraph, new(Unit.Paragraph, false, false, false));
        RegisterMove(controlType, EditingCommands.MoveDownByPage, EditingCommands.SelectDownByPage, new(Unit.Page, true, false, false));
        RegisterMove(controlType, EditingCommands.MoveUpByPage, EditingCommands.SelectUpByPage, new(Unit.Page, false, false, false));
        RegisterMove(controlType, EditingCommands.MoveToLineStart, EditingCommands.SelectToLineStart, new(Unit.LineEdge, false, false, false));
        RegisterMove(controlType, EditingCommands.MoveToLineEnd, EditingCommands.SelectToLineEnd, new(Unit.LineEdge, true, false, false));
        RegisterMove(controlType, EditingCommands.MoveToDocumentStart, EditingCommands.SelectToDocumentStart, new(Unit.Document, false, false, false));
        RegisterMove(controlType, EditingCommands.MoveToDocumentEnd, EditingCommands.SelectToDocumentEnd, new(Unit.Document, true, false, false));
    }

    /// <summary>Registers a command that moves the caret and the command that extends the selection the same way.</summary>
    /// <param name="controlType">The control class.</param>
    /// <param name="moveCommand">The command that moves the caret.</param>
    /// <param name="selectCommand">The command that extends the selection.</param>
    /// <param name="move">The movement, without the extension of the selection.</param>
    private static void RegisterMove(Type controlType, RoutedCommand moveCommand, RoutedCommand selectCommand, Move move)
    {
        Register(controlType, moveCommand, new MoveHandler(move).OnExecuted, OnQueryCaretNavigation);
        Register(controlType, selectCommand, new MoveHandler(move with { Extend = true }).OnExecuted, OnQueryKeyboardSelection);
    }

    /// <summary>Registers the commands that delete text.</summary>
    /// <param name="controlType">The control class.</param>
    private static void RegisterDeletions(Type controlType)
    {
        Register(controlType, EditingCommands.Delete, static (sender, _) => DeleteCharacter(sender, false), OnQueryEnabled);
        Register(controlType, EditingCommands.Backspace, static (sender, _) => DeleteCharacter(sender, true), OnQueryEnabled);
        Register(controlType, EditingCommands.DeleteNextWord, static (sender, _) => DeleteWord(sender, true), OnQueryEnabled);
        Register(controlType, EditingCommands.DeletePreviousWord, static (sender, _) => DeleteWord(sender, false), OnQueryEnabled);
        CommandManager.RegisterClassInputBinding(controlType, new KeyBinding(EditingCommands.Backspace, Key.Back, ModifierKeys.Shift));
    }

    /// <summary>Registers the commands that enter line breaks and tabs, and the one that toggles overtyping.</summary>
    /// <param name="controlType">The control class.</param>
    private static void RegisterBreaksAndTabs(Type controlType)
    {
        Register(controlType, EditingCommands.EnterParagraphBreak, OnEnterBreak, OnQueryEnterBreak);
        Register(controlType, EditingCommands.EnterLineBreak, OnEnterBreak, OnQueryEnterBreak);
        Register(controlType, EditingCommands.TabForward, OnTab, OnQueryTab);
        Register(controlType, EditingCommands.TabBackward, OnTab, OnQueryTab);
        Register(controlType, EditingCommands.ToggleInsert, OnToggleInsert, OnQueryToggleInsert);
    }

    /// <summary>Runs the select all command.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnSelectAll(object sender, ExecutedRoutedEventArgs e)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true } surface)
        {
            return;
        }

        surface.BreakUndoUnit();
        surface.SelectAll();
    }

    /// <summary>Reports whether a selection command can run, which it can in every enabled control.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryKeyboardSelection(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = SurfaceOf(sender) is { IsEnabled: true };

    /// <summary>Reports whether a caret movement command can run, which it cannot in a read-only control that shows no caret.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryCaretNavigation(object sender, CanExecuteRoutedEventArgs e) =>
        e.CanExecute = SurfaceOf(sender) is { IsEnabled: true } surface && (!surface.IsReadOnly || surface.IsReadOnlyCaretVisible);

    /// <summary>Reports whether a command runs in every control, as the commands do that check the read-only state when they run.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryEnabled(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = SurfaceOf(sender) is not null;

    /// <summary>Switches the overtype mode of a control that has one, which does nothing in a read-only control.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnToggleInsert(object sender, ExecutedRoutedEventArgs e)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true, IsReadOnly: false, SupportsOvertype: true } surface)
        {
            return;
        }

        surface.IsOvertype = !surface.IsOvertype;
    }

    /// <summary>Reports whether the insert command can run, which it can in a control that has an overtype mode, and otherwise lets the key go on.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryToggleInsert(object sender, CanExecuteRoutedEventArgs e)
    {
        var supported = SurfaceOf(sender) is { SupportsOvertype: true };
        e.CanExecute = supported;
        e.ContinueRouting = !supported;
    }

    /// <summary>Deletes the selection or the character next to the caret.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="backwards">Whether to delete before the caret.</param>
    private static void DeleteCharacter(object sender, bool backwards)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true, IsReadOnly: false } surface)
        {
            return;
        }

        surface.DeleteCharacter(backwards);
    }

    /// <summary>Deletes the selection, or from the caret to the next word boundary.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="forward">Whether to delete towards the end of the text.</param>
    private static void DeleteWord(object sender, bool forward)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true, IsReadOnly: false } surface)
        {
            return;
        }

        var start = Math.Min(surface.Anchor, surface.Caret);
        var end = Math.Max(surface.Anchor, surface.Caret);
        if (start == end)
        {
            var boundary = TextEditorWordBreaker.NextCommandBoundary(surface.Text, start, forward);
            (start, end) = forward ? (start, boundary) : (boundary, end);
        }

        if (end <= start)
        {
            return;
        }

        surface.DeleteRange(start, end - start);
    }

    /// <summary>Enters a line break when the control accepts the return key.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnEnterBreak(object sender, ExecutedRoutedEventArgs e)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true, IsReadOnly: false, AcceptsReturn: true } surface)
        {
            return;
        }

        surface.BreakUndoUnit();
        if (e.Command == EditingCommands.EnterLineBreak)
        {
            surface.EnterLineBreak();
        }
        else if (!surface.TryLeaveEmptyListItem())
        {
            surface.EnterParagraphBreak();
        }

        surface.BreakUndoUnit();
    }

    /// <summary>Reports whether the return key enters a line break, or else lets the key go on.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryEnterBreak(object sender, CanExecuteRoutedEventArgs e)
    {
        var enters = SurfaceOf(sender) is { IsEnabled: true, IsReadOnly: false, AcceptsReturn: true };
        e.CanExecute = enters;
        e.ContinueRouting = !enters;
    }

    /// <summary>Enters a tab character when the control accepts tabs.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnTab(object sender, ExecutedRoutedEventArgs e)
    {
        if (SurfaceOf(sender) is not { IsEnabled: true, IsReadOnly: false, AcceptsTab: true } surface)
        {
            return;
        }

        if (surface.TryIndentOnTab(e.Command == EditingCommands.TabForward))
        {
            return;
        }

        surface.InsertText("\t");
    }

    /// <summary>Reports whether the tab key enters a tab character, or else lets the key move the focus.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryTab(object sender, CanExecuteRoutedEventArgs e)
    {
        var accepts = SurfaceOf(sender) is { AcceptsTab: true };
        e.CanExecute = accepts;
        e.ContinueRouting = !accepts;
    }
}
