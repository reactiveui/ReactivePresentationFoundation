// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations
/// <summary>Converts Boolean values to and from visibility values.</summary>
[Localizability(LocalizationCategory.NeverLocalize)]
public sealed class BooleanToVisibilityConverter : Data.IValueConverter
{
    /// <summary>Converts a Boolean value to a visibility value.</summary>
    /// <param name="value">The Boolean or nullable Boolean value to convert.</param>
    /// <param name="targetType">The target type. This parameter is not used.</param>
    /// <param name="parameter">The converter parameter. This parameter is not used.</param>
    /// <param name="culture">The conversion culture. This parameter is not used.</param>
    /// <returns>Visible for true; otherwise, Collapsed.</returns>
    public object Convert(object value, Type targetType, object parameter, Globalization.CultureInfo culture) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Converts a visibility value to a Boolean value.</summary>
    /// <param name="value">The visibility value to convert.</param>
    /// <param name="targetType">The target type. This parameter is not used.</param>
    /// <param name="parameter">The converter parameter. This parameter is not used.</param>
    /// <param name="culture">The conversion culture. This parameter is not used.</param>
    /// <returns>True for Visible; otherwise, false.</returns>
    public object ConvertBack(object value, Type targetType, object parameter, Globalization.CultureInfo culture) =>
        value is Visibility.Visible;
}
#nullable restore annotations
