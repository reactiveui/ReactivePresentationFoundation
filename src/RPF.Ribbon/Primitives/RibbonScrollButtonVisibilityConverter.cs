// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/Primitives/RibbonScrollButtonVisibilityConverter.cs.
using System.Globalization;
using System.Windows.Data;
using MS.Internal;

namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>
/// Decides whether a scroll button of a ribbon is shown. The values are the visibility of the scroll bar, the offset, the extent and
/// the viewport of the scroll viewer; the parameter is the scroll position in percent at which the button is no use: 0 for the button
/// that scrolls back and 100 for the one that scrolls on.
/// </summary>
public sealed class RibbonScrollButtonVisibilityConverter : IMultiValueConverter
{
    /// <summary>The scroll position at the end of the content, in percent.</summary>
    private const double Full = 100.0;

    /// <summary>Converts the state of a scroll viewer into the visibility of a scroll button.</summary>
    /// <param name="values">The visibility of the scroll bar, the offset, the extent and the viewport.</param>
    /// <param name="targetType">The type of the target, which is not looked at.</param>
    /// <param name="parameter">The scroll position in percent at which the button is hidden, as a double or as text in the invariant culture.</param>
    /// <param name="culture">The culture, which is not looked at.</param>
    /// <returns>
    /// Visible when the scroll bar is visible, the content is larger than the viewport and the position is not the one of the parameter;
    /// otherwise collapsed. <see cref="DependencyProperty.UnsetValue"/> when the values or the parameter are not of the expected kinds.
    /// </returns>
    /// <exception cref="FormatException">The scroll bar is visible and the parameter is text that is no number.</exception>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (parameter is not (double or string) || values is not [Visibility scrollBarVisibility, double offset, double extent, double viewport])
        {
            return DependencyProperty.UnsetValue;
        }

        if (scrollBarVisibility != Visibility.Visible)
        {
            return Visibility.Collapsed;
        }

        // As in WPF the parameter is read before the sizes are compared, so text that is no number fails whatever the sizes are.
        var target = parameter is string text ? double.Parse(text, NumberFormatInfo.InvariantInfo) : (double)parameter;
        if (DoubleUtil.LessThanOrClose(extent, viewport))
        {
            return Visibility.Collapsed;
        }

        var percent = Math.Min(Full, Math.Max(0.0, offset * Full / (extent - viewport)));
        return DoubleUtil.AreClose(percent, target) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Converts nothing back: the binding leaves its sources alone.</summary>
    /// <param name="value">The value, which is not looked at.</param>
    /// <param name="targetTypes">The types of the sources, which are not looked at.</param>
    /// <param name="parameter">The parameter, which is not looked at.</param>
    /// <param name="culture">The culture, which is not looked at.</param>
    /// <returns>One <see cref="Binding.DoNothing"/>.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => [Binding.DoNothing];
}
