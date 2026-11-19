// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Provides the pointer, keyboard and state members that content elements share with visual elements.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
public partial class ContentElement
{
#nullable disable annotations
    /// <summary>Identifies the tunneling keyboard press event.</summary>
    public static readonly RoutedEvent PreviewKeyDownEvent = Input.Keyboard.PreviewKeyDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling keyboard release event.</summary>
    public static readonly RoutedEvent PreviewKeyUpEvent = Input.Keyboard.PreviewKeyUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling committed-text event.</summary>
    public static readonly RoutedEvent PreviewTextInputEvent = UIElement.PreviewTextInputEvent;

    /// <summary>Identifies the tunneling keyboard-focus acquisition event.</summary>
    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent = Input.Keyboard.PreviewGotKeyboardFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling keyboard-focus loss event.</summary>
    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent = Input.Keyboard.PreviewLostKeyboardFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling left button press event.</summary>
    public static readonly RoutedEvent MouseLeftButtonDownEvent = UIElement.MouseLeftButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling left button release event.</summary>
    public static readonly RoutedEvent MouseLeftButtonUpEvent = UIElement.MouseLeftButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling left button press event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonDownEvent = UIElement.PreviewMouseLeftButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling left button release event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonUpEvent = UIElement.PreviewMouseLeftButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling right button press event.</summary>
    public static readonly RoutedEvent MouseRightButtonDownEvent = UIElement.MouseRightButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling right button release event.</summary>
    public static readonly RoutedEvent MouseRightButtonUpEvent = UIElement.MouseRightButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling right button press event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonDownEvent = UIElement.PreviewMouseRightButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling right button release event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonUpEvent = UIElement.PreviewMouseRightButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling mouse move event.</summary>
    public static readonly RoutedEvent MouseMoveEvent = Input.Mouse.MouseMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling mouse move event.</summary>
    public static readonly RoutedEvent PreviewMouseMoveEvent = Input.Mouse.PreviewMouseMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the direct event raised when the pointer enters the content.</summary>
    public static readonly RoutedEvent MouseEnterEvent = Input.Mouse.MouseEnterEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the direct event raised when the pointer leaves the content.</summary>
    public static readonly RoutedEvent MouseLeaveEvent = Input.Mouse.MouseLeaveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling event raised when the content gains mouse capture.</summary>
    public static readonly RoutedEvent GotMouseCaptureEvent = Input.Mouse.GotMouseCaptureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling event raised when the content loses mouse capture.</summary>
    public static readonly RoutedEvent LostMouseCaptureEvent = Input.Mouse.LostMouseCaptureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the read-only keyboard focus within state.</summary>
    public static readonly DependencyProperty IsKeyboardFocusWithinProperty;

    /// <summary>Identifies the read-only direct mouse-over state.</summary>
    public static readonly DependencyProperty IsMouseDirectlyOverProperty;

    /// <summary>Identifies the read-only mouse-over state.</summary>
    public static readonly DependencyProperty IsMouseOverProperty;

    /// <summary>Identifies the read-only mouse capture state.</summary>
    public static readonly DependencyProperty IsMouseCapturedProperty;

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

    /// <summary>Occurs before this content acquires keyboard focus.</summary>
    public event KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus
    {
        add => AddHandler(PreviewGotKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewGotKeyboardFocusEvent, value);
    }

    /// <summary>Occurs before this content loses keyboard focus.</summary>
    public event KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus
    {
        add => AddHandler(PreviewLostKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewLostKeyboardFocusEvent, value);
    }

