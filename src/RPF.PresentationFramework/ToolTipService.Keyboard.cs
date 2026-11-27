// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/PopupControlService.cs.
using System.Windows.Input;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Shows the tool tip of the element that has the keyboard focus, on focus and on Ctrl+Shift+F10.</summary>
public static partial class ToolTipService
{
    /// <summary>The modifier keys that count for the keyboard triggers of a tool tip.</summary>
    private const ModifierKeys ModifierMask = ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Windows;

    /// <summary>The key event that the keyboard handlers processed last, so that each class handler on the route acts once per event.</summary>
    [ThreadStatic]
    private static RoutedEventArgs _lastKeyboardEvent;

    /// <summary>The Ctrl key that was pressed alone while a tool tip from the keyboard was open, which closes the tool tip when it is released.</summary>
    [ThreadStatic]
    private static Key _lastCtrlKeyDown;

    /// <summary>What triggers a tool tip.</summary>
    private enum TriggerAction
    {
        /// <summary>The keyboard focus moved to the owner.</summary>
        KeyboardFocus,

        /// <summary>The shortcut key was pressed while the owner had the focus.</summary>
        KeyboardShortcut,
    }

    /// <summary>Gets the keyboard focus event handler for elements.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The focus change.</param>
    private static void HandleGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Every focus change closes the tool tips that the keyboard opened, and the new element may open its own.
        if (sender is not UIElement element || !ReferenceEquals(element, e.NewFocus))
        {
            return;
        }

        _session?.DismissKeyboard();
        if (InputManager.Current.MostRecentInputDevice is not KeyboardDevice || !ToolTipIsEnabled(element, TriggerAction.KeyboardFocus))
        {
            return;
        }

