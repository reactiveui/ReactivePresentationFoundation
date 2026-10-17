// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable

namespace System.Windows;

/// <summary>Describes the previous and current values of a routed property change.</summary>
/// <typeparam name="T">The property value type.</typeparam>
public class RoutedPropertyChangedEventArgs<T> : RoutedEventArgs
{
    /// <summary>The value before the change.</summary>
    private readonly T _oldValue;

    /// <summary>The value after the change.</summary>
    private readonly T _newValue;

    /// <summary>Initializes a new instance of the <see cref="RoutedPropertyChangedEventArgs{T}"/> class.</summary>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The current value.</param>
    public RoutedPropertyChangedEventArgs(T oldValue, T newValue)
        : this(oldValue, newValue, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedPropertyChangedEventArgs{T}"/> class.</summary>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The current value.</param>
    /// <param name="routedEvent">The event identity.</param>
    public RoutedPropertyChangedEventArgs(T oldValue, T newValue, RoutedEvent routedEvent)
        : base(routedEvent)
    {
        _oldValue = oldValue;
        _newValue = newValue;
    }

    /// <summary>Gets the value before the change.</summary>
    public T OldValue => _oldValue;

    /// <summary>Gets the value after the change.</summary>
    public T NewValue => _newValue;

    /// <summary>Invokes the strongly typed property change handler.</summary>
    /// <param name="genericHandler">The handler to invoke.</param>
    /// <param name="genericTarget">The current object along the event route.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        RoutedPropertyChangedEventHandler<T> handler = (RoutedPropertyChangedEventHandler<T>)genericHandler;
        handler(genericTarget, this);
    }
}
