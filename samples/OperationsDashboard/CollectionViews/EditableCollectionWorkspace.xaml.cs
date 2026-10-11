// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Exercises the canonical WPF editable collection-view contract.</summary>
public partial class EditableCollectionWorkspace : UserControl
{
    /// <summary>The minimum rank admitted by the committed-item filter.</summary>
    private const int MinimumRank = 50;

    /// <summary>The rank of the initially completed row.</summary>
    private const int CompleteRank = 90;

    /// <summary>The rank of the row excluded by the filter.</summary>
    private const int FilteredRank = 10;

    /// <summary>The rank of the initially ready row.</summary>
    private const int ReadyRank = 60;

    /// <summary>The rank assigned to a caller-supplied row.</summary>
    private const int SuppliedRank = 70;

    /// <summary>The rank assigned to pending and canceled rows.</summary>
    private const int PendingRank = 75;

    /// <summary>The rank assigned before a canceled edit.</summary>
    private const int CanceledEditRank = 100;

    /// <summary>The rank assigned by the committed edit.</summary>
    private const int CommittedEditRank = 80;

    /// <summary>The rank of the pending item that will be filtered after commit.</summary>
    private const int HiddenRank = 5;

    /// <summary>The canonical title of the editable source row.</summary>
    private const string ReadyTitle = "Ready";

    /// <summary>The projected order after the caller-supplied row is committed.</summary>
    private const string SuppliedProjection = "<placeholder>,Ready,Supplied,Complete";

    /// <summary>The mutable source displayed by the list.</summary>
    private readonly ObservableCollection<EditableWorkItem> _source = new();

    /// <summary>The ListBox ItemCollection viewed through WPF's editable interface.</summary>
    private readonly IEditableCollectionViewAddNewItem _editableView;

    /// <summary>The same ItemCollection viewed through the common collection-view interface.</summary>
    private readonly ItemCollection _view;

    /// <summary>Initializes a new instance of the <see cref="EditableCollectionWorkspace"/> class.</summary>
    public EditableCollectionWorkspace()
    {
        InitializeComponent();
        EditableItems.ItemsSource = _source;
        _view = EditableItems.Items;
        _editableView = (IEditableCollectionViewAddNewItem)EditableItems.Items;
        ConfigureProjection();
        ResetRows();
        UpdateTransactionState();
    }

    /// <summary>Gets the deterministic receipt from the most recent run.</summary>
    public string LastReceipt { get; private set; } = "editable-not-run";

    /// <summary>Runs add, edit, cancel, placeholder, projection, and removal parity checks.</summary>
    /// <returns>Whether every editable collection-view check passed.</returns>
    public bool RunScenario()
    {
        ResetRows();
        _editableView.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning;
        var checks = new List<(string Name, bool Passed)>
        {
            ("capabilities", _editableView.CanAddNew && _editableView.CanAddNewItem && _editableView.CanRemove),
            ("placeholder-begin", DescribeView() == "<placeholder>,Ready,Complete"),
        };
        CheckFilteredAdd(checks);
        var supplied = CheckSuppliedAdd(checks);
        CheckCanceledAdd(checks);
        var ready = FindRow(ReadyTitle);
        CheckCanceledEdit(checks, ready);
        CheckCommittedEdit(checks, ready);
        CheckRemoveAndPlaceholder(checks, supplied);

        var passed = true;
        var details = new List<string>();
        foreach (var check in checks)
        {
            passed &= check.Passed;
            details.Add($"{check.Name}={check.Passed}");
        }

        LastReceipt = $"editable[{passed}] {string.Join(",", details)} | final={DescribeView()}";
        ScenarioStatus.Text = LastReceipt;
        UpdateTransactionState();
        return passed;
    }

