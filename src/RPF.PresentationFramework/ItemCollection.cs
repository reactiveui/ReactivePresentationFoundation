// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Exposes local items or a read-only view of the assigned item source.</summary>
public sealed class ItemCollection : ObservableCollection<object?>
{
    /// <summary>Stores the owner access check.</summary>
    private readonly Action _verifyAccess;

    /// <summary>Stores the source notification handler.</summary>
    private readonly NotifyCollectionChangedEventHandler _sourceChanged;

    /// <summary>Stores the assigned source collection.</summary>
    private IEnumerable? _source;

    /// <summary>Initializes a new instance of the <see cref="ItemCollection"/> class.</summary>
    /// <param name="verifyAccess">The owner access check.</param>
    internal ItemCollection(Action verifyAccess)
    {
        _verifyAccess = verifyAccess;
        _sourceChanged = (_, _) => RefreshSource();
    }

    /// <summary>Gets whether items are supplied by an external source.</summary>
    public bool IsReadOnly => _source is not null;

    /// <summary>Adds a local item and returns its index.</summary>
    /// <param name="value">The item to add.</param>
    /// <returns>The added item's index.</returns>
    public new int Add(object? value)
    {
        base.Add(value);
        return Count - 1;
    }

    /// <summary>Sets the external source and publishes its current contents.</summary>
    /// <param name="source">The source, or null to restore local item mode.</param>
    internal void SetItemsSource(IEnumerable? source)
    {
        _verifyAccess();
        if (ReferenceEquals(source, this))
        {
            throw new ArgumentException("An item collection cannot use itself as its source.", nameof(source));
        }

        if (_source is INotifyCollectionChanged previous)
        {
            previous.CollectionChanged -= _sourceChanged;
        }

        _source = source;
        if (_source is INotifyCollectionChanged current)
        {
            current.CollectionChanged += _sourceChanged;
        }

        RefreshSource();
    }

    /// <summary>Inserts an item while the collection is in local item mode.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The item.</param>
    protected override void InsertItem(int index, object? item)
    {
        VerifyMutable();
        base.InsertItem(index, item);
    }

    /// <summary>Replaces an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="item">The replacement.</param>
    protected override void SetItem(int index, object? item)
    {
        VerifyMutable();
        base.SetItem(index, item);
    }

    /// <summary>Removes an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    protected override void RemoveItem(int index)
    {
        VerifyMutable();
        base.RemoveItem(index);
    }

    /// <summary>Clears items while the collection is in local item mode.</summary>
    protected override void ClearItems()
    {
        VerifyMutable();
        base.ClearItems();
    }

    /// <summary>Moves an item while the collection is in local item mode.</summary>
    /// <param name="oldIndex">The current index.</param>
    /// <param name="newIndex">The destination index.</param>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        VerifyMutable();
        base.MoveItem(oldIndex, newIndex);
    }

    /// <summary>Replaces the source view after a source notification.</summary>
    private void RefreshSource()
    {
        _verifyAccess();
        var snapshot = new List<object?>();
        if (_source is not null)
        {
            foreach (var item in _source)
            {
                snapshot.Add(item);
            }
        }

        Items.Clear();
        foreach (var item in snapshot)
        {
            Items.Add(item);
        }

        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Rejects direct mutations while an item source is active.</summary>
    private void VerifyMutable()
    {
        _verifyAccess();
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("Direct item changes are not allowed while ItemsSource is assigned.");
    }
}
