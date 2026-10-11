// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Provides effective visual-tree visibility.</summary>
public partial class UIElement
{
    /// <summary>Identifies the read-only effective visibility state.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsVisibleProperty;
#nullable restore annotations

    /// <summary>Authorizes publication of the effective visibility state.</summary>
    internal static readonly DependencyPropertyKey IsVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsVisible),
        typeof(bool),
        typeof(UIElement),
        new(false, OnIsVisibleChanged));

    /// <summary>Stores effective visibility separately from the requested visibility.</summary>
    private bool _isVisibleCache;

    /// <summary>Retains the immutable invocation snapshot for effective visibility observers.</summary>
    private DependencyPropertyChangedEventHandler? _isVisibleChangedHandlers;

    /// <summary>Retains the immutable invocation snapshot for focusability observers.</summary>
    private DependencyPropertyChangedEventHandler? _focusableChangedHandlers;

    /// <summary>Retains the immutable invocation snapshot for enabled-state observers.</summary>
    private DependencyPropertyChangedEventHandler? _isEnabledChangedHandlers;

    /// <summary>Counts occupied framework event keys in the shared event store.</summary>
    private int _frameworkEventHandlerKeyCount;

    /// <summary>Tracks the lazy shared event store, including an allocation followed by a rejected null add.</summary>
    private bool _eventHandlersStoreExists;

    /// <summary>Occurs when the effective visibility changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsVisibleChanged
    {
        add => AddIsVisibleChangedHandler(value);
        remove => RemoveIsVisibleChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Occurs when the effective focusability changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler FocusableChanged
    {
        add => AddFocusableChangedHandler(value);
        remove => RemoveFocusableChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Occurs when the effective enabled state changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsEnabledChanged
    {
        add => AddIsEnabledChangedHandler(value);
        remove => RemoveIsEnabledChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Gets whether this element is visible in a connected presentation tree.</summary>
    public bool IsVisible => _isVisibleCache;

    /// <summary>Reconciles an element or walks through a transparent visual subtree.</summary>
    /// <param name="visual">The root of the changed visual subtree.</param>
    internal static void UpdateIsVisibleSubtree(Media.Visual visual)
    {
        if (visual is UIElement element)
        {
            element.UpdateIsVisibleCache();
            return;
        }

        UpdateIsVisibleChildren(visual);
    }

    /// <summary>Reconciles each declared visual child in the order it is retrieved.</summary>
    /// <param name="visual">The visual whose immediate children are traversed.</param>
    internal static void UpdateIsVisibleChildren(Media.Visual visual)
    {
        var count = visual.DeclaredVisualChildrenCount;
        for (var index = 0; index < count; index++)
        {
            if (visual.DeclaredVisualChild(index) is { } child)
            {
                UpdateIsVisibleSubtree(child);
            }
        }

        (visual as Media.Media3D.Viewport3DVisual)?.RefreshHostedVisibility();
    }

    /// <summary>Reconciles effective visibility after a local, parent, or presentation change.</summary>
    internal void UpdateIsVisibleCache()
    {
        var visible = _visibilityCache == Visibility.Visible && IsVisibleAllowedByParent();
        if (_isVisibleCache == visible)
        {
            return;
        }

        _isVisibleCache = visible;
        SetValue(IsVisiblePropertyKey, visible);
    }

    /// <summary>Adds a framework event handler to the shared event store.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="storage">The event key's current delegate.</param>
    /// <param name="handler">The handler to append.</param>
    internal void AddFrameworkEventHandler<TDelegate>(ref TDelegate? storage, TDelegate handler)
        where TDelegate : Delegate
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        var wasEmpty = storage is null;
        storage = (TDelegate)Delegate.Combine(storage, handler)!;
        if (!wasEmpty)
        {
            return;
        }

        _frameworkEventHandlerKeyCount++;
    }

    /// <summary>Removes a framework event handler without reclaiming the shared store.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="storage">The event key's current delegate.</param>
    /// <param name="handler">The handler sequence to remove.</param>
    internal void RemoveFrameworkEventHandler<TDelegate>(ref TDelegate? storage, TDelegate handler)
        where TDelegate : Delegate
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        var wasOccupied = storage is not null;
        storage = (TDelegate?)Delegate.Remove(storage, handler);
        if (!wasOccupied || storage is not null)
        {
            return;
        }

        _frameworkEventHandlerKeyCount--;
    }

    /// <summary>Notifies observers before updating enabled-state interaction behavior.</summary>
    /// <param name="owner">The element whose enabled state changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void OnIsEnabledChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element.OnEnabledConstraintChanged(args);
    }

    /// <summary>Notifies observers before invalidating effective visibility on descendants.</summary>
    /// <param name="owner">The element whose effective visibility changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void OnIsVisibleChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element._isVisibleChangedHandlers?.Invoke(element, args);
        Input.InputManager.SafeCurrentNotifyHitTestInvalidated();
        UpdateIsVisibleChildren(element);
    }

    /// <summary>Schedules focus reevaluation and notifies observers of the committed focusability change.</summary>
    /// <param name="owner">The element whose focusability changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void OnFocusableChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        Input.Keyboard.ScheduleFocusReevaluation();
        var element = (UIElement)owner;
        element._focusableChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Allocates shared event storage before validating a private event handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsVisibleChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isVisibleChangedHandlers += handler;
    }

    /// <summary>Removes the last matching invocation sequence when shared event storage exists.</summary>
    /// <param name="handler">The observer sequence to remove.</param>
    private void RemoveIsVisibleChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        _isVisibleChangedHandlers -= handler;
        ReclaimEventHandlersStore();
    }

    /// <summary>Allocates shared event storage before validating a focusability handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddFocusableChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _focusableChangedHandlers += handler;
    }

    /// <summary>Removes the last matching focusability invocation sequence when shared storage exists.</summary>
    /// <param name="handler">The observer sequence to remove.</param>
    private void RemoveFocusableChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        _focusableChangedHandlers -= handler;
        ReclaimEventHandlersStore();
    }

    /// <summary>Allocates shared event storage before validating an enabled-state handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsEnabledChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isEnabledChangedHandlers += handler;
    }

    /// <summary>Removes the last matching enabled-state invocation sequence when shared storage exists.</summary>
    /// <param name="handler">The observer sequence to remove.</param>
    private void RemoveIsEnabledChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        _isEnabledChangedHandlers -= handler;
        ReclaimEventHandlersStore();
    }

    /// <summary>Reclaims shared storage once private and routed event registrations are empty.</summary>
    private void ReclaimEventHandlersStore()
    {
        if (_isVisibleChangedHandlers is not null || _focusableChangedHandlers is not null || _isEnabledChangedHandlers is not null ||
            _isHitTestVisibleChangedHandlers is not null || _isKeyboardFocusedChangedHandlers is not null ||
            _frameworkEventHandlerKeyCount != 0 || _handlers is { Count: not 0 })
        {
            return;
        }

        _eventHandlersStoreExists = false;
    }

    /// <summary>Determines whether a containing element or presentation source permits visibility.</summary>
    /// <returns>Whether the ancestor constraint permits visibility.</returns>
    private bool IsVisibleAllowedByParent()
    {
        for (var parent = InputParentVisual; parent is not null; parent = parent.InputParentVisual)
        {
            if (parent is UIElement element)
            {
                return element.IsVisible;
            }
        }

        return IsPresentationRoot;
    }
}
