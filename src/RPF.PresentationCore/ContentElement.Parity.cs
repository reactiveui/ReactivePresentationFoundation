// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Declares additional input members.</summary>
public partial class ContentElement
{
    /// <summary>Identifies the preview mouse down routed event.</summary>
    public static readonly RoutedEvent PreviewMouseDownEvent = Mouse.PreviewMouseDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the mouse down routed event.</summary>
    public static readonly RoutedEvent MouseDownEvent = Mouse.MouseDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview mouse up routed event.</summary>
    public static readonly RoutedEvent PreviewMouseUpEvent = Mouse.PreviewMouseUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the mouse up routed event.</summary>
    public static readonly RoutedEvent MouseUpEvent = Mouse.MouseUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the query cursor routed event.</summary>
    public static readonly RoutedEvent QueryCursorEvent = Mouse.QueryCursorEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusDownEvent = Stylus.PreviewStylusDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus down routed event.</summary>
    public static readonly RoutedEvent StylusDownEvent = Stylus.StylusDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusUpEvent = Stylus.PreviewStylusUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus up routed event.</summary>
    public static readonly RoutedEvent StylusUpEvent = Stylus.StylusUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusMoveEvent = Stylus.PreviewStylusMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus move routed event.</summary>
    public static readonly RoutedEvent StylusMoveEvent = Stylus.StylusMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus in air move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInAirMoveEvent = Stylus.PreviewStylusInAirMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus in air move routed event.</summary>
    public static readonly RoutedEvent StylusInAirMoveEvent = Stylus.StylusInAirMoveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus enter routed event.</summary>
    public static readonly RoutedEvent StylusEnterEvent = Stylus.StylusEnterEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus leave routed event.</summary>
    public static readonly RoutedEvent StylusLeaveEvent = Stylus.StylusLeaveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus in range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInRangeEvent = Stylus.PreviewStylusInRangeEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus in range routed event.</summary>
    public static readonly RoutedEvent StylusInRangeEvent = Stylus.StylusInRangeEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus out of range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent = Stylus.PreviewStylusOutOfRangeEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus out of range routed event.</summary>
    public static readonly RoutedEvent StylusOutOfRangeEvent = Stylus.StylusOutOfRangeEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus system gesture routed event.</summary>
    public static readonly RoutedEvent PreviewStylusSystemGestureEvent = Stylus.PreviewStylusSystemGestureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus system gesture routed event.</summary>
    public static readonly RoutedEvent StylusSystemGestureEvent = Stylus.StylusSystemGestureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the got stylus capture routed event.</summary>
    public static readonly RoutedEvent GotStylusCaptureEvent = Stylus.GotStylusCaptureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the lost stylus capture routed event.</summary>
    public static readonly RoutedEvent LostStylusCaptureEvent = Stylus.LostStylusCaptureEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus button down routed event.</summary>
    public static readonly RoutedEvent StylusButtonDownEvent = Stylus.StylusButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the stylus button up routed event.</summary>
    public static readonly RoutedEvent StylusButtonUpEvent = Stylus.StylusButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus button down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonDownEvent = Stylus.PreviewStylusButtonDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview stylus button up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonUpEvent = Stylus.PreviewStylusButtonUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the preview touch down routed event.</summary>
    public static readonly RoutedEvent PreviewTouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchDown),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the touch down routed event.</summary>
    public static readonly RoutedEvent TouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchDown),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the preview touch move routed event.</summary>
    public static readonly RoutedEvent PreviewTouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchMove),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the touch move routed event.</summary>
    public static readonly RoutedEvent TouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchMove),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the preview touch up routed event.</summary>
    public static readonly RoutedEvent PreviewTouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchUp),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the touch up routed event.</summary>
    public static readonly RoutedEvent TouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchUp),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the got touch capture routed event.</summary>
    public static readonly RoutedEvent GotTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(GotTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the lost touch capture routed event.</summary>
    public static readonly RoutedEvent LostTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(LostTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the touch enter routed event.</summary>
    public static readonly RoutedEvent TouchEnterEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchEnter),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

    /// <summary>Identifies the touch leave routed event.</summary>
    public static readonly RoutedEvent TouchLeaveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchLeave),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(ContentElement));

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

    /// <summary>Identifies the bubbling drag-enter event.</summary>
    public static readonly RoutedEvent DragEnterEvent = DragDrop.DragEnterEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling drag-leave event.</summary>
    public static readonly RoutedEvent DragLeaveEvent = DragDrop.DragLeaveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling drag-over event.</summary>
    public static readonly RoutedEvent DragOverEvent = DragDrop.DragOverEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling drop event.</summary>
    public static readonly RoutedEvent DropEvent = DragDrop.DropEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling feedback event.</summary>
    public static readonly RoutedEvent GiveFeedbackEvent = DragDrop.GiveFeedbackEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the bubbling query-continue event.</summary>
    public static readonly RoutedEvent QueryContinueDragEvent = DragDrop.QueryContinueDragEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling drag-enter event.</summary>
    public static readonly RoutedEvent PreviewDragEnterEvent = DragDrop.PreviewDragEnterEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling drag-leave event.</summary>
    public static readonly RoutedEvent PreviewDragLeaveEvent = DragDrop.PreviewDragLeaveEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling drag-over event.</summary>
    public static readonly RoutedEvent PreviewDragOverEvent = DragDrop.PreviewDragOverEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling drop event.</summary>
    public static readonly RoutedEvent PreviewDropEvent = DragDrop.PreviewDropEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling feedback event.</summary>
    public static readonly RoutedEvent PreviewGiveFeedbackEvent = DragDrop.PreviewGiveFeedbackEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the tunneling query-continue event.</summary>
    public static readonly RoutedEvent PreviewQueryContinueDragEvent = DragDrop.PreviewQueryContinueDragEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies the read-only mouse capture-within state.</summary>
    public static readonly DependencyProperty IsMouseCaptureWithinProperty;

    /// <summary>Gets or sets the Focusable change observers.</summary>
    private DependencyPropertyChangedEventHandler? _focusableChangedHandlers;

    /// <summary>Gets or sets the IsStylusDirectlyOver change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusDirectlyOverChangedHandlers;

    /// <summary>Gets or sets the IsStylusCaptured change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCapturedChangedHandlers;

    /// <summary>Gets or sets the IsStylusCaptureWithin change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCaptureWithinChangedHandlers;

    /// <summary>Gets or sets the IsKeyboardFocusWithin change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isKeyboardFocusWithinChangedHandlers;

    /// <summary>Gets or sets the IsMouseDirectlyOver change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseDirectlyOverChangedHandlers;

    /// <summary>Gets or sets the IsMouseCaptured change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseCapturedChangedHandlers;

    /// <summary>Gets or sets the IsMouseCaptureWithin change observers.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseCaptureWithinChangedHandlers;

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

    /// <summary>Occurs when a drag enters this element.</summary>
    public event DragEventHandler DragEnter
    {
        add => AddHandler(DragEnterEvent, value);
        remove => RemoveHandler(DragEnterEvent, value);
    }

    /// <summary>Occurs when a drag leaves this element.</summary>
    public event DragEventHandler DragLeave
    {
        add => AddHandler(DragLeaveEvent, value);
        remove => RemoveHandler(DragLeaveEvent, value);
    }

    /// <summary>Occurs while a drag is over this element.</summary>
    public event DragEventHandler DragOver
    {
        add => AddHandler(DragOverEvent, value);
        remove => RemoveHandler(DragOverEvent, value);
    }

    /// <summary>Occurs when data is dropped on this element.</summary>
    public event DragEventHandler Drop
    {
        add => AddHandler(DropEvent, value);
        remove => RemoveHandler(DropEvent, value);
    }

    /// <summary>Occurs when the drag source asks for feedback over this element.</summary>
    public event GiveFeedbackEventHandler GiveFeedback
    {
        add => AddHandler(GiveFeedbackEvent, value);
        remove => RemoveHandler(GiveFeedbackEvent, value);
    }

    /// <summary>Occurs when a drag continues or ends over this element.</summary>
    public event QueryContinueDragEventHandler QueryContinueDrag
    {
        add => AddHandler(QueryContinueDragEvent, value);
        remove => RemoveHandler(QueryContinueDragEvent, value);
    }

    /// <summary>Occurs before a drag enters this element.</summary>
    public event DragEventHandler PreviewDragEnter
    {
        add => AddHandler(PreviewDragEnterEvent, value);
        remove => RemoveHandler(PreviewDragEnterEvent, value);
    }

    /// <summary>Occurs before a drag leaves this element.</summary>
    public event DragEventHandler PreviewDragLeave
    {
        add => AddHandler(PreviewDragLeaveEvent, value);
        remove => RemoveHandler(PreviewDragLeaveEvent, value);
    }

    /// <summary>Occurs before a drag is over this element.</summary>
    public event DragEventHandler PreviewDragOver
    {
        add => AddHandler(PreviewDragOverEvent, value);
        remove => RemoveHandler(PreviewDragOverEvent, value);
    }

    /// <summary>Occurs before data is dropped on this element.</summary>
    public event DragEventHandler PreviewDrop
    {
        add => AddHandler(PreviewDropEvent, value);
        remove => RemoveHandler(PreviewDropEvent, value);
    }

    /// <summary>Occurs before the drag source asks for feedback over this element.</summary>
    public event GiveFeedbackEventHandler PreviewGiveFeedback
    {
        add => AddHandler(PreviewGiveFeedbackEvent, value);
        remove => RemoveHandler(PreviewGiveFeedbackEvent, value);
    }

    /// <summary>Occurs before a drag continues or ends over this element.</summary>
    public event QueryContinueDragEventHandler PreviewQueryContinueDrag
    {
        add => AddHandler(PreviewQueryContinueDragEvent, value);
        remove => RemoveHandler(PreviewQueryContinueDragEvent, value);
    }

    /// <summary>Occurs when the keyboard focus within state changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsKeyboardFocusWithinChanged
    {
        add => _isKeyboardFocusWithinChangedHandlers += value;
        remove => _isKeyboardFocusWithinChangedHandlers -= value;
    }

    /// <summary>Occurs when the direct mouse-over state changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsMouseDirectlyOverChanged
    {
        add => _isMouseDirectlyOverChangedHandlers += value;
        remove => _isMouseDirectlyOverChangedHandlers -= value;
    }

    /// <summary>Occurs when the mouse capture state changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsMouseCapturedChanged
    {
        add => _isMouseCapturedChangedHandlers += value;
        remove => _isMouseCapturedChangedHandlers -= value;
    }

    /// <summary>Occurs when the mouse capture-within state changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsMouseCaptureWithinChanged
    {
        add => _isMouseCaptureWithinChangedHandlers += value;
        remove => _isMouseCaptureWithinChangedHandlers -= value;
    }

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

    /// <summary>Occurs when the mouse moves over this element and the cursor for the position is requested.</summary>
    public event QueryCursorEventHandler QueryCursor
    {
        add => AddHandler(Input.Mouse.QueryCursorEvent, value);
        remove => RemoveHandler(Input.Mouse.QueryCursorEvent, value);
    }

    /// <summary>Gets a value indicating whether an input method is enabled for this element.</summary>
    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty)!;

    /// <summary>Gets the stylus devices that captured this element.</summary>
    public IEnumerable<TouchDevice> TouchesCaptured => [];

    /// <summary>Gets the stylus devices that captured this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesCapturedWithin => [];

    /// <summary>Gets the touch devices over this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesOver => [];

    /// <summary>Gets the touch devices directly over this element.</summary>
    public IEnumerable<TouchDevice> TouchesDirectlyOver => [];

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

    /// <summary>Gets whether the mouse is captured by this element or one of its visual descendants.</summary>
    public bool IsMouseCaptureWithin => (bool)GetValue(IsMouseCaptureWithinProperty);

    /// <summary>Gets a value indicating whether any property of this element is animated.</summary>
    public bool HasAnimatedProperties => _animationStore?.HasAnimations == true;

    /// <summary>Captures the stylus for this element.</summary>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureStylus() => Stylus.Capture(this);

    /// <summary>Releases stylus capture held by this element.</summary>
    public void ReleaseStylusCapture() => ReleaseMouseCapture();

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
        // No touch device registry exists, so there is nothing to enumerate.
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

        if (!_handlers.TryGetValue(e.RoutedEvent, out var registrations))
        {
            return;
        }

        foreach (var registration in registrations)
        {
            route.Add(this, registration.OriginalHandler, registration.HandledEventsToo);
        }
    }

    /// <summary>Replaces animations using a snapshot of the current effective value.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove all animation state.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock) => ApplyAnimationClock(dp, clock, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Applies a clock using replacement or composition.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior) => AnimationState.ApplyAnimationClock(dp, clock, handoffBehavior);

    /// <summary>Begins a replacement animation or removes all animation state.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation) => BeginAnimation(dp, animation, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Begins an animation with replacement or composition.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior) => AnimationState.BeginAnimation(dp, animation, handoffBehavior);

    /// <summary>Reads the base value of a property without animation or coercion.</summary>
    /// <param name="dp">The property to read.</param>
    /// <returns>The current base value.</returns>
    public object? GetAnimationBaseValue(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        return ReadAnimationBaseValue(dp);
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

    /// <summary>Handles a drag entering this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragEnter(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag leaving this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragLeave(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag over this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDragOver(DragEventArgs e)
    {
    }

    /// <summary>Handles a drop on this element.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnDrop(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag entering this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragEnter(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag leaving this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragLeave(DragEventArgs e)
    {
    }

    /// <summary>Handles a drag over this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDragOver(DragEventArgs e)
    {
    }

    /// <summary>Handles a drop on this element, before the bubbling route.</summary>
    /// <param name="e">The drag event.</param>
    protected virtual void OnPreviewDrop(DragEventArgs e)
    {
    }

    /// <summary>Handles feedback for a drag over this element.</summary>
    /// <param name="e">The feedback event.</param>
    protected virtual void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    /// <summary>Handles feedback for a drag over this element, before the bubbling route.</summary>
    /// <param name="e">The feedback event.</param>
    protected virtual void OnPreviewGiveFeedback(GiveFeedbackEventArgs e)
    {
    }

    /// <summary>Handles the decision whether a drag continues over this element.</summary>
    /// <param name="e">The query event.</param>
    protected virtual void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    /// <summary>Handles the decision whether a drag continues over this element, before the bubbling route.</summary>
    /// <param name="e">The query event.</param>
    protected virtual void OnPreviewQueryContinueDrag(QueryContinueDragEventArgs e)
    {
    }

    /// <summary>Called when the keyboard focus within state changes.</summary>
    /// <param name="e">The committed dependency-property change.</param>
    protected virtual void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Called when the direct mouse-over state changes.</summary>
    /// <param name="e">The committed dependency-property change.</param>
    protected virtual void OnIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Called when the mouse capture state changes.</summary>
    /// <param name="e">The committed dependency-property change.</param>
    protected virtual void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Called when the mouse capture-within state changes.</summary>
    /// <param name="e">The committed dependency-property change.</param>
    protected virtual void OnIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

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

    /// <summary>Handles a physical key release.</summary>
    /// <param name="e">The key event.</param>
    protected virtual void OnKeyUp(KeyEventArgs e)
    {
    }

    /// <summary>Handles committed Unicode text.</summary>
    /// <param name="e">The text event.</param>
    protected virtual void OnTextInput(TextCompositionEventArgs e)
    {
    }

    /// <summary>Handles acquired keyboard focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Handles lost keyboard focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Handles acquired logical focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnGotFocus(RoutedEventArgs e)
    {
    }

    /// <summary>Handles lost logical focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnLostFocus(RoutedEventArgs e)
    {
    }

    /// <summary>Handles bubbling wheel input.</summary>
    /// <param name="e">The wheel event.</param>
    protected virtual void OnMouseWheel(MouseWheelEventArgs e)
    {
    }

    /// <summary>Handles tunneling wheel input.</summary>
    /// <param name="e">The wheel event.</param>
    protected virtual void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
    }

    /// <summary>Routes committed state changes of this type to its observers.</summary>
    private static void RegisterStateChangeCallbacks()
    {
        UIElement.IsStylusDirectlyOverPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsStylusDirectlyOverChanged(a), static e => e._isStylusDirectlyOverChangedHandlers)));
        UIElement.IsStylusCapturedPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsStylusCapturedChanged(a), static e => e._isStylusCapturedChangedHandlers)));
        UIElement.IsStylusCaptureWithinPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsStylusCaptureWithinChanged(a), static e => e._isStylusCaptureWithinChangedHandlers)));
        UIElement.IsKeyboardFocusWithinPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsKeyboardFocusWithinChanged(a), static e => e._isKeyboardFocusWithinChangedHandlers)));
        UIElement.IsMouseDirectlyOverPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsMouseDirectlyOverChanged(a), static e => e._isMouseDirectlyOverChangedHandlers)));
        UIElement.IsMouseCapturedPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsMouseCapturedChanged(a), static e => e._isMouseCapturedChangedHandlers)));
        UIElement.IsMouseCaptureWithinPropertyKey.OverrideMetadata(
            typeof(ContentElement),
            new(false, static (owner, args) => Notify(owner, args, static (e, a) => e.OnIsMouseCaptureWithinChanged(a), static e => e._isMouseCaptureWithinChangedHandlers)));
    }

    /// <summary>Invokes the overridable hook and the observers for a committed change.</summary>
    /// <param name="owner">The element whose state changed.</param>
    /// <param name="args">The committed change.</param>
    /// <param name="hook">The overridable hook.</param>
    /// <param name="handlers">Selects the observers.</param>
    private static void Notify(
        DependencyObject owner,
        DependencyPropertyChangedEventArgs args,
        Action<ContentElement, DependencyPropertyChangedEventArgs> hook,
        Func<ContentElement, DependencyPropertyChangedEventHandler?> handlers)
    {
        if (owner is not ContentElement element)
        {
            return;
        }

        hook(element, args);
        handlers(element)?.Invoke(element, args);
    }
}
