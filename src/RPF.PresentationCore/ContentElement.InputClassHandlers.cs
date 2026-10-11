// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Routes input events of a content element to its overridable handlers.</summary>
public partial class ContentElement
{
    /// <summary>Routes the input events of a content element to its overridable handlers.</summary>
    private static void RegisterInputClassHandlers()
    {
        RegisterInputClassHandlers1();
        RegisterInputClassHandlers2();
        RegisterInputClassHandlers3();
        RegisterInputClassHandlers4();
        RegisterInputClassHandlers5();
        RegisterInputClassHandlers6();
        RegisterInputClassHandlers7();
    }

    /// <summary>Routes input events to their overridable handlers, part 1.</summary>
    private static void RegisterInputClassHandlers1()
    {
        Register(PreviewMouseDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseDown(e)));
        Register(MouseDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseDown(e)));
        Register(PreviewMouseUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseUp(e)));
        Register(MouseUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseUp(e)));
        Register(PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseLeftButtonDown(e)));
        Register(MouseLeftButtonDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseLeftButtonDown(e)));
        Register(PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseLeftButtonUp(e)));
        Register(MouseLeftButtonUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseLeftButtonUp(e)));
        Register(PreviewMouseRightButtonDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseRightButtonDown(e)));
        Register(MouseRightButtonDownEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseRightButtonDown(e)));
        Register(PreviewMouseRightButtonUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseRightButtonUp(e)));
        Register(MouseRightButtonUpEvent, new MouseButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseRightButtonUp(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 2.</summary>
    private static void RegisterInputClassHandlers2()
    {
        Register(PreviewMouseMoveEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseMove(e)));
        Register(MouseMoveEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseMove(e)));
        Register(PreviewMouseWheelEvent, new MouseWheelEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewMouseWheel(e)));
        Register(MouseWheelEvent, new MouseWheelEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseWheel(e)));
        Register(MouseEnterEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseEnter(e)));
        Register(MouseLeaveEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnMouseLeave(e)));
        Register(GotMouseCaptureEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnGotMouseCapture(e)));
        Register(LostMouseCaptureEvent, new MouseEventHandler(static (sender, e) => ((ContentElement)sender).OnLostMouseCapture(e)));
        Register(QueryCursorEvent, new QueryCursorEventHandler(static (sender, e) => ((ContentElement)sender).OnQueryCursor(e)));
        Register(PreviewStylusDownEvent, new StylusDownEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusDown(e)));
        Register(StylusDownEvent, new StylusDownEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusDown(e)));
        Register(PreviewStylusUpEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusUp(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 3.</summary>
    private static void RegisterInputClassHandlers3()
    {
        Register(StylusUpEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusUp(e)));
        Register(PreviewStylusMoveEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusMove(e)));
        Register(StylusMoveEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusMove(e)));
        Register(PreviewStylusInAirMoveEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusInAirMove(e)));
        Register(StylusInAirMoveEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusInAirMove(e)));
        Register(StylusEnterEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusEnter(e)));
        Register(StylusLeaveEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusLeave(e)));
        Register(PreviewStylusInRangeEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusInRange(e)));
        Register(StylusInRangeEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusInRange(e)));
        Register(PreviewStylusOutOfRangeEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusOutOfRange(e)));
        Register(StylusOutOfRangeEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusOutOfRange(e)));
        Register(PreviewStylusSystemGestureEvent, new StylusSystemGestureEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusSystemGesture(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 4.</summary>
    private static void RegisterInputClassHandlers4()
    {
        Register(StylusSystemGestureEvent, new StylusSystemGestureEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusSystemGesture(e)));
        Register(GotStylusCaptureEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnGotStylusCapture(e)));
        Register(LostStylusCaptureEvent, new StylusEventHandler(static (sender, e) => ((ContentElement)sender).OnLostStylusCapture(e)));
        Register(StylusButtonDownEvent, new StylusButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusButtonDown(e)));
        Register(StylusButtonUpEvent, new StylusButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnStylusButtonUp(e)));
        Register(PreviewStylusButtonDownEvent, new StylusButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusButtonDown(e)));
        Register(PreviewStylusButtonUpEvent, new StylusButtonEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewStylusButtonUp(e)));
        Register(PreviewKeyDownEvent, new KeyEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewKeyDown(e)));
        Register(KeyDownEvent, new KeyEventHandler(static (sender, e) => ((ContentElement)sender).OnKeyDown(e)));
        Register(PreviewKeyUpEvent, new KeyEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewKeyUp(e)));
        Register(KeyUpEvent, new KeyEventHandler(static (sender, e) => ((ContentElement)sender).OnKeyUp(e)));
        Register(PreviewGotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewGotKeyboardFocus(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 5.</summary>
    private static void RegisterInputClassHandlers5()
    {
        Register(GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(static (sender, e) => ((ContentElement)sender).OnGotKeyboardFocus(e)));
        Register(PreviewLostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewLostKeyboardFocus(e)));
        Register(LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(static (sender, e) => ((ContentElement)sender).OnLostKeyboardFocus(e)));
        Register(PreviewTextInputEvent, new TextCompositionEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewTextInput(e)));
        Register(TextInputEvent, new TextCompositionEventHandler(static (sender, e) => ((ContentElement)sender).OnTextInput(e)));
        Register(PreviewQueryContinueDragEvent, new QueryContinueDragEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewQueryContinueDrag(e)));
        Register(QueryContinueDragEvent, new QueryContinueDragEventHandler(static (sender, e) => ((ContentElement)sender).OnQueryContinueDrag(e)));
        Register(PreviewGiveFeedbackEvent, new GiveFeedbackEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewGiveFeedback(e)));
        Register(GiveFeedbackEvent, new GiveFeedbackEventHandler(static (sender, e) => ((ContentElement)sender).OnGiveFeedback(e)));
        Register(PreviewDragEnterEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewDragEnter(e)));
        Register(DragEnterEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnDragEnter(e)));
        Register(PreviewDragOverEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewDragOver(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 6.</summary>
    private static void RegisterInputClassHandlers6()
    {
        Register(DragOverEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnDragOver(e)));
        Register(PreviewDragLeaveEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewDragLeave(e)));
        Register(DragLeaveEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnDragLeave(e)));
        Register(PreviewDropEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnPreviewDrop(e)));
        Register(DropEvent, new DragEventHandler(static (sender, e) => ((ContentElement)sender).OnDrop(e)));
        Register(PreviewTouchDownEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnPreviewTouchDown(e)));
        Register(TouchDownEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnTouchDown(e)));
        Register(PreviewTouchMoveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnPreviewTouchMove(e)));
        Register(TouchMoveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnTouchMove(e)));
        Register(PreviewTouchUpEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnPreviewTouchUp(e)));
        Register(TouchUpEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnTouchUp(e)));
        Register(GotTouchCaptureEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnGotTouchCapture(e)));
    }

    /// <summary>Routes input events to their overridable handlers, part 7.</summary>
    private static void RegisterInputClassHandlers7()
    {
        Register(LostTouchCaptureEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnLostTouchCapture(e)));
        Register(TouchEnterEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnTouchEnter(e)));
        Register(TouchLeaveEvent, new EventHandler<TouchEventArgs>(static (sender, e) => ((ContentElement)sender!).OnTouchLeave(e)));
    }

    /// <summary>Registers a class handler for a routed event on this type.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
    private static void Register(RoutedEvent routedEvent, Delegate handler) => EventManager.RegisterClassHandler(typeof(ContentElement), routedEvent, handler);
}