    /// <summary>Reports whether an action throws the WPF transaction-state exception.</summary>
    /// <param name="action">The action to invoke.</param>
    /// <returns>Whether <see cref="InvalidOperationException"/> was thrown.</returns>
    private static bool ThrowsInvalidOperation(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Filters committed rows by rank.</summary>
    /// <param name="item">The candidate row.</param>
    /// <returns>Whether the row belongs in the projection.</returns>
    private static bool PassesRankFilter(object item) => item is EditableWorkItem row && row.Rank >= MinimumRank;

    /// <summary>Checks the state restored by <see cref="IEditableObject.CancelEdit"/>.</summary>
    /// <param name="item">The restored item.</param>
    /// <returns>Whether its canonical state was restored.</returns>
    private static bool HasCanceledEditState(EditableWorkItem item) =>
        item.Title == ReadyTitle && item.Rank == ReadyRank && item.CancelEditCount == 1;

    /// <summary>Formats one projected item for a deterministic receipt.</summary>
    /// <param name="item">The projected item.</param>
    /// <returns>The receipt label.</returns>
    private static string DescribeItem(object? item)
    {
        if (ReferenceEquals(item, CollectionView.NewItemPlaceholder))
        {
            return "<placeholder>";
        }

        return item is EditableWorkItem row ? row.Title : "<null>";
    }

    /// <summary>Configures the filter and stable rank ordering used by every run.</summary>
    private void ConfigureProjection()
    {
        _view.Filter = PassesRankFilter;
        _view.SortDescriptions.Add(new(nameof(EditableWorkItem.Rank), ListSortDirection.Ascending));
    }

    /// <summary>Checks pending visibility and filtering after commit.</summary>
    /// <param name="checks">The receipt checks.</param>
    private void CheckFilteredAdd(List<(string Name, bool Passed)> checks)
    {
        var hidden = (EditableWorkItem)_editableView.AddNew();
        hidden.Title = "PendingHidden";
        hidden.Rank = HiddenRank;
        checks.Add(("pending-visible", _editableView.IsAddingNew &&
            ReferenceEquals(_editableView.CurrentAddItem, hidden) &&
            DescribeView() == "<placeholder>,PendingHidden,Ready,Complete"));
        checks.Add(("refresh-blocked", ThrowsInvalidOperation(_view.Refresh)));
        _editableView.CommitNew();
        checks.Add(("commit-filter", !_editableView.IsAddingNew &&
            _source.Contains(hidden) &&
            hidden.BeginEditCount == 1 && hidden.EndEditCount == 1 &&
            DescribeView() == "<placeholder>,Ready,Complete"));
    }

    /// <summary>Checks adding a caller-supplied item and committed sorting.</summary>
    /// <param name="checks">The receipt checks.</param>
    /// <returns>The supplied item.</returns>
    private EditableWorkItem CheckSuppliedAdd(List<(string Name, bool Passed)> checks)
    {
        var supplied = new EditableWorkItem { Title = "Supplied", Rank = SuppliedRank };
        var returned = _editableView.AddNewItem(supplied);
        checks.Add(("add-supplied", ReferenceEquals(returned, supplied) &&
            DescribeView() == "<placeholder>,Supplied,Ready,Complete"));
        _editableView.CommitNew();
        checks.Add(("commit-sort", DescribeView() == SuppliedProjection &&
            supplied.BeginEditCount == 1 && supplied.EndEditCount == 1));
        return supplied;
    }

    /// <summary>Checks that canceling a new item removes its source occurrence.</summary>
    /// <param name="checks">The receipt checks.</param>
    private void CheckCanceledAdd(List<(string Name, bool Passed)> checks)
    {
        var canceled = (EditableWorkItem)_editableView.AddNew();
        canceled.Title = "Canceled";
        canceled.Rank = PendingRank;
        _editableView.CancelNew();
        checks.Add(("cancel-new", !_source.Contains(canceled) && canceled.CancelEditCount == 1 &&
            DescribeView() == SuppliedProjection));
    }

    /// <summary>Checks that canceling an edit restores the item's values and order.</summary>
    /// <param name="checks">The receipt checks.</param>
    /// <param name="ready">The edited row.</param>
    private void CheckCanceledEdit(List<(string Name, bool Passed)> checks, EditableWorkItem ready)
    {
        _editableView.EditItem(ready);
        ready.Title = "Canceled edit";
        ready.Rank = CanceledEditRank;
        _editableView.CancelEdit();
        checks.Add(("cancel-edit", HasCanceledEditState(ready) && DescribeView() == SuppliedProjection));
    }

    /// <summary>Checks that committing an edit repositions the item.</summary>
    /// <param name="checks">The receipt checks.</param>
    /// <param name="ready">The edited row.</param>
    private void CheckCommittedEdit(List<(string Name, bool Passed)> checks, EditableWorkItem ready)
    {
        _editableView.EditItem(ready);
        ready.Title = "Committed";
        ready.Rank = CommittedEditRank;
        _editableView.CommitEdit();
        checks.Add(("commit-edit", ready.EndEditCount == 1 &&
            DescribeView() == "<placeholder>,Supplied,Committed,Complete"));
    }

    /// <summary>Checks view-relative removal and placeholder placement at the end.</summary>
    /// <param name="checks">The receipt checks.</param>
    /// <param name="supplied">The row to remove.</param>
    private void CheckRemoveAndPlaceholder(List<(string Name, bool Passed)> checks, EditableWorkItem supplied)
    {
        _editableView.RemoveAt(IndexOf(supplied));
        checks.Add(("view-remove", !_source.Contains(supplied) &&
            DescribeView() == "<placeholder>,Committed,Complete"));
        _editableView.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd;
        checks.Add(("placeholder-end", DescribeView() == "Committed,Complete,<placeholder>"));
    }

    /// <summary>Restores the canonical source and transaction state.</summary>
    private void ResetRows()
    {
        if (_editableView.IsAddingNew)
        {
            _editableView.CancelNew();
        }

        if (_editableView.IsEditingItem)
        {
            _editableView.CancelEdit();
        }

        _editableView.NewItemPlaceholderPosition = NewItemPlaceholderPosition.None;
        _source.Clear();
        _source.Add(new() { Title = "Complete", Rank = CompleteRank });
        _source.Add(new() { Title = "Filtered", Rank = FilteredRank });
        _source.Add(new() { Title = ReadyTitle, Rank = ReadyRank });
    }

    /// <summary>Returns the ordered visible view, including the synthetic placeholder.</summary>
    /// <returns>A deterministic comma-separated view description.</returns>
    private string DescribeView()
    {
        var parts = new List<string>();
        foreach (var item in _view)
        {
            parts.Add(DescribeItem(item));
        }

        return string.Join(",", parts);
    }

    /// <summary>Finds one source row by title.</summary>
    /// <param name="title">The title to find.</param>
    /// <returns>The matching row.</returns>
    private EditableWorkItem FindRow(string title)
    {
        foreach (var item in _source)
        {
            if (item.Title == title)
            {
                return item;
            }
        }

        throw new InvalidOperationException($"The row '{title}' was not found.");
    }

    /// <summary>Finds the visible index for a projected item.</summary>
    /// <param name="target">The item to locate.</param>
    /// <returns>The visible index.</returns>
    private int IndexOf(object target)
    {
        var index = 0;
        foreach (var item in _view)
        {
            if (ReferenceEquals(item, target))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>Updates the visible transaction diagnostics.</summary>
    private void UpdateTransactionState() => TransactionState.Text =
        $"Adding={_editableView.IsAddingNew}; Editing={_editableView.IsEditingItem}; CanRemove={_editableView.CanRemove}; View={DescribeView()}";

    /// <summary>Begins an add transaction.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnAddPending(object sender, RoutedEventArgs args)
    {
        var item = (EditableWorkItem)_editableView.AddNew();
        item.Title = "Pending";
        item.Rank = PendingRank;
        UpdateTransactionState();
    }

    /// <summary>Commits the active add transaction.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnCommitNew(object sender, RoutedEventArgs args)
    {
        _editableView.CommitNew();
        UpdateTransactionState();
    }

    /// <summary>Cancels the active add transaction.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnCancelNew(object sender, RoutedEventArgs args)
    {
        _editableView.CancelNew();
        UpdateTransactionState();
    }

    /// <summary>Begins editing the selected row.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnEditCurrent(object sender, RoutedEventArgs args)
    {
        if (EditableItems.SelectedItem is EditableWorkItem item)
        {
            _editableView.EditItem(item);
            item.Title += " edited";
        }

        UpdateTransactionState();
    }

    /// <summary>Commits the active edit transaction.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnCommitEdit(object sender, RoutedEventArgs args)
    {
        _editableView.CommitEdit();
        UpdateTransactionState();
    }

    /// <summary>Cancels the active edit transaction.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnCancelEdit(object sender, RoutedEventArgs args)
    {
        _editableView.CancelEdit();
        UpdateTransactionState();
    }

    /// <summary>Removes the selected row through the view.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRemoveCurrent(object sender, RoutedEventArgs args)
    {
        if (EditableItems.SelectedItem is EditableWorkItem item && _editableView.CanRemove)
        {
            _editableView.Remove(item);
        }

        UpdateTransactionState();
    }

    /// <summary>Runs the deterministic parity scenario.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRunScenario(object sender, RoutedEventArgs args) => _ = RunScenario();
}