    /// <summary>Occurs when the left mouse button is pressed over this content.</summary>
    public event MouseButtonEventHandler MouseLeftButtonDown
    {
        add => AddHandler(MouseLeftButtonDownEvent, value);
        remove => RemoveHandler(MouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs when the left mouse button is released over this content.</summary>
    public event MouseButtonEventHandler MouseLeftButtonUp
    {
        add => AddHandler(MouseLeftButtonUpEvent, value);
        remove => RemoveHandler(MouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs before the left mouse button is pressed over this content.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonDown
    {
        add => AddHandler(PreviewMouseLeftButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs before the left mouse button is released over this content.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonUp
    {
        add => AddHandler(PreviewMouseLeftButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs when the right mouse button is pressed over this content.</summary>
    public event MouseButtonEventHandler MouseRightButtonDown
    {
        add => AddHandler(MouseRightButtonDownEvent, value);
        remove => RemoveHandler(MouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs when the right mouse button is released over this content.</summary>
    public event MouseButtonEventHandler MouseRightButtonUp
    {
        add => AddHandler(MouseRightButtonUpEvent, value);
        remove => RemoveHandler(MouseRightButtonUpEvent, value);
    }

    /// <summary>Occurs before the right mouse button is pressed over this content.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonDown
    {
        add => AddHandler(PreviewMouseRightButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs before the right mouse button is released over this content.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonUp
    {
        add => AddHandler(PreviewMouseRightButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonUpEvent, value);
    }

    /// <summary>Occurs when the mouse moves over this content.</summary>
    public event MouseEventHandler MouseMove
    {
        add => AddHandler(MouseMoveEvent, value);
        remove => RemoveHandler(MouseMoveEvent, value);
    }

    /// <summary>Occurs before the mouse moves over this content.</summary>
    public event MouseEventHandler PreviewMouseMove
    {
        add => AddHandler(PreviewMouseMoveEvent, value);
        remove => RemoveHandler(PreviewMouseMoveEvent, value);
    }

    /// <summary>Occurs when the pointer enters this content.</summary>
    public event MouseEventHandler MouseEnter
    {
        add => AddHandler(MouseEnterEvent, value);
        remove => RemoveHandler(MouseEnterEvent, value);
    }

    /// <summary>Occurs when the pointer leaves this content.</summary>
    public event MouseEventHandler MouseLeave
    {
        add => AddHandler(MouseLeaveEvent, value);
        remove => RemoveHandler(MouseLeaveEvent, value);
    }

    /// <summary>Occurs when this content gains mouse capture.</summary>
    public event MouseEventHandler GotMouseCapture
    {
        add => AddHandler(GotMouseCaptureEvent, value);
        remove => RemoveHandler(GotMouseCaptureEvent, value);
    }

    /// <summary>Occurs when this content loses mouse capture.</summary>
    public event MouseEventHandler LostMouseCapture
    {
        add => AddHandler(LostMouseCaptureEvent, value);
        remove => RemoveHandler(LostMouseCaptureEvent, value);
    }

    /// <summary>Gets whether this content or one of its descendants has keyboard focus.</summary>
    public bool IsKeyboardFocusWithin => (bool)GetValue(IsKeyboardFocusWithinProperty);

    /// <summary>Gets whether the pointer is directly over this content.</summary>
    public bool IsMouseDirectlyOver => (bool)GetValue(IsMouseDirectlyOverProperty);

    /// <summary>Gets whether the pointer is over this content.</summary>
    public bool IsMouseOver => (bool)GetValue(IsMouseOverProperty);

    /// <summary>Gets whether this content has captured the mouse.</summary>
    public bool IsMouseCaptured => (bool)GetValue(IsMouseCapturedProperty);

    /// <summary>Captures the mouse to this content.</summary>
    /// <returns>Whether the capture was applied.</returns>
    public bool CaptureMouse() => Input.Mouse.Capture(this);

    /// <summary>Releases any mouse capture.</summary>
    public void ReleaseMouseCapture() => Input.Mouse.Capture(null);

    /// <summary>Publishes the direct mouse-over state of this content.</summary>
    /// <param name="value">Whether the pointer is directly over this content.</param>
    internal void SetMouseDirectlyOver(bool value) => SetDerivedReadOnlyBoolean(UIElement.IsMouseDirectlyOverPropertyKey, _ => value);

    /// <summary>Publishes the mouse-over state of this content.</summary>
    /// <param name="value">Whether the pointer is over this content or content inside it.</param>
    internal void SetMouseOver(bool value) => SetDerivedReadOnlyBoolean(UIElement.IsMouseOverPropertyKey, _ => value);

    /// <summary>Publishes the mouse capture state of this content.</summary>
    /// <param name="value">Whether this content has captured the mouse.</param>
    internal void SetMouseCaptured(bool value) => SetDerivedReadOnlyBoolean(UIElement.IsMouseCapturedPropertyKey, _ => value);

    /// <summary>Publishes whether the mouse is captured by this content or by an element inside it.</summary>
    /// <param name="value">Whether the capture is within this content.</param>
    internal void SetMouseCaptureWithin(bool value) => SetDerivedReadOnlyBoolean(UIElement.IsMouseCaptureWithinPropertyKey, _ => value);
#nullable restore annotations
}
