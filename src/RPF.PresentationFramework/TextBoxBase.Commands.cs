// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Runs the clipboard commands of the text editing controls and shows their default context menu.</summary>
public abstract partial class TextBoxBase
{
    /// <summary>Gets whether any text is selected.</summary>
    internal virtual bool HasSelectionCore => false;

    /// <summary>Registers the handlers of the clipboard commands of every text editing control.</summary>
    internal static void RegisterClipboardCommands()
    {
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.Cut, OnCut, OnQueryCut));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.Copy, OnCopy, OnQueryCopy));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.Paste, OnPaste, OnQueryPaste));
    }

    /// <summary>Puts the caret where the context menu was requested, unless that is inside the selection.</summary>
    /// <param name="position">The position of the mouse relative to this control.</param>
    /// <returns>Whether the position is inside the selection.</returns>
    internal virtual bool PrepareContextMenuAt(Point position) => false;

    /// <summary>Shows the default context menu when neither the application nor the content of the text provides one.</summary>
    /// <param name="e">The opening request.</param>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        if (!TextEditorContextMenu.UsesDefaultMenu(this, e))
        {
            return;
        }

        var inSelection = false;
        if (!TextEditorContextMenu.IsKeyboardInvoked(e))
        {
            inSelection = PrepareContextMenuAt(Mouse.GetPosition(this));
        }

        // A control that cannot be edited offers its menu only on a selection, which is what there is to copy.
        if (IsReadOnly && !(TextEditorContextMenu.IsKeyboardInvoked(e) ? HasSelectionCore : inSelection))
        {
            return;
        }

        TextEditorContextMenu.Open(this, e);
    }

    /// <summary>Gets the text control a clipboard command runs on.</summary>
    /// <param name="sender">The element that handles the command.</param>
    /// <returns>The text control.</returns>
    private static TextBoxBase Target(object sender) => (TextBoxBase)sender;

    /// <summary>Cuts the selection.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnCut(object sender, ExecutedRoutedEventArgs e)
    {
        Target(sender).Cut();
        e.Handled = true;
    }

    /// <summary>Reports whether the selection can be cut.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryCut(object sender, CanExecuteRoutedEventArgs e)
    {
        var target = Target(sender);
        e.CanExecute = !target.IsReadOnly && target.HasSelectionCore;
        e.Handled = true;
    }

    /// <summary>Copies the selection.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnCopy(object sender, ExecutedRoutedEventArgs e)
    {
        Target(sender).Copy();
        e.Handled = true;
    }

    /// <summary>Reports whether the selection can be copied.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryCopy(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = Target(sender).HasSelectionCore;
        e.Handled = true;
    }

    /// <summary>Pastes the clipboard.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnPaste(object sender, ExecutedRoutedEventArgs e)
    {
        Target(sender).Paste();
        e.Handled = true;
    }

    /// <summary>Reports whether the clipboard can be pasted.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryPaste(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = !Target(sender).IsReadOnly && Clipboard.ContainsText();
        e.Handled = true;
    }
}
