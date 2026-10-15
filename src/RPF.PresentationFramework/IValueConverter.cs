// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations
// Preserve the nullable-oblivious WPF interface contract for existing converter implementations.
/// <summary>Converts values between binding source and target types.</summary>
public interface IValueConverter
{
    /// <summary>Converts a source value for the target.</summary>
    /// <param name="value">The source value.</param>
    /// <param name="targetType">The target property type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The converted value.</returns>
    object Convert(object value, Type targetType, object parameter, Globalization.CultureInfo culture);

    /// <summary>Converts a target value for the source.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="targetType">The source property type.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The converted value.</returns>
    object ConvertBack(object value, Type targetType, object parameter, Globalization.CultureInfo culture);
}
#nullable restore annotations
