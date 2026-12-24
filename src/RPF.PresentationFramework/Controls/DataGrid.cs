// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Displays the items of a data source in rows and columns.</summary>
/// <remarks>
/// The grid generates a <see cref="DataGridRow"/> container for each item and a cell for each visible column.
/// With <see cref="EnableColumnVirtualization"/> the cells and the headers are realized only for the frozen columns and the columns in view.
/// See docs/controls/data-grid.md for the new item row, column reordering and row validation.
/// </remarks>
public partial class DataGrid : MultiSelector
{
    /// <summary>Stores the default minimum column width.</summary>
    private const double DefaultMinColumnWidth = 20.0;

    /// <summary>Stores the default width of the row headers.</summary>
    private const double DefaultRowHeaderWidth = 16.0;

    /// <summary>Stores the columns.</summary>
    private readonly DataGridColumnCollection _columns;

    /// <summary>Stores the visible columns in display order.</summary>
    private readonly List<DataGridColumn> _visibleColumns = [];

    /// <summary>Stores the presenter of the column headers, which a part of the template of the grid is, once it has applied its template.</summary>
    private DataGridColumnHeadersPresenter? _headers;

    /// <summary>Stores whether row selection flags are being synchronized from the selection.</summary>
    private bool _syncingRows;

    /// <summary>Stores the width that the star columns were last given a share of.</summary>
    private double _starWidth;

    /// <summary>Stores whether the star columns are being given their shares.</summary>
    private bool _allocatingStars;

    /// <summary>Stores the index of the row that starts a range selection.</summary>
    private int _anchorIndex = -1;

