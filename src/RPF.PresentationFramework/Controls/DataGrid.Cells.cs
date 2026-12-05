// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Current cell, cell selection and per-item row details of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Identifies the <see cref="CurrentCell"/> property.</summary>
    public static readonly DependencyProperty CurrentCellProperty = Register(nameof(CurrentCell), default(DataGridCellInfo), OnCurrentCellPropertyChanged);

    /// <summary>Identifies the <see cref="CurrentColumn"/> property.</summary>
    public static readonly DependencyProperty CurrentColumnProperty = Register<DataGridColumn?>(nameof(CurrentColumn), null, OnCurrentColumnPropertyChanged);

    /// <summary>Identifies the <see cref="CurrentItem"/> property.</summary>
    public static readonly DependencyProperty CurrentItemProperty = Register<object?>(nameof(CurrentItem), null, OnCurrentItemPropertyChanged);

    /// <summary>Stores the selected cells.</summary>
    private readonly List<DataGridCellInfo> _selectedCells = [];

    /// <summary>Stores the details visibility that was set for individual items.</summary>
    private readonly Dictionary<object, Visibility> _detailsByItem = [];

    /// <summary>Stores the read-only view of the selected cells.</summary>
    private ReadOnlyCollection<DataGridCellInfo>? _selectedCellsView;

    /// <summary>Stores whether the current cell, item and column are being synchronized.</summary>
    private bool _syncingCurrent;

    /// <summary>Gets or sets the current cell.</summary>
    public DataGridCellInfo CurrentCell { get => (DataGridCellInfo)GetValue(CurrentCellProperty)!; set => SetValue(CurrentCellProperty, value); }

    /// <summary>Gets or sets the column of the current cell.</summary>
    public DataGridColumn? CurrentColumn { get => (DataGridColumn?)GetValue(CurrentColumnProperty); set => SetValue(CurrentColumnProperty, value); }

    /// <summary>Gets or sets the item of the current cell.</summary>
    public object? CurrentItem { get => GetValue(CurrentItemProperty); set => SetValue(CurrentItemProperty, value); }

    /// <summary>Gets the selected cells.</summary>
    /// <remarks>
    /// The list is a read-only live view. Use <see cref="SelectAllCells"/>, <see cref="UnselectAllCells"/> or the selection
    /// of the items to change it; WPF returns a list that also accepts direct changes.
    /// </remarks>
    public IList<DataGridCellInfo> SelectedCells => _selectedCellsView ??= new(_selectedCells);

    /// <summary>Gets the column that is displayed at an index.</summary>
    /// <param name="displayIndex">The display index.</param>
    /// <returns>The column.</returns>
    public DataGridColumn ColumnFromDisplayIndex(int displayIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(displayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(displayIndex, _columns.Count);
        foreach (var column in _columns)
        {
            if (column.DisplayIndex == displayIndex)
            {
                return column;
            }
        }

        return _columns[displayIndex];
    }

    /// <summary>Selects every cell of every row.</summary>
    public void SelectAllCells()
    {
        if (SelectionUnit == DataGridSelectionUnit.FullRow)
        {
            SelectAll();
            return;
        }

        var all = new List<DataGridCellInfo>();
        foreach (var item in Items)
        {
            AddRowCells(item, all);
        }

        PickCells(all);
    }

    /// <summary>Clears the selection of the cells.</summary>
    public void UnselectAllCells()
    {
        if (SelectionUnit == DataGridSelectionUnit.FullRow)
        {
            UnselectAll();
            return;
        }

        PickCells([]);
    }

    /// <summary>Gets the visibility of the details of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The visibility that was set for the item, otherwise the one that <see cref="RowDetailsVisibilityMode"/> gives it.</returns>
    public Visibility GetDetailsVisibilityForItem(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _detailsByItem.TryGetValue(item, out var visibility) ? visibility : GetModeDetailsVisibility(SelectedItems.Contains(item));
    }

    /// <summary>Sets the visibility of the details of an item, overriding <see cref="RowDetailsVisibilityMode"/>.</summary>
    /// <param name="item">The item.</param>
    /// <param name="detailsVisibility">The visibility of the details.</param>
    public void SetDetailsVisibilityForItem(object item, Visibility detailsVisibility)
    {
        ArgumentNullException.ThrowIfNull(item);
        _detailsByItem[item] = detailsVisibility;
        ApplyDetailsVisibility(item);
    }

    /// <summary>Removes the visibility that was set for an item so that <see cref="RowDetailsVisibilityMode"/> applies again.</summary>
    /// <param name="item">The item.</param>
    public void ClearDetailsVisibilityForItem(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_detailsByItem.Remove(item))
        {
            return;
        }

        ApplyDetailsVisibility(item);
    }

    /// <summary>Brings a row into view.</summary>
    /// <param name="item">The item of the row.</param>
    public void ScrollIntoView(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        BringItemIntoView(item);
    }

    /// <summary>Brings a cell into view, which realizes it when the columns are virtualized.</summary>
    /// <param name="item">The item of the row, or null to scroll horizontally only.</param>
    /// <param name="column">The column of the cell, or null to scroll vertically only.</param>
    public void ScrollIntoView(object item, DataGridColumn column)
    {
        if (column is null)
        {
            ArgumentNullException.ThrowIfNull(item);
            ScrollIntoView(item);
            return;
        }

        if (!ReferenceEquals(column.Owner, this))
        {
            throw new ArgumentException("The column does not belong to this grid.", nameof(column));
        }

        if (column.Visibility != Visibility.Visible)
        {
            return;
        }

        if (item is null)
        {
            BringColumnIntoView(column);
            return;
        }

        var row = RowFromItem(item) ?? BringItemIndexIntoView(Items.IndexOf(item)) as DataGridRow;
        if (row is null)
        {
            return;
        }

        row.BringIntoView();
        var index = _visibleColumns.IndexOf(column);
        if (row.CellsPresenter is { } cells)
        {
            cells.ScrollCellIntoView(index);
            return;
        }

        BringColumnIntoView(column);
    }

    /// <summary>Checks whether a cell is one of the selected cells.</summary>
    /// <param name="item">The item of the row.</param>
    /// <param name="column">The column.</param>
    /// <returns>Whether the cell is selected.</returns>
    internal bool IsCellSelected(object item, DataGridColumn column)
    {
        for (var i = 0; i < _selectedCells.Count; i++)
        {
            if (ReferenceEquals(_selectedCells[i].Column, column) && Equals(_selectedCells[i].Item, item))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reflects a changed selection of the items in the selected cells when whole rows are selected.</summary>
    internal void RefreshSelectedCells()
    {
        if (SelectionUnit != DataGridSelectionUnit.FullRow)
        {
            return;
        }

        var fresh = new List<DataGridCellInfo>();
        foreach (var item in GetSelectionSnapshot())
        {
            AddRowCells(item, fresh);
        }

        ReplaceSelectedCells(fresh);
    }

    /// <summary>Makes the clicked cell current and selects it or its row.</summary>
    /// <param name="cell">The clicked cell.</param>
    /// <param name="row">The row of the cell.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    internal void ActivateCell(DataGridCell cell, DataGridRow row, ModifierKeys modifiers)
    {
        if (cell.Column is not { } column || row.Item is not { } item)
        {
            ActivateRow(row, modifiers);
            return;
        }

        var info = new DataGridCellInfo(item, column);
        if (SelectionUnit == DataGridSelectionUnit.FullRow)
        {
            CurrentCell = info;
            ActivateRow(row, modifiers);
            return;
        }

        CurrentCell = info;
        var picked = SelectionMode == DataGridSelectionMode.Extended && (modifiers & ModifierKeys.Control) != 0
            ? new List<DataGridCellInfo>(_selectedCells)
            : [];
        if (!picked.Remove(info))
        {
            picked.Add(info);
        }

        PickCells(picked);
    }

    /// <summary>Selects or unselects a single cell for automation clients.</summary>
    /// <param name="info">The cell.</param>
    /// <param name="selected">True to select the cell; false to unselect it.</param>
    /// <param name="additive">True to keep the other selected cells.</param>
    internal void SetCellSelected(DataGridCellInfo info, bool selected, bool additive)
    {
        var picked = additive ? new List<DataGridCellInfo>(_selectedCells) : [];
        _ = picked.Remove(info);
        if (selected)
        {
            picked.Add(info);
            CurrentCell = info;
        }

        PickCells(picked);
    }

    /// <summary>Selects a row when its header is clicked.</summary>
    /// <param name="row">The row whose header was clicked.</param>
    internal void SelectRowFromHeader(DataGridRow row)
    {
        var modifiers = Keyboard.Modifiers;
        if (SelectionUnit != DataGridSelectionUnit.CellOrRowHeader || row.Item is not { } item)
        {
            ActivateRow(row, modifiers);
            return;
        }

        var extended = SelectionMode == DataGridSelectionMode.Extended && (modifiers & ModifierKeys.Control) != 0;
        var picked = extended ? new List<DataGridCellInfo>(_selectedCells) : [];
        var rowCells = new List<DataGridCellInfo>();
        AddRowCells(item, rowCells);
        foreach (var info in rowCells)
        {
            if (!picked.Contains(info))
            {
                picked.Add(info);
            }
        }

        CurrentItem = item;
        PickCells(picked);
    }

    /// <summary>Synchronizes the current cell when the current item changes.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnCurrentItemPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGrid)d).RebuildCurrentCell();

    /// <summary>Synchronizes the current cell when the current column changes.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnCurrentColumnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => OnCurrentItemPropertyChanged(d, e);

    /// <summary>Synchronizes the current item and column when the current cell changes.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnCurrentCellPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DataGrid)d).CurrentCellChangedCore((DataGridCellInfo)e.OldValue!, (DataGridCellInfo)e.NewValue!);

    /// <summary>Gets the cells of an item for every visible column.</summary>
    /// <param name="item">The item.</param>
    /// <param name="cells">The list to append to.</param>
    private void AddRowCells(object item, List<DataGridCellInfo> cells)
    {
        foreach (var column in _visibleColumns)
        {
            cells.Add(new(item, column));
        }
    }

    /// <summary>Copies a changed current cell to the current item and column and raises the change event.</summary>
    /// <param name="previous">The previous current cell.</param>
    /// <param name="cell">The new current cell.</param>
    private void CurrentCellChangedCore(DataGridCellInfo previous, DataGridCellInfo cell)
    {
        CommitEditOnRowChange(previous.Item, cell.Item);
        if (!_syncingCurrent)
        {
            _syncingCurrent = true;
            try
            {
                CurrentItem = cell.Item;
                CurrentColumn = cell.Column;
            }
            finally
            {
                _syncingCurrent = false;
            }
        }

        OnCurrentCellChanged(EventArgs.Empty);
    }

    /// <summary>Recomputes the current cell from the current item and column.</summary>
    private void RebuildCurrentCell()
    {
        if (_syncingCurrent)
        {
            return;
        }

        var item = CurrentItem;
        var column = CurrentColumn ?? (item is null || _visibleColumns.Count == 0 ? null : _visibleColumns[0]);
        var cell = item is not null && column is not null ? new DataGridCellInfo(item, column) : default;
        _syncingCurrent = true;
        try
        {
            CurrentCell = cell;
        }
        finally
        {
            _syncingCurrent = false;
        }
    }

    /// <summary>Replaces the selected cells, updates the items to match, and raises the change event.</summary>
    /// <param name="cells">The cells to select.</param>
    private void PickCells(List<DataGridCellInfo> cells)
    {
        if (SelectionMode == DataGridSelectionMode.Single && cells.Count > 1)
        {
            cells.RemoveRange(0, cells.Count - 1);
        }

        ReplaceSelectedCells(cells);
        var wanted = new HashSet<object>();
        var toAdd = new List<object>();
        foreach (var cell in cells)
        {
            if (cell.Item is { } item && wanted.Add(item) && !SelectedItems.Contains(item))
            {
                toAdd.Add(item);
            }
        }

        var toRemove = new List<object>();
        foreach (var selected in GetSelectionSnapshot())
        {
            if (!wanted.Contains(selected))
            {
                toRemove.Add(selected);
            }
        }

        ChangeSelectedItems(toAdd, toRemove);
    }

    /// <summary>Replaces the selected cells and raises <see cref="SelectedCellsChanged"/> when they differ.</summary>
    /// <param name="fresh">The new selected cells.</param>
    private void ReplaceSelectedCells(List<DataGridCellInfo> fresh)
    {
        var previous = new HashSet<DataGridCellInfo>(_selectedCells);
        var current = new HashSet<DataGridCellInfo>(fresh);
        var added = new List<DataGridCellInfo>();
        foreach (var cell in fresh)
        {
            if (!previous.Contains(cell))
            {
                added.Add(cell);
            }
        }

        var removed = new List<DataGridCellInfo>();
        foreach (var cell in _selectedCells)
        {
            if (!current.Contains(cell))
            {
                removed.Add(cell);
            }
        }

        if (added.Count == 0 && removed.Count == 0)
        {
            return;
        }

        _selectedCells.Clear();
        _selectedCells.AddRange(fresh);
        if (SelectionUnit != DataGridSelectionUnit.FullRow)
        {
            MarkCells(removed, false);
            MarkCells(added, true);
        }

        OnSelectedCellsChanged(new(added, removed));
    }

    /// <summary>Sets the selection flag of the realized cells.</summary>
    /// <param name="cells">The cells.</param>
    /// <param name="selected">The flag value.</param>
    private void MarkCells(List<DataGridCellInfo> cells, bool selected)
    {
        foreach (var info in cells)
        {
            if (info.Column is { } column && RowFromItem(info.Item)?.TryGetCell(column) is { } cell)
            {
                cell.IsSelected = selected;
            }
        }
    }

    /// <summary>Applies the details visibility of an item to its realized row.</summary>
    /// <param name="item">The item.</param>
    private void ApplyDetailsVisibility(object item)
    {
        if (RowFromItem(item) is not { } row)
        {
            return;
        }

        row.DetailsVisibility = GetRowDetailsVisibility(row);
        OnRowDetailsVisibilityChanged(new(row, row.GetDetailsElement()));
    }
}
