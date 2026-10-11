// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Creates the opacity mask that leaves a gap in a GroupBox border around its header.</summary>
public class BorderGapMaskConverter : IMultiValueConverter
{
    /// <summary>The number of values the converter reads: header width, border width and border height.</summary>
    private const int ValueCount = 3;

    /// <summary>The number of rows the side bars span, and the second row index used by the header cell.</summary>
    private const int RowCount = 2;

    /// <summary>The column index of the right-hand bar.</summary>
    private const int ThirdColumn = 2;

    /// <summary>Converts the header width, border width and border height into a visual brush mask.</summary>
    /// <param name="values">The header width, border width and border height.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="parameter">The width of the line to the left of the header, as a number or a string.</param>
    /// <param name="culture">The culture information.</param>
    /// <returns>A visual brush for the border's opacity mask, or null when the border has no size.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (!IsValidInput(values, parameter))
        {
            return DependencyProperty.UnsetValue;
        }

        double headerWidth = (double)values[0];
        double borderWidth = (double)values[1];
        double borderHeight = (double)values[2];

        // A grid with zero width or height cannot form a mask.
        if (borderWidth == 0 || borderHeight == 0)
        {
            return null;
        }

        double lineWidth = parameter is string text
            ? double.Parse(text, NumberFormatInfo.InvariantInfo)
            : (double)parameter;

        return new VisualBrush(CreateMaskGrid(headerWidth, borderWidth, borderHeight, lineWidth));
    }

    /// <summary>Not supported; returns the do-nothing marker for every source.</summary>
    /// <param name="value">The value produced by the target.</param>
    /// <param name="targetTypes">The target types.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <param name="culture">The culture information.</param>
    /// <returns>An array containing <see cref="Binding.DoNothing"/>.</returns>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return [Binding.DoNothing];
    }

    /// <summary>Checks that the values are three doubles and the parameter is a double or a string.</summary>
    /// <param name="values">The converter input values.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <returns>True when the input is valid.</returns>
    private static bool IsValidInput(object[] values, object parameter)
    {
        return parameter is double or string
            && values is { Length: ValueCount }
            && values[0] is double
            && values[1] is double
            && values[2] is double;
    }

    /// <summary>Builds the three-column mask grid used as the border's opacity mask.</summary>
    /// <param name="headerWidth">The width of the header column.</param>
    /// <param name="borderWidth">The width of the grid.</param>
    /// <param name="borderHeight">The height of the grid.</param>
    /// <param name="lineWidth">The width of the first column.</param>
    /// <returns>The mask grid.</returns>
    private static Grid CreateMaskGrid(double headerWidth, double borderWidth, double borderHeight, double lineWidth)
    {
        Grid grid = new() { Width = borderWidth, Height = borderHeight };

        grid.ColumnDefinitions.Add(new() { Width = new(lineWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(headerWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });

        grid.RowDefinitions.Add(new() { Height = new(borderHeight / RowCount) });
        grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });

        Rectangle rectColumn1 = new() { Fill = Brushes.Black };
        Rectangle rectColumn2 = new() { Fill = Brushes.Black };
        Rectangle rectColumn3 = new() { Fill = Brushes.Black };

        Grid.SetRowSpan(rectColumn1, RowCount);
        Grid.SetRow(rectColumn1, 0);
        Grid.SetColumn(rectColumn1, 0);

        Grid.SetRow(rectColumn2, 1);
        Grid.SetColumn(rectColumn2, 1);

        Grid.SetRowSpan(rectColumn3, RowCount);
        Grid.SetRow(rectColumn3, 0);
        Grid.SetColumn(rectColumn3, ThirdColumn);

        _ = grid.Children.Add(rectColumn1);
        _ = grid.Children.Add(rectColumn2);
        _ = grid.Children.Add(rectColumn3);

        return grid;
    }
}

#nullable restore annotations
