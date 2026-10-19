// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MultiBindingParitySample;

/// <summary>Combines names using the WPF-Samples normal and last-first parameter pattern.</summary>
public sealed class NameConverter : IMultiValueConverter
{
    /// <inheritdoc/>
    public object? Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(culture);
        return Array.Exists(values, static value => ReferenceEquals(value, DependencyProperty.UnsetValue))
            ? DependencyProperty.UnsetValue
            : (parameter as string) switch
        {
            "Nullable" => values[0],
            "FormatLastFirst" => $"{values[1]}, {values[0]}",
            "FormatCulture" => $"{values[0]} {values[1]} ({((decimal)values[2]).ToString("F1", culture)})",
            _ => $"{values[0]} {values[1]}",
        };
    }

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("This sample combines names through OneWay and OneTime bindings.");
}
