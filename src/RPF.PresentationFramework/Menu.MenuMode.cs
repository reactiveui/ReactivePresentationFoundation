// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Entering menu mode of the main menu with the Alt and F10 keys.</summary>
public partial class Menu
{
    /// <summary>Gives the keyboard focus to the first item that takes it, which enters menu mode, when Alt or F10 was pressed in the window of the menu.</summary>
    /// <param name="sender">The presentation source in which the key was pressed.</param>
    /// <param name="e">The event data.</param>
    /// <returns>Whether the menu took the focus.</returns>
    internal bool OnEnterMenuMode(object? sender, EventArgs e)
    {
        // Menu mode cannot be entered while another element owns the mouse.
        if (Mouse.Captured is not null || !ReferenceEquals(sender, PresentationSource.FromVisual(this)))
        {
            return false;
        }

        for (var index = 0; index < Items.Count; index++)
        {
            if (Items[index] is not Separator && ItemContainerGenerator.ContainerFromIndex(index) is MenuItem item && item.Focus())
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        if (!IsMainMenu)
        {
            return;
        }

        SetupMainMenu();
    }

    /// <summary>Applies a change of <see cref="IsMainMenu"/>.</summary>
    /// <param name="d">The menu.</param>
    /// <param name="e">The change.</param>
    private static void OnIsMainMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menu = (Menu)d;
        if ((bool)e.NewValue!)
        {
            menu.SetupMainMenu();
            return;
        }

        menu.CleanupMainMenu();
    }

    /// <summary>Makes the menu respond to Alt and F10.</summary>
    private void SetupMainMenu() => MenuModeKeyboard.Register(this);

    /// <summary>Stops the menu from responding to Alt and F10.</summary>
    private void CleanupMainMenu() => MenuModeKeyboard.Unregister(this);
}
