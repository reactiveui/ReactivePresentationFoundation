// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>The dialog cancel command of <see cref="Window"/>, which a cancel button executes, ported from WPF.</summary>
public partial class Window
{
    /// <summary>The command a cancel button with no command executes: it closes a dialog with a false result.</summary>
    internal static readonly RoutedCommand DialogCancelCommand = new("DialogCancel", typeof(Window));

    /// <summary>Whether the class binding of the dialog command is registered.</summary>
    private static bool _dialogCommandAdded;

    /// <summary>Registers the class binding of the dialog command once, as WPF does when a window is shown as a dialog.</summary>
    private static void EnsureDialogCommand()
    {
        if (_dialogCommandAdded)
        {
            return;
        }

        var binding = new CommandBinding(DialogCancelCommand);
        binding.Executed += OnDialogCommand;
        CommandManager.RegisterClassCommandBinding(typeof(Window), binding);
        _dialogCommandAdded = true;
    }

    /// <summary>Closes the window with a false result when it is shown as a dialog.</summary>
    /// <param name="target">The window.</param>
    /// <param name="e">The command event.</param>
    private static void OnDialogCommand(object target, ExecutedRoutedEventArgs e)
    {
        if (target is not Window { _showingAsDialog: true } window)
        {
            return;
        }

        window.DialogResult = false;
    }
}
