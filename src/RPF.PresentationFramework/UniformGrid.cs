// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges children in equal cells with optional automatic row and column counts.</summary>
public class UniformGrid : Panel
{
    /// <summary>Identifies the number of rows, or zero for automatic sizing.</summary>
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows),
        typeof(int),
        typeof(UniformGrid),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsNonNegative);

    /// <summary>Identifies the number of columns, or zero for automatic sizing.</summary>
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
        nameof(Columns),
        typeof(int),
        typeof(UniformGrid),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsNonNegative);

    /// <summary>Identifies the leading empty cells in the first row.</summary>
    public static readonly DependencyProperty FirstColumnProperty = DependencyProperty.Register(
        nameof(FirstColumn),
        typeof(int),
        typeof(UniformGrid),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsNonNegative);

    /// <summary>The row count determined by the last measurement.</summary>
    private int _rows;

    /// <summary>The column count determined by the last measurement.</summary>
    private int _columns;

    /// <summary>Gets or sets the number of rows, or zero for automatic sizing.</summary>
    public int Rows { get => (int)GetValue(RowsProperty)!; set => SetValue(RowsProperty, value); }

    /// <summary>Gets or sets the number of columns, or zero for automatic sizing.</summary>
    public int Columns { get => (int)GetValue(ColumnsProperty)!; set => SetValue(ColumnsProperty, value); }

    /// <summary>Gets or sets the leading empty cells in the first row.</summary>
    public int FirstColumn { get => (int)GetValue(FirstColumnProperty)!; set => SetValue(FirstColumnProperty, value); }

    /// <summary>Measures every child against an equal cell constraint.</summary>
    /// <param name="availableSize">The available panel space.</param>
    /// <returns>The largest child size multiplied by the computed grid dimensions.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        UpdateDimensions();
        var constraint = new Size(availableSize.Width / _columns, availableSize.Height / _rows);
        var width = 0D;
        var height = 0D;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(constraint);
                width = Math.Max(width, child.DesiredSize.Width);
                height = Math.Max(height, child.DesiredSize.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(width * _columns, height * _rows);
    }

    /// <summary>Arranges all children, consuming cells only for non-collapsed children.</summary>
    /// <param name="finalSize">The allocated panel space.</param>
    /// <returns>The allocated panel size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = finalSize.Width / _columns;
        var height = finalSize.Height / _rows;
        var slot = (long)FirstColumn;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var row = (double)Math.DivRem(slot, _columns, out var column);
                child.Arrange(new(column * width, row * height, width, height));
                if (child.Visibility != Visibility.Collapsed)
                {
                    slot++;
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }

    /// <summary>Validates a grid dimension or leading cell count.</summary>
    /// <param name="value">The proposed dependency property value.</param>
    /// <returns>Whether the value is a non-negative integer.</returns>
    private static bool IsNonNegative(object? value) => value is int and >= 0;

    /// <summary>Counts children that occupy a cell.</summary>
    /// <returns>At least one cell for automatic grid dimension calculation.</returns>
    private int CountOccupiedCells()
    {
        var count = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                if (enumerator.Current.Visibility != Visibility.Collapsed)
                {
                    count++;
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return Math.Max(1, count);
    }

    /// <summary>Resolves dimensions using the native observed first-column reset order.</summary>
    private void UpdateDimensions()
    {
        _rows = Rows;
        _columns = Columns;
        if (FirstColumn >= _columns)
        {
            FirstColumn = 0;
        }

        if (_rows != 0 && _columns != 0)
        {
            return;
        }

        var count = CountOccupiedCells();
        if (_columns == 0)
        {
            if (_rows == 0)
            {
                _rows = (int)Math.Ceiling(Math.Sqrt(count));
                _columns = _rows;
            }
            else
            {
                _columns = (int)(((long)count + _rows - 1) / _rows);
            }
        }
        else
        {
            _rows = (int)(((long)count + FirstColumn + _columns - 1) / _columns);
        }
    }
}
