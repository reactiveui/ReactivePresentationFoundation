// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon scroll button visibility converter.</summary>
public sealed class RibbonScrollButtonVisibilityConverter : IMultiValueConverter
{
    /// <summary>Performs the convert operation.</summary>
    /// <param name="values">The values.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The object.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("RibbonScrollButtonVisibilityConverter.Convert is not implemented by RPF yet.");

    /// <summary>Performs the convert back operation.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetTypes">The target types.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The object.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("RibbonScrollButtonVisibilityConverter.ConvertBack is not implemented by RPF yet.");
}
