// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

/// <summary>Editing of the cells and rows of the <see cref="DataGrid"/>.</summary>
/// <remarks>
/// A cell is edited through the editing element of its column. The item edit is started and ended through the
/// <see cref="IEditableCollectionView"/> of the items.
/// </remarks>
public partial class DataGrid
{
    /// <summary>Stores the cell that is being edited.</summary>
    private DataGridCell? _editingCell;

    /// <summary>Stores the row that is being edited.</summary>
    private DataGridRow? _editingRow;

    /// <summary>Stores the value that <see cref="DataGridColumn"/> returned when the cell entered edit mode.</summary>
    private object? _uneditedValue;

    /// <summary>Puts the current cell into edit mode.</summary>
    /// <returns>True when the cell is in edit mode.</returns>
    public bool BeginEdit() => BeginEdit(null);

    /// <summary>Puts the current cell into edit mode.</summary>
    /// <param name="editingEventArgs">The event that started the edit, or null.</param>
    /// <returns>True when the cell is in edit mode.</returns>
    public bool BeginEdit(RoutedEventArgs? editingEventArgs)
    {
        if (!TryGetCurrentCell(out var row, out var cell, out var column) || IsReadOnly || column.IsReadOnly)
        {
            return false;
        }

        if (ReferenceEquals(_editingCell, cell))
        {
            return true;
        }

        if (_editingCell is not null && !CommitEdit(DataGridEditingUnit.Cell, true))
        {
            return false;
        }

        var args = editingEventArgs ?? new RoutedEventArgs();
        var added = IsNewItemPlaceholder(row.Item);
        if (added && !TryBeginAddingRow(column, out row, out cell))
        {
            return false;
        }

        return EnterEditAfterBeginning(row, cell, column, args, added);
    }

    /// <summary>Commits the edit of the cell and of the row.</summary>
    /// <returns>True when nothing is being edited afterwards.</returns>
    public bool CommitEdit() => CommitEdit(DataGridEditingUnit.Row, true);

    /// <summary>Commits an edit.</summary>
    /// <param name="editingUnit">Whether to commit the cell only or the cell and its row.</param>
    /// <param name="exitEditingMode">True to leave edit mode after the commit.</param>
    /// <returns>True when the commit succeeded.</returns>
    public bool CommitEdit(DataGridEditingUnit editingUnit, bool exitEditingMode)
    {
        if (_editingCell is not null && !CommitCell(exitEditingMode))
        {
            return false;
        }

        return editingUnit == DataGridEditingUnit.Cell || _editingRow is null || !exitEditingMode || CommitRow();
    }

    /// <summary>Cancels the edit of the cell and of the row.</summary>
    /// <returns>True when nothing is being edited afterwards.</returns>
    public bool CancelEdit() => CancelEdit(DataGridEditingUnit.Row);

    /// <summary>Cancels an edit.</summary>
    /// <param name="editingUnit">Whether to cancel the cell only or the cell and its row.</param>
    /// <returns>True when the cancel succeeded.</returns>
    public bool CancelEdit(DataGridEditingUnit editingUnit)
    {
        if (_editingCell is not null && !CancelCell())
        {
            return false;
        }

        return editingUnit == DataGridEditingUnit.Cell || _editingRow is null || CancelRow();
    }

    /// <summary>Drops the edit state of a row that is no longer realized.</summary>
    /// <param name="row">The row that is cleared.</param>
    internal void ForgetEditing(DataGridRow row)
    {
        if (!ReferenceEquals(_editingRow, row))
        {
            return;
        }

        _editingRow = null;
        _editingCell = null;
        _uneditedValue = null;
    }

    /// <summary>Cancels the edit of an item, or only ends it when the item cannot restore its values.</summary>
    /// <param name="view">The view that edits the item.</param>
    private static void CancelOrEndItemEdit(IEditableCollectionView view)
    {
        if (view.CanCancelEdit)
        {
            view.CancelEdit();
            return;
        }

        view.CommitEdit();
    }

    /// <summary>Raises <see cref="BeginningEdit"/> and puts the cell into edit mode unless the event is canceled, which also cancels a new item that was added for the edit.</summary>
    /// <param name="row">The row of the cell.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="column">The column of the cell.</param>
    /// <param name="args">The event that started the edit.</param>
    /// <param name="added">True when the row was added for this edit.</param>
    /// <returns>True when the cell is in edit mode.</returns>
    private bool EnterEditAfterBeginning(DataGridRow row, DataGridCell cell, DataGridColumn column, RoutedEventArgs args, bool added)
    {
        var beginning = new DataGridBeginningEditEventArgs(column, row, args);
        OnBeginningEdit(beginning);
        if (!beginning.Cancel)
        {
            EnterEditMode(row, cell, column, args);
            return true;
        }

        _ = added && AbortNewItem(column);
        return false;
    }

    /// <summary>Finds the realized row, cell and column of the current cell.</summary>
    /// <param name="row">The row.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="column">The column.</param>
    /// <returns>True when the current cell is realized.</returns>
    private bool TryGetCurrentCell([NotNullWhen(true)] out DataGridRow? row, [NotNullWhen(true)] out DataGridCell? cell, [NotNullWhen(true)] out DataGridColumn? column)
    {
        var current = CurrentCell;
        column = current.Column;
        row = RowFromItem(current.Item);
        cell = column is null ? null : row?.TryGetCell(column) ?? RealizeCurrentCell(row, current);
        return row is not null && cell is not null && column is not null;
    }

