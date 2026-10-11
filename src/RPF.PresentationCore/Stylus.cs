// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides access to the stylus routed events and attached properties; stylus devices appear once a host reports pen or touch input.</summary>
public static class Stylus
{
    /// <summary>Identifies the tunneling stylus down event.</summary>
    public static readonly RoutedEvent PreviewStylusDownEvent = EventManager.RegisterRoutedEvent("PreviewStylusDown", RoutingStrategy.Tunnel, typeof(StylusDownEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus down event.</summary>
    public static readonly RoutedEvent StylusDownEvent = EventManager.RegisterRoutedEvent("StylusDown", RoutingStrategy.Bubble, typeof(StylusDownEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus up event.</summary>
    public static readonly RoutedEvent PreviewStylusUpEvent = EventManager.RegisterRoutedEvent("PreviewStylusUp", RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus up event.</summary>
    public static readonly RoutedEvent StylusUpEvent = EventManager.RegisterRoutedEvent("StylusUp", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus move event.</summary>
    public static readonly RoutedEvent PreviewStylusMoveEvent = EventManager.RegisterRoutedEvent("PreviewStylusMove", RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus move event.</summary>
    public static readonly RoutedEvent StylusMoveEvent = EventManager.RegisterRoutedEvent("StylusMove", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus in-air move event.</summary>
    public static readonly RoutedEvent PreviewStylusInAirMoveEvent = EventManager.RegisterRoutedEvent("PreviewStylusInAirMove", RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus in-air move event.</summary>
    public static readonly RoutedEvent StylusInAirMoveEvent = EventManager.RegisterRoutedEvent("StylusInAirMove", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the direct stylus enter event.</summary>
    public static readonly RoutedEvent StylusEnterEvent = EventManager.RegisterRoutedEvent("StylusEnter", RoutingStrategy.Direct, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the direct stylus leave event.</summary>
    public static readonly RoutedEvent StylusLeaveEvent = EventManager.RegisterRoutedEvent("StylusLeave", RoutingStrategy.Direct, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus in-range event.</summary>
    public static readonly RoutedEvent PreviewStylusInRangeEvent = EventManager.RegisterRoutedEvent("PreviewStylusInRange", RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus in-range event.</summary>
    public static readonly RoutedEvent StylusInRangeEvent = EventManager.RegisterRoutedEvent("StylusInRange", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus out-of-range event.</summary>
    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent = EventManager.RegisterRoutedEvent("PreviewStylusOutOfRange", RoutingStrategy.Tunnel, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus out-of-range event.</summary>
    public static readonly RoutedEvent StylusOutOfRangeEvent = EventManager.RegisterRoutedEvent("StylusOutOfRange", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus system gesture event.</summary>
    public static readonly RoutedEvent PreviewStylusSystemGestureEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusSystemGesture", RoutingStrategy.Tunnel, typeof(StylusSystemGestureEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus system gesture event.</summary>
    public static readonly RoutedEvent StylusSystemGestureEvent =
        EventManager.RegisterRoutedEvent("StylusSystemGesture", RoutingStrategy.Bubble, typeof(StylusSystemGestureEventHandler), typeof(Stylus));

    /// <summary>Identifies the event raised when an element gains stylus capture.</summary>
    public static readonly RoutedEvent GotStylusCaptureEvent = EventManager.RegisterRoutedEvent("GotStylusCapture", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the event raised when an element loses stylus capture.</summary>
    public static readonly RoutedEvent LostStylusCaptureEvent = EventManager.RegisterRoutedEvent("LostStylusCapture", RoutingStrategy.Bubble, typeof(StylusEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus button down event.</summary>
    public static readonly RoutedEvent StylusButtonDownEvent = EventManager.RegisterRoutedEvent("StylusButtonDown", RoutingStrategy.Bubble, typeof(StylusButtonEventHandler), typeof(Stylus));

    /// <summary>Identifies the bubbling stylus button up event.</summary>
    public static readonly RoutedEvent StylusButtonUpEvent = EventManager.RegisterRoutedEvent("StylusButtonUp", RoutingStrategy.Bubble, typeof(StylusButtonEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus button down event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonDownEvent =
        EventManager.RegisterRoutedEvent("PreviewStylusButtonDown", RoutingStrategy.Tunnel, typeof(StylusButtonEventHandler), typeof(Stylus));

    /// <summary>Identifies the tunneling stylus button up event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonUpEvent = EventManager.RegisterRoutedEvent("PreviewStylusButtonUp", RoutingStrategy.Tunnel, typeof(StylusButtonEventHandler), typeof(Stylus));

    /// <summary>Identifies the IsPressAndHoldEnabled attached property.</summary>
    public static readonly DependencyProperty IsPressAndHoldEnabledProperty = DependencyProperty.RegisterAttached("IsPressAndHoldEnabled", typeof(bool), typeof(Stylus), new(true));

    /// <summary>Identifies the IsFlicksEnabled attached property.</summary>
    public static readonly DependencyProperty IsFlicksEnabledProperty = DependencyProperty.RegisterAttached("IsFlicksEnabled", typeof(bool), typeof(Stylus), new(true));

    /// <summary>Identifies the IsTapFeedbackEnabled attached property.</summary>
    public static readonly DependencyProperty IsTapFeedbackEnabledProperty = DependencyProperty.RegisterAttached("IsTapFeedbackEnabled", typeof(bool), typeof(Stylus), new(true));

    /// <summary>Identifies the IsTouchFeedbackEnabled attached property.</summary>
    public static readonly DependencyProperty IsTouchFeedbackEnabledProperty = DependencyProperty.RegisterAttached("IsTouchFeedbackEnabled", typeof(bool), typeof(Stylus), new(true));

    /// <summary>Gets the element directly under the stylus, which is none while no stylus input is active.</summary>
    public static IInputElement DirectlyOver => CurrentStylusDevice?.DirectlyOver;

    /// <summary>Gets the element that has captured the stylus, falling back to the mouse capture.</summary>
    public static IInputElement Captured => CurrentStylusDevice?.Captured ?? Mouse.Captured;

    /// <summary>Gets the stylus device that is currently producing input, which is none while no stylus is in range.</summary>
    public static StylusDevice CurrentStylusDevice => StylusDevice.Current;

    /// <summary>Adds a handler for the tunneling stylus down event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusDownHandler(DependencyObject element, StylusDownEventHandler handler) => AddHandler(element, PreviewStylusDownEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus down event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusDownHandler(DependencyObject element, StylusDownEventHandler handler) => RemoveHandler(element, PreviewStylusDownEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus down event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusDownHandler(DependencyObject element, StylusDownEventHandler handler) => AddHandler(element, StylusDownEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus down event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusDownHandler(DependencyObject element, StylusDownEventHandler handler) => RemoveHandler(element, StylusDownEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus up event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusUpHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, PreviewStylusUpEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus up event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusUpHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, PreviewStylusUpEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus up event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusUpHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusUpEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus up event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusUpHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusUpEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus move event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusMoveHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, PreviewStylusMoveEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus move event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusMoveHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, PreviewStylusMoveEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus move event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusMoveHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusMoveEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus move event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusMoveHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusMoveEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus in-air move event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, PreviewStylusInAirMoveEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus in-air move event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, PreviewStylusInAirMoveEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus in-air move event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusInAirMoveEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus in-air move event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusInAirMoveHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusInAirMoveEvent, handler);

    /// <summary>Adds a handler for the stylus enter event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusEnterHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusEnterEvent, handler);

    /// <summary>Removes a handler for the stylus enter event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusEnterHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusEnterEvent, handler);

    /// <summary>Adds a handler for the stylus leave event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusLeaveHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusLeaveEvent, handler);

    /// <summary>Removes a handler for the stylus leave event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusLeaveHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusLeaveEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus in-range event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusInRangeHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, PreviewStylusInRangeEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus in-range event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusInRangeHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, PreviewStylusInRangeEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus in-range event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusInRangeHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusInRangeEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus in-range event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusInRangeHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusInRangeEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus out-of-range event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, PreviewStylusOutOfRangeEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus out-of-range event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, PreviewStylusOutOfRangeEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus out-of-range event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, StylusOutOfRangeEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus out-of-range event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusOutOfRangeHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, StylusOutOfRangeEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus system gesture event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusSystemGestureHandler(DependencyObject element, StylusSystemGestureEventHandler handler) => AddHandler(element, PreviewStylusSystemGestureEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus system gesture event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusSystemGestureHandler(DependencyObject element, StylusSystemGestureEventHandler handler) => RemoveHandler(element, PreviewStylusSystemGestureEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus system gesture event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusSystemGestureHandler(DependencyObject element, StylusSystemGestureEventHandler handler) => AddHandler(element, StylusSystemGestureEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus system gesture event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusSystemGestureHandler(DependencyObject element, StylusSystemGestureEventHandler handler) => RemoveHandler(element, StylusSystemGestureEvent, handler);

    /// <summary>Adds a handler for the stylus capture gained event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddGotStylusCaptureHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, GotStylusCaptureEvent, handler);

    /// <summary>Removes a handler for the stylus capture gained event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveGotStylusCaptureHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, GotStylusCaptureEvent, handler);

    /// <summary>Adds a handler for the stylus capture lost event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddLostStylusCaptureHandler(DependencyObject element, StylusEventHandler handler) => AddHandler(element, LostStylusCaptureEvent, handler);

    /// <summary>Removes a handler for the stylus capture lost event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveLostStylusCaptureHandler(DependencyObject element, StylusEventHandler handler) => RemoveHandler(element, LostStylusCaptureEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus button down event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler) => AddHandler(element, StylusButtonDownEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus button down event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler) => RemoveHandler(element, StylusButtonDownEvent, handler);

    /// <summary>Adds a handler for the bubbling stylus button up event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler) => AddHandler(element, StylusButtonUpEvent, handler);

    /// <summary>Removes a handler for the bubbling stylus button up event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler) => RemoveHandler(element, StylusButtonUpEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus button down event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler) => AddHandler(element, PreviewStylusButtonDownEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus button down event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusButtonDownHandler(DependencyObject element, StylusButtonEventHandler handler) => RemoveHandler(element, PreviewStylusButtonDownEvent, handler);

    /// <summary>Adds a handler for the tunneling stylus button up event.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler) => AddHandler(element, PreviewStylusButtonUpEvent, handler);

    /// <summary>Removes a handler for the tunneling stylus button up event.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewStylusButtonUpHandler(DependencyObject element, StylusButtonEventHandler handler) => RemoveHandler(element, PreviewStylusButtonUpEvent, handler);

    /// <summary>Gets whether press-and-hold gestures are enabled for an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>True when press-and-hold is enabled.</returns>
    public static bool GetIsPressAndHoldEnabled(DependencyObject element) => GetFlag(element, IsPressAndHoldEnabledProperty);

    /// <summary>Sets whether press-and-hold gestures are enabled for an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="enabled">True to enable press-and-hold.</param>
    public static void SetIsPressAndHoldEnabled(DependencyObject element, bool enabled) => SetFlag(element, IsPressAndHoldEnabledProperty, enabled);

    /// <summary>Gets whether flick gestures are enabled for an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>True when flicks are enabled.</returns>
    public static bool GetIsFlicksEnabled(DependencyObject element) => GetFlag(element, IsFlicksEnabledProperty);

    /// <summary>Sets whether flick gestures are enabled for an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="enabled">True to enable flicks.</param>
    public static void SetIsFlicksEnabled(DependencyObject element, bool enabled) => SetFlag(element, IsFlicksEnabledProperty, enabled);

    /// <summary>Gets whether tap feedback is enabled for an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>True when tap feedback is enabled.</returns>
    public static bool GetIsTapFeedbackEnabled(DependencyObject element) => GetFlag(element, IsTapFeedbackEnabledProperty);

    /// <summary>Sets whether tap feedback is enabled for an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="enabled">True to enable tap feedback.</param>
    public static void SetIsTapFeedbackEnabled(DependencyObject element, bool enabled) => SetFlag(element, IsTapFeedbackEnabledProperty, enabled);

    /// <summary>Gets whether touch feedback is enabled for an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>True when touch feedback is enabled.</returns>
    public static bool GetIsTouchFeedbackEnabled(DependencyObject element) => GetFlag(element, IsTouchFeedbackEnabledProperty);

    /// <summary>Sets whether touch feedback is enabled for an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="enabled">True to enable touch feedback.</param>
    public static void SetIsTouchFeedbackEnabled(DependencyObject element, bool enabled) => SetFlag(element, IsTouchFeedbackEnabledProperty, enabled);

    /// <summary>Captures the stylus to an element; the stylus that is in range captures, or the mouse when no stylus is in range.</summary>
    /// <param name="element">The element that should receive capture, or none to release it.</param>
    /// <returns>True when capture was taken.</returns>
    public static bool Capture(IInputElement element) => Capture(element, CaptureMode.Element);

    /// <summary>Captures the stylus to an element using a capture mode; the stylus that is in range captures, or the mouse when no stylus is in range.</summary>
    /// <param name="element">The element that should receive capture, or none to release it.</param>
    /// <param name="captureMode">The scope of the capture.</param>
    /// <returns>True when capture was taken.</returns>
    public static bool Capture(IInputElement element, CaptureMode captureMode) =>
        CurrentStylusDevice is { } current ? current.Capture(element, captureMode) : Mouse.Capture(element, captureMode);

    /// <summary>Forces the current stylus to resynchronize, which has no effect while no stylus device is in range.</summary>
    public static void Synchronize() => CurrentStylusDevice?.Synchronize();

    /// <summary>Reads a boolean attached property.</summary>
    /// <param name="element">The element to read.</param>
    /// <param name="property">The property to read.</param>
    /// <returns>The property value.</returns>
    private static bool GetFlag(DependencyObject element, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(property);
    }

    /// <summary>Writes a boolean attached property.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="property">The property to write.</param>
    /// <param name="value">The value to store.</param>
    private static void SetFlag(DependencyObject element, DependencyProperty property, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(property, value);
    }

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

#nullable restore annotations
