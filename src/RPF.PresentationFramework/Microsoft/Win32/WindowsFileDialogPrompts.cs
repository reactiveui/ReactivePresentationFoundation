// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using System.Windows;

namespace Microsoft.Win32;

/// <summary>Displays the managed warnings used by Windows Shell file dialogs.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class WindowsFileDialogPrompts
{
    /// <summary>Asks whether a selected file should be created or overwritten.</summary>
    /// <param name="window">The Shell window.</param>
    /// <param name="text">The warning text.</param>
    /// <returns>Whether the user selected Yes.</returns>
    internal static bool Confirm(nint window, string text) => Show(window, text, MessageBoxButton.YesNo);

    /// <summary>Reports a file-selection validation error.</summary>
    /// <param name="window">The Shell window.</param>
    /// <param name="text">The warning text.</param>
    internal static void Message(nint window, string text) => Show(window, text, MessageBoxButton.OK);

    /// <summary>Restores focus even when reading the caption or showing the warning fails.</summary>
    /// <param name="getFocus">Reads the currently focused window.</param>
    /// <param name="setFocus">Restores the focused window.</param>
    /// <param name="show">Shows the warning.</param>
    /// <returns>Whether the user selected Yes.</returns>
    internal static bool ShowWithFocusRestore(Func<nint> getFocus, Func<nint, nint> setFocus, Func<MessageBoxResult> show)
    {
        var focus = getFocus();
        try
        {
            return show() == MessageBoxResult.Yes;
        }
        finally
        {
            _ = setFocus(focus);
        }
    }

    /// <summary>Shows a warning while restoring the previously focused control.</summary>
    /// <param name="window">The Shell window.</param>
    /// <param name="text">The warning text.</param>
    /// <param name="buttons">The buttons to display.</param>
    /// <returns>Whether the user selected Yes.</returns>
    private static bool Show(nint window, string text, MessageBoxButton buttons) => ShowWithFocusRestore(
        NativeMethods.GetFocus,
        NativeMethods.SetFocus,
        () => MessageBox.Show(text, Caption(window), buttons, MessageBoxImage.Warning, MessageBoxResult.OK, 0));

    /// <summary>Reads the current Shell title, or an empty title for an invalid window.</summary>
    /// <param name="window">The Shell window.</param>
    /// <returns>The window title.</returns>
    private static string Caption(nint window)
    {
        if (!NativeMethods.IsWindow(window))
        {
            return string.Empty;
        }

        var buffer = new char[checked(NativeMethods.GetWindowTextLength(window) + 1)];
        fixed (char* text = buffer)
        {
            var count = NativeMethods.GetWindowText(window, text, buffer.Length);
            return new(text, 0, count);
        }
    }
}
