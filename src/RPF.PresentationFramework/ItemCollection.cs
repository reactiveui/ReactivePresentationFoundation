// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Exposes local items or a read-only view of the assigned item source.</summary>
public sealed class ItemCollection : ObservableCollection<object?>
{
    /// <summary>Stores the collection owner.</summary>
    private readonly ItemsControl _owner;

    /// <summary>Stores whether a source snapshot is being published.</summary>
    private bool _refreshingSource;

    /// <summary>Stores whether a nested source change requires another snapshot.</summary>
    private bool _sourceRefreshPending;

    /// <summary>Stores whether the preceding snapshot still requires a collection notification.</summary>
    private bool _sourceResetRequired;

    /// <summary>Stores the assigned source collection.</summary>
    private IEnumerable? _source;

    /// <summary>Stores the active collection view projected from the assigned source.</summary>
    private ICollectionView? _view;

    /// <summary>Stores the weak source event subscription.</summary>
    private SourceSubscription? _sourceSubscription;

    /// <summary>Initializes a new instance of the <see cref="ItemCollection"/> class.</summary>
    /// <param name="owner">The owning items control.</param>
    internal ItemCollection(ItemsControl owner)
    {
        _owner = owner;
    }

    /// <summary>Gets whether items are supplied by an external source.</summary>
    public bool IsReadOnly => _source is not null;

    /// <summary>Gets the assigned source without replacing its public identity with the active view.</summary>
    internal IEnumerable? SourceCollection => _source;

    /// <summary>Gets the view currently projected by this collection.</summary>
    internal ICollectionView? CollectionView => _view;

    /// <summary>Adds a local item and returns its index.</summary>
    /// <param name="value">The item to add.</param>
    /// <returns>The added item's index.</returns>
    public new int Add(object? value)
    {
        base.Add(value);
        return Count - 1;
    }

    /// <summary>Constructs a callback-free owned collection for immediate storage by its owner.</summary>
    /// <param name="owner">The owning items control.</param>
    /// <returns>The collection, which only retains the supplied owner during construction.</returns>
    internal static ItemCollection Create(ItemsControl owner) => new(owner);

