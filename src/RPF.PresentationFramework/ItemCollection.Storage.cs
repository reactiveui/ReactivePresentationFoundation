// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Composes raw item storage independently of the public collection-view API.</summary>
public sealed partial class ItemCollection
{
    /// <summary>Tracks native direct-storage creation independently of a queried projection.</summary>
    private LocalStorageState? _localStorage;

    /// <inheritdoc/>
    public override bool NeedsRefresh => StoredCollectionView is Data.CollectionView view && view.NeedsRefresh;

    /// <summary>Gets committed local membership or the current external publication snapshot.</summary>
    private List<object?> Items { get; } = [];

    /// <summary>Gets metadata support only from an actual external source view.</summary>
    private IItemProperties? ItemPropertiesView => _isUsingItemsSource ? StoredCollectionView as IItemProperties : null;

    /// <inheritdoc/>
    bool ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object ICollection.SyncRoot
    {
        get
        {
            if (_isUsingItemsSource)
            {
                throw new NotSupportedException(
                    "ItemCollection cannot provide a sync root for synchronization because the underlying collection can be changed. " +
                    "Use ItemsControl.ItemsSource or ItemCollection.InnerList to get the sync root for the respective inner collections.");
            }

            return _localStorage!.SyncRoot;
        }
    }

#nullable disable annotations

    /// <inheritdoc/>
    public override object GetItemAt(int index) => GetProjectedItem(index);

    /// <inheritdoc/>
    public override bool PassesFilter(object item) => StoredCollectionView?.Filter?.Invoke(item) ?? true;

    /// <summary>Copies projected membership to a one-dimensional array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    public void CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank > 1)
        {
            throw new ArgumentException("CopyTo target is not a one-dimensional array.", nameof(array));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (!_isUsingItemsSource && _localStorage is null)
        {
            return;
        }

        var view = ContentView;
        if (view is null)
        {
            return;
        }

        List<object> snapshot = [];
        foreach (var item in view)
        {
            snapshot.Add(item);
        }

        Array.Copy(snapshot.ToArray(), 0, array, index, snapshot.Count);
    }

    /// <inheritdoc/>
    ReadOnlyCollection<ItemPropertyInfo> IItemProperties.ItemProperties => ItemPropertiesView?.ItemProperties;

    /// <summary>Retains the native legacy weak-listener compatibility entry point.</summary>
    /// <param name="managerType">The event manager type.</param>
    /// <param name="sender">The original publisher.</param>
    /// <param name="e">The event arguments.</param>
    /// <returns>False, as the canonical entry point no longer handles notifications.</returns>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => false;

#nullable restore annotations

    /// <summary>Validates a direct mutation and records creation of native local storage before item validation.</summary>
    private void BeginLocalMutation()
    {
        VerifyMutable();
        _localStorage ??= new();
    }

    /// <summary>Inserts an item while the collection is in local item mode.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The item.</param>
    private void InsertItem(int index, object? item)
    {
        VerifyMutable();
        ValidateLogicalItem(item);
        Items.Insert(index, item);
        try
        {
            AddLogicalItem(item);
        }
        catch
        {
            if (index < Items.Count && ReferenceEquals(Items[index], item))
            {
                Items.RemoveAt(index);
            }

            RemoveLogicalItem(item);
            throw;
        }

        PublishLocalItemChange(new(NotifyCollectionChangedAction.Add, item, index), true);
    }

    /// <summary>Replaces an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="item">The replacement.</param>
    private void SetItem(int index, object? item)
    {
        VerifyMutable();
        var previous = Items[index];
        ValidateLogicalItem(item);
        Items[index] = item;
        try
        {
            AddLogicalItem(item);
        }
        catch
        {
            Items[index] = previous;
            throw;
        }

        RemoveLogicalItem(previous);
        PublishLocalItemChange(new(NotifyCollectionChangedAction.Replace, item, previous, index), false);
    }

    /// <summary>Removes an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    private void RemoveItem(int index)
    {
        VerifyMutable();
        var previous = Items[index];
        Items.RemoveAt(index);
        try
        {
            RemoveLogicalItem(previous);
        }
        finally
        {
            PublishLocalItemChange(new(NotifyCollectionChangedAction.Remove, previous, index), true);
        }
    }

    /// <summary>Clears items while the collection is in local item mode.</summary>
    private void ClearItems()
    {
        VerifyMutable();
        try
        {
            for (var index = Items.Count - 1; index >= 0; index--)
            {
                RemoveLogicalItem(Items[index]);
            }
        }
        finally
        {
            Items.Clear();
            PublishLocalItemChange(new(NotifyCollectionChangedAction.Reset), true);
        }
    }

    /// <summary>Retains initialized direct-storage identity independently of the raw list implementation.</summary>
    private sealed class LocalStorageState
    {
        /// <summary>Gets the stable synchronization object exposed by native direct storage.</summary>
        public object SyncRoot { get; } = new();
    }
}
