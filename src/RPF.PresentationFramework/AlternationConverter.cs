// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows.Controls;

#nullable disable annotations
/// <summary>Converts integers to and from objects in a repeating list.</summary>
[ContentProperty(nameof(Values))]
public class AlternationConverter : IValueConverter
{
    /// <summary>Stores the values in insertion order.</summary>
    private readonly List<object> _values = new();

    /// <summary>Gets the ordered, mutable list of converted values.</summary>
    public IList Values => _values;

    /// <summary>Returns the list value at the integer's wrapped index.</summary>
    /// <param name="o">The integer index.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The selected value, or <see cref="DependencyProperty.UnsetValue"/> for an empty list or a noninteger input.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public object Convert(object o, Type targetType, object parameter, CultureInfo culture)
    {
        if (o is not int index || _values.Count == 0)
        {
            return DependencyProperty.UnsetValue;
        }

        index %= _values.Count;
        if (index < 0)
        {
            index += _values.Count;
        }

        return _values[index];
    }

    /// <summary>Returns the first index of a value in the list.</summary>
    /// <param name="o">The value to find.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The first matching index, or -1 when the value is absent.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Retains parameter names from pinned WPF 10.0.13 public declarations.")]
    public object ConvertBack(object o, Type targetType, object parameter, CultureInfo culture) => _values.IndexOf(o);
}
#nullable restore annotations
