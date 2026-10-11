// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Converts a <see cref="DataGridHeadersVisibility"/> and the header kind in the parameter to a <see cref="Visibility"/>.</summary>
internal sealed class DataGridHeadersVisibilityConverter : IValueConverter
{
#nullable disable annotations
    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var visible = value is DataGridHeadersVisibility headers && parameter is DataGridHeadersVisibility kind && Shows(headers, kind);
        if (targetType != typeof(Visibility))
        {
            return DependencyProperty.UnsetValue;
        }

        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
#nullable restore annotations

    /// <summary>Determines whether a header setting shows a kind of header.</summary>
    /// <param name="headers">The headers setting of the grid.</param>
    /// <param name="kind">The kind of header.</param>
    /// <returns>True when the header is shown.</returns>
    private static bool Shows(DataGridHeadersVisibility headers, DataGridHeadersVisibility kind) => headers switch
    {
        DataGridHeadersVisibility.All => true,
        DataGridHeadersVisibility.Column => kind is DataGridHeadersVisibility.Column or DataGridHeadersVisibility.None,
        DataGridHeadersVisibility.Row => kind is DataGridHeadersVisibility.Row or DataGridHeadersVisibility.None,
        _ => false,
    };
}
