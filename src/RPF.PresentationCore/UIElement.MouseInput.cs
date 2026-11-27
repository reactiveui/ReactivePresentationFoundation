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

    /// <summary>Identifies the bubbling right button press event.</summary>
    public static readonly RoutedEvent MouseRightButtonDownEvent = EventManager.RegisterRoutedEvent(
        nameof(MouseRightButtonDown),
        RoutingStrategy.Bubble,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the bubbling right button release event.</summary>
    public static readonly RoutedEvent MouseRightButtonUpEvent = EventManager.RegisterRoutedEvent(
        nameof(MouseRightButtonUp),
        RoutingStrategy.Bubble,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the tunneling right button press event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonDownEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewMouseRightButtonDown),
        RoutingStrategy.Tunnel,
        typeof(MouseButtonEventHandler),
        typeof(UIElement));

    /// <summary>Identifies the tunneling right button release event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonUpEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewMouseRightButtonUp),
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

    /// <summary>Occurs when the right mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler MouseRightButtonDown
    {
        add => AddHandler(MouseRightButtonDownEvent, value);
        remove => RemoveHandler(MouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs when the right mouse button is released over this element.</summary>
    public event MouseButtonEventHandler MouseRightButtonUp
    {
        add => AddHandler(MouseRightButtonUpEvent, value);
        remove => RemoveHandler(MouseRightButtonUpEvent, value);
    }

    /// <summary>Occurs before the right mouse button is pressed over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonDown
    {
        add => AddHandler(PreviewMouseRightButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs before the right mouse button is released over this element.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonUp
    {
        add => AddHandler(PreviewMouseRightButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonUpEvent, value);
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

    /// <summary>Raises the mouse move events for a pointer motion, on the element the route names.</summary>
    /// <param name="route">The route of the pointer.</param>
    internal static void RaiseMouseMove(in PointerRoute route)
    {
        var mouse = Input.Mouse.PrimaryDevice;
        mouse.RecordPointer(route.Target, route.Over, route.Host, route.HostPosition, route.PhysicallyOver);
        var timestamp = Environment.TickCount;
        var preview = new MouseEventArgs(mouse, timestamp, Input.StylusPromotion.Current) { RoutedEvent = Input.Mouse.PreviewMouseMoveEvent };
        route.Target.RaiseEvent(preview);
        var bubble = new MouseEventArgs(mouse, timestamp, Input.StylusPromotion.Current) { RoutedEvent = Input.Mouse.MouseMoveEvent, Handled = preview.Handled };
        route.Target.RaiseEvent(bubble);
        _ = mouse.QueryCursorOver(route.Target);
    }

    /// <summary>Raises the button press or release events for a pointer transition on this element.</summary>
    /// <param name="button">The button that changed.</param>
    /// <param name="position">The element-local pointer position.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    internal void RaiseButtonTransition(MouseButton button, Point position, bool pressed)
    {
        var mouse = Input.Mouse.PrimaryDevice;
        var route = ResolvePointerRoute(position);
        mouse.RecordPointer(route.Target, route.Over, route.Host, route.HostPosition, route.PhysicallyOver);
        mouse.SetButtonState(button, pressed ? MouseButtonState.Pressed : MouseButtonState.Released);
        var timestamp = Environment.TickCount;
        var clickCount = Input.MouseClickTracker.Register(button, position, timestamp, pressed);
        RaiseOutsideCapturedElement(mouse, timestamp, button, pressed, route.PhysicallyOver);
        var preview = CreateButtonArgs(mouse, timestamp, button, pressed ? Input.Mouse.PreviewMouseDownEvent : Input.Mouse.PreviewMouseUpEvent, false, clickCount);
        StageInput(preview, route.Target);
        var handled = preview.Handled;
        var previewButton = PreviewButtonEvent(button, pressed);
        if (previewButton is not null)
        {
            var previewButtonArgs = CreateButtonArgs(mouse, timestamp, button, previewButton, handled, clickCount);
            StageInput(previewButtonArgs, route.Target);
            handled = previewButtonArgs.Handled;
        }

        var bubble = CreateButtonArgs(mouse, timestamp, button, pressed ? Input.Mouse.MouseDownEvent : Input.Mouse.MouseUpEvent, handled, clickCount);
        StageInput(bubble, route.Target);
        handled = bubble.Handled;
        var bubbleButton = BubbleButtonEvent(button, pressed);
        if (bubbleButton is null)
        {
            return;
        }

        StageInput(CreateButtonArgs(mouse, timestamp, button, bubbleButton, handled, clickCount), route.Target);
    }

    /// <summary>Raises the mouse move events for a pointer motion over this element.</summary>
    /// <param name="position">The element-local pointer position.</param>
    internal void RaiseMouseMove(Point position) => RaiseMouseMove(new PointerRoute(this, this, this, position));

    /// <summary>Handles a mouse button press over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a mouse button release over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a left mouse button press over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a left mouse button release over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a right mouse button press over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a right mouse button release over this element, before the bubbling route.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a mouse button press over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a mouse button release over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a left mouse button press over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a left mouse button release over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a right mouse button press over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles a right mouse button release over this element.</summary>
    /// <param name="e">The mouse button event.</param>
    protected virtual void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
    }

    /// <summary>Handles tunneling mouse movement before the element's bubbling move.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnPreviewMouseMove(MouseEventArgs e)
    {
    }

    /// <summary>Handles mouse movement over this element.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnMouseMove(MouseEventArgs e)
    {
    }

    /// <summary>Handles the pointer entering this element.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnMouseEnter(MouseEventArgs e)
    {
    }

    /// <summary>Handles the pointer leaving this element.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnMouseLeave(MouseEventArgs e)
    {
    }

    /// <summary>Handles this element gaining mouse capture.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnGotMouseCapture(MouseEventArgs e)
    {
    }

    /// <summary>Handles this element losing mouse capture.</summary>
    /// <param name="e">The mouse event.</param>
    protected virtual void OnLostMouseCapture(MouseEventArgs e)
    {
    }

    /// <summary>Handles a request for the cursor over this element.</summary>
    /// <param name="e">The cursor query.</param>
    protected virtual void OnQueryCursor(QueryCursorEventArgs e)
    {
    }

    /// <summary>Raises the tunneling event for a button pressed or released outside the captured element, on the capture element, before the press or release itself.</summary>
    /// <param name="mouse">The mouse that produced the transition.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="button">The button that changed.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <param name="physicallyOver">Whether the pointer is over the element that receives the transition.</param>
    private static void RaiseOutsideCapturedElement(MouseDevice mouse, int timestamp, MouseButton button, bool pressed, bool physicallyOver)
    {
        if (physicallyOver || mouse.Captured is not { } captured)
        {
            return;
        }

        var routedEvent = pressed ? Input.Mouse.PreviewMouseDownOutsideCapturedElementEvent : Input.Mouse.PreviewMouseUpOutsideCapturedElementEvent;
        StageInput(CreateButtonArgs(mouse, timestamp, button, routedEvent, false, 0), captured);
    }

    /// <summary>Creates the event data for one button route stage.</summary>
    /// <param name="mouse">The mouse that produced the transition.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="button">The button that changed.</param>
    /// <param name="routedEvent">The routed event for this stage.</param>
    /// <param name="handled">Whether an earlier stage handled the transition.</param>
    /// <param name="clickCount">The consecutive click count of the transition.</param>
    /// <returns>The event data for the stage.</returns>
    private static MouseButtonEventArgs CreateButtonArgs(MouseDevice mouse, int timestamp, MouseButton button, RoutedEvent routedEvent, bool handled, int clickCount)
    {
        var args = new MouseButtonEventArgs(mouse, timestamp, button, Input.StylusPromotion.Current)
        {
            RoutedEvent = routedEvent,
            Handled = handled,
        };
        args.ClickCount = clickCount;
        return args;
    }

    /// <summary>Stages mouse input from a source element through the input manager, so that the monitors of the input pipeline see it before and after it is routed.</summary>
    /// <param name="e">The input.</param>
    /// <param name="source">The element the input comes from.</param>
    private static void StageInput(InputEventArgs e, IInputElement source)
    {
        e.Source = source;
        _ = InputManager.Current.ProcessInput(e);
    }

    /// <summary>Gets the tunneling event for a button, or null when the button has no button-specific event.</summary>
    /// <param name="button">The button.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <returns>The tunneling button event, or null.</returns>
    private static RoutedEvent PreviewButtonEvent(MouseButton button, bool pressed) => button switch
    {
        MouseButton.Left => pressed ? PreviewMouseLeftButtonDownEvent : PreviewMouseLeftButtonUpEvent,
        MouseButton.Right => pressed ? PreviewMouseRightButtonDownEvent : PreviewMouseRightButtonUpEvent,
        _ => null,
    };

    /// <summary>Gets the bubbling event for a button, or null when the button has no button-specific event.</summary>
    /// <param name="button">The button.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <returns>The bubbling button event, or null.</returns>
    private static RoutedEvent BubbleButtonEvent(MouseButton button, bool pressed) => button switch
    {
        MouseButton.Left => pressed ? MouseLeftButtonDownEvent : MouseLeftButtonUpEvent,
        MouseButton.Right => pressed ? MouseRightButtonDownEvent : MouseRightButtonUpEvent,
        _ => null,
    };

    /// <summary>Invokes the pointer hook matching a mouse or cursor routed event.</summary>
    /// <param name="e">The routed event.</param>
    /// <returns>Whether the event is a pointer event.</returns>
    private bool InvokePointerInputHook(RoutedEventArgs e) => e switch
    {
        MouseButtonEventArgs button => InvokeButtonHook(button),
        QueryCursorEventArgs cursor when ReferenceEquals(e.RoutedEvent, Input.Mouse.QueryCursorEvent) => InvokeQueryCursorHook(cursor),
        MouseEventArgs mouse => InvokeMouseHook(mouse),
        _ => false,
    };

    /// <summary>Invokes the cursor query hook.</summary>
    /// <param name="e">The cursor query.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeQueryCursorHook(QueryCursorEventArgs e)
    {
        OnQueryCursor(e);
        return true;
    }

    /// <summary>Invokes the mouse button hook matching the routed-event identity.</summary>
    /// <param name="e">The mouse button event.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeButtonHook(MouseButtonEventArgs e)
    {
        var routed = e.RoutedEvent;
        if (ReferenceEquals(routed, Input.Mouse.PreviewMouseDownEvent))
        {
            OnPreviewMouseDown(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.PreviewMouseUpEvent))
        {
            OnPreviewMouseUp(e);
        }
        else if (ReferenceEquals(routed, PreviewMouseLeftButtonDownEvent) || ReferenceEquals(routed, PreviewMouseLeftButtonUpEvent)
            || ReferenceEquals(routed, PreviewMouseRightButtonDownEvent) || ReferenceEquals(routed, PreviewMouseRightButtonUpEvent))
        {
            InvokePreviewButtonHook(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.MouseDownEvent))
        {
            OnMouseDown(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.MouseUpEvent))
        {
            OnMouseUp(e);
        }
        else
        {
            InvokeBubbleButtonHook(e);
        }

        return true;
    }

    /// <summary>Invokes the tunneling button-specific hook matching the routed-event identity.</summary>
    /// <param name="e">The mouse button event.</param>
    private void InvokePreviewButtonHook(MouseButtonEventArgs e)
    {
        var routed = e.RoutedEvent;
        if (ReferenceEquals(routed, PreviewMouseLeftButtonDownEvent))
        {
            OnPreviewMouseLeftButtonDown(e);
        }
        else if (ReferenceEquals(routed, PreviewMouseLeftButtonUpEvent))
        {
            OnPreviewMouseLeftButtonUp(e);
        }
        else if (ReferenceEquals(routed, PreviewMouseRightButtonDownEvent))
        {
            OnPreviewMouseRightButtonDown(e);
        }
        else
        {
            OnPreviewMouseRightButtonUp(e);
        }
    }

    /// <summary>Invokes the bubbling button-specific hook matching the routed-event identity.</summary>
    /// <param name="e">The mouse button event.</param>
    private void InvokeBubbleButtonHook(MouseButtonEventArgs e)
    {
        var routed = e.RoutedEvent;
        if (ReferenceEquals(routed, MouseLeftButtonDownEvent))
        {
            OnMouseLeftButtonDown(e);
        }
        else if (ReferenceEquals(routed, MouseLeftButtonUpEvent))
        {
            OnMouseLeftButtonUp(e);
        }
        else if (ReferenceEquals(routed, MouseRightButtonDownEvent))
        {
            OnMouseRightButtonDown(e);
        }
        else if (ReferenceEquals(routed, MouseRightButtonUpEvent))
        {
            OnMouseRightButtonUp(e);
        }
    }

    /// <summary>Invokes the pointer movement, hover and capture hook matching the routed-event identity.</summary>
    /// <param name="e">The mouse event.</param>
    /// <returns>Whether the event was dispatched.</returns>
    private bool InvokeMouseHook(MouseEventArgs e)
    {
        var routed = e.RoutedEvent;
        if (ReferenceEquals(routed, Input.Mouse.PreviewMouseMoveEvent))
        {
            OnPreviewMouseMove(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.MouseMoveEvent))
        {
            OnMouseMove(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.MouseEnterEvent))
        {
            OnMouseEnter(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.MouseLeaveEvent))
        {
            OnMouseLeave(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.GotMouseCaptureEvent))
        {
            OnGotMouseCapture(e);
        }
        else if (ReferenceEquals(routed, Input.Mouse.LostMouseCaptureEvent))
        {
            OnLostMouseCapture(e);
        }

        return true;
    }
}

#nullable restore annotations
