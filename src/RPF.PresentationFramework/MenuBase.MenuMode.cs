// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Menu mode of <see cref="MenuBase"/>: capture and restore of the keyboard focus, and opening on mouse enter.</summary>
public abstract partial class MenuBase
{
    /// <summary>Retains the presentation source whose input manager was told that this menu is in menu mode.</summary>
    private PresentationSource? _pushedMenuMode;

    /// <summary>Retains the element that had the keyboard focus before the menu took it.</summary>
    private IInputElement? _focusBeforeMenuMode;

    /// <summary>Retains whether the menu is in menu mode.</summary>
    private bool _isMenuMode;

    /// <summary>Occurs when the menu enters or leaves menu mode.</summary>
    internal event EventHandler? InternalMenuModeChanged;

    /// <summary>Gets or sets the item of the menu that is selected, which is the one that is highlighted or has its submenu open.</summary>
    internal MenuItem? CurrentSelection
    {
        get => _navigation.Selected;
        set => _navigation.SetCurrentSelection(value);
    }

    /// <summary>Gets or sets whether the top-level items open when the mouse enters them, which they do only in menu mode.</summary>
    internal bool OpenOnMouseEnter { get; set; }

    /// <summary>
    /// Gets or sets whether the menu is in menu mode, in which it owns the keyboard focus. Leaving menu mode closes the open submenus,
    /// clears the selection, and gives the keyboard focus back to the element that had it before the menu.
    /// </summary>
    internal bool IsMenuMode
    {
        get => _isMenuMode;
        set
        {
            VerifyAccess();
            if (value)
            {
                EnterMode();
                return;
            }

            LeaveMode();
        }
    }

    /// <summary>Gets whether the input manager was told that this menu is in menu mode.</summary>
    internal bool HasPushedMenuMode => _pushedMenuMode is not null;

    /// <summary>Enters menu mode, remembering where the keyboard focus was.</summary>
    /// <param name="openOnMouseEnter">Whether the top-level items open when the mouse enters them.</param>
    /// <param name="focusBeforeMenu">The element that had the keyboard focus before the menu took it.</param>
    internal void EnterMenuMode(bool openOnMouseEnter, IInputElement? focusBeforeMenu)
    {
        VerifyAccess();
        if (_isMenuMode)
        {
            return;
        }

        _focusBeforeMenuMode = focusBeforeMenu is not null && !IsFocusWithinMenu(focusBeforeMenu) ? focusBeforeMenu : null;
        IsMenuMode = true;
        OpenOnMouseEnter = openOnMouseEnter;
    }

    /// <summary>Leaves menu mode, or, when the menu is not in menu mode, clears the selection and gives the focus back.</summary>
    internal void KeyboardLeaveMenuMode()
    {
        if (IsMenuMode)
        {
            IsMenuMode = false;
            return;
        }

        _navigation.Dismiss();
        RestorePreviousFocus();
    }

    /// <summary>Tells the input manager that menu mode ends.</summary>
    internal void PopMenuMode()
    {
        var source = _pushedMenuMode;
        _pushedMenuMode = null;
        if (source is null)
        {
            return;
        }

        InputManager.Current.PopMenuMode(source);
    }

    /// <summary>Determines whether an element is the menu, one of its items or something shown by one of them.</summary>
    /// <param name="element">The element, such as the one that has the keyboard focus.</param>
    /// <returns>Whether the element belongs to this menu.</returns>
    internal bool IsFocusWithinMenu(IInputElement? element)
    {
        for (var current = element as DependencyObject; current is not null; current = (current as Visual)?.ParentVisual ?? LogicalTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, this) || IsMenuItemOfThisMenu(current) || IsPopupSurface(current))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        // As WPF does: the cues show when the keyboard moved focus into the menu, and go when focus leaves it.
        if (!IsKeyboardFocusWithin)
        {
            KeyboardNavigation.EnableKeyboardCues(this, enable: false);
        }
        else if (KeyboardNavigation.IsKeyboardMostRecentInputDevice())
        {
            KeyboardNavigation.EnableKeyboardCues(this, enable: true);
        }
    }

    /// <summary>Determines whether an element is the window of a popup, such as the window that shows a submenu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is a popup window.</returns>
    private static bool IsPopupSurface(DependencyObject element) => element is Window window && PopupPresentationRuntime.TryGetPopupBounds(window, out _);

    /// <summary>Determines whether an element is an item of this menu or of one of its submenus.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is such an item.</returns>
    private bool IsMenuItemOfThisMenu(DependencyObject element) => element is MenuItem { ParentMenu: { } navigation } && ReferenceEquals(navigation.RootMenu, this);

    /// <summary>Takes the menu into menu mode.</summary>
    private void EnterMode()
    {
        if (_isMenuMode)
        {
            return;
        }

        _isMenuMode = true;

        // Take the capture so that all mouse input stays below the menu; without it the menu cannot be in menu mode.
        if (!TakeMenuCapture())
        {
            _isMenuMode = false;
            return;
        }

        OpenOnMouseEnter = true;
        PushMenuMode(false);
        InternalMenuModeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Takes the menu out of menu mode.</summary>
    private void LeaveMode()
    {
        if (!_isMenuMode)
        {
            return;
        }

        _isMenuMode = false;
        OpenOnMouseEnter = false;
        try
        {
            _navigation.Dismiss();
        }
        finally
        {
            // Pop menu mode before the focus changes, so that the focus change can activate windows again.
            if (HasPushedMenuMode)
            {
                PopMenuMode();
            }

            InternalMenuModeChanged?.Invoke(this, EventArgs.Empty);
            ReleaseMenuCapture();
            RestorePreviousFocus();
        }
    }

    /// <summary>Tells the input manager of the presentation source of the menu that menu mode starts.</summary>
    /// <param name="isAcquireFocusMenuMode">Whether menu mode starts because the focus is about to enter the menu.</param>
    private void PushMenuMode(bool isAcquireFocusMenuMode)
    {
        if (isAcquireFocusMenuMode || HasPushedMenuMode || PresentationSource.FromVisual(this) is not { } source)
        {
            return;
        }

        _pushedMenuMode = source;
        InputManager.Current.PushMenuMode(source);
    }

    /// <summary>Gives the keyboard focus back to the element that had it before the menu, if the focus is still in the menu.</summary>
    private void RestorePreviousFocus()
    {
        var previous = _focusBeforeMenuMode;
        _focusBeforeMenuMode = null;

        // Only restore the focus if it is still within the menu, or was cleared when a popup of the menu closed; focus that has moved elsewhere is not disturbed.
        if (Keyboard.FocusedElement is { } focused && !IsFocusWithinMenu(focused))
        {
            return;
        }

        if (previous is not null && ReferenceEquals(Keyboard.Focus(previous), previous))
        {
            return;
        }

        Keyboard.ClearFocus();
    }
}
