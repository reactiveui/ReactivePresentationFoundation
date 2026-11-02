// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Provides the standard window system commands, and the actions that the commands perform on a window.</summary>
public static class SystemCommands
{
    /// <summary>Gets the command that closes a window.</summary>
    public static RoutedCommand CloseWindowCommand { get; } = new(nameof(CloseWindowCommand), typeof(SystemCommands));

    /// <summary>Gets the command that maximizes a window.</summary>
    public static RoutedCommand MaximizeWindowCommand { get; } = new(nameof(MaximizeWindowCommand), typeof(SystemCommands));

    /// <summary>Gets the command that minimizes a window.</summary>
    public static RoutedCommand MinimizeWindowCommand { get; } = new(nameof(MinimizeWindowCommand), typeof(SystemCommands));

    /// <summary>Gets the command that restores a window to its normal size.</summary>
    public static RoutedCommand RestoreWindowCommand { get; } = new(nameof(RestoreWindowCommand), typeof(SystemCommands));

    /// <summary>Gets the command that shows the system menu of a window.</summary>
    public static RoutedCommand ShowSystemMenuCommand { get; } = new(nameof(ShowSystemMenuCommand), typeof(SystemCommands));

    /// <summary>Closes a window.</summary>
    /// <param name="window">The window to close.</param>
    public static void CloseWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.Close();
    }

    /// <summary>Maximizes a window.</summary>
    /// <param name="window">The window to maximize.</param>
    public static void MaximizeWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.WindowState = WindowState.Maximized;
    }

    /// <summary>Minimizes a window.</summary>
    /// <param name="window">The window to minimize.</param>
    public static void MinimizeWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.WindowState = WindowState.Minimized;
    }

    /// <summary>Restores a window to its normal size.</summary>
    /// <param name="window">The window to restore.</param>
    public static void RestoreWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.WindowState = WindowState.Normal;
    }

    /// <summary>Shows the menu that a window frame provides. That menu comes from the operating system, which this platform does not supply.</summary>
    /// <param name="window">The window whose system menu is shown.</param>
    /// <param name="screenLocation">The screen location of the menu.</param>
    /// <exception cref="PlatformNotSupportedException">Always thrown, because this platform has no window frame menu.</exception>
    public static void ShowSystemMenu(Window window, Point screenLocation)
    {
        ArgumentNullException.ThrowIfNull(window);
        throw new PlatformNotSupportedException("The window system menu is not available on this platform.");
    }
}