    /// <summary>Realizes the current cell when column virtualization has not.</summary>
    /// <param name="row">The row of the cell.</param>
    /// <param name="current">The current cell.</param>
    /// <returns>The cell, or null when it cannot be realized.</returns>
    private DataGridCell? RealizeCurrentCell(DataGridRow? row, DataGridCellInfo current)
    {
        if (row is null || !EnableColumnVirtualization || current.Item is not { } rowItem || current.Column is not { Visibility: Visibility.Visible } column)
        {
            return null;
        }

        ScrollIntoView(rowItem, column);
        return row.TryGetCell(column);
    }

    /// <summary>Starts the edit of the item and of the cell.</summary>
    /// <param name="row">The row.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="column">The column.</param>
    /// <param name="args">The event that started the edit.</param>
    private void EnterEditMode(DataGridRow row, DataGridCell cell, DataGridColumn column, RoutedEventArgs args)
    {
        if (!row.IsEditing)
        {
            if (row.Item is { } item && Items is IEditableCollectionView { IsAddingNew: false } view)
            {
                view.EditItem(item);
            }

            row.BindingGroup?.BeginEdit();
            row.SetEditing(true);
        }

        _editingRow = row;
        _editingCell = cell;
        cell.IsEditing = true;
        if (cell.Content is not FrameworkElement element)
        {
            return;
        }

        _uneditedValue = column.InvokePrepareCellForEdit(element, args);
        OnPreparingCellForEdit(new(column, row, args, element));
    }

    /// <summary>Ends the edit of the cell by committing it.</summary>
    /// <param name="exit">True to leave edit mode.</param>
    /// <returns>True when the cell was committed.</returns>
    private bool CommitCell(bool exit)
    {
        if (_editingCell is not { Column: { } column } cell || _editingRow is not { } row)
        {
            return true;
        }

        var element = cell.Content as FrameworkElement ?? cell;
        var args = new DataGridCellEditEndingEventArgs(column, row, element, DataGridEditAction.Commit);
        OnCellEditEnding(args);
        if (args.Cancel || !column.InvokeCommitCellEdit(element))
        {
            return false;
        }

        if (!exit)
        {
            return true;
        }

        LeaveCellEdit(cell);
        return true;
    }

    /// <summary>Ends the edit of the cell by cancelling it.</summary>
    /// <returns>True when the cell edit was cancelled.</returns>
    private bool CancelCell()
    {
        if (_editingCell is not { Column: { } column } cell || _editingRow is not { } row)
        {
            return true;
        }

        var element = cell.Content as FrameworkElement ?? cell;
        var args = new DataGridCellEditEndingEventArgs(column, row, element, DataGridEditAction.Cancel);
        OnCellEditEnding(args);
        if (args.Cancel)
        {
            return false;
        }

        column.InvokeCancelCellEdit(element, _uneditedValue);
        LeaveCellEdit(cell);
        return true;
    }

    /// <summary>Ends the edit of the item by committing it.</summary>
    /// <returns>True when the row was committed.</returns>
    private bool CommitRow()
    {
        if (_editingRow is not { } row)
        {
            return true;
        }

        var args = new DataGridRowEditEndingEventArgs(row, DataGridEditAction.Commit);
        OnRowEditEnding(args);
        if (args.Cancel)
        {
            return false;
        }

        if (row.BindingGroup is { } group && !group.CommitEdit())
        {
            return false;
        }

        if (Items is IEditableCollectionView { IsEditingItem: true } view)
        {
            view.CommitEdit();
        }
        else
        {
            CommitNewItem();
        }

        LeaveRowEdit(row);
        return true;
    }

    /// <summary>Ends the edit of the item by cancelling it.</summary>
    /// <returns>True when the row edit was cancelled.</returns>
    private bool CancelRow()
    {
        if (_editingRow is not { } row)
        {
            return true;
        }

        var args = new DataGridRowEditEndingEventArgs(row, DataGridEditAction.Cancel);
        OnRowEditEnding(args);
        if (args.Cancel)
        {
            return false;
        }

        row.BindingGroup?.CancelEdit();
        if (Items is IEditableCollectionView { IsEditingItem: true } view)
        {
            CancelOrEndItemEdit(view);
        }
        else
        {
            _ = CancelNewItem();
        }

        LeaveRowEdit(row);
        row.NotifyColumnsChanged(_columns, new(System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
        return true;
    }

    /// <summary>Leaves edit mode for a cell.</summary>
    /// <param name="cell">The cell.</param>
    private void LeaveCellEdit(DataGridCell cell)
    {
        cell.IsEditing = false;
        _editingCell = null;
        _uneditedValue = null;
    }

    /// <summary>Leaves edit mode for a row.</summary>
    /// <param name="row">The row.</param>
    private void LeaveRowEdit(DataGridRow row)
    {
        row.SetEditing(false);
        _editingRow = null;
    }
}
