// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Declares the routed event identifiers of a three-dimensional input element.</summary>
public partial class UIElement3D
{
    /// <summary>Identifies the preview mouse down routed event.</summary>
    public static readonly RoutedEvent PreviewMouseDownEvent = Mouse.PreviewMouseDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse down routed event.</summary>
    public static readonly RoutedEvent MouseDownEvent = Mouse.MouseDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse up routed event.</summary>
    public static readonly RoutedEvent PreviewMouseUpEvent = Mouse.PreviewMouseUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse up routed event.</summary>
    public static readonly RoutedEvent MouseUpEvent = Mouse.MouseUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse left button down routed event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonDownEvent = UIElement.PreviewMouseLeftButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse left button down routed event.</summary>
    public static readonly RoutedEvent MouseLeftButtonDownEvent = UIElement.MouseLeftButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse left button up routed event.</summary>
    public static readonly RoutedEvent PreviewMouseLeftButtonUpEvent = UIElement.PreviewMouseLeftButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse left button up routed event.</summary>
    public static readonly RoutedEvent MouseLeftButtonUpEvent = UIElement.MouseLeftButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse right button down routed event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonDownEvent = UIElement.PreviewMouseRightButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse right button down routed event.</summary>
    public static readonly RoutedEvent MouseRightButtonDownEvent = UIElement.MouseRightButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse right button up routed event.</summary>
    public static readonly RoutedEvent PreviewMouseRightButtonUpEvent = UIElement.PreviewMouseRightButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse right button up routed event.</summary>
    public static readonly RoutedEvent MouseRightButtonUpEvent = UIElement.MouseRightButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse move routed event.</summary>
    public static readonly RoutedEvent PreviewMouseMoveEvent = Mouse.PreviewMouseMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse move routed event.</summary>
    public static readonly RoutedEvent MouseMoveEvent = Mouse.MouseMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview mouse wheel routed event.</summary>
    public static readonly RoutedEvent PreviewMouseWheelEvent = UIElement.PreviewMouseWheelEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse wheel routed event.</summary>
    public static readonly RoutedEvent MouseWheelEvent = UIElement.MouseWheelEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse enter routed event.</summary>
    public static readonly RoutedEvent MouseEnterEvent = Mouse.MouseEnterEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the mouse leave routed event.</summary>
    public static readonly RoutedEvent MouseLeaveEvent = Mouse.MouseLeaveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the got mouse capture routed event.</summary>
    public static readonly RoutedEvent GotMouseCaptureEvent = Mouse.GotMouseCaptureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the lost mouse capture routed event.</summary>
    public static readonly RoutedEvent LostMouseCaptureEvent = Mouse.LostMouseCaptureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the query cursor routed event.</summary>
    public static readonly RoutedEvent QueryCursorEvent = Mouse.QueryCursorEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusDownEvent = Stylus.PreviewStylusDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus down routed event.</summary>
    public static readonly RoutedEvent StylusDownEvent = Stylus.StylusDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusUpEvent = Stylus.PreviewStylusUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus up routed event.</summary>
    public static readonly RoutedEvent StylusUpEvent = Stylus.StylusUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusMoveEvent = Stylus.PreviewStylusMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus move routed event.</summary>
    public static readonly RoutedEvent StylusMoveEvent = Stylus.StylusMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus in air move routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInAirMoveEvent = Stylus.PreviewStylusInAirMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus in air move routed event.</summary>
    public static readonly RoutedEvent StylusInAirMoveEvent = Stylus.StylusInAirMoveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus enter routed event.</summary>
    public static readonly RoutedEvent StylusEnterEvent = Stylus.StylusEnterEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus leave routed event.</summary>
    public static readonly RoutedEvent StylusLeaveEvent = Stylus.StylusLeaveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus in range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusInRangeEvent = Stylus.PreviewStylusInRangeEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus in range routed event.</summary>
    public static readonly RoutedEvent StylusInRangeEvent = Stylus.StylusInRangeEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus out of range routed event.</summary>
    public static readonly RoutedEvent PreviewStylusOutOfRangeEvent = Stylus.PreviewStylusOutOfRangeEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus out of range routed event.</summary>
    public static readonly RoutedEvent StylusOutOfRangeEvent = Stylus.StylusOutOfRangeEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus system gesture routed event.</summary>
    public static readonly RoutedEvent PreviewStylusSystemGestureEvent = Stylus.PreviewStylusSystemGestureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus system gesture routed event.</summary>
    public static readonly RoutedEvent StylusSystemGestureEvent = Stylus.StylusSystemGestureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the got stylus capture routed event.</summary>
    public static readonly RoutedEvent GotStylusCaptureEvent = Stylus.GotStylusCaptureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the lost stylus capture routed event.</summary>
    public static readonly RoutedEvent LostStylusCaptureEvent = Stylus.LostStylusCaptureEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus button down routed event.</summary>
    public static readonly RoutedEvent StylusButtonDownEvent = Stylus.StylusButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the stylus button up routed event.</summary>
    public static readonly RoutedEvent StylusButtonUpEvent = Stylus.StylusButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus button down routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonDownEvent = Stylus.PreviewStylusButtonDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview stylus button up routed event.</summary>
    public static readonly RoutedEvent PreviewStylusButtonUpEvent = Stylus.PreviewStylusButtonUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview key down routed event.</summary>
    public static readonly RoutedEvent PreviewKeyDownEvent = UIElement.PreviewKeyDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the key down routed event.</summary>
    public static readonly RoutedEvent KeyDownEvent = UIElement.KeyDownEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview key up routed event.</summary>
    public static readonly RoutedEvent PreviewKeyUpEvent = UIElement.PreviewKeyUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the key up routed event.</summary>
    public static readonly RoutedEvent KeyUpEvent = UIElement.KeyUpEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview got keyboard focus routed event.</summary>
    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent = UIElement.PreviewGotKeyboardFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the got keyboard focus routed event.</summary>
    public static readonly RoutedEvent GotKeyboardFocusEvent = UIElement.GotKeyboardFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview lost keyboard focus routed event.</summary>
    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent = UIElement.PreviewLostKeyboardFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the lost keyboard focus routed event.</summary>
    public static readonly RoutedEvent LostKeyboardFocusEvent = UIElement.LostKeyboardFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview text input routed event.</summary>
    public static readonly RoutedEvent PreviewTextInputEvent = UIElement.PreviewTextInputEvent;