    /// <summary>Initializes static members of the <see cref="DataGrid"/> class.</summary>
    static DataGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGrid), new FrameworkPropertyMetadata(typeof(DataGrid)));
        CellsPanelHorizontalOffsetProperty = CellsPanelHorizontalOffsetPropertyKey.DependencyProperty;
        NewItemMarginProperty = NewItemMarginPropertyKey.DependencyProperty;
        NonFrozenColumnsViewportHorizontalOffsetProperty = NonFrozenColumnsViewportHorizontalOffsetPropertyKey.DependencyProperty;
        RowHeaderActualWidthProperty = RowHeaderActualWidthPropertyKey.DependencyProperty;
        RegisterCommands();
        IsEnabledProperty.OverrideMetadata(typeof(DataGrid), new UIPropertyMetadata(true, OnIsEnabledChanged));

        // As in WPF, the rows are hosted in a rows presenter that recycles them; EnableRowVirtualization switches virtualization.
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new DataGridRowsPresenter() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(DataGrid), new FrameworkPropertyMetadata(template));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(DataGrid), new FrameworkPropertyMetadata(true, null, CoerceIsVirtualizing));
        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(typeof(DataGrid), new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
    }

    /// <summary>Initializes a new instance of the <see cref="DataGrid"/> class.</summary>
    [SuppressMessage("Usage", "SST2403", Justification = "The collection only stores the owner reference during construction.")]
    public DataGrid()
    {
        _columns = new(this);
    }

    /// <summary>Gets the columns of the grid.</summary>
    public ObservableCollection<DataGridColumn> Columns => _columns;

    /// <summary>Gets the visible columns in display order.</summary>
    internal IReadOnlyList<DataGridColumn> VisibleColumns => _visibleColumns;

    /// <summary>Gets the presenter of the column headers, which is null until the template of the grid has made one.</summary>
    internal DataGridColumnHeadersPresenter? ColumnHeadersPresenter => _headers;

    /// <summary>Gets a value indicating whether rows show a header.</summary>
    internal bool RowHeaderVisible => (HeadersVisibility & DataGridHeadersVisibility.Row) != 0;

    /// <summary>Gets a value indicating whether rows paint their own selection background.</summary>
    internal bool PaintsRowSelection => SelectionUnit == DataGridSelectionUnit.FullRow;

    /// <summary>Makes the presenter that the template of the grid made the presenter of the column headers, and gives it the visible columns.</summary>
    /// <param name="presenter">The presenter.</param>
    internal void AttachColumnHeadersPresenter(DataGridColumnHeadersPresenter presenter)
    {
        if (_headers is not null)
        {
            _headers.SizeChanged -= OnHeadersPresenterSizeChanged;
        }

        _headers = presenter;
        presenter.SizeChanged += OnHeadersPresenterSizeChanged;
        presenter.SetColumns(_visibleColumns);
    }

    /// <summary>Gets the realized row of an item.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The row, or null when it is not realized.</returns>
    internal DataGridRow? RowFromItem(object? item) => item is null ? null : ItemContainerGenerator.ContainerFromItem(item) as DataGridRow;

    /// <summary>Gets the realized row at an index.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The row, or null when it is not realized.</returns>
    internal DataGridRow? RowAt(int index) => ItemContainerGenerator.ContainerFromIndex(index) as DataGridRow;

    /// <summary>Rebuilds the visible column list and updates every row.</summary>
    /// <param name="e">The change that caused the rebuild, or null for a reset.</param>
    internal void RefreshColumns(NotifyCollectionChangedEventArgs? e = null)
    {
        CoerceValue(FrozenColumnCountProperty);
        UpdateFrozenColumns();
        _visibleColumns.Clear();
        foreach (var column in _columns)
        {
            if (column.Visibility == Visibility.Visible)
            {
                InsertByDisplayIndex(column);
            }
        }

        ShareStarWidth();
        _headers?.SetColumns(_visibleColumns);
        RefreshSelectedCells();
        var args = e ?? new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset);
        for (var i = 0; i < Items.Count; i++)
        {
            RowAt(i)?.NotifyColumnsChanged(_columns, args);
        }

        InvalidateMeasure();
    }

    /// <summary>Refreshes the column headers after a visual property of a column changed.</summary>
    internal void RefreshVisuals()
    {
        _headers?.RefreshHeaders();
        InvalidateMeasure();
    }

    /// <summary>Recomputes the layout after a column changed its width.</summary>
    internal void InvalidateColumnWidths()
    {
        InvalidateAverageColumnWidth();
        ShareStarWidth();
        _headers?.InvalidateMeasure();
        InvalidateMeasure();
        InvalidateColumnLayout(true);
    }

    /// <summary>Updates the visuals of a column after one of its properties changed.</summary>
    /// <param name="column">The changed column.</param>
    /// <param name="propertyName">The name of the changed property.</param>
    internal void NotifyColumnPropertyChanged(DataGridColumn column, string propertyName)
    {
        _headers?.RefreshHeaders();
        for (var i = 0; i < Items.Count; i++)
        {
            if (RowAt(i)?.TryGetCell(column) is { } cell)
            {
                column.InvokeRefreshCellContent(cell, propertyName);
            }
        }
    }

    /// <summary>Applies a change of the column collection.</summary>
    /// <param name="e">The change description.</param>
    internal void ColumnsChanged(NotifyCollectionChangedEventArgs e) => RefreshColumns(e);

    /// <summary>Selects a row as a pointer or header click does.</summary>
    /// <param name="row">The clicked row.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    internal void ActivateRow(DataGridRow row, ModifierKeys modifiers)
    {
        var index = row.GetIndex();
        var item = row.Item;
        if (item is null || index < 0)
        {
            return;
        }

        CurrentItem = item;
        var extended = SelectionMode == DataGridSelectionMode.Extended;
        if (extended && (modifiers & ModifierKeys.Control) != 0)
        {
            ChangeSelectedItems(SelectedItems.Contains(item) ? null : [item], SelectedItems.Contains(item) ? [item] : null);
            _anchorIndex = index;
        }
        else if (extended && (modifiers & ModifierKeys.Shift) != 0 && _anchorIndex >= 0)
        {
            SelectRange(_anchorIndex, index);
        }
        else
        {
            ReplaceSelection(item);
            _anchorIndex = index;
        }
    }

    /// <summary>Reflects a change of a row's selection flag in the selection.</summary>
    /// <param name="row">The row.</param>
    /// <param name="selected">Whether the row is selected.</param>
    internal void RowSelectionChanged(DataGridRow row, bool selected)
    {
        if (_syncingRows || row.Item is not { } item)
        {
            return;
        }

        ChangeSelectedItems(selected ? [item] : null, selected ? null : [item]);
    }

    /// <inheritdoc/>
    internal override void OnSelectedItemsChangedInternal(List<object> added, List<object> removed)
    {
        _syncingRows = true;
        try
        {
            SetRowsSelected(removed, false);
            SetRowsSelected(added, true);
        }
        finally
        {
            _syncingRows = false;
        }
    }

    /// <summary>Shares the width that remains after the row headers between the star columns, and measures the template.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        var corner = UpdateRowHeaderWidth();
        AllocateStarColumns(availableSize.Width - corner - BorderThickness.Left - BorderThickness.Right - Padding.Left - Padding.Right);
        return base.MeasureControlContent(availableSize);
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is DataGridRow;

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new DataGridRow();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        EnsureItemBindingGroup();
        base.PrepareContainerForItemOverride(element, item);
        if (element is not DataGridRow row)
        {
            return;
        }

        row.SetIsNewItem(IsNewItemPlaceholder(item) || (IsAddingNewItem && Items is IEditableCollectionView { CurrentAddItem: { } added } && ReferenceEquals(added, item)));
        row.PrepareRow(this, item);
        EnqueueNewItemMarginComputation();
        _syncingRows = true;
        try
        {
            row.IsSelected = SelectedItems.Contains(item);
        }
        finally
        {
            _syncingRows = false;
        }

        ApplyRowSettings(row);
        OnLoadingRow(new(row));
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is DataGridRow row)
        {
            ForgetEditing(row);
            row.SetIsNewItem(false);
            OnUnloadingRow(new(row));
            row.ClearRow();
            EnqueueNewItemMarginComputation();
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        InvalidateMeasure();
    }

    /// <summary>Called when the control template changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected override void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
        DetachScrollHost();
        _headers = null;
        InvalidateMeasure();
    }

    /// <summary>Applies the grid-level row settings to a row.</summary>
    /// <param name="row">The row.</param>
    private void ApplyRowSettings(DataGridRow row)
    {
        var index = row.GetIndex();
        var alternate = index >= 0 && (index & 1) == 1 && AlternatingRowBackground is not null;
        var background = alternate ? AlternatingRowBackground : RowBackground;
        if (background is null)
        {
            row.ClearValue(Control.BackgroundProperty);
        }
        else
        {
            row.Background = background;
        }

        row.Style = RowStyle ?? RowStyleSelector?.SelectStyle(row.Item, row);
        row.MinHeight = MinRowHeight;
        row.Height = RowHeight;
        row.DetailsVisibility = GetRowDetailsVisibility(row);
        row.RefreshHeader();
    }

    /// <summary>Computes the details visibility of a row from the grid mode.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The visibility of the details.</returns>
    private Visibility GetRowDetailsVisibility(DataGridRow row) =>
        row.Item is { } item && _detailsByItem.TryGetValue(item, out var overridden) ? overridden : GetModeDetailsVisibility(row.IsSelected);

    /// <summary>Computes the details visibility that <see cref="RowDetailsVisibilityMode"/> gives a row.</summary>
    /// <param name="selected">Whether the row is selected.</param>
    /// <returns>The visibility of the details.</returns>
    private Visibility GetModeDetailsVisibility(bool selected) => RowDetailsVisibilityMode switch
    {
        DataGridRowDetailsVisibilityMode.Visible => Visibility.Visible,
        DataGridRowDetailsVisibilityMode.VisibleWhenSelected when selected => Visibility.Visible,
        _ => Visibility.Collapsed,
    };

    /// <summary>Updates the row header width and returns the width that the column headers must skip.</summary>
    /// <returns>The row header width.</returns>
    private double UpdateRowHeaderWidth()
    {
        var configured = double.IsNaN(RowHeaderWidth) ? DefaultRowHeaderWidth : RowHeaderWidth;
        var width = RowHeaderVisible ? configured : 0;
        if (Math.Abs(width - RowHeaderActualWidth) <= double.Epsilon)
        {
            return width;
        }

        RowHeaderActualWidth = width;
        CellsPanelHorizontalOffset = width;
        InvalidateColumnLayout(true);
        return width;
    }

    /// <summary>Shares the width of the column headers, which is the width of the viewport of the rows without their row headers, between the star columns.</summary>
    /// <param name="sender">The presenter of the column headers.</param>
    /// <param name="e">The size change.</param>
    private void OnHeadersPresenterSizeChanged(object sender, SizeChangedEventArgs e)
    {
        AllocateStarColumns(e.NewSize.Width);
        InvalidateColumnWidths();
    }

    /// <summary>Shares the width that remains after the fixed columns between the star columns.</summary>
    /// <param name="width">The width available to the columns.</param>
    private void AllocateStarColumns(double width)
    {
        if (double.IsInfinity(width) || Math.Abs(width - _starWidth) <= double.Epsilon)
        {
            return;
        }

        _starWidth = width;
        ShareStarWidth();
    }

    /// <summary>Gives each star column its share of the width that the fixed columns leave, unless they are being given it already.</summary>
    private void ShareStarWidth()
    {
        var width = _starWidth;
        if (_allocatingStars || width <= 0)
        {
            return;
        }

        _allocatingStars = true;
        try
        {
            ShareStarColumns(width);
        }
        finally
        {
            _allocatingStars = false;
        }
    }

    /// <summary>Gives each star column its share of the width that the fixed columns leave.</summary>
    /// <param name="width">The width available to the columns.</param>
    private void ShareStarColumns(double width)
    {
        var used = 0.0;
        var stars = 0.0;
        foreach (var column in _visibleColumns)
        {
            if (column.Width.IsStar)
            {
                stars += column.Width.Value;
            }
            else
            {
                used += column.ActualWidth;
            }
        }

        if (stars <= 0)
        {
            return;
        }

        var remaining = Math.Max(0, width - used);
        foreach (var column in _visibleColumns)
        {
            if (column.Width.IsStar)
            {
                column.SetActualWidth(remaining * column.Width.Value / stars);
            }
        }
    }

    /// <summary>Inserts a column into the visible list ordered by display index, then by position.</summary>
    /// <param name="column">The column to insert.</param>
    private void InsertByDisplayIndex(DataGridColumn column)
    {
        var order = column.DisplayIndex;
        var position = _visibleColumns.Count;
        while (position > 0 && order >= 0 && _visibleColumns[position - 1].DisplayIndex > order)
        {
            position--;
        }

        _visibleColumns.Insert(position, column);
    }

    /// <summary>Sets the selection flag of the realized rows of some items.</summary>
    /// <param name="items">The items.</param>
    /// <param name="selected">The flag value.</param>
    private void SetRowsSelected(List<object> items, bool selected)
    {
        foreach (var item in items)
        {
            if (RowFromItem(item) is { } row)
            {
                row.IsSelected = selected;
                row.DetailsVisibility = GetRowDetailsVisibility(row);
            }
        }
    }

    /// <summary>Makes an item the only selected item.</summary>
    /// <param name="item">The item to select.</param>
    private void ReplaceSelection(object item)
    {
        var others = new List<object>();
        foreach (var selected in GetSelectionSnapshot())
        {
            if (!Equals(selected, item))
            {
                others.Add(selected);
            }
        }

        ChangeSelectedItems(SelectedItems.Contains(item) ? null : [item], others);
    }

    /// <summary>Selects the items between two indices.</summary>
    /// <param name="from">The first index.</param>
    /// <param name="to">The second index.</param>
    private void SelectRange(int from, int to)
    {
        var start = Math.Min(from, to);
        var end = Math.Max(from, to);
        var range = new List<object>();
        var rest = new List<object>(GetSelectionSnapshot());
        for (var i = start; i <= end; i++)
        {
            var item = Items[i];
            if (item is null)
            {
                continue;
            }

            if (!rest.Remove(item))
            {
                range.Add(item);
            }
        }

        ChangeSelectedItems(range, rest);
    }
}
