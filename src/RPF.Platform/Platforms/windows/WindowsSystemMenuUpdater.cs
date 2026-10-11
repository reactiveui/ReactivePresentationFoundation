// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_UpdateSystemMenu, _ModifyStyle, _HandleNCRButtonUp).
namespace RPF.Platform.Windows;

/// <summary>Keeps the items of the system menu of one window in step with its state, so the system does not draw the caption to do it.</summary>
/// <param name="api">The calls that read and change the menu and the style.</param>
internal sealed class WindowsSystemMenuUpdater(IWindowsSystemMenuApi api)
{
    /// <summary>The state the menu was last updated for.</summary>
    private WindowState _lastState;

    /// <summary>Updates the items for an assumed state, or for the state of the native window when only the last update is stale.</summary>
    /// <param name="window">The window.</param>
    /// <param name="assumeState">The state to assume, which forces the update; null reads the native state and updates only when it changed.</param>
    internal void Update(nint window, WindowState? assumeState)
    {
        var state = assumeState ?? api.ReadState(window);
        if (assumeState is null && _lastState == state)
        {
            return;
        }

        _lastState = state;
        var modified = ModifyStyle(window, WindowsSystemMenuTable.VisibleStyle, 0);
        var menu = api.GetMenu(window);
        if (menu != 0)
        {
            Apply(menu, WindowsSystemMenuTable.Decide(state, api.ReadStyle(window)));
        }

        if (modified)
        {
            _ = ModifyStyle(window, 0, WindowsSystemMenuTable.VisibleStyle);
        }
    }

    /// <summary>Shows the system menu at a screen position and posts the chosen command, as the system does for a right click on the caption.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The horizontal position in device pixels.</param>
    /// <param name="y">The vertical position in device pixels.</param>
    internal void Show(nint window, int x, int y)
    {
        var menu = api.GetMenu(window);
        if (menu == 0)
        {
            return;
        }

        var command = api.Track(window, menu, x, y);
        if (command != 0)
        {
            api.PostCommand(window, command);
        }
    }

    /// <summary>Sets the enabled state of the five window commands.</summary>
    /// <param name="menu">The menu.</param>
    /// <param name="items">The states.</param>
    private void Apply(nint menu, SystemMenuItems items)
    {
        api.SetItemEnabled(menu, WindowsSystemMenuTable.CommandRestore, items.Restore);
        api.SetItemEnabled(menu, WindowsSystemMenuTable.CommandMove, items.Move);
        api.SetItemEnabled(menu, WindowsSystemMenuTable.CommandSize, items.Size);
        api.SetItemEnabled(menu, WindowsSystemMenuTable.CommandMinimize, items.Minimize);
        api.SetItemEnabled(menu, WindowsSystemMenuTable.CommandMaximize, items.Maximize);
    }

    /// <summary>Removes and adds style bits.</summary>
    /// <param name="window">The window.</param>
    /// <param name="remove">The bits to remove.</param>
    /// <param name="add">The bits to add.</param>
    /// <returns>Whether the style changed.</returns>
    private bool ModifyStyle(nint window, uint remove, uint add)
    {
        var style = api.ReadStyle(window);
        var updated = (style & ~remove) | add;
        if (style == updated)
        {
            return false;
        }

        api.WriteStyle(window, updated);
        return true;
    }
}
