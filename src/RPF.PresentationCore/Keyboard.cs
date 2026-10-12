// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Tracks keyboard focus on the current UI thread.</summary>
public static class Keyboard
{
    /// <summary>Stores the focused element for each UI thread.</summary>
    [ThreadStatic]
    private static UIElement? _focusedElement;

    /// <summary>Stores the most recent modifiers delivered on each UI thread.</summary>
    [ThreadStatic]
    private static ModifierKeys _modifiers;

    /// <summary>Gets the element with keyboard focus.</summary>
    public static UIElement? FocusedElement => _focusedElement;

    /// <summary>Gets the modifiers held during the latest keyboard input.</summary>
    public static ModifierKeys Modifiers => _modifiers;

    /// <summary>Moves keyboard focus to an element, or clears focus.</summary>
    /// <param name="element">The new focused element.</param>
    /// <returns>The focused element after the request.</returns>
    public static UIElement? Focus(UIElement? element)
    {
        element?.VerifyAccess();
        _focusedElement?.VerifyAccess();
        if (element is not null && !CanFocus(element))
        {
            return _focusedElement;
        }

        if (ReferenceEquals(_focusedElement, element))
        {
            return _focusedElement;
        }

        var previous = _focusedElement;
        _focusedElement = element;
        NotifyFocus(previous, false);
        NotifyFocus(element, true);
        return _focusedElement;
    }

    /// <summary>Updates the modifiers before delivering input.</summary>
    /// <param name="modifiers">The current input modifiers.</param>
    internal static void UpdateModifiers(ModifierKeys modifiers) => _modifiers = modifiers;

    /// <summary>Checks focus eligibility through enabled visual ancestors.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether it can receive keyboard focus.</returns>
    private static bool CanFocus(UIElement element)
    {
        if (!element.Focusable)
        {
            return false;
        }

        for (Media.Visual? current = element; current is not null; current = current.VisualParent)
        {
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Updates the element and delivers a focus notification.</summary>
    /// <param name="element">The affected element.</param>
    /// <param name="focused">The new focus state.</param>
    private static void NotifyFocus(UIElement? element, bool focused)
    {
        if (element is null)
        {
            return;
        }

        element.SetValue(UIElement.IsKeyboardFocusedProperty, focused);
        element.RaiseEvent(new(focused ? UIElement.GotKeyboardFocusEvent : UIElement.LostKeyboardFocusEvent));
        element.InvalidateVisual();
    }
}