    /// <summary>Identifies the text input routed event.</summary>
    public static readonly RoutedEvent TextInputEvent = UIElement.TextInputEvent;

    /// <summary>Identifies the preview query continue drag routed event.</summary>
    public static readonly RoutedEvent PreviewQueryContinueDragEvent = UIElement.PreviewQueryContinueDragEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the query continue drag routed event.</summary>
    public static readonly RoutedEvent QueryContinueDragEvent = UIElement.QueryContinueDragEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview give feedback routed event.</summary>
    public static readonly RoutedEvent PreviewGiveFeedbackEvent = UIElement.PreviewGiveFeedbackEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the give feedback routed event.</summary>
    public static readonly RoutedEvent GiveFeedbackEvent = UIElement.GiveFeedbackEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview drag enter routed event.</summary>
    public static readonly RoutedEvent PreviewDragEnterEvent = UIElement.PreviewDragEnterEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the drag enter routed event.</summary>
    public static readonly RoutedEvent DragEnterEvent = UIElement.DragEnterEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview drag over routed event.</summary>
    public static readonly RoutedEvent PreviewDragOverEvent = UIElement.PreviewDragOverEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the drag over routed event.</summary>
    public static readonly RoutedEvent DragOverEvent = UIElement.DragOverEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview drag leave routed event.</summary>
    public static readonly RoutedEvent PreviewDragLeaveEvent = UIElement.PreviewDragLeaveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the drag leave routed event.</summary>
    public static readonly RoutedEvent DragLeaveEvent = UIElement.DragLeaveEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview drop routed event.</summary>
    public static readonly RoutedEvent PreviewDropEvent = UIElement.PreviewDropEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the drop routed event.</summary>
    public static readonly RoutedEvent DropEvent = UIElement.DropEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the preview touch down routed event.</summary>
    public static readonly RoutedEvent PreviewTouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchDown),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the touch down routed event.</summary>
    public static readonly RoutedEvent TouchDownEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchDown),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the preview touch move routed event.</summary>
    public static readonly RoutedEvent PreviewTouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchMove),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the touch move routed event.</summary>
    public static readonly RoutedEvent TouchMoveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchMove),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the preview touch up routed event.</summary>
    public static readonly RoutedEvent PreviewTouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(PreviewTouchUp),
        RoutingStrategy.Tunnel,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the touch up routed event.</summary>
    public static readonly RoutedEvent TouchUpEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchUp),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the got touch capture routed event.</summary>
    public static readonly RoutedEvent GotTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(GotTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the lost touch capture routed event.</summary>
    public static readonly RoutedEvent LostTouchCaptureEvent = EventManager.RegisterRoutedEvent(
        nameof(LostTouchCapture),
        RoutingStrategy.Bubble,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the touch enter routed event.</summary>
    public static readonly RoutedEvent TouchEnterEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchEnter),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));

    /// <summary>Identifies the touch leave routed event.</summary>
    public static readonly RoutedEvent TouchLeaveEvent = EventManager.RegisterRoutedEvent(
        nameof(TouchLeave),
        RoutingStrategy.Direct,
        typeof(EventHandler<TouchEventArgs>),
        typeof(UIElement3D));
}
