// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Exposes the routed input events of a three-dimensional input element.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom input delegates that must keep their canonical names.")]
public partial class UIElement3D
{
    /// <summary>Occurs for the preview mouse down routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseDown
    {
        add => AddHandler(PreviewMouseDownEvent, value);
        remove => RemoveHandler(PreviewMouseDownEvent, value);
    }

    /// <summary>Occurs for the mouse down routed event.</summary>
    public event MouseButtonEventHandler MouseDown
    {
        add => AddHandler(MouseDownEvent, value);
        remove => RemoveHandler(MouseDownEvent, value);
    }

    /// <summary>Occurs for the preview mouse up routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseUp
    {
        add => AddHandler(PreviewMouseUpEvent, value);
        remove => RemoveHandler(PreviewMouseUpEvent, value);
    }

    /// <summary>Occurs for the mouse up routed event.</summary>
    public event MouseButtonEventHandler MouseUp
    {
        add => AddHandler(MouseUpEvent, value);
        remove => RemoveHandler(MouseUpEvent, value);
    }

    /// <summary>Occurs for the preview mouse left button down routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonDown
    {
        add => AddHandler(PreviewMouseLeftButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs for the mouse left button down routed event.</summary>
    public event MouseButtonEventHandler MouseLeftButtonDown
    {
        add => AddHandler(MouseLeftButtonDownEvent, value);
        remove => RemoveHandler(MouseLeftButtonDownEvent, value);
    }

    /// <summary>Occurs for the preview mouse left button up routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseLeftButtonUp
    {
        add => AddHandler(PreviewMouseLeftButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs for the mouse left button up routed event.</summary>
    public event MouseButtonEventHandler MouseLeftButtonUp
    {
        add => AddHandler(MouseLeftButtonUpEvent, value);
        remove => RemoveHandler(MouseLeftButtonUpEvent, value);
    }

    /// <summary>Occurs for the preview mouse right button down routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonDown
    {
        add => AddHandler(PreviewMouseRightButtonDownEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs for the mouse right button down routed event.</summary>
    public event MouseButtonEventHandler MouseRightButtonDown
    {
        add => AddHandler(MouseRightButtonDownEvent, value);
        remove => RemoveHandler(MouseRightButtonDownEvent, value);
    }

    /// <summary>Occurs for the preview mouse right button up routed event.</summary>
    public event MouseButtonEventHandler PreviewMouseRightButtonUp
    {
        add => AddHandler(PreviewMouseRightButtonUpEvent, value);
        remove => RemoveHandler(PreviewMouseRightButtonUpEvent, value);
    }

    /// <summary>Occurs for the mouse right button up routed event.</summary>
    public event MouseButtonEventHandler MouseRightButtonUp
    {
        add => AddHandler(MouseRightButtonUpEvent, value);
        remove => RemoveHandler(MouseRightButtonUpEvent, value);
    }

    /// <summary>Occurs for the preview mouse move routed event.</summary>
    public event MouseEventHandler PreviewMouseMove
    {
        add => AddHandler(PreviewMouseMoveEvent, value);
        remove => RemoveHandler(PreviewMouseMoveEvent, value);
    }

    /// <summary>Occurs for the mouse move routed event.</summary>
    public event MouseEventHandler MouseMove
    {
        add => AddHandler(MouseMoveEvent, value);
        remove => RemoveHandler(MouseMoveEvent, value);
    }

    /// <summary>Occurs for the preview mouse wheel routed event.</summary>
    public event MouseWheelEventHandler PreviewMouseWheel
    {
        add => AddHandler(PreviewMouseWheelEvent, value);
        remove => RemoveHandler(PreviewMouseWheelEvent, value);
    }

    /// <summary>Occurs for the mouse wheel routed event.</summary>
    public event MouseWheelEventHandler MouseWheel
    {
        add => AddHandler(MouseWheelEvent, value);
        remove => RemoveHandler(MouseWheelEvent, value);
    }

    /// <summary>Occurs for the mouse enter routed event.</summary>
    public event MouseEventHandler MouseEnter
    {
        add => AddHandler(MouseEnterEvent, value);
        remove => RemoveHandler(MouseEnterEvent, value);
    }

    /// <summary>Occurs for the mouse leave routed event.</summary>
    public event MouseEventHandler MouseLeave
    {
        add => AddHandler(MouseLeaveEvent, value);
        remove => RemoveHandler(MouseLeaveEvent, value);
    }

    /// <summary>Occurs for the got mouse capture routed event.</summary>
    public event MouseEventHandler GotMouseCapture
    {
        add => AddHandler(GotMouseCaptureEvent, value);
        remove => RemoveHandler(GotMouseCaptureEvent, value);
    }

    /// <summary>Occurs for the lost mouse capture routed event.</summary>
    public event MouseEventHandler LostMouseCapture
    {
        add => AddHandler(LostMouseCaptureEvent, value);
        remove => RemoveHandler(LostMouseCaptureEvent, value);
    }

    /// <summary>Occurs for the query cursor routed event.</summary>
    public event QueryCursorEventHandler QueryCursor
    {
        add => AddHandler(QueryCursorEvent, value);
        remove => RemoveHandler(QueryCursorEvent, value);
    }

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

    /// <summary>Occurs for the preview key down routed event.</summary>
    public event KeyEventHandler PreviewKeyDown
    {
        add => AddHandler(PreviewKeyDownEvent, value);
        remove => RemoveHandler(PreviewKeyDownEvent, value);
    }

    /// <summary>Occurs for the key down routed event.</summary>
    public event KeyEventHandler KeyDown
    {
        add => AddHandler(KeyDownEvent, value);
        remove => RemoveHandler(KeyDownEvent, value);
    }

    /// <summary>Occurs for the preview key up routed event.</summary>
    public event KeyEventHandler PreviewKeyUp
    {
        add => AddHandler(PreviewKeyUpEvent, value);
        remove => RemoveHandler(PreviewKeyUpEvent, value);
    }

    /// <summary>Occurs for the key up routed event.</summary>
    public event KeyEventHandler KeyUp
    {
        add => AddHandler(KeyUpEvent, value);
        remove => RemoveHandler(KeyUpEvent, value);
    }

    /// <summary>Occurs for the preview got keyboard focus routed event.</summary>
    public event KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus
    {
        add => AddHandler(PreviewGotKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewGotKeyboardFocusEvent, value);
    }

    /// <summary>Occurs for the got keyboard focus routed event.</summary>
    public event KeyboardFocusChangedEventHandler GotKeyboardFocus
    {
        add => AddHandler(GotKeyboardFocusEvent, value);
        remove => RemoveHandler(GotKeyboardFocusEvent, value);
    }

    /// <summary>Occurs for the preview lost keyboard focus routed event.</summary>
    public event KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus
    {
        add => AddHandler(PreviewLostKeyboardFocusEvent, value);
        remove => RemoveHandler(PreviewLostKeyboardFocusEvent, value);
    }

    /// <summary>Occurs for the lost keyboard focus routed event.</summary>
    public event KeyboardFocusChangedEventHandler LostKeyboardFocus
    {
        add => AddHandler(LostKeyboardFocusEvent, value);
        remove => RemoveHandler(LostKeyboardFocusEvent, value);
    }

    /// <summary>Occurs for the preview text input routed event.</summary>
    public event TextCompositionEventHandler PreviewTextInput
    {
        add => AddHandler(PreviewTextInputEvent, value);
        remove => RemoveHandler(PreviewTextInputEvent, value);
    }

    /// <summary>Occurs for the text input routed event.</summary>
    public event TextCompositionEventHandler TextInput
    {
        add => AddHandler(TextInputEvent, value);
        remove => RemoveHandler(TextInputEvent, value);
    }

    /// <summary>Occurs for the preview query continue drag routed event.</summary>
    public event QueryContinueDragEventHandler PreviewQueryContinueDrag
    {
        add => AddHandler(PreviewQueryContinueDragEvent, value);
        remove => RemoveHandler(PreviewQueryContinueDragEvent, value);
    }

    /// <summary>Occurs for the query continue drag routed event.</summary>
    public event QueryContinueDragEventHandler QueryContinueDrag
    {
        add => AddHandler(QueryContinueDragEvent, value);
        remove => RemoveHandler(QueryContinueDragEvent, value);
    }

    /// <summary>Occurs for the preview give feedback routed event.</summary>
    public event GiveFeedbackEventHandler PreviewGiveFeedback
    {
        add => AddHandler(PreviewGiveFeedbackEvent, value);
        remove => RemoveHandler(PreviewGiveFeedbackEvent, value);
    }

    /// <summary>Occurs for the give feedback routed event.</summary>
    public event GiveFeedbackEventHandler GiveFeedback
    {
        add => AddHandler(GiveFeedbackEvent, value);
        remove => RemoveHandler(GiveFeedbackEvent, value);
    }

    /// <summary>Occurs for the preview drag enter routed event.</summary>
    public event DragEventHandler PreviewDragEnter
    {
        add => AddHandler(PreviewDragEnterEvent, value);
        remove => RemoveHandler(PreviewDragEnterEvent, value);
    }

    /// <summary>Occurs for the drag enter routed event.</summary>
    public event DragEventHandler DragEnter
    {
        add => AddHandler(DragEnterEvent, value);
        remove => RemoveHandler(DragEnterEvent, value);
    }

    /// <summary>Occurs for the preview drag over routed event.</summary>
    public event DragEventHandler PreviewDragOver
    {
        add => AddHandler(PreviewDragOverEvent, value);
        remove => RemoveHandler(PreviewDragOverEvent, value);
    }

    /// <summary>Occurs for the drag over routed event.</summary>
    public event DragEventHandler DragOver
    {
        add => AddHandler(DragOverEvent, value);
        remove => RemoveHandler(DragOverEvent, value);
    }

    /// <summary>Occurs for the preview drag leave routed event.</summary>
    public event DragEventHandler PreviewDragLeave
    {
        add => AddHandler(PreviewDragLeaveEvent, value);
        remove => RemoveHandler(PreviewDragLeaveEvent, value);
    }

    /// <summary>Occurs for the drag leave routed event.</summary>
    public event DragEventHandler DragLeave
    {
        add => AddHandler(DragLeaveEvent, value);
        remove => RemoveHandler(DragLeaveEvent, value);
    }

    /// <summary>Occurs for the preview drop routed event.</summary>
    public event DragEventHandler PreviewDrop
    {
        add => AddHandler(PreviewDropEvent, value);
        remove => RemoveHandler(PreviewDropEvent, value);
    }

    /// <summary>Occurs for the drop routed event.</summary>
    public event DragEventHandler Drop
    {
        add => AddHandler(DropEvent, value);
        remove => RemoveHandler(DropEvent, value);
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
}
