// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Controls/ViewIsGridViewConverter.cs.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace Fluent.Controls;

/// <summary>Tells whether the view of a list view is a grid view.</summary>
internal sealed class ViewIsGridViewConverter : IValueConverter
{
    /// <summary>Tells whether a value is a grid view.</summary>
    /// <param name="value">The view.</param>
    /// <param name="targetType">The type of the target property.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>True when the value is a <see cref="GridView"/>; otherwise false.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is GridView;

    /// <summary>Not supported.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetType">The type of the source.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
