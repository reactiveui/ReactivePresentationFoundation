// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Documents;

#nullable disable annotations
/// <summary>Converts document zoom values to and from percentage text.</summary>
public sealed class ZoomPercentageConverter : IValueConverter
{
    /// <summary>The numeric pattern followed by a space and percent sign.</summary>
    private const int TrailingSpacedPercentPattern = 0;

    /// <summary>The numeric pattern followed immediately by a percent sign.</summary>
    private const int TrailingPercentPattern = 1;

    /// <summary>The percent sign followed immediately by the numeric pattern.</summary>
    private const int LeadingPercentPattern = 2;

    /// <summary>Formats a zoom value or returns it as a double.</summary>
    /// <param name="value">The zoom value, which must be a double.</param>
    /// <param name="targetType">The requested string, object, or double type.</param>
    /// <param name="parameter">An unused converter parameter.</param>
    /// <param name="culture">An unused culture; formatting uses the current culture.</param>
    /// <returns>The formatted percentage, the double value, or <see cref="DependencyProperty.UnsetValue"/> when conversion is unsupported.</returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (targetType is null)
        {
            return DependencyProperty.UnsetValue;
        }

        if (value is double percentage)
        {
            if (targetType == typeof(string) || targetType == typeof(object))
            {
                return double.IsNaN(percentage) || double.IsInfinity(percentage)
                    ? DependencyProperty.UnsetValue
                    : $"{percentage:0.##}%";
            }

            if (targetType == typeof(double))
            {
                return percentage;
            }
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Converts an integer, double, or percentage string to a zoom value.</summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="targetType">The requested type, which must be double.</param>
    /// <param name="parameter">An unused converter parameter.</param>
    /// <param name="culture">The culture used to parse strings and locate the percent symbol.</param>
    /// <returns>The double value or <see cref="DependencyProperty.UnsetValue"/> when conversion is unsupported or parsing fails.</returns>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (targetType != typeof(double) || value is null)
        {
            return DependencyProperty.UnsetValue;
        }

        if (value is int integer)
        {
            return (double)integer;
        }

        if (value is double number)
        {
            return number;
        }

        return value is string text ? ParsePercentage(text, culture) : DependencyProperty.UnsetValue;
    }

    /// <summary>Parses percentage text, preserving the framework's anticipated-error fallback.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="culture">The parsing culture.</param>
    /// <returns>The parsed value or the unset sentinel.</returns>
    private static object ParsePercentage(string text, CultureInfo culture)
    {
        try
        {
            if (culture is not null && !string.IsNullOrEmpty(text))
            {
                text = text.Trim();
                if (!culture.IsNeutralCulture && text.Length > 0 && culture.NumberFormat is not null)
                {
                    text = RemovePercentSymbol(text, culture);
                }

                return System.Convert.ToDouble(text, culture);
            }
        }
        catch (ArgumentOutOfRangeException)
        {
        }
        catch (ArgumentNullException)
        {
        }
        catch (FormatException)
        {
        }
        catch (OverflowException)
        {
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Removes one percent character according to the culture's positive pattern.</summary>
    /// <param name="text">The trimmed input text.</param>
    /// <param name="culture">The culture supplying the pattern and percent symbol.</param>
    /// <returns>The input with the matching leading or trailing character removed.</returns>
    [SuppressMessage("Performance", "PSH1221", Justification = "Preserve canonical linguistic IndexOf behavior for custom percent symbols.")]
    private static string RemovePercentSymbol(string text, CultureInfo culture)
    {
        return culture.NumberFormat.PercentPositivePattern switch
        {
            TrailingSpacedPercentPattern or TrailingPercentPattern
                when text.Length - 1 == text.LastIndexOf(culture.NumberFormat.PercentSymbol, StringComparison.CurrentCultureIgnoreCase) => text[..^1],
            LeadingPercentPattern when text.IndexOf(culture.NumberFormat.PercentSymbol, StringComparison.CurrentCultureIgnoreCase) == 0 => text[1..],
            _ => text,
        };
    }
}
#nullable restore annotations
