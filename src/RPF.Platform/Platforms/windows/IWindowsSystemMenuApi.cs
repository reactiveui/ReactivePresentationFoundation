// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>The calls that read and change the system menu and the style of a window. A test replaces them.</summary>
internal interface IWindowsSystemMenuApi
{
    /// <summary>Reads the style bits of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The <c>WS_*</c> bits.</returns>
    uint ReadStyle(nint window);

    /// <summary>Writes the style bits of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="style">The <c>WS_*</c> bits.</param>
    void WriteStyle(nint window, uint style);

    /// <summary>Reads the state of the native window, which the application window may not know yet.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The state of the native window.</returns>
    WindowState ReadState(nint window);

    /// <summary>Gets the system menu of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The menu, or zero when the window has none.</returns>
    nint GetMenu(nint window);

    /// <summary>Enables or grays out one command of a menu.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="command">The <c>SC_*</c> command.</param>
    /// <param name="enabled">Whether the item is enabled; otherwise it is grayed and disabled.</param>
    void SetItemEnabled(nint menu, uint command, bool enabled);

    /// <summary>Shows a menu at a screen position and waits for the choice.</summary>
    /// <param name="window">The window that owns the menu.</param>
    /// <param name="menu">The menu.</param>
    /// <param name="x">The horizontal position in device pixels.</param>
    /// <param name="y">The vertical position in device pixels.</param>
    /// <returns>The chosen command, or zero.</returns>
    uint Track(nint window, nint menu, int x, int y);

    /// <summary>Posts a system command to a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">The <c>SC_*</c> command.</param>
    void PostCommand(nint window, uint command);
}
