// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Property change callbacks of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Makes the headers and the cells realize their columns again, after column virtualization was switched on or off.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnEnableColumnVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)d;
        grid._headers?.NotifyColumnVirtualizationChanged();
        for (var i = 0; i < grid.Items.Count; i++)
        {
            grid.RowAt(i)?.CellsPresenter?.NotifyColumnVirtualizationChanged();
        }
    }

    /// <summary>Rebuilds the rows after a grid-level row setting changed.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)d;
        for (var i = 0; i < grid.Items.Count; i++)
        {
            if (grid.RowAt(i) is { } row)
            {
                grid.ApplyRowSettings(row);
                row.RefreshDetails();
                row.CellsPresenter?.SetColumns(grid._visibleColumns);
                row.InvalidateCells();
            }
        }

        grid.InvalidateMeasure();
    }

    /// <summary>Applies a change of <see cref="IsReadOnly"/>: a read-only grid cannot add rows.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        OnRowsChanged(d, e);
        ((DataGrid)d).RefreshNewItemPlaceholder();
    }

    /// <summary>Applies a change of the enabled state: a disabled grid cannot add rows.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGrid)d).RefreshNewItemPlaceholder();

    /// <summary>Refreshes the headers after a header setting changed.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnHeadersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGrid)d).RefreshVisuals();

    /// <summary>Refreshes headers and rows after the visible header kinds changed.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnHeadersVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        OnRowsChanged(d, e);
        OnHeadersChanged(d, e);
    }

    /// <summary>Handles a change of the auto-generate setting.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnAutoGenerateColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGrid)d).OnAutoGenerateColumnsChanged((bool)e.NewValue!);

    /// <summary>Limits the selection when the selection mode changes.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)d;
        var single = (DataGridSelectionMode)e.NewValue! == DataGridSelectionMode.Single;
        grid.CanSelectMultipleItems = !single;
        var selection = grid.GetSelectionSnapshot();
        if (!single || selection.Count <= 1)
        {
            return;
        }

        grid.ChangeSelectedItems(null, selection.GetRange(1, selection.Count - 1));
    }

    /// <summary>Repaints the rows when the selection unit changes.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnSelectionUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => OnRowsChanged(d, e);
}