    /// <summary>Sets the external source and publishes its current contents.</summary>
    /// <param name="source">The source, or null to restore local item mode.</param>
    internal void SetItemsSource(IEnumerable? source)
    {
        _owner.VerifyAccess();
        if (ReferenceEquals(source, this))
        {
            throw new ArgumentException("An item collection cannot use itself as its source.", nameof(source));
        }

        _sourceSubscription?.Detach();
        _sourceSubscription = null;
        _source = source;
        _view = source switch
        {
            null => null,
            ICollectionView explicitView => explicitView,
            _ => CollectionViewSource.GetDefaultView(source),
        };

        if (_view is INotifyCollectionChanged current)
        {
            _sourceSubscription = new(this, current);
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

    /// <summary>Captures relative subscriptions before owner and public collection callbacks.</summary>
    /// <param name="e">The committed collection change.</param>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        var scope = _owner.BeginRelativeSourceNotification();
        try
        {
            base.OnCollectionChanged(e);
        }
        finally
        {
            scope.Restore();
        }
    }

    /// <summary>Checks whether source notifications contain usable occurrence positions.</summary>
    /// <param name="change">The source notification.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the original delta can be forwarded.</returns>
    private static bool IsUsableDelta(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount) => change.Action switch
    {
        NotifyCollectionChangedAction.Add => IsUsableInsertion(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Remove => IsUsableRemoval(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Replace => IsUsableReplacement(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Move => IsUsableMove(change, previousCount, currentCount),
        _ => false,
    };

    /// <summary>Validates source insertion positions and item counts.</summary>
    /// <param name="change">The source insertion.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the insertion positions are usable.</returns>
    private static bool IsUsableInsertion(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var addedCount = change.NewItems?.Count ?? 0;
        return addedCount > 0 && currentCount - previousCount == addedCount && IsValidRange(change.NewStartingIndex, addedCount, currentCount);
    }

    /// <summary>Validates source removal positions and item counts.</summary>
    /// <param name="change">The source removal.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the removal positions are usable.</returns>
    private static bool IsUsableRemoval(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var removedCount = change.OldItems?.Count ?? 0;
        return removedCount > 0 && previousCount - currentCount == removedCount && IsValidRange(change.OldStartingIndex, removedCount, previousCount);
    }

    /// <summary>Validates source replacement positions and item counts.</summary>
    /// <param name="change">The source replacement.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the replacement positions are usable.</returns>
    private static bool IsUsableReplacement(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var removedCount = change.OldItems?.Count ?? 0;
        var addedCount = change.NewItems?.Count ?? 0;
        if (removedCount <= 0 || addedCount <= 0 || change.NewStartingIndex != change.OldStartingIndex)
        {
            return false;
        }

        return currentCount - previousCount == addedCount - removedCount &&
            IsValidRange(change.OldStartingIndex, removedCount, previousCount) && IsValidRange(change.NewStartingIndex, addedCount, currentCount);
    }

    /// <summary>Validates source movement positions and item counts.</summary>
    /// <param name="change">The source movement.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the movement positions are usable.</returns>
    private static bool IsUsableMove(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var movedCount = change.OldItems?.Count ?? 0;
        var addedCount = change.NewItems?.Count ?? 0;
        return movedCount > 0 && movedCount == addedCount && previousCount == currentCount &&
            IsValidRange(change.OldStartingIndex, movedCount, previousCount) && IsValidRange(change.NewStartingIndex, movedCount, currentCount);
    }

    /// <summary>Checks that a source range lies within a snapshot without overflowing.</summary>
    /// <param name="start">The first source position.</param>
    /// <param name="count">The source range length.</param>
    /// <param name="totalCount">The snapshot length.</param>
    /// <returns>Whether the range lies within the snapshot.</returns>
    private static bool IsValidRange(int start, int count, int totalCount) => start >= 0 && count <= totalCount && start <= totalCount - count;

    /// <summary>Publishes coherent source snapshots, collapsing nested notifications to resets.</summary>
    /// <param name="change">The source delta, or null when replacing the entire source.</param>
    private void RefreshSource(NotifyCollectionChangedEventArgs? change = null)
    {
        _owner.VerifyAccess();
        if (_refreshingSource)
        {
            _sourceRefreshPending = true;
            return;
        }

        _refreshingSource = true;
        ExceptionDispatchInfo? failure = null;
        try
        {
            if (_sourceResetRequired || _sourceRefreshPending)
            {
                change = null;
            }

            do
            {
                _sourceRefreshPending = false;
                var notification = RefreshSourceView(change);
                PublishSourceView(notification, ref failure);

                change = null;
            }
            while (_sourceRefreshPending);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _refreshingSource = false;
        }

        failure?.Throw();
    }

    /// <summary>Notifies source observers while preserving the first error for deferred refreshes.</summary>
    /// <param name="notification">The coherent source notification.</param>
    /// <param name="failure">The first observer error, preserving its original stack.</param>
    private void PublishSourceView(NotifyCollectionChangedEventArgs notification, ref ExceptionDispatchInfo? failure)
    {
        _sourceResetRequired = true;
        TryNotifySourceProperty(nameof(Count), ref failure);
        TryNotifySourceProperty("Item[]", ref failure);
        if (_sourceRefreshPending)
        {
            return;
        }

        _sourceResetRequired = false;
        try
        {
            OnCollectionChanged(notification);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Attempts a source property notification without interrupting deferred reconciliation.</summary>
    /// <param name="propertyName">The refreshed property name.</param>
    /// <param name="failure">The first observer error, preserving its original stack.</param>
    private void TryNotifySourceProperty(string propertyName, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            OnPropertyChanged(new(propertyName));
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Refreshes the source view and normalizes notifications lacking usable positions.</summary>
    /// <param name="change">The source delta, if supplied.</param>
    /// <returns>The usable delta or a reset for the refreshed snapshot.</returns>
    private NotifyCollectionChangedEventArgs RefreshSourceView(NotifyCollectionChangedEventArgs? change)
    {
        var previousCount = Items.Count;
        var snapshot = new List<object?>();
        var items = (IEnumerable?)_view ?? _source;
        if (items is not null)
        {
            foreach (var item in items)
            {
                snapshot.Add(item);
            }
        }

        var notification = change is not null && IsUsableDelta(change, previousCount, snapshot.Count)
            ? change
            : new(NotifyCollectionChangedAction.Reset);
        Items.Clear();
        foreach (var item in snapshot)
        {
            Items.Add(item);
        }

        return notification;
    }

    /// <summary>Rejects direct mutations while an item source is active.</summary>
    private void VerifyMutable()
    {
        _owner.VerifyAccess();
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("Direct item changes are not allowed while ItemsSource is assigned.");
    }

    /// <summary>Relays source changes without letting a long-lived source retain its owner.</summary>
    private sealed class SourceSubscription
    {
        /// <summary>Stores the collection owner weakly.</summary>
        private readonly WeakReference<ItemCollection> _owner;

        /// <summary>Stores the source weakly for detachment, including null event senders.</summary>
        private readonly WeakReference<INotifyCollectionChanged> _source;

        /// <summary>Initializes a new instance of the <see cref="SourceSubscription"/> class.</summary>
        /// <param name="owner">The collection receiving source changes.</param>
        /// <param name="source">The notifying source.</param>
        internal SourceSubscription(ItemCollection owner, INotifyCollectionChanged source)
        {
            _owner = new(owner);
            _source = new(source);
            source.CollectionChanged += HandleCollectionChanged;
        }

        /// <summary>Removes the source handler when its owner changes sources or is collected.</summary>
        internal void Detach()
        {
            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            source.CollectionChanged -= HandleCollectionChanged;
        }

        /// <summary>Refreshes a live owner or detaches after the owner has been collected.</summary>
        /// <param name="sender">The source sender, which may be null.</param>
        /// <param name="change">The source change.</param>
        private void HandleCollectionChanged(object? sender, NotifyCollectionChangedEventArgs change)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.RefreshSource(change);
                return;
            }

            Detach();
        }
    }
}
