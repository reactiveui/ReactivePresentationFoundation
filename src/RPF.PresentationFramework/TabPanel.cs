// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TabPanel.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// Arranges the tab headers of a <see cref="TabControl"/> along the edge given by its <see cref="TabControl.TabStripPlacement"/>: in rows
/// that flow when the headers do not fit, for a strip at the top or the bottom, and in one column for a strip on the left or the right.
/// </summary>
public class TabPanel : Panel
{
    /// <summary>Stores the number of rows calculated in measure and used in arrange.</summary>
    private int _numRows = 1;

    /// <summary>Stores the number of headers, without the collapsed ones.</summary>
    private int _numHeaders;

    /// <summary>Stores the largest height of the headers.</summary>
    private double _rowHeight;

    /// <summary>Initializes static members of the <see cref="TabPanel"/> class.</summary>
    static TabPanel()
    {
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(TabPanel), new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(TabPanel), new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
    }

    /// <summary>Gets the edge of the tab control that the headers are placed along.</summary>
    private Dock TabStripPlacement => TemplatedParent is TabControl control ? control.TabStripPlacement : Dock.Top;

    /// <summary>Measures the headers and finds how many rows they need.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The size of the headers.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _numRows = 1;
        _numHeaders = 0;
        _rowHeight = 0;
        return TabStripPlacement is Dock.Top or Dock.Bottom ? MeasureHorizontal(availableSize) : MeasureVertical(availableSize);
    }

    /// <summary>Arranges the headers in rows or in a column.</summary>
    /// <param name="finalSize">The final space.</param>
    /// <returns>The size that the panel takes.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (TabStripPlacement is Dock.Top or Dock.Bottom)
        {
            ArrangeHorizontal(finalSize);
        }
        else
        {
            ArrangeVertical(finalSize);
        }

        return finalSize;
    }

    /// <summary>Gets no clip, so that the selected header can overlap its neighbors and the content.</summary>
    /// <param name="layoutSlotSize">The size of the layout slot.</param>
    /// <returns>Null.</returns>
#nullable disable annotations
    protected override Geometry GetLayoutClip(Size layoutSlotSize) => null;
