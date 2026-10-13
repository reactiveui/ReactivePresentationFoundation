// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Coordinates dependent selection values without changing the public WPF API.</summary>
internal sealed class SelectionCoordinator
{
    /// <summary>Tracks the last committed selection independently of collection indices.</summary>
    private object? _selection;

    /// <summary>Tracks whether an item, including a null item, is selected.</summary>
    private bool _hasSelection;

    /// <summary>Prevents dependent property updates from starting another transaction.</summary>
    private bool _updating;

    /// <summary>Gets whether dependent selection values are being committed.</summary>
    internal bool IsUpdating => _updating;

    /// <summary>Provides CoerceIndex.</summary>
    /// <param name = "owner">The owner value.</param>
    /// <param name = "value">The requested value.</param>
    /// <returns>The operation result.</returns>
    internal static int CoerceIndex(Selector owner, object? value) => value is int index && index < owner.Items.Count ? index : -1;

    /// <summary>Provides ReadMemberPath.</summary>
    /// <param name = "item">The item value.</param>
    /// <param name = "path">The path value.</param>
    /// <returns>The operation result.</returns>
    internal static object? ReadMemberPath(object? item, string path)
    {
        foreach (var member in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (item is null)
            {
                return null;
            }

            item = item is IDictionary dictionary ? dictionary[member] : item.GetType().GetProperty(member)?.GetValue(item);
        }

        return item;
    }

    /// <summary>Provides CoerceItem.</summary>
    /// <param name = "owner">The owner value.</param>
    /// <param name = "value">The requested value.</param>
    /// <returns>The operation result.</returns>
    internal object? CoerceItem(Selector owner, object? value) => _updating || value is null || owner.Items.Contains(value) ? value : _selection;

    /// <summary>Preserves selection across collection changes.</summary>
    /// <param name = "owner">The selected-items control.</param>
    internal void HandleItemsChanged(Selector owner) => CommitSelection(owner, _hasSelection ? owner.Items.IndexOf(_selection) : -1);

    /// <summary>Provides OnPropertyChanged.</summary>
    /// <param name = "owner">The owner value.</param>
    /// <param name = "args">The args value.</param>
    internal void OnPropertyChanged(Selector owner, DependencyPropertyChangedEventArgs args)
    {
        if (_updating)
        {
            return;
        }

        if (args.Property == Selector.SelectedIndexProperty)
        {
            CommitSelection(owner, owner.SelectedIndex);
        }
        else if (args.Property == Selector.SelectedItemProperty)
        {
            CommitSelection(owner, owner.SelectedItem is null ? -1 : owner.Items.IndexOf(owner.SelectedItem));
        }
        else if (args.Property == Selector.SelectedValueProperty)
        {
            CommitSelection(owner, FindValue(owner, owner.SelectedValue));
        }
        else if (args.Property == Selector.SelectedValuePathProperty)
        {
            CommitSelection(owner, owner.SelectedIndex);
        }
    }

    /// <summary>Provides CommitSelection.</summary>
    /// <param name = "owner">The owner value.</param>
    /// <param name = "index">The index value.</param>
    internal void CommitSelection(Selector owner, int index)
    {
        var hadSelection = _hasSelection;
        var previous = _selection;
        var hasSelection = index >= 0 && index < owner.Items.Count;
        var item = hasSelection ? owner.Items[index] : null;
        _updating = true;
        try
        {
            _selection = item;
            _hasSelection = hasSelection;
            owner.SetCurrentValue(Selector.SelectedIndexProperty, hasSelection ? index : -1);
            owner.SetCurrentValue(Selector.SelectedItemProperty, item);
            owner.SetCurrentValue(Selector.SelectedValueProperty, hasSelection ? ReadMemberPath(item, owner.SelectedValuePath) : null);
        }
        finally
        {
            _updating = false;
        }

        if (hadSelection == hasSelection && Equals(previous, item))
        {
            return;
        }

        var removedItems = hadSelection ? new object?[] { previous } : Array.Empty<object?>();
        var addedItems = hasSelection ? new object?[] { item } : Array.Empty<object?>();
        owner.NotifySelectionChanged(new(Selector.SelectionChangedEvent, removedItems, addedItems) { Source = owner });
    }

    /// <summary>Provides FindValue.</summary>
    /// <param name = "owner">The owner value.</param>
    /// <param name = "value">The requested value.</param>
    /// <returns>The operation result.</returns>
    private static int FindValue(Selector owner, object? value)
    {
        for (var index = 0; index < owner.Items.Count; index++)
        {
            if (Equals(ReadMemberPath(owner.Items[index], owner.SelectedValuePath), value))
            {
                return index;
            }
        }

        return -1;
    }
}
