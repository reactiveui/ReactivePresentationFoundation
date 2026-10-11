// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Evaluates and updates a binding against a data item without a visual tree.</summary>
internal sealed class DataGridBindingProbe : FrameworkElement
{
    /// <summary>Identifies the dependency property that receives the evaluated binding.</summary>
    internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(DataGridBindingProbe),
        new(null));

    /// <summary>Gets or sets the evaluated value.</summary>
    internal object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>Reads the value a binding yields for an item.</summary>
    /// <param name="binding">The binding to evaluate.</param>
    /// <param name="item">The data item that is the binding source.</param>
    /// <returns>The evaluated value.</returns>
    internal static object? Read(BindingBase binding, object item)
    {
        var probe = new DataGridBindingProbe { DataContext = item };
        _ = BindingOperations.SetBinding(probe, ValueProperty, binding);
        return probe.Value;
    }

    /// <summary>Writes a value through a binding to an item.</summary>
    /// <param name="binding">The binding to write through.</param>
    /// <param name="item">The data item that is the binding source.</param>
    /// <param name="value">The value to write.</param>
    internal static void Write(BindingBase binding, object item, object? value)
    {
        var probe = new DataGridBindingProbe { DataContext = item };
        var expression = BindingOperations.SetBinding(probe, ValueProperty, binding);
        probe.Value = value;
        expression.UpdateSource();
    }
}
