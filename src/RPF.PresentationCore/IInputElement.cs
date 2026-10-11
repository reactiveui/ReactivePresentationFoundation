// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes the keyboard, mouse, stylus and routed-event input contract.</summary>
public interface IInputElement
{
#nullable disable annotations
    /// <summary>Occurs when a physical key is pressed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler KeyDown;

    /// <summary>Occurs when a physical key is released.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler KeyUp;

    /// <summary>Occurs before a physical key is pressed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler PreviewKeyDown;

    /// <summary>Occurs before a physical key is released.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler PreviewKeyUp;

    /// <summary>Occurs when text is committed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.TextCompositionEventHandler TextInput;

    /// <summary>Occurs before text is committed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.TextCompositionEventHandler PreviewTextInput;

    /// <summary>Occurs when this element acquires keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyboardFocusChangedEventHandler GotKeyboardFocus;

    /// <summary>Occurs when this element loses keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyboardFocusChangedEventHandler LostKeyboardFocus;

    /// <summary>Occurs before this element acquires keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyboardFocusChangedEventHandler PreviewGotKeyboardFocus;

    /// <summary>Occurs before this element loses keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyboardFocusChangedEventHandler PreviewLostKeyboardFocus;

    /// <summary>Occurs when wheel input bubbles through this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseWheelEventHandler MouseWheel;

    /// <summary>Occurs when wheel input tunnels through this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseWheelEventHandler PreviewMouseWheel;

    /// <summary>Occurs when the left mouse button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler MouseLeftButtonDown;

    /// <summary>Occurs when the left mouse button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler MouseLeftButtonUp;

    /// <summary>Occurs when the right mouse button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler MouseRightButtonDown;

    /// <summary>Occurs when the right mouse button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler MouseRightButtonUp;

    /// <summary>Occurs before the left mouse button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler PreviewMouseLeftButtonDown;

    /// <summary>Occurs before the left mouse button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler PreviewMouseLeftButtonUp;

    /// <summary>Occurs before the right mouse button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler PreviewMouseRightButtonDown;

    /// <summary>Occurs before the right mouse button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseButtonEventHandler PreviewMouseRightButtonUp;

    /// <summary>Occurs when the mouse moves over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler MouseMove;

    /// <summary>Occurs before the mouse moves over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler PreviewMouseMove;

    /// <summary>Occurs when the pointer enters this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler MouseEnter;

    /// <summary>Occurs when the pointer leaves this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler MouseLeave;

    /// <summary>Occurs when this element gains mouse capture.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler GotMouseCapture;

    /// <summary>Occurs when this element loses mouse capture.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseEventHandler LostMouseCapture;

    /// <summary>Occurs before a stylus touches the digitizer over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusDownEventHandler PreviewStylusDown;

    /// <summary>Occurs when a stylus touches the digitizer over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusDownEventHandler StylusDown;

    /// <summary>Occurs before a stylus leaves the digitizer over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler PreviewStylusUp;

    /// <summary>Occurs when a stylus leaves the digitizer over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusUp;

    /// <summary>Occurs before a stylus moves over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler PreviewStylusMove;

    /// <summary>Occurs when a stylus moves over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusMove;

    /// <summary>Occurs before a stylus moves in the air over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler PreviewStylusInAirMove;

    /// <summary>Occurs when a stylus moves in the air over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusInAirMove;

    /// <summary>Occurs when a stylus enters this element's bounds.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusEnter;

    /// <summary>Occurs when a stylus leaves this element's bounds.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusLeave;

    /// <summary>Occurs before a stylus comes into range over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler PreviewStylusInRange;

    /// <summary>Occurs when a stylus comes into range over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusInRange;

    /// <summary>Occurs before a stylus moves out of range over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler PreviewStylusOutOfRange;

    /// <summary>Occurs when a stylus moves out of range over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler StylusOutOfRange;

    /// <summary>Occurs before a stylus system gesture over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusSystemGestureEventHandler PreviewStylusSystemGesture;

    /// <summary>Occurs when a stylus system gesture occurs over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusSystemGestureEventHandler StylusSystemGesture;

    /// <summary>Occurs when this element gains stylus capture.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler GotStylusCapture;

    /// <summary>Occurs when this element loses stylus capture.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusEventHandler LostStylusCapture;

    /// <summary>Occurs when a stylus button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusButtonEventHandler StylusButtonDown;

    /// <summary>Occurs when a stylus button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusButtonEventHandler StylusButtonUp;

    /// <summary>Occurs before a stylus button is pressed over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusButtonEventHandler PreviewStylusButtonDown;

    /// <summary>Occurs before a stylus button is released over this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.StylusButtonEventHandler PreviewStylusButtonUp;

    /// <summary>Gets whether the stylus is over this element or one of its descendants.</summary>
    bool IsStylusOver { get; }

    /// <summary>Gets whether the stylus is directly over this element.</summary>
    bool IsStylusDirectlyOver { get; }

    /// <summary>Gets whether this element has captured the stylus.</summary>
    bool IsStylusCaptured { get; }

    /// <summary>Gets whether this element is enabled.</summary>
    bool IsEnabled { get; }

    /// <summary>Gets whether this element holds keyboard focus.</summary>
    bool IsKeyboardFocused { get; }

    /// <summary>Gets whether this element or one of its descendants holds keyboard focus.</summary>
    bool IsKeyboardFocusWithin { get; }

    /// <summary>Gets whether the pointer is over this element or one of its descendants.</summary>
    bool IsMouseOver { get; }

    /// <summary>Gets whether the pointer is directly over this element.</summary>
    bool IsMouseDirectlyOver { get; }

    /// <summary>Gets whether this element has captured the mouse.</summary>
    bool IsMouseCaptured { get; }

    /// <summary>Gets or sets whether keyboard focus is permitted.</summary>
    bool Focusable { get; set; }

    /// <summary>Requests keyboard focus.</summary>
    /// <returns>Whether this element received focus.</returns>
    bool Focus();

    /// <summary>Captures the mouse to this element.</summary>
    /// <returns>Whether the capture was applied.</returns>
    bool CaptureMouse();

    /// <summary>Releases any mouse capture.</summary>
    void ReleaseMouseCapture();

    /// <summary>Captures the stylus to this element.</summary>
    /// <returns>Whether the capture was applied.</returns>
    bool CaptureStylus();

    /// <summary>Releases any stylus capture.</summary>
    void ReleaseStylusCapture();

    /// <summary>Adds a typed routed-event handler.</summary>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The callback.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void AddHandler(RoutedEvent routedEvent, Delegate handler);

    /// <summary>Removes a typed routed-event handler.</summary>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The callback.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void RemoveHandler(RoutedEvent routedEvent, Delegate handler);

    /// <summary>Raises an event through the element's route.</summary>
    /// <param name="e">The routed event arguments.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void RaiseEvent(RoutedEventArgs e);
#nullable restore annotations
}
