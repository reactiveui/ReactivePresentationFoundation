// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores the identity and values delivered by a dependency property change.</summary>
internal readonly record struct DependencyPropertyChangeStorage
{
    /// <summary>Stores the property identity.</summary>
    private readonly DependencyProperty _property;

    /// <summary>Stores the original old identity.</summary>
    private readonly object? _oldValue;

    /// <summary>Stores the original new identity.</summary>
    private readonly object? _newValue;

    /// <summary>Distinguishes logical value notifications from equal-value source transitions.</summary>
    private readonly bool _isValueChange;

    /// <summary>Initializes a new instance of the <see cref="DependencyPropertyChangeStorage"/> struct.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="oldValue">The previous effective value.</param>
    /// <param name="newValue">The current effective value.</param>
    /// <param name="isValueChange">Whether the notification reports a logical value change.</param>
    internal DependencyPropertyChangeStorage(DependencyProperty property, object? oldValue, object? newValue, bool isValueChange = true)
    {
        _property = property;
        _oldValue = oldValue;
        _newValue = newValue;
        _isValueChange = isValueChange;
    }

    /// <summary>Gets the changed property.</summary>
    internal DependencyProperty Property => _property;

    /// <summary>Gets the original old identity without projecting an unresolved deferred reference.</summary>
    internal object? OldValueIdentity => _oldValue;

    /// <summary>Gets the previous effective value.</summary>
    internal object? OldValue => _oldValue is DependencyObject.DeferredPropertyValue reference ? reference.Read() : _oldValue;

    /// <summary>Gets the current effective value.</summary>
    internal object? NewValue => _newValue is DependencyObject.DeferredPropertyValue reference ? reference.Read() : _newValue;

    /// <summary>Gets whether this is a logical value notification.</summary>
    internal bool IsValueChange => _isValueChange;

    /// <summary>Preserves raw identities while creating an equal-value source-change notification.</summary>
    /// <returns>The source-only change.</returns>
    internal DependencyPropertyChangeStorage AsSourceChange() => new(_property, _oldValue, _newValue, false);

    /// <summary>Compares the identities delivered by two changes.</summary>
    /// <param name="other">The other change.</param>
    /// <returns>Whether the property and both values have the same identities.</returns>
    internal bool HasSameIdentity(in DependencyPropertyChangeStorage other) =>
        ReferenceEquals(Property, other.Property) && ReferenceEquals(_oldValue, other._oldValue) && ReferenceEquals(_newValue, other._newValue) && _isValueChange == other._isValueChange;
}
