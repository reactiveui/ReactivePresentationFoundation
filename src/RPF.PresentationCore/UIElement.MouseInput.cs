// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the mouse button and motion events of an element.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom mouse delegates that must keep their canonical names.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom mouse delegates that must keep their canonical names.")]
public partial class UIElement
{
    /// <summary>Identifies the bubbling left button press event.</summary>
    public static readonly RoutedEvent MouseLeftButtonDownEvent = EventManager.RegisterRoutedEvent(
        nameof(MouseLeftButtonDown),
        RoutingStrategy.Bubble,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the bubbling left button release event.</summary>
    public static readonly RoutedEvent MouseLeftButtonUpEvent = EventManager.RegisterRoutedEvent(
        nameof(MouseLeftButtonUp),
        RoutingStrategy.Bubble,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the tunneling left button press event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonDownEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewMouseLeftButtonDown),
        RoutingStrategy.Tunnel,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the tunneling left button release event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonUpEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewMouseLeftButtonUp),
        RoutingStrategy.Tunnel,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Occurs when a mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler MouseDown
    {
        add => AddHandler(Input.Mouse.MouseDownEvent, value);
        remove => RemoveHandler(Input.Mouse.MouseDownEvent, value);
    }

    /// <summary>Occurs when a mouse button is released over this element.</summary>
    public event MouseButtonEventHandler MouseUp
    {
        add => AddHandler(Input.Mouse.MouseUpEvent, value);
        remove => RemoveHandler(Input.Mouse.MouseUpEvent, value);
    }

    /// <summary>Occurs when the mouse moves over this element.</summary>
    public event MouseEventHandler MouseMove
    {
        add => AddHandler(Input.Mouse.MouseMoveEvent, value);
        remove => RemoveHandler(Input.Mouse.MouseMoveEvent, value);
    }

    /// <summary>Occurs before a mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseDown
    {
        add => AddHandler(Input.Mouse.PreviewMouseDownEvent, value);
        remove => RemoveHandler(Input.Mouse.PreviewMouseDownEvent, value);
    }

    /// <summary>Occurs before a mouse button is released over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseUp
    {
        add => AddHandler(Input.Mouse.PreviewMouseUpEvent, value);
        remove => RemoveHandler(Input.Mouse.PreviewMouseUpEvent, value);
    }

    /// <summary>Occurs before the mouse moves over this element.</summary>
    public event MouseEventHandler PreviewMouseMove
    {
        add => AddHandler(Input.Mouse.PreviewMouseMoveEvent, value);
        remove => RemoveHandler(Input.Mouse.PreviewMouseMoveEvent, value);
    }

