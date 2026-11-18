// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Arranges the <see cref="DataGridCell"/> children of a row horizontally, one column after another.</summary>
/// <remarks>
/// Cells are sized from <see cref="DataGridColumn.ActualWidth"/> and frozen columns stay in place while the other cells
/// follow <see cref="DataGrid.NonFrozenColumnsViewportHorizontalOffset"/>. RPF does not virtualize or clip columns, so every cell is realized.
/// </remarks>
public class DataGridCellsPanel : VirtualizingPanel
{
    /// <inheritdoc/>
    protected internal override void BringIndexIntoView(int index)
    {
        if (index < 0 || index >= InternalChildren.Count)
        {
            return;
        }

        (InternalChildren[index] as FrameworkElement)?.BringIntoView();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        foreach (UIElement child in InternalChildren)
        {
            var column = GetColumn(child);
            MeasureCell(child, column, availableSize.Height);
            width += GetWidth(child, column);
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new(double.IsInfinity(availableSize.Width) ? width : Math.Min(width, availableSize.Width), height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var grid = FindDataGrid();
        var frozen = grid?.FrozenColumnCount ?? 0;
        double frozenStart = 0;
        double nonFrozenStart = -(grid?.NonFrozenColumnsViewportHorizontalOffset ?? 0);
        foreach (UIElement child in InternalChildren)
        {
            var column = GetColumn(child);
            var width = GetWidth(child, column);
            var isFrozen = column?.DisplayIndex < frozen;
            child.Arrange(new(isFrozen ? frozenStart : nonFrozenStart, 0, width, finalSize.Height));
            frozenStart += isFrozen ? width : 0;
            nonFrozenStart += width;
        }

        return finalSize;
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical WPF override.")]
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost) => base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);

    /// <inheritdoc/>
    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void OnClearChildren()
    {
        base.OnClearChildren();
        InvalidateMeasure();
    }

    /// <summary>Gets the column of a cell or of a column header.</summary>
    /// <param name="child">The child of the panel.</param>
    /// <returns>The column, or null.</returns>
    private static DataGridColumn? GetColumn(UIElement child) => child switch
    {
        DataGridCell cell => cell.Column,
        DataGridColumnHeader header => header.Column,
        _ => null,
    };

    /// <summary>Measures a cell at the width of its column, or unbounded for an automatically sized column.</summary>
    /// <param name="child">The cell.</param>
    /// <param name="column">The column of the cell, or null.</param>
    /// <param name="height">The available height.</param>
    private static void MeasureCell(UIElement child, DataGridColumn? column, double height)
    {
        if (column is null)
        {
            child.Measure(new(double.PositiveInfinity, height));
            return;
        }

        var autoWidth = !column.Width.IsAbsolute && !column.Width.IsStar;
        child.Measure(new(autoWidth ? double.PositiveInfinity : column.ActualWidth, height));
        _ = autoWidth && ReportWidth(column, child);
    }

    /// <summary>Reports the desired width of a cell to its automatically sized column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="child">The measured cell.</param>
    /// <returns>Always true.</returns>
    private static bool ReportWidth(DataGridColumn column, UIElement child)
    {
        column.ReportDesiredWidth(child.DesiredSize.Width);
        return true;
    }

    /// <summary>Gets the width a cell occupies.</summary>
    /// <param name="child">The cell.</param>
    /// <param name="column">The column of the cell, or null.</param>
    /// <returns>The actual column width, or the desired width of a cell without a column.</returns>
    private static double GetWidth(UIElement child, DataGridColumn? column) => column?.ActualWidth ?? child.DesiredSize.Width;

    /// <summary>Finds the data grid that hosts the panel.</summary>
    /// <returns>The data grid, or null when the panel is not hosted by one.</returns>
    private DataGrid? FindDataGrid()
    {
        for (var parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is DataGrid grid)
            {
                return grid;
            }
        }

        return null;
    }
}
