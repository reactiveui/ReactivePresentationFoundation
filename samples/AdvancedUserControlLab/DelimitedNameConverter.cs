// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace AdvancedUserControlLab;

/// <summary>Combines and splits two name values using a configurable delimiter.</summary>
public sealed class DelimitedNameConverter : IMultiValueConverter
{
    /// <summary>The number of name values in the aggregate.</summary>
    private const int NamePartCount = 2;

    /// <summary>Gets the number of reverse conversions.</summary>
    public int ConvertBackCallCount { get; private set; }

    /// <summary>Gets whether the latest reverse conversion received both string source types.</summary>
    public bool LastTargetTypesMatch { get; private set; }

    /// <inheritdoc/>
    public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
        string.Join(parameter as string ?? "|", values);

    /// <inheritdoc/>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
    {
        ConvertBackCallCount++;
        LastTargetTypesMatch = targetTypes is [var firstType, var lastType] && firstType == typeof(string) && lastType == typeof(string);
        var parts = ((string)value).Split(parameter as string ?? "|", NamePartCount);
        return parts.Length == NamePartCount ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
    }
}
