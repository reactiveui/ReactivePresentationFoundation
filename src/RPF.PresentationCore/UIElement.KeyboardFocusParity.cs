// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Provides keyboard focus change notifications.</summary>
public partial class UIElement
{
    /// <summary>Retains the immutable invocation snapshot for keyboard focus observers.</summary>
    private DependencyPropertyChangedEventHandler? _isKeyboardFocusedChangedHandlers;

    /// <summary>Occurs when the keyboard focus state changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsKeyboardFocusedChanged
    {
        add => AddIsKeyboardFocusedChangedHandler(value);
        remove => RemoveIsKeyboardFocusedChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Publishes the keyboard manager's selected focus state.</summary>
    internal void UpdateKeyboardFocused()
    {
        SetDerivedReadOnlyBoolean(IsKeyboardFocusedPropertyKey, static owner => ReferenceEquals(Input.Keyboard.FocusedElement, owner));
        UpdateKeyboardFocusWithin();
    }

    /// <summary>Called before keyboard focus change event handlers.</summary>
    /// <param name="e">The committed dependency-property change.</param>
    protected virtual void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Dispatches a committed keyboard focus change.</summary>
    /// <param name="owner">The element whose focus changed.</param>
    /// <param name="args">The committed dependency-property change.</param>
    private static void IsKeyboardFocused_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement)owner;
        element.OnIsKeyboardFocusedChanged(args);
        element._isKeyboardFocusedChangedHandlers?.Invoke(element, args);
        if (args.NewValue is not true || !Automation.Provider.AutomationInteropProvider.ClientsAreListening)
        {
            return;
        }

        element.GetAutomationPeer()?.RaiseAutomationEvent(Automation.Peers.AutomationEvents.AutomationFocusChanged);
    }

    /// <summary>Allocates shared event storage before validating a keyboard focus handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsKeyboardFocusedChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isKeyboardFocusedChangedHandlers += handler;
    }

    /// <summary>Removes the last matching keyboard focus invocation sequence when shared storage exists.</summary>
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
}
