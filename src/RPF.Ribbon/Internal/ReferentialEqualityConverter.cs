// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/GenericValueConverters.cs.
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Converts values to true when they are all the same object.</summary>
internal sealed class ReferentialEqualityConverter : IMultiValueConverter
{
    /// <summary>The number of values that make a comparison.</summary>
    private const int MinimumValueCount = 2;

    /// <summary>Compares values for referential equality.</summary>
    /// <param name="values">The values to compare.</param>
    /// <param name="targetType">The type of the target property; not used.</param>
    /// <param name="parameter">The parameter of the converter; not used.</param>
    /// <param name="culture">The culture; not used.</param>
    /// <returns>True when the values are all the same object; false when they are not, or when there are fewer than two.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < MinimumValueCount)
        {
            return false;
        }

        for (var index = 1; index < values.Length; index++)
        {
            if (!ReferenceEquals(values[0], values[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Not supported.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetTypes">The types of the source properties.</param>
    /// <param name="parameter">The parameter of the converter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Nothing.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
