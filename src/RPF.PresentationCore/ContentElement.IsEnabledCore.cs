// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the overridable contribution to effective content enabled state.</summary>
public partial class ContentElement
{
    /// <summary>Retains enabled-state observers as an immutable multicast delegate.</summary>
    private DependencyPropertyChangedEventHandler? _isEnabledChangedHandlers;

    /// <summary>Occurs when the effective enabled value changes.</summary>
    /// <remarks>WPF requires this non-generic delegate with struct arguments; changing it breaks API compatibility.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Matches the WPF DependencyPropertyChangedEventHandler API.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Matches the WPF DependencyPropertyChangedEventHandler API with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsEnabledChanged
    {
        add => AddIsEnabledChangedHandler(value);
        remove => RemoveIsEnabledChangedHandler(value);
    }
#nullable restore annotations

    /// <summary>Gets whether the content element's implementation permits interaction.</summary>
    /// <remarks>Derived implementations must coerce <see cref="IsEnabledProperty"/> when their requirements change.</remarks>
    protected virtual bool IsEnabledCore => true;

    /// <summary>Notifies observers before scheduling keyboard eligibility maintenance.</summary>
    /// <param name="args">The committed effective dependency-property change.</param>
    private void OnEnabledChanged(DependencyPropertyChangedEventArgs args)
    {
        EnabledConstraint.Notify(this, () => _isEnabledChangedHandlers?.Invoke(this, args), Input.Keyboard.ScheduleFocusReevaluation);
    }

    /// <summary>Allocates shared event storage before validating a private event handler.</summary>
    /// <param name="handler">The observer to append.</param>
    private void AddIsEnabledChangedHandler(DependencyPropertyChangedEventHandler handler)
    {
        _eventHandlersStoreExists = true;
        ArgumentNullException.ThrowIfNull(handler);
        _isEnabledChangedHandlers += handler;
    }

    /// <summary>Removes the last matching invocation sequence when shared storage exists.</summary>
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
}
