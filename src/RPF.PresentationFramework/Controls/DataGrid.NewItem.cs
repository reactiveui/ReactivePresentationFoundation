// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGrid.cs.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>The new item row of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Stores the visibility that the row of the new item placeholder gets.</summary>
    private Visibility _placeholderVisibility;

    /// <summary>Stores whether the current cell is being moved to the row of a new item, which must not commit it.</summary>
    private bool _beginningAdd;

    /// <summary>Stores whether the first measure has coerced <see cref="CanUserAddRows"/> and set the placeholder position.</summary>
    private bool _placeholderInitialized;

    /// <summary>Gets the visibility of the row of the new item placeholder.</summary>
    internal Visibility PlaceholderVisibility => _placeholderVisibility;

    /// <summary>Gets a value indicating whether a new item is being added and has not been committed or canceled.</summary>
    internal bool IsAddingNewItem => Items is IEditableCollectionView { IsAddingNew: true };

    /// <summary>Gets a value indicating whether the items have a new item placeholder.</summary>
    internal bool HasNewItemPlaceholder => Items is IEditableCollectionView { NewItemPlaceholderPosition: not NewItemPlaceholderPosition.None };

    /// <summary>Determines whether an item is the new item placeholder.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item is <see cref="CollectionView.NewItemPlaceholder"/>.</returns>
    internal static bool IsNewItemPlaceholder(object? item) => ReferenceEquals(item, CollectionView.NewItemPlaceholder);

    /// <summary>Coerces <see cref="CanUserAddRows"/>: a grid can only add rows when it is writable, enabled and its view can add a new item.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The effective value.</returns>
    internal static object CoerceCanUserAddRows(DependencyObject d, object? baseValue) => ((DataGrid)d).CanAddRows((bool)baseValue!);

    /// <summary>Updates the placeholder when <see cref="CanUserAddRows"/> changed.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    internal static void OnCanUserAddRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((DataGrid)d).UpdateNewItemPlaceholder(false);

    /// <summary>Coerces <see cref="CanUserAddRows"/> after the items, the read-only flag or the enabled state changed and updates the placeholder.</summary>
    internal void RefreshNewItemPlaceholder()
    {
        CoerceValue(CanUserAddRowsProperty);
        UpdateNewItemPlaceholder(false);
    }

    /// <summary>Does what the first measure of the grid does for the new item row.</summary>
    internal void InitializeNewItemPlaceholder()
    {
        if (_placeholderInitialized)
        {
            return;
        }

        _placeholderInitialized = true;
        RefreshNewItemPlaceholder();
    }

    /// <summary>Shows or hides the row of the new item placeholder and gives the view the placeholder position the grid wants.</summary>
    /// <param name="isAddingNewItem">True while a new item is added, which hides the placeholder.</param>
    internal void UpdateNewItemPlaceholder(bool isAddingNewItem)
    {
        if (Items is not IEditableCollectionView editable)
        {
            return;
        }

        if (isAddingNewItem)
        {
            _placeholderVisibility = Visibility.Collapsed;
        }
        else if (CanAddRows(CanUserAddRows))
        {
            if (editable.NewItemPlaceholderPosition == NewItemPlaceholderPosition.None)
            {
                editable.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd;
            }

            _placeholderVisibility = Visibility.Visible;
        }
        else
        {
            if (editable.NewItemPlaceholderPosition != NewItemPlaceholderPosition.None)
            {
                editable.NewItemPlaceholderPosition = NewItemPlaceholderPosition.None;
            }

            _placeholderVisibility = Visibility.Collapsed;
        }

        (ItemContainerGenerator.ContainerFromItem(CollectionView.NewItemPlaceholder) as DataGridRow)?.CoerceValue(VisibilityProperty);
    }

    /// <summary>Handles the editing keys: Enter commits the row and moves down, Escape cancels the cell and then the row, Tab moves between the cells.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleEditingKey(KeyEventArgs e)
    {
        var editing = _editingCell is not null || _editingRow is not null || IsAddingNewItem;
        if (e.Key == Key.Enter && editing)
        {
            return CommitAndMoveDown();
        }

        if (e.Key == Key.Escape && editing)
        {
            _ = CancelEdit(_editingCell is not null ? DataGridEditingUnit.Cell : DataGridEditingUnit.Row);
            return true;
        }

        return e.Key == Key.Tab && MoveToNextCell((Keyboard.Modifiers & ModifierKeys.Shift) == 0, editing);
    }

    /// <summary>Commits the edit and makes the cell of the next row in the same column the current cell.</summary>
    /// <returns>True when the key was handled.</returns>
    private bool CommitAndMoveDown()
    {
        if (!CommitEdit())
        {
            return true;
        }

        MoveCurrentCell(1, 0);
        return true;
    }

    /// <summary>Makes the next or previous cell the current cell; the row of an edit that is left is committed.</summary>
    /// <param name="forward">True to move to the next cell, false to move to the previous.</param>
    /// <param name="editing">True when a cell or a row is being edited.</param>
    /// <returns>True when the current cell moved, false when the focus leaves the grid.</returns>
    private bool MoveToNextCell(bool forward, bool editing)
    {
        if (_visibleColumns.Count == 0 || Items.IsEmpty || CurrentCell.Item is not { } item)
        {
            return false;
        }

        var (row, column) = GetNeighbourCell(Items.IndexOf(item), forward);
        return row < 0 || row >= Items.Count ? editing && !CommitEdit() : MoveEditingTo(row, column, item, editing);
    }

    /// <summary>Makes a cell the current cell after the edit of the cell that is left was committed, and begins the edit of the new cell when the row stays the same.</summary>
    /// <param name="row">The index of the row of the new cell.</param>
    /// <param name="column">The index of the visible column of the new cell.</param>
    /// <param name="item">The item of the cell that is left.</param>
    /// <param name="editing">True when a cell or a row is being edited.</param>
    /// <returns>True.</returns>
    private bool MoveEditingTo(int row, int column, object item, bool editing)
    {
        if (editing && _editingCell is not null && !CommitEdit(DataGridEditingUnit.Cell, true))
        {
            return true;
        }

        MoveCurrentTo(row, column);
        _ = editing && ReferenceEquals(Items[row], item) && BeginEdit();
        return true;
    }

    /// <summary>Gets the row and the column of the cell after or before the current cell, which wrap to the next or previous row.</summary>
    /// <param name="row">The index of the row of the current cell.</param>
    /// <param name="forward">True for the next cell, false for the previous.</param>
    /// <returns>The index of the row and of the visible column; the row is outside the items when the current cell is the first or the last.</returns>
    private (int Row, int Column) GetNeighbourCell(int row, bool forward)
    {
        var column = (CurrentCell.Column is { } current ? _visibleColumns.IndexOf(current) : 0) + (forward ? 1 : -1);
        if (column >= _visibleColumns.Count)
        {
            return (row + 1, 0);
        }

        return column < 0 ? (row - 1, _visibleColumns.Count - 1) : (row, column);
    }

    /// <summary>Makes a cell the current cell, and selects its row when whole rows are selected.</summary>
    /// <param name="row">The index of the row.</param>
    /// <param name="column">The index of the visible column.</param>
    private void MoveCurrentTo(int row, int column)
    {
        if (Items[row] is not { } target)
        {
            return;
        }

        CurrentCell = new(target, _visibleColumns[column]);
        if (SelectionUnit != DataGridSelectionUnit.FullRow)
        {
            PickCells([new(target, _visibleColumns[column])]);
            return;
        }

        ReplaceSelection(target);
        _anchorIndex = row;
    }

    /// <summary>Commits the row of the edit that is left when the current cell moved to another row.</summary>
    /// <param name="previous">The item of the previous current cell.</param>
    /// <param name="current">The item of the new current cell.</param>
    private void CommitEditOnRowChange(object? previous, object? current)
    {
        if (_beginningAdd || ReferenceEquals(previous, current) || (_editingRow is null && !IsAddingNewItem && _editingCell is null))
        {
            return;
        }

        _ = CommitEdit(DataGridEditingUnit.Row, true);
    }

    /// <summary>Determines whether the grid can add rows.</summary>
    /// <param name="requested">The value that was set.</param>
    /// <returns>False when the grid is read-only or disabled or its view cannot add an item, otherwise the requested value.</returns>
    private bool CanAddRows(bool requested) =>
        requested && !IsReadOnly && IsEnabled && Items is IEditableCollectionView { CanAddNew: true };

    /// <summary>Creates a new item, hiding the placeholder while it is added.</summary>
    /// <returns>The new item.</returns>
    private object? AddNewItem()
    {
        UpdateNewItemPlaceholder(true);
        var editable = (IEditableCollectionView)Items;
        object? newItem = null;
        if (editable is IEditableCollectionViewAddNewItem { CanAddNewItem: true } addNewItem)
        {
            var args = new AddingNewItemEventArgs();
            OnAddingNewItem(args);
            newItem = args.NewItem is { } supplied ? addNewItem.AddNewItem(supplied) : null;
        }

        newItem ??= editable.AddNew();
        if (newItem is not null)
        {
            OnInitializingNewItem(new(newItem));
        }

        CommandManager.InvalidateRequerySuggested();
        return newItem;
    }

    /// <summary>Starts adding a new item for the edit of a cell of the placeholder row and makes that cell of the new row the current cell.</summary>
    /// <param name="column">The column of the cell.</param>
    /// <param name="row">The row of the new item.</param>
    /// <param name="cell">The cell of the new item.</param>
    /// <returns>True when the new row and its cell were realized.</returns>
    private bool TryBeginAddingRow(DataGridColumn column, [NotNullWhen(true)] out DataGridRow? row, [NotNullWhen(true)] out DataGridCell? cell)
    {
        row = null;
        cell = null;
        var placeholderSelected = SelectedItems.Contains(CollectionView.NewItemPlaceholder);
        if (AddNewItem() is not { } newItem)
        {
            UpdateNewItemPlaceholder(false);
            return false;
        }

        _beginningAdd = true;
        try
        {
            CurrentCell = new(newItem, column);
        }
        finally
        {
            _beginningAdd = false;
        }

        if (placeholderSelected)
        {
            ChangeSelectedItems([newItem], [CollectionView.NewItemPlaceholder]);
        }

        if (RowFromItem(newItem) is null)
        {
            UpdateLayout();
        }

        if (RowFromItem(newItem) is not { } newRow || newRow.TryGetCell(column) is not { } newCell)
        {
            _ = CancelNewItem();
            return false;
        }

        row = newRow;
        cell = newCell;
        return true;
    }

    /// <summary>Cancels the new item when the edit of its first cell was canceled by <see cref="BeginningEdit"/>.</summary>
    /// <param name="column">The column that was current.</param>
    /// <returns>True.</returns>
    private bool AbortNewItem(DataGridColumn column)
    {
        _ = CancelNewItem();
        SetCurrentToPlaceholder(column);
        return true;
    }

    /// <summary>Cancels the pending new item and shows the placeholder again.</summary>
    /// <returns>True when a new item was canceled.</returns>
    private bool CancelNewItem()
    {
        if (Items is not IEditableCollectionView { IsAddingNew: true, CurrentAddItem: { } added } editable)
        {
            return false;
        }

        var wasCurrent = ReferenceEquals(added, CurrentItem);
        var wasSelected = SelectedItems.Contains(added);
        if (wasSelected)
        {
            ChangeSelectedItems(null, [added]);
        }

        editable.CancelNew();
        UpdateNewItemPlaceholder(false);
        if (wasCurrent)
        {
            SetCurrentToPlaceholder(CurrentColumn);
        }

        _ = wasSelected && SelectPlaceholder();
        return true;
    }

    /// <summary>Selects the new item placeholder.</summary>
    /// <returns>True.</returns>
    private bool SelectPlaceholder()
    {
        ChangeSelectedItems([CollectionView.NewItemPlaceholder], null);
        return true;
    }

    /// <summary>Commits the pending new item and shows the placeholder again.</summary>
    private void CommitNewItem()
    {
        if (Items is not IEditableCollectionView { IsAddingNew: true } editable)
        {
            return;
        }

        editable.CommitNew();
        UpdateNewItemPlaceholder(false);
    }

    /// <summary>Makes a cell of the placeholder row the current cell.</summary>
    /// <param name="column">The column of the cell, or null for the first column.</param>
    private void SetCurrentToPlaceholder(DataGridColumn? column)
    {
        if (!HasNewItemPlaceholder || (column ?? (_visibleColumns.Count > 0 ? _visibleColumns[0] : null)) is not { } target)
        {
            return;
        }

        CurrentCell = new(CollectionView.NewItemPlaceholder, target);
    }
}
