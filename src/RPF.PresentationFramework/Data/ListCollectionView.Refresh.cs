// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Streams native unshaped grouped refresh callbacks against the current mutable root.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains native IsEmpty notification state independently of transient group clearing.</summary>
    private bool _streamPublishedEmpty;

    /// <summary>Gets the declared hidden-root population independently of actual leaf enumeration.</summary>
    private int StreamingGroupCount => _grouping.StreamingItemCount + LiveDecorationCount;

    /// <summary>Checks whether refresh replaces a private list that owns live property observations.</summary>
    /// <returns>Whether refresh must retire live observations against the old list.</returns>
    private bool UsesLiveRefresh()
    {
        var hasLocalList = UsesPendingLocalList || (IsLiveGrouping == true && Groups is not null);
        return _retiringLiveRefreshObservers || (_liveModes != LiveModes.None && hasLocalList);
    }

    /// <summary>Refreshes a live source reset after reconciling an active edit.</summary>
    /// <param name="action">The source notification action.</param>
    /// <returns>Whether live refresh handled the notification.</returns>
    private bool TryRefreshLiveSource(NotifyCollectionChangedAction action)
    {
        if (action != NotifyCollectionChangedAction.Reset || IsAddingNew ||
            _pendingCompletion?.Ending == true || IsRefreshDeferred || !UsesLiveRefresh())
        {
            return false;
        }

        if (IsEditingItem)
        {
            ImplicitlyCancelEdit();
        }

        if (IsAddingNew || IsRefreshDeferred)
        {
            return false;
        }

        RunSynchronousRefresh(RefreshLiveProjection);
        return true;
    }

    /// <summary>Refreshes a live local list after retiring its observations against the old view.</summary>
    private void RefreshLiveProjection()
    {
        if (AllowsCrossThreadChanges && !TryReadSourceSnapshot(out _))
        {
            return;
        }

        var currency = new SourceGroupReplacementCurrency(this);
        OnCurrentChanging();
        RetireLiveRefreshObservers();

        // WPF reads the live source only after clearing the former local list.
        // The synchronized path instead keeps using the shadow built before CurrentChanging.
        if (AllowsCrossThreadChanges)
        {
            _projection.Reset(_shadowCollection);
        }
        else
        {
            if (SourceCollection is null)
            {
                _projection.Reset(Array.Empty<object>());
                _liveSortTree = null;
                _liveSortHandles.Clear();
                InstallPendingEntries([]);
            }

            _projection.Reset(CaptureSourceSnapshot());
        }

        CompleteLiveRefresh(currency);
    }

    /// <summary>Installs the rebuilt live list, restores currency, and publishes the reset.</summary>
    /// <param name="currency">The original refresh currency.</param>
    private void CompleteLiveRefresh(SourceGroupReplacementCurrency currency)
    {
        var version = _projection.Version;
        SyncLiveObservers();
        var next = CreateProjection();
        if (version != _projection.Version)
        {
            return;
        }

        var oldCount = Count;
        var oldEmpty = IsEmpty;
        InstallPendingEntries(next);
        PrepareProjectionNotifications();
        var position = FindRefreshCurrencyOccurrence(currency.Item, currency.Before, currency.After, out var matched);
        var item = position >= 0 && position < _viewEntries.Count ? _viewEntries[position].Item : null;
        if (matched)
        {
            item = currency.Item;
        }

        SetCurrent(item, position, _viewEntries.Count);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        if (oldCount != Count)
        {
            OnPropertyChanged(new(nameof(Count)));
        }

        if (oldEmpty != IsEmpty)
        {
            OnPropertyChanged(new(nameof(IsEmpty)));
        }

        OnCurrentChanged();
        var state = new SortedSourceMoveState(this, version);
        PublishGroupedReplacementCurrencyChanges(state, currency, new(this));
    }

    /// <summary>Reads native declared counts while supporting base construction before grouping exists.</summary>
    /// <param name="count">The accepted base item count.</param>
    /// <returns>The native callback-visible count.</returns>
    private int ResolveListCount(int count)
    {
        if (_grouping?.HasStreamingHierarchy == true)
        {
            return StreamingGroupCount;
        }

        return _grouping?.IsLiveReadActive == true ? InternalCount : count;
    }

    /// <summary>Reads emptiness from the active native hierarchy's declared population.</summary>
    /// <param name="empty">The accepted base emptiness.</param>
    /// <returns>The callback-visible emptiness.</returns>
    private bool ResolveListIsEmpty(bool empty)
    {
        if (_grouping?.HasStreamingHierarchy == true)
        {
            return StreamingGroupCount == 0;
        }

        return _grouping?.IsLiveReadActive == true ? InternalCount == 0 : empty;
    }

    /// <summary>Selects the native streaming cohort while preserving independent sorted and live projection paths.</summary>
    /// <returns>Whether synchronous grouped refresh was handled.</returns>
    private bool TryRefreshStreamingGroups()
    {
        if (Comparer is not null || Filter is not null || _liveModes != LiveModes.None || GroupBySelector is not null
            || GroupDescriptions.Count != 1 || GroupDescriptions[0].GroupNames.Count != 0 || GroupDescriptions[0].CustomSort is not null
            || GroupDescriptions[0].ShouldSerializeSortDescriptions() || NewItemPlaceholderPosition != NewItemPlaceholderPosition.None)
        {
            return false;
        }

        RunSynchronousRefresh(RefreshStreamingGroups);
        return true;
    }

    /// <summary>Clears and loads groups in native callback order while nested frames use the same root.</summary>
    private void RefreshStreamingGroups()
    {
        if (!_grouping.IsStreamingRefresh)
        {
            _streamPublishedEmpty = IsEmpty;
        }

        var currency = new SourceGroupReplacementCurrency(this);
        OnCurrentChanging();
        try
        {
            _grouping.BeginStreamingRefresh(SynchronizeStreamingGroupEntries);
            if (!TryReadSourceSnapshot(out var source))
            {
                return;
            }

            _projection.Reset(source);
            _grouping.SetStreamingBackbone(_projection.SourceEntries);
            var count = _projection.SourceEntries.Count;
            for (var index = 0; index < count; index++)
            {
                _grouping.LoadStreamingEntry(_projection.SourceEntries[index], Culture, SynchronizeStreamingGroupEntries);
            }

            FinishStreamingRefresh(currency);
        }
        finally
        {
            _grouping.EndStreamingRefresh();
        }
    }

    /// <summary>Installs actual root slots while native count metadata may be temporarily different.</summary>
    private void SynchronizeStreamingGroupEntries()
    {
        _viewEntries = _grouping.GetStreamingEntries();
        AddTransactionEntries(_viewEntries);
        _viewItems = CollectionViewProjectionChange.CreateItemList(_viewEntries);
        SetProjectionSilently(_viewItems);
    }

    /// <summary>Restores current-item equality only after loading has completed, then publishes native Reset ordering.</summary>
    /// <param name="currency">The frame's original currency.</param>
    private void FinishStreamingRefresh(SourceGroupReplacementCurrency currency)
    {
        var position = FindRefreshCurrencyOccurrence(currency.Item, currency.Before, currency.After);
        SetCurrent(position >= 0 && position < _viewEntries.Count ? _viewEntries[position].Item : null, position, StreamingGroupCount);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        PublishStreamingSizeChanges();
        OnCurrentChanged();
        var state = new SortedSourceMoveState(this, _projection.Version);
        var final = new SourceGroupReplacementCurrency(this);
        PublishGroupedReplacementCurrencyChanges(state, currency, final);
    }

    /// <summary>Publishes a source mutation immediately against the callback-visible partial grouping root.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <returns>Whether the active streaming frame handled the notification.</returns>
    private bool TryPublishStreamingSourceChange(NotifyCollectionChangedEventArgs args)
    {
        if (!_grouping.IsStreamingRefresh)
        {
            return false;
        }

        var currency = new SourceGroupReplacementCurrency(this);
        _grouping.SetStreamingBackbone(_projection.SourceEntries);
        InvalidateStreamingItemConstructor(args.Action);
        if (args.Action == NotifyCollectionChangedAction.Reset)
        {
            RunSynchronousRefresh(RefreshStreamingGroups);
            return true;
        }

        PublishStreamingSourceOperation(args);
        var state = new SortedSourceMoveState(this, _projection.Version);
        CompleteGroupedReplacementCurrency(state, currency);
        return true;
    }

    /// <summary>Invalidates native constructor discovery before source additions, replacements and resets.</summary>
    /// <param name="action">The accepted source action.</param>
    private void InvalidateStreamingItemConstructor(NotifyCollectionChangedAction action)
    {
        if (_sourceCapabilityNotified || _isItemConstructorValid || action is not (NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace or NotifyCollectionChangedAction.Reset))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CanAddNew)));
    }

    /// <summary>Applies one positioned native source operation without rebuilding the partial tree.</summary>
    /// <param name="args">The accepted source notification.</param>
    private void PublishStreamingSourceOperation(NotifyCollectionChangedEventArgs args)
    {
        var entry = args.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace
            ? _projection.SourceEntries[args.NewStartingIndex]
            : null;
        if (args.Action == NotifyCollectionChangedAction.Move)
        {
            _grouping.MoveStreamingEntry(
                args.NewItems![0],
                args.OldStartingIndex,
                args.NewStartingIndex,
                Culture,
                SynchronizeStreamingGroupEntries,
                (oldIndex, newIndex) => PublishStreamingGroupMove(args.NewItems[0], oldIndex, newIndex));
            return;
        }

        if (args.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace)
        {
            var item = args.OldItems![0];
            _grouping.RemoveStreamingEntry(
                item,
                Culture,
                SynchronizeStreamingGroupEntries,
                (oldCount, index) => PublishStreamingGroupChange(item, false, oldCount, index));
        }

        if (entry is null)
        {
            return;
        }

        _grouping.LoadStreamingEntry(
            entry,
            Culture,
            SynchronizeStreamingGroupEntries,
            (oldCount, index) => PublishStreamingGroupChange(entry.Item, true, oldCount, index));
    }

    /// <summary>Publishes native grouped source events against declared counts, including negative partial counts.</summary>
    /// <param name="item">The affected source payload.</param>
    /// <param name="added">Whether an appearance was admitted.</param>
    /// <param name="oldCount">The declared population before this appearance.</param>
    /// <param name="index">The native flat coordinate.</param>
    private void PublishStreamingGroupChange(object? item, bool added, int oldCount, int index)
    {
        RecordGroupedCurrentRemoval(added, index, CurrentPosition);
        AdjustStreamingGroupCurrency(added, oldCount, index);
        OnCollectionChanged(new(added ? NotifyCollectionChangedAction.Add : NotifyCollectionChangedAction.Remove, item, index));
        PublishStreamingSizeChanges();
    }

    /// <summary>Adjusts numeric currency while preserving stale native items during partial mutation.</summary>
    /// <param name="added">Whether the appearance was added.</param>
    /// <param name="oldCount">The declared population before mutation.</param>
    /// <param name="index">The reached flat coordinate.</param>
    private void AdjustStreamingGroupCurrency(bool added, int oldCount, int index)
    {
        var position = CurrentPosition;
        if (added && oldCount == 0)
        {
            SetCurrent(null, -1, StreamingGroupCount);
        }
        else if (added && index <= position)
        {
            if (position >= oldCount)
            {
                SetCurrent(null, StreamingGroupCount, StreamingGroupCount);
            }
            else
            {
                SetCurrent(InternalItemAt(position + 1), position + 1, StreamingGroupCount);
            }
        }
        else if (!added && index < position)
        {
            SetCurrent(CurrentItem, position - 1, StreamingGroupCount);
        }
    }

    /// <summary>Publishes one native move after its group item collection has moved.</summary>
    /// <param name="item">The moved source payload.</param>
    /// <param name="oldIndex">The original flat coordinate.</param>
    /// <param name="newIndex">The destination flat coordinate.</param>
    private void PublishStreamingGroupMove(object? item, int oldIndex, int newIndex)
    {
        SetCurrent(CurrentItem, FindSortedMoveCurrencyPosition(oldIndex, newIndex), StreamingGroupCount);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Move, item, newIndex, oldIndex));
    }

    /// <summary>Publishes size changes from native cached notification state.</summary>
    private void PublishStreamingSizeChanges()
    {
        OnPropertyChanged(new(nameof(Count)));
        var empty = IsEmpty;
        if (empty == _streamPublishedEmpty)
        {
            return;
        }

        _streamPublishedEmpty = empty;
        OnPropertyChanged(new(nameof(IsEmpty)));
    }

    /// <summary>Reconciles pending transactions before publishing an accepted source change.</summary>
    /// <param name="args">The source notification.</param>
    /// <param name="version">The accepted source generation.</param>
    /// <param name="pendingMutation">The captured positioned mutation.</param>
    /// <param name="retiredReset">The pending appearance retired by a reset, when present.</param>
    /// <param name="retainResetAppearance">Whether the old native grouped slot remains during reset preparation.</param>
    private void CompleteAcceptedPendingSourceChange(
        NotifyCollectionChangedEventArgs args,
        long version,
        PendingSourceMutation? pendingMutation,
        CollectionViewProjection.Entry? retiredReset,
        bool retainResetAppearance)
    {
        if (TryPublishPendingCompletionSourceReset(args))
        {
            return;
        }

        ReconcilePendingSourceTransaction(args, pendingMutation);
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        if (IsRefreshDeferred)
        {
            RefreshOrDefer();
            return;
        }

        if (retiredReset is not null && !IsAddingNew)
        {
            PublishRetiredPendingReset(retiredReset, version, retainResetAppearance);
            return;
        }

        PublishSourceChange(args, version, pendingMutation);
    }

    /// <summary>Publishes a callback Clear while outer retired completion retains its original coordinates.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <returns>Whether the empty callback Reset was handled.</returns>
    private bool TryPublishPendingCompletionSourceReset(NotifyCollectionChangedEventArgs args)
    {
        if (_pendingCompletion?.Ending != true || args.Action != NotifyCollectionChangedAction.Reset || _projection.SourceEntries.Count != 0)
        {
            return false;
        }

        if (!_sourceCapabilityNotified)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
        }

        CancelPendingCompletionTransactionForReset();
        var currency = new PendingCompletionCurrency(this);
        var oldCount = _viewEntries.Count;
        var oldEmpty = oldCount == 0;
        OnCurrentChanging();
        var next = CreateProjection();
        InstallPendingEntries(next);
        PrepareProjectionNotifications();
        SetCurrent(null, -1, _viewEntries.Count);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        if (oldCount != _viewEntries.Count)
        {
            OnPropertyChanged(new(nameof(Count)));
        }

        if (oldEmpty != (_viewEntries.Count == 0))
        {
            OnPropertyChanged(new(nameof(IsEmpty)));
        }

        OnCurrentChanged();
        PublishPendingCompletionCurrency(currency);
        return true;
    }

    /// <summary>Ends a nested pending transaction before reset exposes its retained ordinary local list.</summary>
    private void CancelPendingCompletionTransactionForReset()
    {
        if (!IsAddingNew)
        {
            return;
        }

        if (Groups is null)
        {
            var next = new List<CollectionViewProjection.Entry>(_viewEntries);
            _ = next.RemoveAll(entry => entry.Identity == _newItemIdentity);
            InstallPendingEntries(next);
        }

        var item = CurrentAddItem;
        SetAddItem(false, null);
        (item as IEditableObject)?.CancelEdit();
        (item as ISupportInitialize)?.EndInit();
    }

    /// <summary>Publishes native reset currency after retiring the pending decoration and before replacing the local list.</summary>
    /// <param name="appearance">The retired transaction decoration.</param>
    /// <param name="version">The accepted reset source generation.</param>
    /// <param name="retainAppearance">Whether the old grouped slot remains visible during CurrentChanging.</param>
    private void PublishRetiredPendingReset(CollectionViewProjection.Entry appearance, long version, bool retainAppearance)
    {
        var retained = new List<CollectionViewProjection.Entry>(_viewEntries);
        if (!retainAppearance)
        {
            _ = retained.RemoveAll(entry => entry.Identity == appearance.Identity);
        }

        var shaped = Groups is not null || UsesPendingLocalList;
        var next = CreateProjection();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        // Native source-backed enumeration already sees Reset's new source, while
        // a private shaped list retains its old ordinary items until refresh loads.
        InstallPendingEntries(shaped ? retained : next);
        var currency = new SourceGroupReplacementCurrency(this);
        OnCurrentChanging();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        InstallPendingEntries(next);
        PrepareProjectionNotifications();
        var position = FindRefreshCurrencyOccurrence(currency.Item, currency.Before, currency.After);
        SetCurrent(position >= 0 && position < _viewEntries.Count ? _viewEntries[position].Item : null, position, _viewEntries.Count);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        OnCurrentChanged();
        PublishStreamingSizeChanges();
        var state = new SortedSourceMoveState(this, version);
        PublishGroupedReplacementCurrencyChanges(state, currency, new(this));
    }
}
