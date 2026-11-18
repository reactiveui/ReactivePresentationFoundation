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
    }

    /// <summary>Gets the data item of the row that contains the cells.</summary>
    public object? Item { get; protected set; }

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

    /// <summary>Replaces the displayed columns.</summary>
    /// <param name="columns">The visible columns in display order.</param>
    internal void SetColumns(IReadOnlyList<DataGridColumn> columns)
    {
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
}
