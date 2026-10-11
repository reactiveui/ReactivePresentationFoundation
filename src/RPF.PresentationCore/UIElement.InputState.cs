// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the pointer and keyboard state properties of an element.</summary>
public partial class UIElement
{
    /// <summary>Identifies the read-only keyboard focus within state.</summary>
    public static readonly DependencyProperty IsKeyboardFocusWithinProperty;

    /// <summary>Identifies the read-only mouse-over state.</summary>
    public static readonly DependencyProperty IsMouseOverProperty;

    /// <summary>Identifies the read-only direct mouse-over state.</summary>
    public static readonly DependencyProperty IsMouseDirectlyOverProperty;

    /// <summary>Identifies the read-only mouse capture state.</summary>
    public static readonly DependencyProperty IsMouseCapturedProperty;

    /// <summary>Identifies the read-only mouse capture-within state.</summary>
    public static readonly DependencyProperty IsMouseCaptureWithinProperty;

    /// <summary>Authorizes the keyboard manager to publish keyboard focus within an element.</summary>
    internal static readonly DependencyPropertyKey IsKeyboardFocusWithinPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsKeyboardFocusWithin),
        typeof(bool),
        typeof(UIElement),
        new(false, IsKeyboardFocusWithin_Changed));

    /// <summary>Authorizes the mouse device to publish whether the pointer is over an element.</summary>
    internal static readonly DependencyPropertyKey IsMouseOverPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsMouseOver),
        typeof(bool),
        typeof(UIElement),
        new(false));

    /// <summary>Authorizes the mouse device to publish whether the pointer is directly over an element.</summary>
    internal static readonly DependencyPropertyKey IsMouseDirectlyOverPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsMouseDirectlyOver),
        typeof(bool),
        typeof(UIElement),
        new(false, IsMouseDirectlyOver_Changed));

    /// <summary>Authorizes the mouse device to publish whether an element captured the mouse.</summary>
    internal static readonly DependencyPropertyKey IsMouseCapturedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsMouseCaptured),
        typeof(bool),
        typeof(UIElement),
        new(false, IsMouseCaptured_Changed));

    /// <summary>Authorizes the mouse device to publish whether the mouse capture is within an element.</summary>
    internal static readonly DependencyPropertyKey IsMouseCaptureWithinPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsMouseCaptureWithin),
        typeof(bool),
        typeof(UIElement),
        new(false, IsMouseCaptureWithin_Changed));

    /// <summary>Retains the immutable invocation snapshot for keyboard focus-within observers.</summary>
    private DependencyPropertyChangedEventHandler _isKeyboardFocusWithinChangedHandlers;

    /// <summary>Retains the immutable invocation snapshot for direct mouse-over observers.</summary>
    private DependencyPropertyChangedEventHandler _isMouseDirectlyOverChangedHandlers;

    /// <summary>Retains the immutable invocation snapshot for mouse capture observers.</summary>
    private DependencyPropertyChangedEventHandler _isMouseCapturedChangedHandlers;

    /// <summary>Retains the immutable invocation snapshot for mouse capture-within observers.</summary>
    private DependencyPropertyChangedEventHandler _isMouseCaptureWithinChangedHandlers;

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

    /// <summary>Gets whether this element or one of its visual descendants has keyboard focus.</summary>
    public bool IsKeyboardFocusWithin => (bool)GetValue(IsKeyboardFocusWithinProperty);

    /// <summary>Gets whether the pointer is over this element or one of its visual descendants.</summary>
    public bool IsMouseOver => (bool)GetValue(IsMouseOverProperty);

    /// <summary>Gets whether the pointer is directly over this element.</summary>
    public bool IsMouseDirectlyOver => (bool)GetValue(IsMouseDirectlyOverProperty);

    /// <summary>Gets whether this element has captured the mouse.</summary>
    public bool IsMouseCaptured => (bool)GetValue(IsMouseCapturedProperty);

    /// <summary>Gets whether the mouse is captured by this element or one of its visual descendants.</summary>
    public bool IsMouseCaptureWithin => (bool)GetValue(IsMouseCaptureWithinProperty);

    /// <summary>Captures the mouse to this element.</summary>
    /// <returns>Whether the capture was applied.</returns>
    public bool CaptureMouse() => Input.Mouse.Capture(this);

    /// <summary>Releases any mouse capture.</summary>
    public void ReleaseMouseCapture() => Input.Mouse.Capture(null);

    /// <summary>
    /// Publishes the keyboard focus within state of this element and the elements above it. As in WPF the chain does not end
    /// with the visual tree: focus inside a popup counts as focus within the popup and the elements above the popup.
    /// </summary>
    internal void UpdateKeyboardFocusWithin()
    {
        var focusedChain = (Input.Keyboard.FocusedElement as UIElement ?? (Input.Keyboard.FocusedElement as UIElement3D)?.GetUIElementAncestor()) is { } focused
            ? Input.MouseGeometry.InputChain(focused)
            : new List<UIElement>();
        var ancestors = Input.MouseGeometry.InputChain(this);
        for (var index = 0; index < ancestors.Count; index++)
        {
            var ancestor = ancestors[index];
            ancestor.SetKeyboardFocusWithin(focusedChain.Contains(ancestor));
        }
    }

    /// <summary>Publishes the keyboard focus within state of this element.</summary>
    /// <param name="value">Whether this element or a descendant has keyboard focus.</param>
    internal void SetKeyboardFocusWithin(bool value) => SetDerivedReadOnlyBoolean(IsKeyboardFocusWithinPropertyKey, _ => value);

    /// <summary>Publishes the direct mouse-over state of this element.</summary>
    /// <param name="value">Whether the pointer is directly over this element.</param>
    internal void SetMouseDirectlyOver(bool value) => SetDerivedReadOnlyBoolean(IsMouseDirectlyOverPropertyKey, _ => value);

    /// <summary>Publishes the mouse-over state of this element.</summary>
    /// <param name="value">Whether the pointer is over this element or a descendant.</param>
    internal void SetMouseOver(bool value) => SetDerivedReadOnlyBoolean(IsMouseOverPropertyKey, _ => value);

    /// <summary>Publishes the mouse capture state of this element.</summary>
    /// <param name="value">Whether this element captured the mouse.</param>
    internal void SetMouseCaptured(bool value) => SetDerivedReadOnlyBoolean(IsMouseCapturedPropertyKey, _ => value);

    /// <summary>Publishes the mouse capture-within state of this element.</summary>
    /// <param name="value">Whether the mouse is captured by this element or a descendant.</param>
    internal void SetMouseCaptureWithin(bool value) => SetDerivedReadOnlyBoolean(IsMouseCaptureWithinPropertyKey, _ => value);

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

    /// <summary>Dispatches a keyboard focus within change to the observers and the hook.</summary>
    /// <param name="owner">The element whose state changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsKeyboardFocusWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not UIElement element)
        {
            return;
        }

        element.OnIsKeyboardFocusWithinChanged(args);
        element._isKeyboardFocusWithinChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a direct mouse-over change to the observers and the hook.</summary>
    /// <param name="owner">The element whose state changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsMouseDirectlyOver_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not UIElement element)
        {
            return;
        }

        element.OnIsMouseDirectlyOverChanged(args);
        element._isMouseDirectlyOverChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a mouse capture change to the observers and the hook.</summary>
    /// <param name="owner">The element whose state changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsMouseCaptured_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not UIElement element)
        {
            return;
        }

        element.OnIsMouseCapturedChanged(args);
        element._isMouseCapturedChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a mouse capture-within change to the observers and the hook.</summary>
    /// <param name="owner">The element whose state changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsMouseCaptureWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not UIElement element)
        {
            return;
        }

        element.OnIsMouseCaptureWithinChanged(args);
        element._isMouseCaptureWithinChangedHandlers?.Invoke(element, args);
    }
}

#nullable restore annotations
