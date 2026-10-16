// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes immutable lookup snapshots while delivering collection notifications outside the shared dictionary lock.</summary>
/// <param name="gate">The owning dictionary's state gate.</param>
internal sealed class ResourceDictionaryCollection(ResourceDictionaryState gate) : ObservableCollection<ResourceDictionary>
{
    /// <summary>The shared Count notification.</summary>
    private static readonly PropertyChangedEventArgs CountChanged = new(nameof(Count));

    /// <summary>The shared indexer notification.</summary>
    private static readonly PropertyChangedEventArgs IndexerChanged = new("Item[]");

    /// <summary>The immutable merged-scope snapshot visible to concurrent lookups.</summary>
    private ResourceDictionary[] _snapshot = [];

    /// <summary>Reads the published snapshot without exposing the mutable collection storage.</summary>
    /// <returns>The immutable lookup snapshot.</returns>
    internal ResourceDictionary[] GetSnapshot() => Volatile.Read(ref _snapshot);

    /// <inheritdoc/>
    protected override void InsertItem(int index, ResourceDictionary item)
    {
        bool publish;
        lock (gate)
        {
            CheckReentrancy();
            Items.Insert(index, item);
            publish = PublishSnapshot();
        }

        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(new ResourceDictionaryChangedEventArgs(NotifyCollectionChangedAction.Add, item, index, publish));
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, ResourceDictionary item)
    {
        ResourceDictionary previous;
        bool publish;
        lock (gate)
        {
            CheckReentrancy();
            previous = Items[index];
            Items[index] = item;
            publish = PublishSnapshot();
        }

        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(new ResourceDictionaryChangedEventArgs(item, previous, index, publish));
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        ResourceDictionary previous;
        bool publish;
        lock (gate)
        {
            CheckReentrancy();
            previous = Items[index];
            Items.RemoveAt(index);
            publish = PublishSnapshot();
        }

        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(new ResourceDictionaryChangedEventArgs(NotifyCollectionChangedAction.Remove, previous, index, publish));
    }

    /// <inheritdoc/>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        ResourceDictionary item;
        bool publish;
        lock (gate)
        {
            CheckReentrancy();
            ArgumentOutOfRangeException.ThrowIfNegative(oldIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(oldIndex, Items.Count);
            ArgumentOutOfRangeException.ThrowIfNegative(newIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newIndex, Items.Count);
            item = Items[oldIndex];
            Items.RemoveAt(oldIndex);
            Items.Insert(newIndex, item);
            publish = PublishSnapshot();
        }

        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(new ResourceDictionaryChangedEventArgs(item, newIndex, oldIndex, publish));
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        bool publish;
        lock (gate)
        {
            CheckReentrancy();
            Items.Clear();
            publish = PublishSnapshot();
        }

        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(new ResourceDictionaryChangedEventArgs(publish));
    }

    /// <summary>Commits lookup storage and its generation before any notification may reenter or throw.</summary>
    /// <returns>Whether this accepted mutation permits immediate global publication.</returns>
    private bool PublishSnapshot()
    {
        var snapshot = new ResourceDictionary[Items.Count];
        Items.CopyTo(snapshot, 0);
        Volatile.Write(ref _snapshot, snapshot);
        return gate.RecordMutation();
    }
}