    /// <summary>Occurs when the left mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler MouseLeftButtonDown
    {
        add => AddHandler(MouseLeftButtonDownEvent, value);
        remove => RemoveHandler(MouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs when the left mouse button is released over this element.</summary>
    public event MouseButtonEventHandler MouseLeftButtonUp
    {
        add => AddHandler(MouseLeftButtonUpEvent, value);
        remove => RemoveHandler(MouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs before the left mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonDown
    {
        add => AddHandler(PreviewMouseLeftButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs before the left mouse button is released over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonUp
    {
        add => AddHandler(PreviewMouseLeftButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs when the pointer enters this element.</summary>
    public event MouseEventHandler MouseEnter
    {
        add => AddHandler(Input.Mouse.MouseEnterEvent, value);
        remove => RemoveHandler(Input.Mouse.MouseEnterEvent, value);
    }

    /// <summary>Occurs when the pointer leaves this element.</summary>
    public event MouseEventHandler MouseLeave
    {
        add => AddHandler(Input.Mouse.MouseLeaveEvent, value);
        remove => RemoveHandler(Input.Mouse.MouseLeaveEvent, value);
    }

    /// <summary>Occurs when this element gains mouse capture.</summary>
    public event MouseEventHandler GotMouseCapture
    {
        add => AddHandler(Input.Mouse.GotMouseCaptureEvent, value);
        remove => RemoveHandler(Input.Mouse.GotMouseCaptureEvent, value);
    }

    /// <summary>Occurs when this element loses mouse capture.</summary>
    public event MouseEventHandler LostMouseCapture
    {
        add => AddHandler(Input.Mouse.LostMouseCaptureEvent, value);
        remove => RemoveHandler(Input.Mouse.LostMouseCaptureEvent, value);
    }

    /// <summary>Occurs when the mouse moves over this element and the cursor for the position is requested.</summary>
    public event QueryCursorEventHandler QueryCursor
    {
        add => AddHandler(Input.Mouse.QueryCursorEvent, value);
        remove => RemoveHandler(Input.Mouse.QueryCursorEvent, value);
    }

    /// <summary>Raises the left button press or release events for a pointer transition on this element.</summary>
    /// <param name="position">The element-local pointer position.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    internal void RaiseLeftButtonTransition(Point position, bool pressed)
    {
        var mouse = Input.Mouse.PrimaryDevice;
        mouse.RecordPointer(this, position);
        var state = pressed ? MouseButtonState.Pressed : MouseButtonState.Released;
        mouse.SetButtonState(MouseButton.Left, state);
        var timestamp = Environment.TickCount;
        var previewRoute = pressed ? Input.Mouse.PreviewMouseDownEvent : Input.Mouse.PreviewMouseUpEvent;
        var previewLeftRoute = pressed ? PreviewMouseLeftButtonDownEvent : PreviewMouseLeftButtonUpEvent;
        var bubbleRoute = pressed ? Input.Mouse.MouseDownEvent : Input.Mouse.MouseUpEvent;
        var bubbleLeftRoute = pressed ? MouseLeftButtonDownEvent : MouseLeftButtonUpEvent;

        var preview = CreateButtonArgs(mouse, timestamp, previewRoute, false);
        RaiseEvent(preview);
        var previewLeft = CreateButtonArgs(mouse, timestamp, previewLeftRoute, preview.Handled);
        RaiseEvent(previewLeft);
        var bubble = CreateButtonArgs(mouse, timestamp, bubbleRoute, previewLeft.Handled);
        RaiseEvent(bubble);
        RaiseEvent(CreateButtonArgs(mouse, timestamp, bubbleLeftRoute, bubble.Handled));
    }

    /// <summary>Raises the mouse move events for a pointer motion over this element.</summary>
    /// <param name="position">The element-local pointer position.</param>
    internal void RaiseMouseMove(Point position)
    {
        var mouse = Input.Mouse.PrimaryDevice;
        mouse.RecordPointer(this, position);
        var timestamp = Environment.TickCount;
        var preview = new MouseEventArgs(mouse, timestamp) { RoutedEvent = Input.Mouse.PreviewMouseMoveEvent };
        RaiseEvent(preview);
        var bubble = new MouseEventArgs(mouse, timestamp) { RoutedEvent = Input.Mouse.MouseMoveEvent, Handled = preview.Handled };
        RaiseEvent(bubble);
        var query = new QueryCursorEventArgs(mouse, timestamp) { RoutedEvent = Input.Mouse.QueryCursorEvent, Handled = bubble.Handled };
        RaiseEvent(query);
        _ = query.Handled && query.Cursor is not null && mouse.SetCursor(query.Cursor);
    }

    /// <summary>Creates the event data for one button route stage.</summary>
    /// <param name="mouse">The mouse that produced the transition.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="routedEvent">The routed event for this stage.</param>
    /// <param name="handled">Whether an earlier stage handled the transition.</param>
    /// <returns>The event data for the stage.</returns>
    private static MouseButtonEventArgs CreateButtonArgs(MouseDevice mouse, int timestamp, RoutedEvent routedEvent, bool handled)
    {
        var args = new MouseButtonEventArgs(mouse, timestamp, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Handled = handled,
        };
        args.ClickCount = 1;
        return args;
    }
}

#nullable restore annotations
