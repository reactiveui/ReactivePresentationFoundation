// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Controls/FallbackBrushConverter.cs.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Fluent.Controls;

/// <summary>Converts a color or a solid color brush to a brush, and anything else to red.</summary>
internal sealed class FallbackBrushConverter : IValueConverter
{
    /// <summary>Converts a color or a brush to a brush.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetType">The type of the target property.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The brush; red where the value is neither a color nor a solid color brush, so that an invalid binding is visible.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        SolidColorBrush brush => brush,
        Color color => new SolidColorBrush(color),
        _ => Brushes.Red,
    };

    /// <summary>Not supported.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetType">The type of the source.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
