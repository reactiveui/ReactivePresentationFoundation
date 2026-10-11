// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Controls/AnimationFactorToValueConverter.cs.
using System.Globalization;
using System.Windows.Data;

namespace Fluent.Controls;

/// <summary>Multiplies the full value of an animation with its current factor.</summary>
internal sealed class AnimationFactorToValueConverter : IMultiValueConverter
{
    /// <summary>The parameter that negates the factor.</summary>
    private const string NegativeParameter = "negative";

    /// <summary>Multiplies the value in the first position with the factor in the second.</summary>
    /// <param name="values">The full value and the factor.</param>
    /// <param name="targetType">The type of the target property.</param>
    /// <param name="parameter">The text negative to negate the factor.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The product, or zero when a value is not a number.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not double completeValue)
        {
            return 0.0;
        }

        if (values[1] is not double factor || double.IsNaN(factor))
        {
            return 0.0;
        }

        if (parameter is NegativeParameter)
        {
            factor = -factor;
        }

        return factor * completeValue;
    }

    /// <summary>Not supported.</summary>
    /// <param name="value">The value.</param>
    /// <param name="targetTypes">The types of the sources.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
