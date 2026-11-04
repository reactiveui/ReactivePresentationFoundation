// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes immutable lookup snapshots while delivering collection notifications outside the shared dictionary lock.</summary>
internal sealed class ResourceDictionaryCollection : ObservableCollection<ResourceDictionary>
{
    /// <summary>The shared Count notification.</summary>
    private static readonly PropertyChangedEventArgs CountChanged = new(nameof(Count));

    /// <summary>The shared indexer notification.</summary>
    private static readonly PropertyChangedEventArgs IndexerChanged = new("Item[]");

    /// <summary>The owning dictionary's state gate.</summary>
    private readonly ResourceDictionaryState _gate;

    /// <summary>Relays notifications without making the retained collection keep its owner alive.</summary>
    private OwnerListener? _ownerListener;

    /// <summary>Retains the source event owner when its collection is shared by source adoption.</summary>
    private ResourceDictionary? _sourceOwner;

    /// <summary>The immutable merged-scope snapshot visible to concurrent lookups.</summary>
    private ResourceDictionary[] _snapshot = [];

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionaryCollection"/> class.</summary>
    /// <param name="gate">The owning dictionary's state gate.</param>
    internal ResourceDictionaryCollection(ResourceDictionaryState gate) => _gate = gate;

    /// <summary>Attaches the owner relay when the collection first escapes its fully constructed owner.</summary>
    /// <param name="owner">The owning resource dictionary.</param>
    internal void AttachOwner(ResourceDictionary owner)
    {
        lock (_gate)
        {
            if (_ownerListener is not null)
            {
                return;
            }

            _ownerListener = new(owner);
            CollectionChanged += _ownerListener.Publish;
        }
    }

    /// <summary>Reads the published snapshot without exposing the mutable collection storage.</summary>
    /// <returns>The immutable lookup snapshot.</returns>
    internal ResourceDictionary[] GetSnapshot() => Volatile.Read(ref _snapshot);

    /// <summary>Preserves the original event owner while an adopted source collection remains alive.</summary>
    internal void PreserveSourceOwner()
    {
        lock (_gate)
        {
            _sourceOwner ??= _ownerListener?.GetOwner();
        }
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, ResourceDictionary item)
    {
        bool publish;
        lock (_gate)
        {
            CheckReentrancy();
            Items.Insert(index, item);
            publish = PublishSnapshot();
        }

        var change = new ResourceDictionaryChangedEventArgs(NotifyCollectionChangedAction.Add, item, index, publish);
        _ownerListener!.Invalidate(change);
        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(change);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, ResourceDictionary item)
    {
        ResourceDictionary previous;
        bool publish;
        lock (_gate)
        {
            CheckReentrancy();
            previous = Items[index];
            Items[index] = item;
            publish = PublishSnapshot();
        }

        var change = new ResourceDictionaryChangedEventArgs(item, previous, index, publish);
        _ownerListener!.Invalidate(change);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(change);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        ResourceDictionary previous;
        bool publish;
        lock (_gate)
        {
            CheckReentrancy();
            previous = Items[index];
            Items.RemoveAt(index);
            publish = PublishSnapshot();
        }

        var change = new ResourceDictionaryChangedEventArgs(NotifyCollectionChangedAction.Remove, previous, index, publish);
        _ownerListener!.Invalidate(change);
        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(change);
    }

    /// <inheritdoc/>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        ResourceDictionary item;
        bool publish;
        lock (_gate)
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

        var change = new ResourceDictionaryChangedEventArgs(item, newIndex, oldIndex, publish);
        _ownerListener!.Invalidate(change);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(change);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        bool publish;
        lock (_gate)
        {
            CheckReentrancy();
            Items.Clear();
            publish = PublishSnapshot();
        }

        var change = new ResourceDictionaryChangedEventArgs(publish);
        _ownerListener!.Invalidate(change);
        OnPropertyChanged(CountChanged);
        OnPropertyChanged(IndexerChanged);
        OnCollectionChanged(change);
    }

    /// <summary>Commits lookup storage and its generation before any notification may reenter or throw.</summary>
    /// <returns>Whether this accepted mutation permits immediate global publication.</returns>
    private bool PublishSnapshot()
    {
        var snapshot = new ResourceDictionary[Items.Count];
        Items.CopyTo(snapshot, 0);
        Volatile.Write(ref _snapshot, snapshot);
        return _gate.RecordMutation();
    }

    /// <summary>Bridges collection notifications to the owner through a weak reference.</summary>
    /// <param name="owner">The owner that receives resource invalidation and publication.</param>
    private sealed class OwnerListener(ResourceDictionary owner)
    {
        /// <summary>The owner without extending its lifetime through a retained merged collection.</summary>
        private readonly WeakReference<ResourceDictionary> _owner = new(owner);

        /// <summary>Obtains the event target before source adoption extends the collection's sharing lifetime.</summary>
        /// <returns>The live event owner, or null when it has already been collected.</returns>
        internal ResourceDictionary? GetOwner() => _owner.TryGetTarget(out var target) ? target : null;

        /// <summary>Invalidates resource expressions before public property observers can throw.</summary>
        /// <param name="change">The committed collection mutation.</param>
        internal void Invalidate(ResourceDictionaryChangedEventArgs change)
        {
            if (!_owner.TryGetTarget(out var target))
            {
                return;
            }

            target.SynchronizeInheritanceContexts();
            ResourceDictionary.InvalidateMutation(target, mergedChange: change);
        }

        /// <summary>Publishes the global change at the original collection notification boundary.</summary>
        /// <param name="sender">The merged dictionary collection.</param>
        /// <param name="arguments">The committed collection mutation.</param>
        internal void Publish(object? sender, NotifyCollectionChangedEventArgs arguments)
        {
            if (arguments is not ResourceDictionaryChangedEventArgs change || !_owner.TryGetTarget(out var target))
            {
                return;
            }

            ResourceDictionary.PublishChanged(change.Publish, target, mergedChange: change);
        }
    }
}
