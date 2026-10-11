// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.Windows.Controls.Primitives;

/// <summary>Lays out the cells of one <see cref="DataGridRow"/> horizontally, one cell per visible column.</summary>
public class DataGridCellsPresenter : ItemsControl
{
    /// <summary>Initializes static members of the <see cref="DataGridCellsPresenter"/> class: the type is the default style key, as in WPF.</summary>
    static DataGridCellsPresenter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridCellsPresenter), new FrameworkPropertyMetadata(typeof(DataGridCellsPresenter)));
        ItemsPanelProperty.OverrideMetadata(typeof(DataGridCellsPresenter), new FrameworkPropertyMetadata(CreatePanelTemplate()));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(DataGridCellsPresenter), new FrameworkPropertyMetadata(false, null, CoerceIsVirtualizing));
        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(typeof(DataGridCellsPresenter), new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
    }

    /// <summary>Gets the data item of the row that contains the cells.</summary>
    public object? Item { get; protected set; }

    /// <summary>Gets or sets the panel that hosts the cells, once it is the items host of the presenter.</summary>
    internal DataGridCellsPanel? InternalItemsHost { get; set; }

    /// <summary>Gets the row that contains the cells, or null for a presenter outside of a row.</summary>
    internal DataGridRow? DataGridRowOwner => DataGridRow.GetRowContainingElement(this);

    /// <summary>Gets the grid that contains the cells, or null for a presenter outside of a grid.</summary>
    internal DataGrid? DataGridOwner => DataGridRowOwner?.Owner;

    /// <summary>Creates the template of the panel of the cells, which lays them out by the widths of their columns.</summary>
    /// <returns>The sealed template.</returns>
    internal static ItemsPanelTemplate CreatePanelTemplate()
    {
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new DataGridCellsPanel() };
        template.Seal();
        return template;
    }

    /// <summary>Sets the row item and notifies derived classes.</summary>
    /// <param name="item">The new item.</param>
    internal void SetRowItem(object? item)
    {
        var old = Item;
        Item = item;
        OnItemChanged(old, item);
    }

    /// <summary>Gets the cell that displays a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The cell, or null when it is not realized.</returns>
    internal DataGridCell? TryGetCell(DataGridColumn column)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ReferenceEquals(Items[i], column))
            {
                return ItemContainerGenerator.ContainerFromIndex(i) as DataGridCell;
            }
        }

        return null;
    }

    /// <summary>Scrolls the grid horizontally until the cell of a column is in view, which also realizes it when the columns are virtualized.</summary>
    /// <param name="index">The position of the column among the visible columns.</param>
    internal void ScrollCellIntoView(int index)
    {
        if (DataGridOwner is not { } grid || index < 0 || index >= grid.VisibleColumns.Count)
        {
            return;
        }

        grid.BringColumnIntoView(grid.VisibleColumns[index]);
        InternalItemsHost?.RealizeColumn(index);
    }

    /// <summary>Lays the cells out again after the horizontal scroll offset or the widths of the columns changed.</summary>
    /// <param name="measure">Whether the realized cells can change.</param>
    internal void NotifyColumnLayoutChanged(bool measure)
    {
        if (measure)
        {
            InvalidateMeasure();
            InternalItemsHost?.InvalidateMeasure();
            return;
        }

        InvalidateArrange();
        InternalItemsHost?.InvalidateArrange();
    }

    /// <summary>Takes the transferred value of <see cref="VirtualizingPanel.IsVirtualizingProperty"/> from the grid again, after <see cref="DataGrid.EnableColumnVirtualization"/> changed.</summary>
    internal void NotifyColumnVirtualizationChanged()
    {
        CoerceValue(VirtualizingPanel.IsVirtualizingProperty);
        if (DataGridOwner is not { } grid)
        {
            return;
        }

        ItemsSource = null;
        SetColumns(grid.VisibleColumns);
        InternalItemsHost?.InvalidateMeasure();
        InvalidateMeasure();
    }

    /// <summary>Replaces the displayed columns.</summary>
    /// <param name="columns">The visible columns in display order.</param>
    internal void SetColumns(IReadOnlyList<DataGridColumn> columns)
    {
        if (ItemsSource is DataGridColumn[] current && IsSameSequence(current, columns))
        {
            return;
        }

        var array = new DataGridColumn[columns.Count];
        for (var i = 0; i < array.Length; i++)
        {
            array[i] = columns[i];
        }

        ItemsSource = array;
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is DataGridCell;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new DataGridCell();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not DataGridCell cell || item is not DataGridColumn column)
        {
            return;
        }

        cell.PrepareCell(column, Item);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        (element as DataGridCell)?.ClearCell();
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Called when the data item of the row changes.</summary>
    /// <param name="oldItem">The previous item.</param>
    /// <param name="newItem">The new item.</param>
    protected virtual void OnItemChanged(object? oldItem, object? newItem)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is DataGridCell cell && Items[i] is DataGridColumn column)
            {
                cell.PrepareCell(column, newItem);
            }
        }
    }

    /// <summary>Called when the columns of the grid change.</summary>
    /// <param name="columns">The columns of the grid.</param>
    /// <param name="e">The change description.</param>
    protected virtual void OnColumnsChanged(ObservableCollection<DataGridColumn> columns, NotifyCollectionChangedEventArgs e) => InvalidateMeasure();

    /// <summary>Takes the value of <see cref="DataGrid.EnableColumnVirtualization"/> unless the presenter has a value of its own.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The effective value.</returns>
    private static object? CoerceIsVirtualizing(DependencyObject d, object? baseValue) =>
        d is DataGridCellsPresenter { DataGridOwner: { } grid } presenter &&
        DependencyPropertyHelper.GetValueSource(presenter, VirtualizingPanel.IsVirtualizingProperty).BaseValueSource == BaseValueSource.Default
            ? grid.EnableColumnVirtualization
            : baseValue;

    /// <summary>Checks whether an array holds the same columns, in the same order, as a list.</summary>
    /// <param name="current">The array.</param>
    /// <param name="columns">The list.</param>
    /// <returns>Whether they hold the same columns.</returns>
    private static bool IsSameSequence(DataGridColumn[] current, IReadOnlyList<DataGridColumn> columns)
    {
        if (current.Length != columns.Count)
        {
            return false;
        }

        for (var i = 0; i < current.Length; i++)
        {
            if (!ReferenceEquals(current[i], columns[i]))
            {
                return false;
            }
        }

        return true;
    }
}
