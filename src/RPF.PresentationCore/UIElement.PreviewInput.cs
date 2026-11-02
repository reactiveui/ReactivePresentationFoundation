// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the tunneling keyboard, text and keyboard-focus events of an element.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
public partial class UIElement
{
    /// <summary>Identifies the tunneling keyboard press event.</summary>
    public static readonly RoutedEvent PreviewKeyDownEvent = Input.Keyboard.PreviewKeyDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling keyboard release event.</summary>
    public static readonly RoutedEvent PreviewKeyUpEvent = Input.Keyboard.PreviewKeyUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling keyboard-focus acquisition event.</summary>
    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent = Input.Keyboard.PreviewGotKeyboardFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling keyboard-focus loss event.</summary>
    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent = Input.Keyboard.PreviewLostKeyboardFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the tunneling committed-text event, which is shared with the text composition manager.</summary>
    public static readonly RoutedEvent PreviewTextInputEvent;

    /// <summary>Occurs before a physical key is pressed.</summary>
    public event KeyEventHandler PreviewKeyDown
    {
        add => AddHandler(PreviewKeyDownEvent, value);
        remove => RemoveHandler(PreviewKeyDownEvent, value);
    }

    /// <summary>Occurs before a physical key is released.</summary>
    public event KeyEventHandler PreviewKeyUp
    {
        add => AddHandler(PreviewKeyUpEvent, value);
        remove => RemoveHandler(PreviewKeyUpEvent, value);
    }

    /// <summary>Occurs before text is committed.</summary>
    public event TextCompositionEventHandler PreviewTextInput
    {
        add => AddHandler(PreviewTextInputEvent, value);
        remove => RemoveHandler(PreviewTextInputEvent, value);
    }

    /// <summary>Occurs before this element gains keyboard focus.</summary>
    public event KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus
    {
        add => AddHandler(PreviewGotKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewGotKeyboardFocusEvent, value);
    }

    /// <summary>Occurs before this element loses keyboard focus.</summary>
    public event KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus
    {
        add => AddHandler(PreviewLostKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewLostKeyboardFocusEvent, value);
    }

    /// <summary>Handles a physical key press before the element's bubbling route.</summary>
    /// <param name="e">The key event.</param>
    protected virtual void OnPreviewKeyDown(KeyEventArgs e)
    {
    }

    /// <summary>Handles a physical key release before the element's bubbling route.</summary>
    /// <param name="e">The key event.</param>
    protected virtual void OnPreviewKeyUp(KeyEventArgs e)
    {
    }

    /// <summary>Handles committed text before the element's bubbling route.</summary>
    /// <param name="e">The text event.</param>
    protected virtual void OnPreviewTextInput(TextCompositionEventArgs e)
    {
    }

    /// <summary>Handles this element acquiring keyboard focus before the focus is announced.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Handles this element losing keyboard focus before the loss is announced.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnPreviewLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Determines whether a routed event is a physical key event.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether the event is a key press or release, tunneling or bubbling.</returns>
    private static bool IsKeyRoute(RoutedEvent routedEvent) =>
        ReferenceEquals(routedEvent, KeyDownEvent)
        || ReferenceEquals(routedEvent, KeyUpEvent)
        || ReferenceEquals(routedEvent, PreviewKeyDownEvent)
        || ReferenceEquals(routedEvent, PreviewKeyUpEvent);

    /// <summary>Invokes the keyboard, text and keyboard-focus hook matching the routed event.</summary>
    /// <param name="e">The routed event.</param>
    /// <returns>Whether the event is a keyboard event.</returns>
    private bool InvokeKeyboardInputHook(RoutedEventArgs e) => e switch
    {
        KeyEventArgs key => InvokeKeyHook(key),
        TextCompositionEventArgs text => InvokeTextHook(text),
        KeyboardFocusChangedEventArgs focus => InvokeKeyboardFocusHook(focus),
        _ => false,
    };

    /// <summary>Invokes the key hook matching the routed-event identity.</summary>
    /// <param name="key">The key event.</param>
    /// <returns>Whether the event matched a key hook.</returns>
    private bool InvokeKeyHook(KeyEventArgs key)
    {
        var routed = key.RoutedEvent;
        if (ReferenceEquals(routed, PreviewKeyDownEvent))
        {
            OnPreviewKeyDown(key);
        }
        else if (ReferenceEquals(routed, PreviewKeyUpEvent))
        {
            OnPreviewKeyUp(key);
        }
        else if (ReferenceEquals(routed, KeyDownEvent))
        {
            OnKeyDown(key);
        }
        else if (ReferenceEquals(routed, KeyUpEvent))
        {
            OnKeyUp(key);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Invokes the text hook matching the routed-event identity.</summary>
    /// <param name="text">The text event.</param>
    /// <returns>Whether the event matched a text hook.</returns>
    private bool InvokeTextHook(TextCompositionEventArgs text)
    {
        var routed = text.RoutedEvent;
        if (ReferenceEquals(routed, PreviewTextInputEvent))
        {
            OnPreviewTextInput(text);
        }
        else if (ReferenceEquals(routed, TextInputEvent))
        {
            OnTextInput(text);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Invokes the keyboard-focus hook matching the routed-event identity.</summary>
    /// <param name="focus">The keyboard-focus event.</param>
    /// <returns>Whether the event matched a keyboard-focus hook.</returns>
    private bool InvokeKeyboardFocusHook(KeyboardFocusChangedEventArgs focus)
    {
        var routed = focus.RoutedEvent;
        if (ReferenceEquals(routed, PreviewGotKeyboardFocusEvent))
        {
            OnPreviewGotKeyboardFocus(focus);
        }
        else if (ReferenceEquals(routed, PreviewLostKeyboardFocusEvent))
        {
            OnPreviewLostKeyboardFocus(focus);
        }
        else if (ReferenceEquals(routed, GotKeyboardFocusEvent))
        {
            OnGotKeyboardFocus(focus);
        }
        else if (ReferenceEquals(routed, LostKeyboardFocusEvent))
        {
            OnLostKeyboardFocus(focus);
        }
        else
        {
            return false;
        }

        return true;
    }
}

#nullable restore annotations
