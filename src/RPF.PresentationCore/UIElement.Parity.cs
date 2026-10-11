// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;

namespace System.Windows;

/// <summary>Declares additional input members.</summary>
public partial class UIElement
{
    /// <summary>Identifies the preview mouse down routed event.</summary>
    public static readonly RoutedEvent PreviewMouseDownEvent = Mouse.PreviewMouseDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the mouse down routed event.</summary>
    public static readonly RoutedEvent MouseDownEvent = Mouse.MouseDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview mouse up routed event.</summary>
    public static readonly RoutedEvent PreviewMouseUpEvent = Mouse.PreviewMouseUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the mouse up routed event.</summary>
    public static readonly RoutedEvent MouseUpEvent = Mouse.MouseUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview mouse move routed event.</summary>
    public static readonly RoutedEvent PreviewMouseMoveEvent = Mouse.PreviewMouseMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the mouse move routed event.</summary>
    public static readonly RoutedEvent MouseMoveEvent = Mouse.MouseMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the mouse enter routed event.</summary>
    public static readonly RoutedEvent MouseEnterEvent = Mouse.MouseEnterEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the mouse leave routed event.</summary>
    public static readonly RoutedEvent MouseLeaveEvent = Mouse.MouseLeaveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the got mouse capture routed event.</summary>
    public static readonly RoutedEvent GotMouseCaptureEvent = Mouse.GotMouseCaptureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the lost mouse capture routed event.</summary>
    public static readonly RoutedEvent LostMouseCaptureEvent = Mouse.LostMouseCaptureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the query cursor routed event.</summary>
    public static readonly RoutedEvent QueryCursorEvent = Mouse.QueryCursorEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusDownEvent = Stylus.PreviewStylusDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus down routed event.</summary>
    public static readonly RoutedEvent StylusDownEvent = Stylus.StylusDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusUpEvent = Stylus.PreviewStylusUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus up routed event.</summary>
    public static readonly RoutedEvent StylusUpEvent = Stylus.StylusUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusMoveEvent = Stylus.PreviewStylusMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus move routed event.</summary>
    public static readonly RoutedEvent StylusMoveEvent = Stylus.StylusMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus in air move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInAirMoveEvent = Stylus.PreviewStylusInAirMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus in air move routed event.</summary>
    public static readonly RoutedEvent StylusInAirMoveEvent = Stylus.StylusInAirMoveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus enter routed event.</summary>
    public static readonly RoutedEvent StylusEnterEvent = Stylus.StylusEnterEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus leave routed event.</summary>
    public static readonly RoutedEvent StylusLeaveEvent = Stylus.StylusLeaveEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus in range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInRangeEvent = Stylus.PreviewStylusInRangeEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus in range routed event.</summary>
    public static readonly RoutedEvent StylusInRangeEvent = Stylus.StylusInRangeEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus out of range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent = Stylus.PreviewStylusOutOfRangeEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus out of range routed event.</summary>
    public static readonly RoutedEvent StylusOutOfRangeEvent = Stylus.StylusOutOfRangeEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus system gesture routed event.</summary>
    public static readonly RoutedEvent PreviewStylusSystemGestureEvent = Stylus.PreviewStylusSystemGestureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus system gesture routed event.</summary>
    public static readonly RoutedEvent StylusSystemGestureEvent = Stylus.StylusSystemGestureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the got stylus capture routed event.</summary>
    public static readonly RoutedEvent GotStylusCaptureEvent = Stylus.GotStylusCaptureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the lost stylus capture routed event.</summary>
    public static readonly RoutedEvent LostStylusCaptureEvent = Stylus.LostStylusCaptureEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus button down routed event.</summary>
    public static readonly RoutedEvent StylusButtonDownEvent = Stylus.StylusButtonDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the stylus button up routed event.</summary>
    public static readonly RoutedEvent StylusButtonUpEvent = Stylus.StylusButtonUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus button down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonDownEvent = Stylus.PreviewStylusButtonDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview stylus button up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonUpEvent = Stylus.PreviewStylusButtonUpEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the preview touch down routed event.</summary>
    public static readonly RoutedEvent PreviewTouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchDown),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the touch down routed event.</summary>
    public static readonly RoutedEvent TouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchDown),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the preview touch move routed event.</summary>
    public static readonly RoutedEvent PreviewTouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchMove),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the touch move routed event.</summary>
    public static readonly RoutedEvent TouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchMove),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the preview touch up routed event.</summary>
    public static readonly RoutedEvent PreviewTouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchUp),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the touch up routed event.</summary>
    public static readonly RoutedEvent TouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchUp),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the got touch capture routed event.</summary>
    public static readonly RoutedEvent GotTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(GotTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the lost touch capture routed event.</summary>
    public static readonly RoutedEvent LostTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(LostTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the touch enter routed event.</summary>
    public static readonly RoutedEvent TouchEnterEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchEnter),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the touch leave routed event.</summary>
    public static readonly RoutedEvent TouchLeaveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchLeave),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the read-only IsStylusDirectlyOver dependency property.</summary>
    public static readonly DependencyProperty IsStylusDirectlyOverProperty;

    /// <summary>Identifies the read-only IsStylusCaptured dependency property.</summary>
    public static readonly DependencyProperty IsStylusCapturedProperty;

    /// <summary>Identifies the read-only IsStylusCaptureWithin dependency property.</summary>
    public static readonly DependencyProperty IsStylusCaptureWithinProperty;

    /// <summary>Identifies the read-only IsStylusOver dependency property.</summary>
    public static readonly DependencyProperty IsStylusOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesDirectlyOver dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesDirectlyOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesOver dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesCaptured dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesCapturedProperty;

    /// <summary>Identifies the read-only AreAnyTouchesCapturedWithin dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesCapturedWithinProperty;

    /// <summary>Authorizes publication of IsStylusDirectlyOver.</summary>
    internal static readonly DependencyPropertyKey IsStylusDirectlyOverPropertyKey;

    /// <summary>Authorizes publication of IsStylusCaptured.</summary>
    internal static readonly DependencyPropertyKey IsStylusCapturedPropertyKey;

    /// <summary>Authorizes publication of IsStylusCaptureWithin.</summary>
    internal static readonly DependencyPropertyKey IsStylusCaptureWithinPropertyKey;

    /// <summary>Authorizes publication of IsStylusOver.</summary>
    internal static readonly DependencyPropertyKey IsStylusOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesDirectlyOver.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesDirectlyOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesOver.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesCaptured.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesCapturedWithin.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedWithinPropertyKey;

    /// <summary>Retains the observers of IsStylusDirectlyOver changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusDirectlyOverChangedHandlers;

    /// <summary>Retains the observers of IsStylusCaptured changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCapturedChangedHandlers;

    /// <summary>Retains the observers of IsStylusCaptureWithin changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCaptureWithinChangedHandlers;

    /// <summary>Occurs for the preview stylus down routed event.</summary>
    public event StylusDownEventHandler PreviewStylusDown
    {
        add => AddHandler(PreviewStylusDownEvent, value);
        remove => RemoveHandler(PreviewStylusDownEvent, value);
    }

    /// <summary>Occurs for the stylus down routed event.</summary>
    public event StylusDownEventHandler StylusDown
    {
        add => AddHandler(StylusDownEvent, value);
        remove => RemoveHandler(StylusDownEvent, value);
    }

    /// <summary>Occurs for the preview stylus up routed event.</summary>
    public event StylusEventHandler PreviewStylusUp
    {
        add => AddHandler(PreviewStylusUpEvent, value);
        remove => RemoveHandler(PreviewStylusUpEvent, value);
    }

    /// <summary>Occurs for the stylus up routed event.</summary>
    public event StylusEventHandler StylusUp
    {
        add => AddHandler(StylusUpEvent, value);
        remove => RemoveHandler(StylusUpEvent, value);
    }

    /// <summary>Occurs for the preview stylus move routed event.</summary>
    public event StylusEventHandler PreviewStylusMove
    {
        add => AddHandler(PreviewStylusMoveEvent, value);
        remove => RemoveHandler(PreviewStylusMoveEvent, value);
    }

    /// <summary>Occurs for the stylus move routed event.</summary>
    public event StylusEventHandler StylusMove
    {
        add => AddHandler(StylusMoveEvent, value);
        remove => RemoveHandler(StylusMoveEvent, value);
    }

    /// <summary>Occurs for the preview stylus in air move routed event.</summary>
    public event StylusEventHandler PreviewStylusInAirMove
    {
        add => AddHandler(PreviewStylusInAirMoveEvent, value);
        remove => RemoveHandler(PreviewStylusInAirMoveEvent, value);
    }

    /// <summary>Occurs for the stylus in air move routed event.</summary>
    public event StylusEventHandler StylusInAirMove
    {
        add => AddHandler(StylusInAirMoveEvent, value);
        remove => RemoveHandler(StylusInAirMoveEvent, value);
    }

    /// <summary>Occurs for the stylus enter routed event.</summary>
    public event StylusEventHandler StylusEnter
    {
        add => AddHandler(StylusEnterEvent, value);
        remove => RemoveHandler(StylusEnterEvent, value);
    }

    /// <summary>Occurs for the stylus leave routed event.</summary>
    public event StylusEventHandler StylusLeave
    {
        add => AddHandler(StylusLeaveEvent, value);
        remove => RemoveHandler(StylusLeaveEvent, value);
    }

    /// <summary>Occurs for the preview stylus in range routed event.</summary>
    public event StylusEventHandler PreviewStylusInRange
    {
        add => AddHandler(PreviewStylusInRangeEvent, value);
        remove => RemoveHandler(PreviewStylusInRangeEvent, value);
    }

    /// <summary>Occurs for the stylus in range routed event.</summary>
    public event StylusEventHandler StylusInRange
    {
        add => AddHandler(StylusInRangeEvent, value);
        remove => RemoveHandler(StylusInRangeEvent, value);
    }

    /// <summary>Occurs for the preview stylus out of range routed event.</summary>
    public event StylusEventHandler PreviewStylusOutOfRange
    {
        add => AddHandler(PreviewStylusOutOfRangeEvent, value);
        remove => RemoveHandler(PreviewStylusOutOfRangeEvent, value);
    }

    /// <summary>Occurs for the stylus out of range routed event.</summary>
    public event StylusEventHandler StylusOutOfRange
    {
        add => AddHandler(StylusOutOfRangeEvent, value);
        remove => RemoveHandler(StylusOutOfRangeEvent, value);
    }

    /// <summary>Occurs for the preview stylus system gesture routed event.</summary>
    public event StylusSystemGestureEventHandler PreviewStylusSystemGesture
    {
        add => AddHandler(PreviewStylusSystemGestureEvent, value);
        remove => RemoveHandler(PreviewStylusSystemGestureEvent, value);
    }

    /// <summary>Occurs for the stylus system gesture routed event.</summary>
    public event StylusSystemGestureEventHandler StylusSystemGesture
    {
        add => AddHandler(StylusSystemGestureEvent, value);
        remove => RemoveHandler(StylusSystemGestureEvent, value);
    }

    /// <summary>Occurs for the got stylus capture routed event.</summary>
    public event StylusEventHandler GotStylusCapture
    {
        add => AddHandler(GotStylusCaptureEvent, value);
        remove => RemoveHandler(GotStylusCaptureEvent, value);
    }

    /// <summary>Occurs for the lost stylus capture routed event.</summary>
    public event StylusEventHandler LostStylusCapture
    {
        add => AddHandler(LostStylusCaptureEvent, value);
        remove => RemoveHandler(LostStylusCaptureEvent, value);
    }

    /// <summary>Occurs for the stylus button down routed event.</summary>
    public event StylusButtonEventHandler StylusButtonDown
    {
        add => AddHandler(StylusButtonDownEvent, value);
        remove => RemoveHandler(StylusButtonDownEvent, value);
    }

    /// <summary>Occurs for the stylus button up routed event.</summary>
    public event StylusButtonEventHandler StylusButtonUp
    {
        add => AddHandler(StylusButtonUpEvent, value);
        remove => RemoveHandler(StylusButtonUpEvent, value);
    }

    /// <summary>Occurs for the preview stylus button down routed event.</summary>
    public event StylusButtonEventHandler PreviewStylusButtonDown
    {
        add => AddHandler(PreviewStylusButtonDownEvent, value);
        remove => RemoveHandler(PreviewStylusButtonDownEvent, value);
    }

    /// <summary>Occurs for the preview stylus button up routed event.</summary>
    public event StylusButtonEventHandler PreviewStylusButtonUp
    {
        add => AddHandler(PreviewStylusButtonUpEvent, value);
        remove => RemoveHandler(PreviewStylusButtonUpEvent, value);
    }

    /// <summary>Occurs for the preview touch down routed event.</summary>
    public event EventHandler<TouchEventArgs> PreviewTouchDown
    {
        add => AddHandler(PreviewTouchDownEvent, value);
        remove => RemoveHandler(PreviewTouchDownEvent, value);
    }

    /// <summary>Occurs for the touch down routed event.</summary>
    public event EventHandler<TouchEventArgs> TouchDown
    {
        add => AddHandler(TouchDownEvent, value);
        remove => RemoveHandler(TouchDownEvent, value);
    }

    /// <summary>Occurs for the preview touch move routed event.</summary>
    public event EventHandler<TouchEventArgs> PreviewTouchMove
    {
        add => AddHandler(PreviewTouchMoveEvent, value);
        remove => RemoveHandler(PreviewTouchMoveEvent, value);
    }

    /// <summary>Occurs for the touch move routed event.</summary>
    public event EventHandler<TouchEventArgs> TouchMove
    {
        add => AddHandler(TouchMoveEvent, value);
        remove => RemoveHandler(TouchMoveEvent, value);
    }

    /// <summary>Occurs for the preview touch up routed event.</summary>
    public event EventHandler<TouchEventArgs> PreviewTouchUp
    {
        add => AddHandler(PreviewTouchUpEvent, value);
        remove => RemoveHandler(PreviewTouchUpEvent, value);
    }

    /// <summary>Occurs for the touch up routed event.</summary>
    public event EventHandler<TouchEventArgs> TouchUp
    {
        add => AddHandler(TouchUpEvent, value);
        remove => RemoveHandler(TouchUpEvent, value);
    }

    /// <summary>Occurs for the got touch capture routed event.</summary>
    public event EventHandler<TouchEventArgs> GotTouchCapture
    {
        add => AddHandler(GotTouchCaptureEvent, value);
        remove => RemoveHandler(GotTouchCaptureEvent, value);
    }

    /// <summary>Occurs for the lost touch capture routed event.</summary>
    public event EventHandler<TouchEventArgs> LostTouchCapture
    {
        add => AddHandler(LostTouchCaptureEvent, value);
        remove => RemoveHandler(LostTouchCaptureEvent, value);
    }

    /// <summary>Occurs for the touch enter routed event.</summary>
    public event EventHandler<TouchEventArgs> TouchEnter
    {
        add => AddHandler(TouchEnterEvent, value);
        remove => RemoveHandler(TouchEnterEvent, value);
    }

    /// <summary>Occurs for the touch leave routed event.</summary>
    public event EventHandler<TouchEventArgs> TouchLeave
    {
        add => AddHandler(TouchLeaveEvent, value);
        remove => RemoveHandler(TouchLeaveEvent, value);
    }

    /// <summary>Occurs when IsStylusDirectlyOver changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusDirectlyOverChanged
    {
        add => _isStylusDirectlyOverChangedHandlers += value;
        remove => _isStylusDirectlyOverChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsStylusCaptured changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusCapturedChanged
    {
        add => _isStylusCapturedChangedHandlers += value;
        remove => _isStylusCapturedChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsStylusCaptureWithin changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusCaptureWithinChanged
    {
        add => _isStylusCaptureWithinChangedHandlers += value;
        remove => _isStylusCaptureWithinChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Gets a value indicating whether an input method is enabled for this element.</summary>
    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty)!;

    /// <summary>Gets the stylus devices that captured this element.</summary>
    public IEnumerable<TouchDevice> TouchesCaptured => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Captured);

    /// <summary>Gets the stylus devices that captured this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesCapturedWithin => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.CapturedWithin);

    /// <summary>Gets the touch devices over this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesOver => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Over);

    /// <summary>Gets the touch devices directly over this element.</summary>
    public IEnumerable<TouchDevice> TouchesDirectlyOver => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.DirectlyOver);

    /// <summary>Gets a value indicating the IsStylusDirectlyOver state.</summary>
    public bool IsStylusDirectlyOver => (bool)GetValue(IsStylusDirectlyOverProperty)!;

    /// <summary>Gets a value indicating the IsStylusCaptured state.</summary>
    public bool IsStylusCaptured => (bool)GetValue(IsStylusCapturedProperty)!;

    /// <summary>Gets a value indicating the IsStylusCaptureWithin state.</summary>
    public bool IsStylusCaptureWithin => (bool)GetValue(IsStylusCaptureWithinProperty)!;

    /// <summary>Gets a value indicating the IsStylusOver state.</summary>
    public bool IsStylusOver => (bool)GetValue(IsStylusOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesDirectlyOver state.</summary>
    public bool AreAnyTouchesDirectlyOver => (bool)GetValue(AreAnyTouchesDirectlyOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesOver state.</summary>
    public bool AreAnyTouchesOver => (bool)GetValue(AreAnyTouchesOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesCaptured state.</summary>
    public bool AreAnyTouchesCaptured => (bool)GetValue(AreAnyTouchesCapturedProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesCapturedWithin state.</summary>
    public bool AreAnyTouchesCapturedWithin => (bool)GetValue(AreAnyTouchesCapturedWithinProperty)!;

    /// <summary>Captures the stylus for this element.</summary>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureStylus() => Stylus.Capture(this);

    /// <summary>Releases stylus capture held by this element.</summary>
    public void ReleaseStylusCapture() => _ = Stylus.Capture(null, CaptureMode.None);

    /// <summary>Captures a touch device for this element.</summary>
    /// <param name="touchDevice">The device to capture.</param>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureTouch(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);
        return touchDevice.Capture(this);
    }

    /// <summary>Releases a touch device captured by this element.</summary>
    /// <param name="touchDevice">The device to release.</param>
    /// <returns>Whether the device was released.</returns>
    public bool ReleaseTouchCapture(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);
        return ReferenceEquals(touchDevice.Captured, this) && touchDevice.Capture(null!);
    }

    /// <summary>Releases every touch device captured by this element.</summary>
    public void ReleaseAllTouchCaptures()
    {
        foreach (var device in TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Captured))
        {
            _ = device.Capture(null);
        }
    }

    /// <summary>Adds this element's handlers to an event route.</summary>
    /// <param name="route">The route.</param>
    /// <param name="e">The event data.</param>
    public void AddToEventRoute(EventRoute route, RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(e);
        foreach (var classHandler in EventManager.GetClassHandlers(GetType(), e.RoutedEvent))
        {
            route.Add(this, classHandler.Handler, classHandler.HandledEventsToo);
        }

        if (_handlers is null || !_handlers.TryGetValue(e.RoutedEvent, out var registrations))
        {
            return;
        }

        foreach (var registration in registrations)
        {
            route.Add(this, registration.OriginalHandler, registration.HandledEventsToo);
        }
    }

    /// <summary>Invoked when IsStylusDirectlyOver changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsStylusCaptured changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsStylusCaptureWithin changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusDown(StylusDownEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusDown(StylusDownEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusUp(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusUp(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusMove(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusMove(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus in air move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusInAirMove(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus in air move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusInAirMove(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus enter event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusEnter(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus leave event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusLeave(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus in range event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusInRange(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus in range event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusInRange(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus out of range event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusOutOfRange(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus out of range event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusOutOfRange(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus system gesture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus system gesture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusSystemGesture(StylusSystemGestureEventArgs e)
    {
    }

    /// <summary>Invoked when the got stylus capture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnGotStylusCapture(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the lost stylus capture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnLostStylusCapture(StylusEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus button down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    /// <summary>Invoked when the stylus button up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus button down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusButtonDown(StylusButtonEventArgs e)
    {
    }

    /// <summary>Invoked when the preview stylus button up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewStylusButtonUp(StylusButtonEventArgs e)
    {
    }

    /// <summary>Invoked when the preview touch down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewTouchDown(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the touch down event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnTouchDown(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the preview touch move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewTouchMove(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the touch move event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnTouchMove(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the preview touch up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPreviewTouchUp(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the touch up event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnTouchUp(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the got touch capture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnGotTouchCapture(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the lost touch capture event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnLostTouchCapture(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the touch enter event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnTouchEnter(TouchEventArgs e)
    {
    }

    /// <summary>Invoked when the touch leave event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnTouchLeave(TouchEventArgs e)
    {
    }

    /// <summary>Dispatches a committed IsStylusDirectlyOver change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusDirectlyOver_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element.OnIsStylusDirectlyOverChanged(args);
        element._isStylusDirectlyOverChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsStylusCaptured change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusCaptured_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element.OnIsStylusCapturedChanged(args);
        element._isStylusCapturedChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsStylusCaptureWithin change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusCaptureWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element.OnIsStylusCaptureWithinChanged(args);
        element._isStylusCaptureWithinChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Routes stylus and touch events to their overridable handlers.</summary>
    private static void RegisterStylusTouchClassHandlers()
    {
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusDownEvent, new StylusDownEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusDownEvent, new StylusDownEventHandler(static (sender, e) => ((UIElement)sender).OnStylusDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusUpEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusUpEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusMoveEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusMoveEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusInAirMoveEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusInAirMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusInAirMoveEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusInAirMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusEnterEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusEnter(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusLeaveEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusLeave(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusInRangeEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusInRange(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusInRangeEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusInRange(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusOutOfRangeEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusOutOfRange(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusOutOfRangeEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnStylusOutOfRange(e)));
        EventManager.RegisterClassHandler(
            typeof(UIElement),
            PreviewStylusSystemGestureEvent,
            new StylusSystemGestureEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusSystemGesture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusSystemGestureEvent, new StylusSystemGestureEventHandler(static (sender, e) => ((UIElement)sender).OnStylusSystemGesture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), GotStylusCaptureEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnGotStylusCapture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), LostStylusCaptureEvent, new StylusEventHandler(static (sender, e) => ((UIElement)sender).OnLostStylusCapture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusButtonDownEvent, new StylusButtonEventHandler(static (sender, e) => ((UIElement)sender).OnStylusButtonDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), StylusButtonUpEvent, new StylusButtonEventHandler(static (sender, e) => ((UIElement)sender).OnStylusButtonUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusButtonDownEvent, new StylusButtonEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusButtonDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewStylusButtonUpEvent, new StylusButtonEventHandler(static (sender, e) => ((UIElement)sender).OnPreviewStylusButtonUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewTouchDownEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnPreviewTouchDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), TouchDownEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnTouchDown(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewTouchMoveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnPreviewTouchMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), TouchMoveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnTouchMove(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), PreviewTouchUpEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnPreviewTouchUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), TouchUpEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnTouchUp(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), GotTouchCaptureEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnGotTouchCapture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), LostTouchCaptureEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnLostTouchCapture(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), TouchEnterEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnTouchEnter(e)));
        EventManager.RegisterClassHandler(typeof(UIElement), TouchLeaveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((UIElement)sender!).OnTouchLeave(e)));
    }
}
