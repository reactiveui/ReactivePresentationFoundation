// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Runs the clipboard commands of the password box and shows its default context menu.</summary>
public sealed partial class PasswordBox
{
    /// <inheritdoc/>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        if (!TextEditorContextMenu.UsesDefaultMenu(this, e))
        {
            return;
        }

        TextEditorContextMenu.Open(this, e);
    }

    /// <summary>Registers the handlers of the clipboard commands: a password is never copied or cut, and can be pasted.</summary>
    private static void RegisterClipboardCommands()
    {
        CommandManager.RegisterClassCommandBinding(typeof(PasswordBox), new(ApplicationCommands.Cut, OnForbiddenClipboardCommand, OnQueryForbiddenClipboardCommand));
        CommandManager.RegisterClassCommandBinding(typeof(PasswordBox), new(ApplicationCommands.Copy, OnForbiddenClipboardCommand, OnQueryForbiddenClipboardCommand));
        CommandManager.RegisterClassCommandBinding(typeof(PasswordBox), new(ApplicationCommands.Paste, OnPaste, OnQueryPaste));
    }

    /// <summary>Consumes a command that would expose the password.</summary>
    /// <param name="sender">The password box.</param>
    /// <param name="e">The command data.</param>
    private static void OnForbiddenClipboardCommand(object sender, ExecutedRoutedEventArgs e) => e.Handled = true;

    /// <summary>Reports that a command that would expose the password cannot run.</summary>
    /// <param name="sender">The password box.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryForbiddenClipboardCommand(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = false;
        e.Handled = true;
    }

    /// <summary>Pastes the clipboard.</summary>
    /// <param name="sender">The password box.</param>
    /// <param name="e">The command data.</param>
    private static void OnPaste(object sender, ExecutedRoutedEventArgs e)
    {
        ((PasswordBox)sender).Paste();
        e.Handled = true;
    }

    /// <summary>Reports whether the clipboard can be pasted.</summary>
    /// <param name="sender">The password box.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryPaste(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = Clipboard.ContainsText();
        e.Handled = true;
    }
}
