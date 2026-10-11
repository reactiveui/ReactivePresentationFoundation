// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Provides the keyboard-focus change notification for content elements.</summary>
public partial class ContentElement
{
    /// <summary>Retains keyboard-focus observers as an immutable multicast delegate.</summary>
    private DependencyPropertyChangedEventHandler? _isKeyboardFocusedChangedHandlers;

    /// <summary>Tracks the lazy store shared by private and routed event handlers.</summary>
    private bool _eventHandlersStoreExists;

    /// <summary>Occurs when the keyboard-focus dependency property changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsKeyboardFocusedChanged
    {
        add => AddIsKeyboardFocusedChangedHandler(value);
        remove => RemoveIsKeyboardFocusedChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Called before the public keyboard-focus change event is raised.</summary>
    /// <param name="e">The dependency-property change.</param>
    protected virtual void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Dispatches the committed keyboard-focus change through the virtual hook and event.</summary>
    /// <param name="owner">The content element whose property changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsKeyboardFocused_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (ContentElement)owner;
        element.OnIsKeyboardFocusedChanged(args);
        element._isKeyboardFocusedChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Allocates shared event storage before validating a private event handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsKeyboardFocusedChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isKeyboardFocusedChangedHandlers += handler;
    }

    /// <summary>Removes the last matching invocation sequence when shared storage exists.</summary>
    /// <param name="handler">The observer sequence to remove.</param>
    private void RemoveIsKeyboardFocusedChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        if (!_eventHandlersStoreExists)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(handler);
        _isKeyboardFocusedChangedHandlers -= handler;
        ReclaimEventHandlersStore();
    }

    /// <summary>Reclaims shared storage after all private and routed registrations are gone.</summary>
    private void ReclaimEventHandlersStore()
    {
        if (_isKeyboardFocusedChangedHandlers is not null || _isEnabledChangedHandlers is not null || _handlers.Count != 0)
        {
            return;
        }

        _eventHandlersStoreExists = false;
    }
}
