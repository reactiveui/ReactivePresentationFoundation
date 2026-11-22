// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/AnnotationObservableCollection.cs.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace MS.Internal.Annotations;

/// <summary>An observable collection of items that belong to one collection at a time and report their own changes.</summary>
/// <typeparam name="T">The item type.</typeparam>
internal class AnnotationObservableCollection<T> : ObservableCollection<T>
    where T : class, INotifyPropertyChanged, IOwnedObject
{
    /// <summary>The name of the count property that collections report.</summary>
    internal const string CountString = "Count";

    /// <summary>The name of the indexer property that collections report.</summary>
    internal const string IndexerName = "Item[]";

    /// <summary>The listener that is attached to every owned item.</summary>
    private readonly PropertyChangedEventHandler _listener;

    /// <summary>Initializes a new instance of the <see cref="AnnotationObservableCollection{T}"/> class.</summary>
    internal AnnotationObservableCollection() => _listener = OnItemPropertyChanged;

    /// <summary>Removes all items and releases their ownership.</summary>
    protected override void ClearItems()
    {
        foreach (var item in this)
        {
            SetOwned(item, false);
        }

        ProtectedClearItems();
    }

    /// <summary>Removes an item and releases its ownership.</summary>
    /// <param name="index">The index of the item.</param>
    protected override void RemoveItem(int index)
    {
        SetOwned(this[index], false);
        base.RemoveItem(index);
    }

    /// <summary>Inserts an item that no collection owns.</summary>
    /// <param name="index">The index to insert at.</param>
    /// <param name="item">The item.</param>
    protected override void InsertItem(int index, T item)
    {
        if (item?.Owned == true)
        {
            throw new ArgumentException("The item already belongs to a collection.");
        }

        base.InsertItem(index, item!);
        SetOwned(item, true);
    }

    /// <summary>Replaces an item with one that no collection owns.</summary>
    /// <param name="index">The index of the item to replace.</param>
    /// <param name="item">The new item.</param>
    protected override void SetItem(int index, T item)
    {
        if (item?.Owned == true)
        {
            throw new ArgumentException("The item already belongs to a collection.");
        }

        SetOwned(this[index], false);
        ProtectedSetItem(index, item!);
        SetOwned(item, true);
    }

    /// <summary>Clears the items through the base collection.</summary>
    protected virtual void ProtectedClearItems() => base.ClearItems();

    /// <summary>Replaces an item and reports a reset.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="item">The new item.</param>
    protected virtual void ProtectedSetItem(int index, T item)
    {
        Items[index] = item;
        OnPropertyChanged(new(CountString));
        OnPropertyChanged(new(IndexerName));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Replaces an item through the observable collection, which reports a replace.</summary>
    /// <param name="index">The index of the item.</param>
    /// <param name="item">The new item.</param>
    protected void ObservableCollectionSetItem(int index, T item) => base.SetItem(index, item);

    /// <summary>Handles a change of an owned item.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The change.</param>
    protected virtual void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e) =>
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));

    /// <summary>Sets whether a collection owns an item and listens to it.</summary>
    /// <param name="item">The item.</param>
    /// <param name="owned">Whether the item is owned.</param>
    private void SetOwned(T? item, bool owned)
    {
        if (item is null)
        {
            return;
        }

        item.Owned = owned;
        if (owned)
        {
            item.PropertyChanged += _listener;
            return;
        }

        item.PropertyChanged -= _listener;
    }
}
