// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Converts the frozen state of the row details to a <see cref="SelectiveScrollingOrientation"/>.</summary>
internal sealed class RowDetailsScrollingValueConverter : IValueConverter
{
#nullable disable annotations
    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? SelectiveScrollingOrientation.None : SelectiveScrollingOrientation.Horizontal;

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
#nullable restore annotations
}
