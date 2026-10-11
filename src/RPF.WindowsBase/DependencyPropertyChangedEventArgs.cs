// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides dependency property changed event args behavior.</summary>
/// <param name = "property">The property value.</param>
/// <param name = "oldValue">The oldValue value.</param>
/// <param name = "newValue">The newValue value.</param>
public sealed class DependencyPropertyChangedEventArgs(DependencyProperty property, object? oldValue, object? newValue) : EventArgs
{
    /// <summary>Gets the property.</summary>
    public DependencyProperty Property { get; } = property;

    /// <summary>Gets the old value.</summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>Gets the new value.</summary>
    public object? NewValue { get; } = newValue;
}
