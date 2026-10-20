// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Arranges overflowed tool bar items in rows that wrap at the wrap width.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1201", Justification = "The static constructor sets the WPF default alignment before the dependency property fields.")]
public class ToolBarOverflowPanel : Panel
{
    /// <summary>Initializes the overflow panel defaults, which centre the panel in its slot as WPF does.</summary>
    static ToolBarOverflowPanel()
    {
        HorizontalAlignmentProperty.OverrideMetadata(typeof(ToolBarOverflowPanel), new FrameworkPropertyMetadata(HorizontalAlignment.Center));
        VerticalAlignmentProperty.OverrideMetadata(typeof(ToolBarOverflowPanel), new FrameworkPropertyMetadata(VerticalAlignment.Center));
    }

    /// <summary>Identifies the WrapWidth dependency property.</summary>
    public static readonly DependencyProperty WrapWidthProperty = DependencyProperty.Register(
        nameof(WrapWidth),
        typeof(double),
        typeof(ToolBarOverflowPanel),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Gets or sets the width at which items wrap onto a new row; NaN wraps at the available width.</summary>
    public double WrapWidth { get => (double)GetValue(WrapWidthProperty)!; set => SetValue(WrapWidthProperty, value); }

    /// <summary>Measures the items into wrapping rows and returns the bounding size of those rows.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size of the wrapped rows.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var limit = double.IsNaN(WrapWidth) ? constraint.Width : WrapWidth;
        double rowWidth = 0;
        double rowHeight = 0;
        double width = 0;
        double height = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
                var size = child.DesiredSize;
                if (rowWidth > 0 && rowWidth + size.Width > limit)
                {
                    width = Math.Max(width, rowWidth);
                    height += rowHeight;
                    rowWidth = 0;
                    rowHeight = 0;
                }

                rowWidth += size.Width;
                rowHeight = Math.Max(rowHeight, size.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        width = Math.Max(width, rowWidth);
        height += rowHeight;
        return new(width, height);
    }

    /// <summary>Places the items left to right, wrapping onto a new row at the wrap width.</summary>
    /// <param name="arrangeBounds">The final bounds of the panel.</param>
    /// <returns>The arranged size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var limit = double.IsNaN(WrapWidth) ? arrangeBounds.Width : WrapWidth;
        double x = 0;
        double y = 0;
        double rowHeight = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var size = child.DesiredSize;
                if (x > 0 && x + size.Width > limit)
                {
                    x = 0;
                    y += rowHeight;
                    rowHeight = 0;
                }

                child.Arrange(new(x, y, size.Width, size.Height));
                x += size.Width;
                rowHeight = Math.Max(rowHeight, size.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return arrangeBounds;
    }
}
