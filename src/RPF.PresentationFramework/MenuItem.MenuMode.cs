// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Menu mode of the menu that owns a <see cref="MenuItem"/>.</summary>
public partial class MenuItem
{
    /// <summary>Enters menu mode of the menu when the item takes the keyboard focus, as the focus entering a menu does in WPF.</summary>
    /// <param name="oldFocus">The element that had the keyboard focus.</param>
    private void EnterMenuModeOnFocus(IInputElement? oldFocus) => ParentMenu?.RootMenu?.EnterMenuMode(!Keyboard.MostRecentInputWasKeyboard, oldFocus);

    /// <summary>Enters menu mode of the menu, as one entered with the mouse, when the pointer presses the item.</summary>
    /// <param name="position">The position of the pointer.</param>
    private void EnterMenuModeForPointer(Point position)
    {
        if (!CanActivate || !Contains(position))
        {
            return;
        }

        ParentMenu?.RootMenu?.EnterMenuMode(true, Keyboard.FocusedElement);
    }

    /// <summary>Leaves menu mode of the menu when the keyboard focus goes to an element that does not belong to the menu.</summary>
    /// <param name="e">The focus change.</param>
    private void LeaveMenuModeWhenFocusLeaves(KeyboardFocusChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, this) || e.NewFocus is null || ParentMenu?.RootMenu is not { IsMenuMode: true } root || root.IsFocusWithinMenu(e.NewFocus))
        {
            return;
        }

        root.IsMenuMode = false;
    }

    /// <summary>Keeps the top-level items from opening when the mouse enters them, which is so after a submenu was closed with the keyboard.</summary>
    private void StopOpeningOnMouseEnter()
    {
        if (ParentMenu?.RootMenu is not { } root)
        {
            return;
        }

        root.OpenOnMouseEnter = false;
    }

    /// <summary>Leaves menu mode when the header of a top-level item that has its submenu open is clicked.</summary>
    /// <param name="wasOpen">Whether the submenu was open before the click.</param>
    private void LeaveTopLevelMenuMode(bool wasOpen)
    {
        if (!wasOpen || ParentMenu?.Owner is not MenuBase { IsMenuMode: true } menu)
        {
            return;
        }

        menu.IsMenuMode = false;
    }

    /// <summary>Leaves menu mode when the popup of the submenu was closed by input outside of it rather than by the menu.</summary>
    /// <param name="sender">The popup.</param>
    /// <param name="args">The event data.</param>
    private void HandleSubmenuPopupClosed(object? sender, EventArgs args)
    {
        // The menu closes a submenu by setting IsSubmenuOpen first; a popup that closes while it is still set was dismissed by input.
        var dismissedByInput = IsSubmenuOpen;
        try
        {
            HandleSubmenuClosed(sender, args);
        }
        finally
        {
            LeaveMenuModeAfterDismissal(dismissedByInput);
        }
    }

    /// <summary>Leaves menu mode of the menu after input dismissed the popup of a submenu.</summary>
    /// <param name="dismissedByInput">Whether input dismissed the popup.</param>
    private void LeaveMenuModeAfterDismissal(bool dismissedByInput)
    {
        if (!dismissedByInput || IsSubmenuOpen || ParentMenu?.RootMenu is not { IsMenuMode: true } root)
        {
            return;
        }

        root.IsMenuMode = false;
    }
}
