// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Commands, converters and input handling of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Identifies the command that puts the current cell into edit mode.</summary>
    public static readonly RoutedCommand BeginEditCommand = new(nameof(BeginEdit), typeof(DataGrid), new() { new KeyGesture(Key.F2) });

    /// <summary>Identifies the command that cancels the current edit.</summary>
    public static readonly RoutedCommand CancelEditCommand = new(nameof(CancelEdit), typeof(DataGrid), new() { new KeyGesture(Key.Escape) });

    /// <summary>Identifies the command that commits the current edit.</summary>
    public static readonly RoutedCommand CommitEditCommand = new(nameof(CommitEdit), typeof(DataGrid), new() { new KeyGesture(Key.Enter) });

    /// <summary>Stores the converter from <see cref="DataGridHeadersVisibility"/> to <see cref="Visibility"/>.</summary>
    private static readonly IValueConverter SharedHeadersVisibilityConverter = new DataGridHeadersVisibilityConverter();

    /// <summary>Stores the converter from a frozen flag to a scrolling orientation.</summary>
    private static readonly IValueConverter SharedRowDetailsScrollingConverter = new RowDetailsScrollingValueConverter();

    /// <summary>Stores the key of the brush of the focus border.</summary>
    private static readonly ComponentResourceKey SharedFocusBorderBrushKey = new(typeof(DataGrid), "FocusBorderBrush");

    /// <summary>Stores the rules that validate a row.</summary>
    private ObservableCollection<ValidationRule>? _rowValidationRules;

    /// <summary>Gets the command that deletes the selected rows.</summary>
    public static RoutedUICommand DeleteCommand => ApplicationCommands.Delete;

    /// <summary>Gets the command that selects all cells.</summary>
    public static RoutedUICommand SelectAllCommand => ApplicationCommands.SelectAll;

    /// <summary>Gets the key of the brush that draws the focus border.</summary>
    public static ComponentResourceKey FocusBorderBrushKey => SharedFocusBorderBrushKey;

    /// <summary>Gets the converter from <see cref="DataGridHeadersVisibility"/> to <see cref="Visibility"/>; its parameter is the header kind.</summary>
    public static IValueConverter HeadersVisibilityConverter => SharedHeadersVisibilityConverter;

    /// <summary>Gets the converter from the frozen state of the row details to a scrolling orientation.</summary>
    public static IValueConverter RowDetailsScrollingConverter => SharedRowDetailsScrollingConverter;

    /// <summary>Gets the rules that validate a row.</summary>
    public ObservableCollection<ValidationRule> RowValidationRules => EnsureRowValidationRules();

    /// <summary>Gets a value indicating whether the grid scrolls its own content.</summary>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Determines whether the current cell can enter edit mode.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnCanExecuteBeginEdit(CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = !IsReadOnly && CurrentCell.IsValid && _editingCell is null;
        e.Handled = true;
    }

    /// <summary>Determines whether the edit can be cancelled.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnCanExecuteCancelEdit(CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = _editingCell is not null || _editingRow is not null;
        e.Handled = true;
    }

    /// <summary>Determines whether the edit can be committed.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnCanExecuteCommitEdit(CanExecuteRoutedEventArgs e) => OnCanExecuteCancelEdit(e);

    /// <summary>Determines whether the selected cells can be copied.</summary>
    /// <param name="args">The command data.</param>
    protected virtual void OnCanExecuteCopy(CanExecuteRoutedEventArgs args)
    {
        args.CanExecute = ClipboardCopyMode != DataGridClipboardCopyMode.None && _selectedCells.Count > 0;
        args.Handled = true;
    }

    /// <summary>Determines whether the selected rows can be deleted.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnCanExecuteDelete(CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = CanUserDeleteRows && !IsReadOnly && SelectedItems.Count > 0 && Items is IEditableCollectionView { CanRemove: true };
        e.Handled = true;
    }

    /// <summary>Puts the current cell into edit mode.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnExecutedBeginEdit(ExecutedRoutedEventArgs e)
    {
        _ = BeginEdit(e);
        e.Handled = true;
    }

    /// <summary>Cancels the current edit.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnExecutedCancelEdit(ExecutedRoutedEventArgs e)
    {
        _ = CancelEdit(_editingCell is not null ? DataGridEditingUnit.Cell : DataGridEditingUnit.Row);
        e.Handled = true;
    }

    /// <summary>Commits the current edit.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnExecutedCommitEdit(ExecutedRoutedEventArgs e)
    {
        _ = CommitEdit();
        e.Handled = true;
    }

    /// <summary>Copies the selected cells to the clipboard as text.</summary>
    /// <param name="args">The command data.</param>
    protected virtual void OnExecutedCopy(ExecutedRoutedEventArgs args)
    {
        args.Handled = true;
        if (ClipboardCopyMode == DataGridClipboardCopyMode.None || _selectedCells.Count == 0)
        {
            return;
        }

        Clipboard.SetText(BuildClipboardText());
    }

    /// <summary>Removes the selected rows from the items.</summary>
    /// <param name="e">The command data.</param>
    protected virtual void OnExecutedDelete(ExecutedRoutedEventArgs e)
    {
        e.Handled = true;
        if (Items is not IEditableCollectionView view)
        {
            return;
        }

        foreach (var item in new List<object>(GetSelectionSnapshot()))
        {
            if (!IsNewItemPlaceholder(item))
            {
                view.Remove(item);
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (HandleColumnDragKey(e) || HandleEditingKey(e))
        {
            e.Handled = true;
            return;
        }

        if (_editingCell is not null || !TryGetMove(e.Key, out var rowDelta, out var columnDelta))
        {
            return;
        }

        MoveCurrentCell(rowDelta, columnDelta);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || _editingCell is not null || string.IsNullOrEmpty(e.Text))
        {
            return;
        }

        e.Handled = BeginEdit(e);
    }

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected override on DataGrid, so the public surface must keep it.")]
    protected override void OnMouseMove(MouseEventArgs e) => base.OnMouseMove(e);

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected override on DataGrid, so the public surface must keep it.")]
    protected override void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e) => base.OnIsMouseCapturedChanged(e);

    /// <inheritdoc/>
    [SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0 declares this protected override on DataGrid, so the public surface must keep it.")]
    protected override void OnContextMenuOpening(ContextMenuEventArgs e) => base.OnContextMenuOpening(e);

    /// <summary>Registers the class command bindings of the grid.</summary>
    private static void RegisterCommands()
    {
        Bind(BeginEditCommand, static (grid, e) => grid.OnExecutedBeginEdit(e), static (grid, e) => grid.OnCanExecuteBeginEdit(e));
        Bind(CancelEditCommand, static (grid, e) => grid.OnExecutedCancelEdit(e), static (grid, e) => grid.OnCanExecuteCancelEdit(e));
        Bind(CommitEditCommand, static (grid, e) => grid.OnExecutedCommitEdit(e), static (grid, e) => grid.OnCanExecuteCommitEdit(e));
        Bind(ApplicationCommands.Copy, static (grid, e) => grid.OnExecutedCopy(e), static (grid, e) => grid.OnCanExecuteCopy(e));
        Bind(ApplicationCommands.Delete, static (grid, e) => grid.OnExecutedDelete(e), static (grid, e) => grid.OnCanExecuteDelete(e));
        Bind(ApplicationCommands.SelectAll, static (grid, e) => grid.ExecuteSelectAll(e), static (grid, e) => grid.CanExecuteSelectAll(e));
    }

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="executed">Runs the command on the grid.</param>
    /// <param name="canExecute">Evaluates the command on the grid.</param>
    private static void Bind(RoutedCommand command, Action<DataGrid, ExecutedRoutedEventArgs> executed, Action<DataGrid, CanExecuteRoutedEventArgs> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(DataGrid),
            new(command, (sender, e) => executed((DataGrid)sender, e), (sender, e) => canExecute((DataGrid)sender, e)));

    /// <summary>Maps an arrow or navigation key to a move of the current cell.</summary>
    /// <param name="key">The key.</param>
    /// <param name="rowDelta">The change of the row index.</param>
    /// <param name="columnDelta">The change of the column index.</param>
    /// <returns>True when the key moves the current cell.</returns>
    private static bool TryGetMove(Key key, out int rowDelta, out int columnDelta)
    {
        rowDelta = key switch
        {
            Key.Up => -1,
            Key.Down => 1,
            _ => 0,
        };
        columnDelta = key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            _ => 0,
        };
        return rowDelta != 0 || columnDelta != 0;
    }

    /// <summary>Selects all cells for the select-all command.</summary>
    /// <param name="e">The command data.</param>
    private void ExecuteSelectAll(ExecutedRoutedEventArgs e)
    {
        SelectAllCells();
        e.Handled = true;
    }

    /// <summary>Determines whether the select-all command can run.</summary>
    /// <param name="e">The command data.</param>
    private void CanExecuteSelectAll(CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = SelectionMode == DataGridSelectionMode.Extended && !Items.IsEmpty;
        e.Handled = true;
    }

    /// <summary>Moves the current cell and selects it.</summary>
    /// <param name="rowDelta">The change of the row index.</param>
    /// <param name="columnDelta">The change of the column index.</param>
    private void MoveCurrentCell(int rowDelta, int columnDelta)
    {
        if (Items.IsEmpty || _visibleColumns.Count == 0)
        {
            return;
        }

        var current = CurrentCell;
        var row = current.Item is { } item ? Items.IndexOf(item) : -1;
        var column = current.Column is { } c ? _visibleColumns.IndexOf(c) : -1;
        row = Math.Clamp(row + rowDelta, 0, Items.Count - 1);
        column = Math.Clamp(column + columnDelta, 0, _visibleColumns.Count - 1);
        if (Items[row] is not { } target)
        {
            return;
        }

        CurrentCell = new(target, _visibleColumns[column]);
        ScrollIntoView(target, _visibleColumns[column]);
        if (SelectionUnit == DataGridSelectionUnit.FullRow)
        {
            ReplaceSelection(target);
            _anchorIndex = row;
            return;
        }

        PickCells([new(target, _visibleColumns[column])]);
    }

    /// <summary>Formats the selected cells as tab separated text.</summary>
    /// <returns>The text.</returns>
    private string BuildClipboardText()
    {
        var first = int.MaxValue;
        var last = -1;
        var selected = new HashSet<DataGridCellInfo>(_selectedCells);
        foreach (var cell in _selectedCells)
        {
            var position = cell.Column is { } column ? _visibleColumns.IndexOf(column) : -1;
            if (position < 0)
            {
                continue;
            }

            first = Math.Min(first, position);
            last = Math.Max(last, position);
        }

        var builder = new StringBuilder();
        if (last < 0)
        {
            return string.Empty;
        }

        if (ClipboardCopyMode == DataGridClipboardCopyMode.IncludeHeader)
        {
            _ = builder.Append(FormatClipboardRow(null, first, last, selected));
        }

        foreach (var item in Items)
        {
            if (item is not null && HasSelectedCell(item, selected))
            {
                _ = builder.Append(FormatClipboardRow(item, first, last, selected));
            }
        }

        return builder.ToString();
    }

    /// <summary>Determines whether any cell of an item is selected.</summary>
    /// <param name="item">The item.</param>
    /// <param name="selected">The selected cells.</param>
    /// <returns>True when a cell of the item is selected.</returns>
    private bool HasSelectedCell(object item, HashSet<DataGridCellInfo> selected)
    {
        foreach (var column in _visibleColumns)
        {
            if (selected.Contains(new(item, column)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Formats one clipboard row and lets <see cref="CopyingRowClipboardContent"/> change it.</summary>
    /// <param name="item">The item of the row, or null for the header row.</param>
    /// <param name="first">The first column position.</param>
    /// <param name="last">The last column position.</param>
    /// <param name="selected">The selected cells.</param>
    /// <returns>The row text including its line end.</returns>
    private string FormatClipboardRow(object? item, int first, int last, HashSet<DataGridCellInfo> selected)
    {
        var args = new DataGridRowClipboardEventArgs(item!, first, last, item is null);
        for (var position = first; position <= last; position++)
        {
            var column = _visibleColumns[position];
            object? content = null;
            if (item is null)
            {
                content = column.Header;
            }
            else if (selected.Contains(new(item, column)))
            {
                content = column.OnCopyingCellClipboardContent(item);
            }

            args.ClipboardRowContent.Add(new(item!, column, content));
        }

        OnCopyingRowClipboardContent(args);
        return args.FormatClipboardCellValues(DataFormats.Text) + Environment.NewLine;
    }
}
