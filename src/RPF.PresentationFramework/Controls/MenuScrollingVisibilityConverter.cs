// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Determines the visibility of repeat buttons in scrolling menus.</summary>
public sealed class MenuScrollingVisibilityConverter : IMultiValueConverter
{
    /// <summary>Converts scrollbar visibility, offset, extent, and viewport into button visibility.</summary>
    /// <param name="values">Scrollbar visibility, vertical offset, extent height, and viewport height.</param>
    /// <param name="targetType">Target type.</param>
    /// <param name="parameter">The boundary percentage as a double or invariant string.</param>
    /// <param name="culture">Conversion culture.</param>
    /// <returns>Button visibility, or the unset sentinel for invalid input types.</returns>
    [SuppressMessage("Maintainability", "SST1473", Justification = "Preserve the canonical WPF exact extent and viewport comparison, including NaN behavior.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1442", Justification = "Preserve WPF's canonical validation and arithmetic branch order.")]
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        const int ExpectedValueCount = 4;
        const double MaximumPercent = 100.0;

        if (parameter is null || values is null || values.Length != ExpectedValueCount ||
            values[0] is not Visibility || values[1] is not double ||
            values[2] is not double || values[3] is not double)
        {
            return DependencyProperty.UnsetValue;
        }

        if (parameter is not double && parameter is not string)
        {
            return DependencyProperty.UnsetValue;
        }

        if ((Visibility)values[0] == Visibility.Visible)
        {
            double target = parameter is string text
                ? double.Parse(text, NumberFormatInfo.InvariantInfo)
                : (double)parameter;
            double verticalOffset = (double)values[1];
            double extentHeight = (double)values[2];
            double viewportHeight = (double)values[3];
            if (extentHeight != viewportHeight)
            {
                double percent = Math.Min(MaximumPercent, Math.Max(0.0, verticalOffset * MaximumPercent / (extentHeight - viewportHeight)));
                if (AreClose(percent, target))
                {
                    return Visibility.Collapsed;
                }
            }

            return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    /// <summary>Returns a single do-nothing sentinel because reverse conversion is unsupported.</summary>
    /// <param name="value">Target value.</param>
    /// <param name="targetTypes">Source types.</param>
    /// <param name="parameter">Converter parameter.</param>
    /// <param name="culture">Conversion culture.</param>
    /// <returns>A new array containing the binding do-nothing sentinel.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        [Binding.DoNothing];

    /// <summary>Compares values using the canonical WPF DoubleUtil.AreClose arithmetic.</summary>
    /// <param name="value1">The first value to compare.</param>
    /// <param name="value2">The second value to compare.</param>
    /// <returns>Whether the values are equal or within the canonical relative tolerance.</returns>
    [SuppressMessage("Maintainability", "SST1473", Justification = "Preserve the canonical WPF exact equality fast path, including infinity and NaN behavior.")]
    private static bool AreClose(double value1, double value2)
    {
        const double ToleranceOffset = 10.0;
        const double DoubleEpsilon = 2.220_446_049_250_313_1e-016;

        if (value1 == value2)
        {
            return true;
        }

        double epsilon = (Math.Abs(value1) + Math.Abs(value2) + ToleranceOffset) * DoubleEpsilon;
        double delta = value1 - value2;
        return -epsilon < delta && epsilon > delta;
    }
}

#nullable restore annotations
