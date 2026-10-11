// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the effective hit-test visibility dependency property.</summary>
public partial class UIElement
{
    /// <summary>Identifies whether this element and its descendants participate in input hit testing.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsHitTestVisibleProperty = DependencyProperty.Register(
        nameof(IsHitTestVisible),
        typeof(bool),
        typeof(UIElement),
        new UIPropertyMetadata(true, OnIsHitTestVisibleChanged, CoerceIsHitTestVisible));
#nullable restore annotations

    /// <summary>Retains the immutable invocation snapshot for hit-test visibility observers.</summary>
    private DependencyPropertyChangedEventHandler? _isHitTestVisibleChangedHandlers;

    /// <summary>Occurs when the effective hit-test visibility changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsHitTestVisibleChanged
    {
        add => AddIsHitTestVisibleChangedHandler(value);
        remove => RemoveIsHitTestVisibleChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Gets or sets whether this element can participate in input hit testing.</summary>
    public bool IsHitTestVisible { get => (bool)GetValue(IsHitTestVisibleProperty)!; set => SetValue(IsHitTestVisibleProperty, value); }

    /// <summary>Checks the nearest UI element at or above a visual parent.</summary>
    /// <param name="parent">The parent visual at which to begin.</param>
    /// <returns>Whether the containing UI element constrains hit-test visibility.</returns>
    internal static bool IsHitTestVisibleParentConstrained(Visual parent)
    {
        for (Visual? current = parent; current is not null; current = current.ParentVisual)
        {
            if (current is UIElement element)
            {
                return !element.IsHitTestVisible;
            }
        }

        return false;
    }

    /// <summary>Coerces the first UI elements reached through a visual subtree.</summary>
    /// <param name="visual">The changed visual subtree.</param>
    internal static void UpdateHitTestVisibilitySubtree(Visual visual)
    {
        if (visual is UIElement element)
        {
            element.CoerceValue(IsHitTestVisibleProperty);
            return;
        }

        UpdateHitTestVisibilityChildren(visual);
    }

    /// <summary>Synchronizes hit-test visibility when a constraining visual parent changes.</summary>
    /// <param name="oldParent">The previous visual parent, or null when attaching.</param>
#nullable disable annotations
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
    {
        var parent = ParentVisual ?? oldParent as Visual;
        if (parent is not null && IsHitTestVisibleParentConstrained(parent))
        {
            CoerceValue(IsHitTestVisibleProperty);
        }

        base.OnVisualParentChanged(oldParent);
    }

    /// <summary>Constrains a true base value by the nearest containing UI element.</summary>
    /// <param name="owner">The element being coerced.</param>
    /// <param name="value">The proposed base value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceIsHitTestVisible(DependencyObject owner, object value)
    {
        var parent = ((UIElement)owner).ParentVisual;
        return (bool)value && parent is not null && IsHitTestVisibleParentConstrained(parent) ? false : value;
    }

    /// <summary>Raises the event before updating effective values on visual descendants.</summary>
    /// <param name="owner">The element whose effective value changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void OnIsHitTestVisibleChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element._isHitTestVisibleChangedHandlers?.Invoke(element, args);
        Input.InputManager.SafeCurrentNotifyHitTestInvalidated();
        UpdateHitTestVisibilityChildren(element);
    }

    /// <summary>Visits declared visual children in live index order using the captured child count.</summary>
    /// <param name="visual">The visual whose children are traversed.</param>
    private static void UpdateHitTestVisibilityChildren(Visual visual)
    {
        var count = visual.DeclaredVisualChildrenCount;
        for (var index = 0; index < count; index++)
        {
            if (visual.DeclaredVisualChild(index) is { } child)
            {
                UpdateHitTestVisibilitySubtree(child);
            }
        }
    }

    /// <summary>Allocates shared event storage before validating a hit-test visibility handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsHitTestVisibleChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isHitTestVisibleChangedHandlers += handler;
    }

    /// <summary>Removes the last matching invocation sequence when shared storage exists.</summary>
    /// <param name="handler">The observer sequence to remove.</param>
    private void RemoveIsHitTestVisibleChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        _isHitTestVisibleChangedHandlers -= handler;
        ReclaimEventHandlersStore();
    }
}