#nullable restore annotations

    /// <summary>Gets the size an element needs without its margin.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The desired size less the margin.</returns>
    private static Size GetDesiredSizeWithoutMargin(UIElement element)
    {
        var margin = (Thickness)element.GetValue(MarginProperty)!;
        return new(
            Math.Max(0D, element.DesiredSize.Width - margin.Left - margin.Right),
            Math.Max(0D, element.DesiredSize.Height - margin.Top - margin.Bottom));
    }

    /// <summary>Determines whether a row is the one that is next to the content, which the rows that follow it start over from.</summary>
    /// <param name="placement">The edge of the strip.</param>
    /// <param name="rowIndex">The row.</param>
    /// <param name="activeRow">The row of the selected header.</param>
    /// <returns>Whether the row is the last one before the offset returns to the first row.</returns>
    private static bool EndsActiveRow(Dock placement, int rowIndex, int activeRow) =>
        (rowIndex == activeRow && placement == Dock.Top) || (rowIndex == activeRow - 1 && placement == Dock.Bottom);

    /// <summary>Measures the headers of a strip at the top or the bottom, which flow into rows.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The size of the rows.</returns>
    private Size MeasureHorizontal(Size constraint)
    {
        var numInCurrentRow = 0;
        double currentRowWidth = 0;
        double maxRowWidth = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            _numHeaders++;
            child.Measure(constraint);
            var childSize = GetDesiredSizeWithoutMargin(child);
            _rowHeight = Math.Max(_rowHeight, childSize.Height);
            if (currentRowWidth + childSize.Width > constraint.Width && numInCurrentRow > 0)
            {
                maxRowWidth = Math.Max(maxRowWidth, currentRowWidth);
                currentRowWidth = childSize.Width;
                numInCurrentRow = 1;
                _numRows++;
                continue;
            }

            currentRowWidth += childSize.Width;
            numInCurrentRow++;
        }

        maxRowWidth = Math.Max(maxRowWidth, currentRowWidth);
        return new(Math.Min(maxRowWidth, constraint.Width), _rowHeight * _numRows);
    }

    /// <summary>Measures the headers of a strip on the left or the right, which form one column.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The size of the column.</returns>
    private Size MeasureVertical(Size constraint)
    {
        double width = 0;
        double height = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            _numHeaders++;
            child.Measure(constraint);
            var childSize = GetDesiredSizeWithoutMargin(child);
            width = Math.Max(width, childSize.Width);
            height += childSize.Height;
        }

        return new(width, height);
    }

    /// <summary>Gets the widths of the headers that are not collapsed, without their margins.</summary>
    /// <returns>The widths.</returns>
    private double[] GetHeadersSize()
    {
        var headerSize = new double[_numHeaders];
        var childIndex = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            headerSize[childIndex] = GetDesiredSizeWithoutMargin(child).Width;
            childIndex++;
        }

        return headerSize;
    }

    /// <summary>Gets the vertical offset of the first row, which puts the row of the selected header next to the content.</summary>
    /// <param name="placement">The edge of the strip.</param>
    /// <param name="activeRow">The row of the selected header.</param>
    /// <returns>The offset.</returns>
    private double GetFirstRowOffset(Dock placement, int activeRow)
    {
        if (placement == Dock.Top)
        {
            return (_numRows - 1 - activeRow) * _rowHeight;
        }

        return placement == Dock.Bottom && activeRow != 0 ? (_numRows - activeRow) * _rowHeight : 0;
    }

    /// <summary>Arranges the headers of a strip at the top or the bottom in rows, the row of the selected header next to the content.</summary>
    /// <param name="arrangeSize">The final space.</param>
    private void ArrangeHorizontal(Size arrangeSize)
    {
        var headerSize = GetHeadersSize();
        var activeRow = 0;
        int[] solution = [];
        if (_numRows > 1)
        {
            solution = TabHeaderDistribution.Calculate(arrangeSize.Width, headerSize, _numRows);
            activeRow = GetActiveRow(solution);
        }

        ArrangeRows(arrangeSize, headerSize, solution, activeRow);
    }

    /// <summary>Places the headers in rows, from the first row on, breaking the rows after the headers of the solution.</summary>
    /// <param name="arrangeSize">The final space.</param>
    /// <param name="headerSize">The widths of the headers.</param>
    /// <param name="solution">The index of the last header of each row.</param>
    /// <param name="activeRow">The row of the selected header.</param>
    private void ArrangeRows(Size arrangeSize, double[] headerSize, int[] solution, int activeRow)
    {
        var placement = TabStripPlacement;
        var isMultiRow = _numRows > 1;
        double offsetX = 0;
        var offsetY = isMultiRow ? GetFirstRowOffset(placement, activeRow) : 0;
        var childIndex = 0;
        var separatorIndex = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            var lastHeaderInRow = isMultiRow && IsLastHeaderInRow(solution, separatorIndex, childIndex);

            // The last header of a row takes the rest of the row, so that the headers are aligned for directional navigation.
            var cellWidth = lastHeaderInRow ? arrangeSize.Width - offsetX : headerSize[childIndex];
            child.Arrange(new(offsetX, offsetY, cellWidth, _rowHeight));
            offsetX += cellWidth;
            if (lastHeaderInRow)
            {
                offsetY = EndsActiveRow(placement, separatorIndex, activeRow) ? 0D : offsetY + _rowHeight;
                offsetX = 0D;
                separatorIndex++;
            }

            childIndex++;
        }
    }

    /// <summary>Arranges the headers of a strip on the left or the right in one column.</summary>
    /// <param name="arrangeSize">The final space.</param>
    private void ArrangeVertical(Size arrangeSize)
    {
        double offsetY = 0D;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            var childSize = GetDesiredSizeWithoutMargin(child);
            child.Arrange(new(0, offsetY, arrangeSize.Width, childSize.Height));
            offsetY += childSize.Height;
        }
    }

    /// <summary>Determines whether a header is the last one of its row.</summary>
    /// <param name="solution">The index of the last header of each row.</param>
    /// <param name="separatorIndex">The row of the header.</param>
    /// <param name="childIndex">The index of the header.</param>
    /// <returns>Whether the row ends with the header.</returns>
    private bool IsLastHeaderInRow(int[] solution, int separatorIndex, int childIndex) =>
        (separatorIndex < solution.Length && solution[separatorIndex] == childIndex) || childIndex == _numHeaders - 1;

    /// <summary>Finds the row that holds the selected header.</summary>
    /// <param name="solution">The index of the last header of each row.</param>
    /// <returns>The row; for a strip at the top without a selected header, the last row.</returns>
    private int GetActiveRow(int[] solution)
    {
        var activeRow = 0;
        var childIndex = 0;
        if (solution.Length > 0)
        {
            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                if ((bool)child.GetValue(Selector.IsSelectedProperty)!)
                {
                    return activeRow;
                }

                if (activeRow < solution.Length && solution[activeRow] == childIndex)
                {
                    activeRow++;
                }

                childIndex++;
            }
        }

        return TabStripPlacement == Dock.Top ? _numRows - 1 : activeRow;
    }
}
