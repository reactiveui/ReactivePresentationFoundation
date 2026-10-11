// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the primary mouse device and routed event identifiers for mouse input.</summary>
public static partial class Mouse
{
    /// <summary>The number of wheel units that correspond to one line of scrolling.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2311", Justification = "Preserves the canonical WPF literal constant for the wheel delta.")]
    public const int MouseWheelDeltaForOneLine = 120;

    /// <summary>Identifies the attached bubbling mouse wheel event.</summary>
#nullable disable annotations
    public static readonly RoutedEvent MouseWheelEvent = EventManager.RegisterRoutedEvent("MouseWheel", RoutingStrategy.Bubble, typeof(MouseWheelEventHandler), typeof(Mouse));

    /// <summary>Identifies the attached tunneling mouse wheel event.</summary>
    public static readonly RoutedEvent PreviewMouseWheelEvent = EventManager.RegisterRoutedEvent("PreviewMouseWheel", RoutingStrategy.Tunnel, typeof(MouseWheelEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling mouse button press event.</summary>
    public static readonly RoutedEvent MouseDownEvent = EventManager.RegisterRoutedEvent("MouseDown", RoutingStrategy.Bubble, typeof(MouseButtonEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling mouse button release event.</summary>
    public static readonly RoutedEvent MouseUpEvent = EventManager.RegisterRoutedEvent("MouseUp", RoutingStrategy.Bubble, typeof(MouseButtonEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling mouse move event.</summary>
    public static readonly RoutedEvent MouseMoveEvent = EventManager.RegisterRoutedEvent("MouseMove", RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Identifies the tunneling mouse button press event.</summary>
    public static readonly RoutedEvent PreviewMouseDownEvent = EventManager.RegisterRoutedEvent("PreviewMouseDown", RoutingStrategy.Tunnel, typeof(MouseButtonEventHandler), typeof(Mouse));

    /// <summary>Identifies the tunneling mouse button release event.</summary>
    public static readonly RoutedEvent PreviewMouseUpEvent = EventManager.RegisterRoutedEvent("PreviewMouseUp", RoutingStrategy.Tunnel, typeof(MouseButtonEventHandler), typeof(Mouse));

    /// <summary>Identifies the tunneling mouse move event.</summary>
    public static readonly RoutedEvent PreviewMouseMoveEvent = EventManager.RegisterRoutedEvent("PreviewMouseMove", RoutingStrategy.Tunnel, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling event raised when an element gains mouse capture.</summary>
    public static readonly RoutedEvent GotMouseCaptureEvent = EventManager.RegisterRoutedEvent("GotMouseCapture", RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling event raised when an element loses mouse capture.</summary>
    public static readonly RoutedEvent LostMouseCaptureEvent = EventManager.RegisterRoutedEvent("LostMouseCapture", RoutingStrategy.Bubble, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Identifies the bubbling event that asks for the cursor to show over an element.</summary>
    public static readonly RoutedEvent QueryCursorEvent = EventManager.RegisterRoutedEvent("QueryCursor", RoutingStrategy.Bubble, typeof(QueryCursorEventHandler), typeof(Mouse));

    /// <summary>Identifies the direct event raised on an element that the pointer enters.</summary>
    public static readonly RoutedEvent MouseEnterEvent = EventManager.RegisterRoutedEvent("MouseEnter", RoutingStrategy.Direct, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Identifies the direct event raised on an element that the pointer leaves.</summary>
    public static readonly RoutedEvent MouseLeaveEvent = EventManager.RegisterRoutedEvent("MouseLeave", RoutingStrategy.Direct, typeof(MouseEventHandler), typeof(Mouse));

    /// <summary>Stores the primary mouse device for the current thread.</summary>
    [ThreadStatic]
    private static MouseDevice _primaryDevice;
#nullable restore annotations

    /// <summary>Gets the primary mouse device for the current thread.</summary>
    public static MouseDevice PrimaryDevice => _primaryDevice ??= new PortableMouseDevice();

    /// <summary>Gets the element that captured the mouse.</summary>
    public static IInputElement Captured => PrimaryDevice.Captured;

    /// <summary>Gets the element directly under the pointer.</summary>
    public static IInputElement DirectlyOver => PrimaryDevice.DirectlyOver;

    /// <summary>Gets the left button state.</summary>
    public static MouseButtonState LeftButton => PrimaryDevice.LeftButton;

    /// <summary>Gets the middle button state.</summary>
    public static MouseButtonState MiddleButton => PrimaryDevice.MiddleButton;

    /// <summary>Gets the right button state.</summary>
    public static MouseButtonState RightButton => PrimaryDevice.RightButton;

    /// <summary>Gets the first extra button state.</summary>
    public static MouseButtonState XButton1 => PrimaryDevice.XButton1;

    /// <summary>Gets the second extra button state.</summary>
    public static MouseButtonState XButton2 => PrimaryDevice.XButton2;

    /// <summary>Gets or sets the cursor that overrides the cursors of elements.</summary>
    public static Cursor OverrideCursor
    {
        get => PrimaryDevice.OverrideCursor;
        set => PrimaryDevice.OverrideCursor = value;
    }

    /// <summary>Captures the mouse to an element.</summary>
    /// <param name="element">The element to capture the mouse to, or null to release the capture.</param>
    /// <returns>Whether the capture was applied.</returns>
    public static bool Capture(IInputElement? element) => PrimaryDevice.Capture(element);

    /// <summary>Captures the mouse to an element in the given mode.</summary>
    /// <param name="element">The element to capture the mouse to, or null to release the capture.</param>
    /// <param name="captureMode">The capture mode.</param>
    /// <returns>Whether the capture was applied.</returns>
    public static bool Capture(IInputElement? element, CaptureMode captureMode) => PrimaryDevice.Capture(element, captureMode);

    /// <summary>Gets the pointer position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    public static Point GetPosition(IInputElement relativeTo) => PrimaryDevice.GetPosition(relativeTo);

    /// <summary>Requests a cursor for the pointer.</summary>
    /// <param name="cursor">The cursor to show, or null to show the default cursor.</param>
    /// <returns>Whether the cursor request was recorded.</returns>
    public static bool SetCursor(Cursor cursor) => PrimaryDevice.SetCursor(cursor);

    /// <summary>Synchronizes the mouse state with the platform.</summary>
    public static void Synchronize() => PrimaryDevice.Synchronize();

    /// <summary>Applies the requested cursor to the pointer.</summary>
    public static void UpdateCursor() => PrimaryDevice.UpdateCursor();

    /// <summary>Adds a handler for the bubbling mouse button press event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler) => AddHandler(element, MouseDownEvent, handler);

    /// <summary>Removes a handler for the bubbling mouse button press event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler) => RemoveHandler(element, MouseDownEvent, handler);

    /// <summary>Adds a handler for the bubbling mouse button release event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler) => AddHandler(element, MouseUpEvent, handler);

    /// <summary>Removes a handler for the bubbling mouse button release event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler) => RemoveHandler(element, MouseUpEvent, handler);

    /// <summary>Adds a handler for the bubbling mouse move event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseMoveHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, MouseMoveEvent, handler);

    /// <summary>Removes a handler for the bubbling mouse move event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseMoveHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, MouseMoveEvent, handler);

    /// <summary>Adds a handler for the tunneling mouse button press event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler) => AddHandler(element, PreviewMouseDownEvent, handler);

    /// <summary>Removes a handler for the tunneling mouse button press event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseDownHandler(DependencyObject element, MouseButtonEventHandler handler) => RemoveHandler(element, PreviewMouseDownEvent, handler);

    /// <summary>Adds a handler for the tunneling mouse button release event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler) => AddHandler(element, PreviewMouseUpEvent, handler);

    /// <summary>Removes a handler for the tunneling mouse button release event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseUpHandler(DependencyObject element, MouseButtonEventHandler handler) => RemoveHandler(element, PreviewMouseUpEvent, handler);

    /// <summary>Adds a handler for the tunneling mouse move event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewMouseMoveHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, PreviewMouseMoveEvent, handler);

    /// <summary>Removes a handler for the tunneling mouse move event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewMouseMoveHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, PreviewMouseMoveEvent, handler);

    /// <summary>Adds a handler for the event raised when an element gains mouse capture.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddGotMouseCaptureHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, GotMouseCaptureEvent, handler);

    /// <summary>Removes a handler for the event raised when an element gains mouse capture.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveGotMouseCaptureHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, GotMouseCaptureEvent, handler);

    /// <summary>Adds a handler for the event raised when an element loses mouse capture.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddLostMouseCaptureHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, LostMouseCaptureEvent, handler);

    /// <summary>Removes a handler for the event raised when an element loses mouse capture.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveLostMouseCaptureHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, LostMouseCaptureEvent, handler);

    /// <summary>Adds a handler for the request for the cursor over an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddQueryCursorHandler(DependencyObject element, QueryCursorEventHandler handler) => AddHandler(element, QueryCursorEvent, handler);

    /// <summary>Removes a handler for the request for the cursor over an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveQueryCursorHandler(DependencyObject element, QueryCursorEventHandler handler) => RemoveHandler(element, QueryCursorEvent, handler);

    /// <summary>Adds a handler for the event raised when the pointer enters an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseEnterHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, MouseEnterEvent, handler);

    /// <summary>Removes a handler for the event raised when the pointer enters an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseEnterHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, MouseEnterEvent, handler);

    /// <summary>Adds a handler for the event raised when the pointer leaves an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddMouseLeaveHandler(DependencyObject element, MouseEventHandler handler) => AddHandler(element, MouseLeaveEvent, handler);

    /// <summary>Removes a handler for the event raised when the pointer leaves an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveMouseLeaveHandler(DependencyObject element, MouseEventHandler handler) => RemoveHandler(element, MouseLeaveEvent, handler);

    /// <summary>Rechecks an existing provider capture after a tree or source change, without creating a device.</summary>
    internal static void ScheduleProviderCaptureReevaluation() => _primaryDevice?.ScheduleProviderCaptureReevaluation();

    /// <summary>Adds a handler for a routed event on an input element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(routedEvent, handler);
    }

    /// <summary>Removes a handler for a routed event on an input element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(routedEvent, handler);
    }

    /// <summary>Requires the element to receive input events.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }
}