        GetSession(element.Dispatcher).BeginFromKeyboard(element, shortcut: false);
    }

    /// <summary>Closes the tool tips that the keyboard opened when the focus leaves an element.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The focus change.</param>
    private static void HandleLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => _session?.DismissKeyboard();

    /// <summary>Opens or closes the tool tip of the focused element on Ctrl+Shift+F10, and remembers a Ctrl key press that closes it on release.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The key event.</param>
    private static void HandleKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled || !TryBeginKeyboardEvent(e))
        {
            return;
        }

        var modifiers = e.Modifiers & ModifierMask;
        if ((e.Key == Key.F10 || e.SystemKey == Key.F10) && modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            e.Handled = OpenOrCloseViaShortcut(Keyboard.FocusedElement as UIElement);
        }

        TrackCtrlKeyDown(e, modifiers);
    }

    /// <summary>Remembers a Ctrl key that is pressed alone while a tool tip from the keyboard is open, which closes the tool tip when it is released.</summary>
    /// <param name="e">The key event.</param>
    /// <param name="modifiers">The modifier keys that are held.</param>
    private static void TrackCtrlKeyDown(KeyEventArgs e, ModifierKeys modifiers)
    {
        _lastCtrlKeyDown = Key.None;
        if (_session?.HasKeyboardToolTip != true || modifiers != ModifierKeys.Control || e.Key is not (Key.LeftCtrl or Key.RightCtrl))
        {
            return;
        }

        _lastCtrlKeyDown = e.Key;
    }

    /// <summary>Closes the tool tip that the keyboard opened when the Ctrl key that was pressed alone is released.</summary>
    /// <param name="sender">The element on the route.</param>
    /// <param name="e">The key event.</param>
    private static void HandleKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Handled || !TryBeginKeyboardEvent(e))
        {
            return;
        }

        if (_lastCtrlKeyDown != Key.None && e.Key == _lastCtrlKeyDown && (e.Modifiers & ModifierMask) == ModifierKeys.None && _session?.HasKeyboardToolTip == true)
        {
            _session.DismissKeyboard();
        }

        _lastCtrlKeyDown = Key.None;
    }

    /// <summary>Gets a value that indicates whether an element has a tool tip that a trigger may show.</summary>
    /// <param name="element">The element.</param>
    /// <param name="triggerAction">What triggers the tool tip.</param>
    /// <returns>True when the tool tip is set, enabled and, for the keyboard focus, allowed to show on keyboard focus.</returns>
    private static bool ToolTipIsEnabled(UIElement element, TriggerAction triggerAction)
    {
        var toolTip = GetToolTip(element);
        if (toolTip is null || !GetIsEnabled(element))
        {
            return false;
        }

        // The attached property of the owner decides first, then the tool tip itself, and the tool tip shows unless one of them says no.
        var enabledOnFocus = true;
        if (triggerAction == TriggerAction.KeyboardFocus)
        {
            var value = GetShowsToolTipOnKeyboardFocus(element) ?? (toolTip as ToolTip)?.ShowsToolTipOnKeyboardFocus;
            enabledOnFocus = value != false;
        }

        return (element.IsEnabled || GetShowOnDisabled(element)) && enabledOnFocus;
    }

    /// <summary>Gets the session of the thread, replacing one of another dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher of the element.</param>
    /// <returns>The session.</returns>
    private static HoverSession GetSession(Threading.Dispatcher dispatcher)
    {
        if (_session is not null && !ReferenceEquals(_session.Dispatcher, dispatcher))
        {
            _session.Leave();
            _session = null;
        }

        return _session ??= new(dispatcher);
    }

    /// <summary>Admits only the first class handler invocation for a key event.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the event was not processed yet.</returns>
    private static bool TryBeginKeyboardEvent(RoutedEventArgs e)
    {
        if (ReferenceEquals(_lastKeyboardEvent, e))
        {
            return false;
        }

        _lastKeyboardEvent = e;
        return true;
    }

    /// <summary>Opens the tool tip of an element, or closes it when it is open, for Ctrl+Shift+F10.</summary>
    /// <param name="element">The element that has the keyboard focus.</param>
    /// <returns>True when the element has a tool tip, which handles the key.</returns>
    private static bool OpenOrCloseViaShortcut(UIElement element)
    {
        if (element is null || !ToolTipIsEnabled(element, TriggerAction.KeyboardShortcut))
        {
            return false;
        }

        GetSession(element.Dispatcher).ToggleFromKeyboard(element);
        return true;
    }

    /// <summary>Registers the class handlers that turn keyboard input into tool tips.</summary>
    private static void RegisterKeyboardHandlers()
    {
        EventManager.RegisterClassHandler(typeof(UIElement), Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(HandleGotKeyboardFocus), true);
        EventManager.RegisterClassHandler(typeof(UIElement), Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(HandleLostKeyboardFocus), true);
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.KeyDownEvent, new KeyEventHandler(HandleKeyDown));
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.KeyUpEvent, new KeyEventHandler(HandleKeyUp));
    }

    /// <summary>The part of the hover session that the keyboard drives.</summary>
    private sealed partial class HoverSession
    {
        /// <summary>Whether the keyboard opened the tool tip that is shown or pending.</summary>
        private bool _fromKeyboard;

        /// <summary>Gets a value that indicates whether a tool tip that the keyboard opened is shown.</summary>
        internal bool HasKeyboardToolTip => _fromKeyboard && _tooltip is not null;

        /// <summary>Closes the tool tip that the keyboard opened, or cancels the one that is pending.</summary>
        internal void DismissKeyboard()
        {
            if (!_fromKeyboard)
            {
                return;
            }

            CancelTarget();
        }

        /// <summary>Shows the tool tip of the element that has the keyboard focus, after the initial delay or at once for the shortcut.</summary>
        /// <param name="element">The element.</param>
        /// <param name="shortcut">Whether the shortcut key asked for the tool tip, which shows it without delay.</param>
        internal void BeginFromKeyboard(UIElement element, bool shortcut)
        {
            var owner = FindWindow(element);
            if (owner is null || owner.NativeHost is not RPF.Presentation.IPopupWindowHost)
            {
                return;
            }

            // A tool tip that is shown or pending for the element already is not asked for again by the focus.
            if (!shortcut && _target is not null && _target.TryGetTarget(out var current) && ReferenceEquals(current, element))
            {
                return;
            }

            TrackOwner(owner);
            CancelTarget();
            _fromKeyboard = true;
            _target = new(element);
            ObserveSources(element);
            if (shortcut)
            {
                _waitingToShow = true;
                Show();
                return;
            }

            BeginHover(element);
        }

        /// <summary>Closes the tool tip of an element when it is shown, and shows it at once otherwise.</summary>
        /// <param name="element">The element that has the keyboard focus.</param>
        internal void ToggleFromKeyboard(UIElement element)
        {
            if (_tooltip is not null && _target is not null && _target.TryGetTarget(out var current) && ReferenceEquals(current, element))
            {
                CancelTarget();
                return;
            }

            BeginFromKeyboard(element, shortcut: true);
        }

        /// <summary>Finds the window that holds an element.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The window, or null when the element is not in a window.</returns>
        private static Window FindWindow(UIElement element)
        {
            for (Visual current = element; current is not null; current = current.ParentVisual)
            {
                if (current is Window window)
                {
                    return window;
                }
            }

            return null;
        }
    }
}
