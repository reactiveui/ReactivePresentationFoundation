// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Streams native unshaped grouped refresh callbacks against the current mutable root.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains native IsEmpty notification state independently of transient group clearing.</summary>
    private bool _streamPublishedEmpty;

    /// <summary>Whether an ungrouped live reset is refreshing an active add transaction.</summary>
    private bool _refreshingLivePendingAdd;

    /// <summary>Retains the reset's source coordinates until the source occurrence list catches up.</summary>
    private LivePendingSourceReset? _livePendingSourceReset;

    /// <summary>Gets whether the live sort list owns the ordinary items outside the pending decoration.</summary>
    private bool UsesUngroupedLiveSort => UsesLiveSortTree && Groups is null;

    /// <summary>Gets whether the live refresh can run in the current transaction state.</summary>
    private bool CanRefreshLiveSource => !IsRefreshDeferred && (!IsAddingNew || CanRefreshPendingLiveSource);

    /// <summary>Gets whether the pending transaction has a refreshable live list.</summary>
    private bool CanRefreshPendingLiveSource => (UsesUngroupedLiveSort || UsesUngroupedLiveFilter) && !_awaitingNewItem;

    /// <summary>Gets whether the selected source removal has yet to end the pending transaction.</summary>
    private bool IsLiveResetCancellationPending =>
        _refreshingLivePendingAdd && _synchronizedNewCancellation?.Identity == _newItemIdentity;

    /// <summary>Gets whether the source operation has yet to finish updating the add transaction.</summary>
    private bool IsAddSourceTransitionPending => _awaitingNewItem || IsLiveResetCancellationPending || RetainsLiveResetDecoration;

    /// <summary>Gets whether nested changes still operate against the former live list.</summary>
    private bool RetainsLiveResetList => _livePendingSourceReset?.Retaining == true;

    /// <summary>Gets whether the old list owns the pending appearance independently of the source.</summary>
    private bool RetainsLiveResetDecoration =>
        _livePendingSourceReset is { Retaining: true } reset && reset.Identity == _newItemIdentity;

    /// <summary>Gets the declared hidden-root population independently of actual leaf enumeration.</summary>
    private int StreamingGroupCount => _grouping.StreamingItemCount + LiveDecorationCount;

    /// <summary>Reconstructs the source order before a nested positioned notification.</summary>
    /// <param name="source">The indexed source order after the change.</param>
    /// <param name="args">The nested notification.</param>
    /// <returns>Whether the notification supplied usable coordinates.</returns>
    private static bool UndoLiveResetSourceChange(ArrayList source, NotifyCollectionChangedEventArgs args)
    {
        if (args.NewItems is { } newItems)
        {
            if (newItems.Count > source.Count || (uint)args.NewStartingIndex > (uint)(source.Count - newItems.Count))
            {
                return false;
            }

            source.RemoveRange(args.NewStartingIndex, newItems.Count);
        }

        if (args.OldItems is not { } oldItems)
        {
            return true;
        }

        if ((uint)args.OldStartingIndex > (uint)source.Count)
        {
            return false;
        }

        source.InsertRange(args.OldStartingIndex, oldItems);
        return true;
    }

    /// <summary>Completes a nested cancellation while the outer live reset retains currency.</summary>
    /// <param name="cancellation">The accepted source cancellation.</param>
    /// <param name="index">The old decorated rank.</param>
    /// <returns>Whether the reset handled cancellation.</returns>
    private bool TryCompleteLiveResetNewCancellation(SynchronizedNewCancellation cancellation, int index)
    {
        if (!RetainsLiveResetList || index < 0)
        {
            return false;
        }

        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        InstallPendingEntries(next);
        SetAddItem(false, null);
        (cancellation.Item as IEditableObject)?.CancelEdit();
        (cancellation.Item as ISupportInitialize)?.EndInit();
        PublishLiveGroupChange(cancellation.Item, false, new() { Index = index, OldCount = oldCount });
        return true;
    }

    /// <summary>Publishes a source removal against the former admitted list.</summary>
    /// <param name="entry">The occurrence removed from the source.</param>
    /// <param name="version">The accepted source generation.</param>
    private void PublishLiveResetSourceRemoval(CollectionViewProjection.Entry entry, long version)
    {
        var index = FindViewIdentity(entry.Identity);
        if (index < 0)
        {
            RetireLiveResetRemoval(entry);
            return;
        }

        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        AcceptLiveSortMembership(next);
        InstallPendingEntries(next);
        RetireLiveResetRemoval(entry);
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        PublishLiveGroupChange(entry.Item, false, new() { Index = index, OldCount = oldCount });
    }

    /// <summary>Captures a positioned occurrence while both source coordinates and retained ranks are available.</summary>
    /// <param name="args">The nested source change.</param>
    /// <returns>The old source occurrence, when one is specified.</returns>
    private CollectionViewProjection.Entry? CaptureLiveResetSourceOccurrence(NotifyCollectionChangedEventArgs args) =>
        RetainsLiveResetList && args.OldItems?.Count == 1 && (uint)args.OldStartingIndex < (uint)_projection.SourceEntries.Count
            ? _projection.SourceEntries[args.OldStartingIndex]
            : null;

    /// <summary>Applies a nested notification without rebuilding the old live list from the new source.</summary>
    /// <param name="args">The nested source change.</param>
    /// <param name="version">The source generation after accepting the change.</param>
    /// <param name="occurrence">The previous source occurrence, if specified.</param>
    /// <returns>Whether the old live list handled the notification.</returns>
    private bool TryPublishLiveResetSourceChange(NotifyCollectionChangedEventArgs args, long version, CollectionViewProjection.Entry? occurrence)
    {
        if (!RetainsLiveResetList || !IsSourceVersionCurrent(version))
        {
            return false;
        }

        if (args.Action == NotifyCollectionChangedAction.Remove && occurrence is not null)
        {
            PublishRetainedLiveResetRemoval(args, version, occurrence);
            return true;
        }

        return args.Action switch
        {
            NotifyCollectionChangedAction.Add when args.NewItems?.Count == 1 => TryPublishRetainedLiveResetAddition(args, version),
            NotifyCollectionChangedAction.Replace when occurrence is not null && !IsPendingLiveObservation(occurrence) =>
                TryPublishSortedSourceReplace(args, version, occurrence),
            NotifyCollectionChangedAction.Move => occurrence is not null && FindViewIdentity(occurrence.Identity) < 0,
            _ => false,
        };
    }

    /// <summary>Retires either a pending decoration or a retained ordinary occurrence.</summary>
    /// <param name="args">The nested source removal.</param>
    /// <param name="version">The generation after the source removal.</param>
    /// <param name="occurrence">The removed source occurrence.</param>
    private void PublishRetainedLiveResetRemoval(NotifyCollectionChangedEventArgs args, long version, CollectionViewProjection.Entry occurrence)
    {
        if (IsAddingNew && occurrence.Identity == _newItemIdentity)
        {
            var cancellation = new SynchronizedNewCancellation(CurrentAddItem, _newItemIdentity, args.OldStartingIndex, version, CurrentPosition, false);
            _ = TryCompleteLiveResetNewCancellation(cancellation, FindViewIdentity(occurrence.Identity));
            return;
        }

        PublishLiveResetSourceRemoval(occurrence, version);
    }

    /// <summary>Admits a nested ordinary addition or publishes a newly begun add transaction.</summary>
    /// <param name="args">The nested source addition.</param>
    /// <param name="version">The generation after the source addition.</param>
    /// <returns>Whether the retained list handled the addition.</returns>
    private bool TryPublishRetainedLiveResetAddition(NotifyCollectionChangedEventArgs args, long version)
    {
        if (!_sourceCapabilityNotified && !_isItemConstructorValid)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
            if (!IsSourceVersionCurrent(version))
            {
                return true;
            }
        }

        var entry = _projection.SourceEntries[args.NewStartingIndex];
        if (!IsAddingNew || entry.Identity != _newItemIdentity)
        {
            return TryPublishPendingRetainedLocalAddition(args, version);
        }

        var next = _viewEntries.FindAll(entry => !IsLiveResetDecoration(entry));
        AddTransactionEntries(next);
        PublishEntries(_viewEntries, next, CollectionViewProjectionChange.Describe(_viewEntries, next));
        return true;
    }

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
        if (action != NotifyCollectionChangedAction.Reset || _pendingCompletion?.Ending == true || !CanRefreshLiveSource || !UsesLiveRefresh())
        {
            return false;
        }

        if (IsEditingItem)
        {
            ImplicitlyCancelEdit();
        }

        if (!CanRefreshLiveSource)
        {
            return false;
        }

        if (IsAddingNew)
        {
            RefreshLivePendingAdd();
        }
        else
        {
            RunSynchronousRefresh(RefreshLiveProjection);
        }

        return true;
    }

    /// <summary>Reconciles the pending decoration before clearing the old live local list.</summary>
    private void RefreshLivePendingAdd()
    {
        if (!_sourceCapabilityNotified && !_isItemConstructorValid)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
        }

        var sourceIndex = IsAddingNew ? SourceList.IndexOf(CurrentAddItem) : -1;
        var refreshing = _refreshingLivePendingAdd;
        var previousReset = _livePendingSourceReset;
        var reset = new LivePendingSourceReset(sourceIndex, _newItemIdentity, _projection.Version, CurrentAddItem, UsesUngroupedLiveFilter);
        foreach (var entry in _projection.SourceEntries)
        {
            if (entry.Item is { } item && !IsPendingLiveObservation(entry))
            {
                reset.ObservedOccurrences.Add(entry.Identity, item);
            }
        }

        _refreshingLivePendingAdd = true;
        _livePendingSourceReset = reset;
        try
        {
            var wasEmpty = IsEmpty;
            if (IsAddingNew && sourceIndex < 0)
            {
                CancelPendingAddForReset();
            }

            var removedLastPendingItem = !wasEmpty && IsEmpty;
            RunSynchronousRefresh(() => RefreshLiveProjection(reset, removedLastPendingItem));
        }
        finally
        {
            _livePendingSourceReset = previousReset;
            _refreshingLivePendingAdd = refreshing;
        }
    }

    /// <summary>Refreshes a live local list after retiring its observations against the old view.</summary>
    private void RefreshLiveProjection() => RefreshLiveProjection(null, false);

    /// <summary>Refreshes the live list and rebinds any surviving pending occurrence to the rebuilt source.</summary>
    /// <param name="reset">The reset's pending source coordinates, if any.</param>
    /// <param name="removedLastPendingItem">Whether the pending decoration made the previously published view nonempty.</param>
    private void RefreshLiveProjection(LivePendingSourceReset? reset, bool removedLastPendingItem)
    {
        if (AllowsCrossThreadChanges && !TryReadSourceSnapshot(out _))
        {
            return;
        }

        if (AllowsCrossThreadChanges && reset is not null && reset.Version == _projection.Version)
        {
            reset.Align(_projection, _shadowCollection);
        }

        var currency = new SourceGroupReplacementCurrency(this);
        var previousIdentity = _newItemIdentity;
        OnCurrentChanging();
        RetireLiveResetObservers(reset);

        var pendingSourceIndex = IsAddingNew ? FindLiveResetPendingSourceIndex(_newItemIdentity) : -1;
        bool? retainedEmpty = null;
        if (reset is not null)
        {
            retainedEmpty = IsEmpty;
            reset.Retaining = false;
            _liveSortTree = null;
            _liveSortHandles.Clear();
            InstallPendingEntries(_viewEntries.FindAll(IsLiveResetDecoration));
        }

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
                ClearDetachedLiveList(reset is not null);
            }

            _projection.Reset(CaptureSourceSnapshot());
        }

        RebindLivePendingSource(pendingSourceIndex, previousIdentity);
        CompleteLiveRefresh(currency, retainedEmpty, removedLastPendingItem);
    }

    /// <summary>Retires observations using the reset's retained-filter policy.</summary>
    /// <param name="reset">The active reset, if any.</param>
    private void RetireLiveResetObservers(LivePendingSourceReset? reset)
    {
        if (reset?.PreservesFilteredObservers == true)
        {
            var retiring = _retiringLiveRefreshObservers;
            _retiringLiveRefreshObservers = true;
            try
            {
                RetireAdmittedLiveResetObservers();
                PreserveClearedLiveFilterObservers();
            }
            finally
            {
                _retiringLiveRefreshObservers = retiring;
            }

            return;
        }

        RetireLiveRefreshObservers();
    }

    /// <summary>Resolves the selected source slot without consulting the pre-reset occurrence order.</summary>
    /// <param name="identity">The pending decoration identity.</param>
    /// <returns>The selected source slot.</returns>
    private int FindLiveResetPendingSourceIndex(long identity)
    {
        if (_livePendingSourceReset is not { Retaining: true } reset || reset.Identity != identity)
        {
            return FindSourceIndex(identity);
        }

        return reset.Version == _projection.Version ? reset.SourceIndex : FindSourceIndex(reset.SourceIdentity);
    }

    /// <summary>Aligns the old source coordinates only when a nested change needs them.</summary>
    /// <param name="args">The positioned notification issued after the source has changed.</param>
    private void AlignLiveResetSource(NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Reset || _livePendingSourceReset is not { Retaining: true } reset ||
            reset.Version != _projection.Version || SourceCollection is null)
        {
            return;
        }

        // Read indexed positions for this notification. The outer refresh still
        // enumerates the source only after clearing the former local list.
        var source = SourceList;
        var before = new ArrayList(source.Count);
        for (var index = 0; index < source.Count; index++)
        {
            _ = before.Add(source[index]);
        }

        if (reset.Version != _projection.Version || !UndoLiveResetSourceChange(before, args))
        {
            return;
        }

        reset.Align(_projection, before);
    }

    /// <summary>Connects the active pending item to its occurrence in the rebuilt source.</summary>
    /// <param name="sourceIndex">The selected source position.</param>
    /// <param name="previousIdentity">The transaction identity before retirement callbacks.</param>
    private void RebindLivePendingSource(int sourceIndex, long previousIdentity)
    {
        if (!IsAddingNew)
        {
            return;
        }

        if ((_newItemIdentity != previousIdentity || sourceIndex < 0) && TryFindSourceIdentity(_currentAddItem, out var replacementIdentity))
        {
            _newItemIdentity = replacementIdentity;
        }
        else if ((uint)sourceIndex < (uint)_projection.SourceEntries.Count)
        {
            _newItemIdentity = _projection.SourceEntries[sourceIndex].Identity;
        }
    }

    /// <summary>Clears the detached local list while retaining pending and placeholder decorations.</summary>
    /// <param name="pendingReset">Whether the interrupted refresh owns a pending decoration.</param>
    private void ClearDetachedLiveList(bool pendingReset)
    {
        _projection.Reset(Array.Empty<object>());
        _liveSortTree = null;
        _liveSortHandles.Clear();
        var decorations = pendingReset ? _viewEntries.FindAll(IsLiveResetDecoration) : [];
        InstallPendingEntries(decorations);
    }

    /// <summary>Checks whether an entry is outside the cleared live list.</summary>
    /// <param name="entry">The old view entry.</param>
    /// <returns>Whether the entry is a placeholder or a surviving pending item.</returns>
    private bool IsLiveResetDecoration(CollectionViewProjection.Entry entry) =>
        entry.Identity == PlaceholderIdentity || (IsAddingNew && entry.Identity == _newItemIdentity);

    /// <summary>Installs the rebuilt live list, restores currency, and publishes the reset.</summary>
    /// <param name="currency">The original refresh currency.</param>
    /// <param name="retainedEmpty">The empty state before clearing a pending reset's old list, if any.</param>
    /// <param name="removedLastPendingItem">Whether the earlier pending removal has yet to publish IsEmpty.</param>
    private void CompleteLiveRefresh(SourceGroupReplacementCurrency currency, bool? retainedEmpty, bool removedLastPendingItem)
    {
        var version = _projection.Version;
        SyncLiveObservers();
        var next = CreateProjection();
        if (version != _projection.Version)
        {
            return;
        }

        var oldCount = Count;
        var oldEmpty = !removedLastPendingItem && (retainedEmpty ?? IsEmpty);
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
        if (retainedEmpty.HasValue || oldCount != Count)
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

        CancelPendingAddForReset();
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
    private void CancelPendingAddForReset()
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

    /// <summary>Tracks the pending slot selected before the reset's retirement callbacks.</summary>
    /// <param name="sourceIndex">The index selected by the source's equality policy.</param>
    /// <param name="identity">The pending view occurrence identity.</param>
    /// <param name="version">The source projection generation before alignment.</param>
    /// <param name="item">The item displayed as the pending decoration.</param>
    /// <param name="preservesFilteredObservers">Whether the old filtered list retains its observations.</param>
    private sealed class LivePendingSourceReset(int sourceIndex, long identity, long version, object? item, bool preservesFilteredObservers)
    {
        /// <summary>Gets the source position before any nested changes.</summary>
        internal int SourceIndex { get; } = sourceIndex;

        /// <summary>Gets the identity of the old pending decoration.</summary>
        internal long Identity { get; } = identity;

        /// <summary>Gets the source generation before alignment.</summary>
        internal long Version { get; } = version;

        /// <summary>Gets the selected source occurrence, which can differ from the pending decoration.</summary>
        internal long SourceIdentity { get; private set; }

        /// <summary>Gets or sets whether the former list is still published.</summary>
        internal bool Retaining { get; set; } = true;

        /// <summary>Gets whether clearing visits only the admitted portion of the old live list.</summary>
        internal bool PreservesFilteredObservers { get; } = preservesFilteredObservers;

        /// <summary>Gets the ordinary occurrences that own old-list observations.</summary>
        internal Dictionary<long, object> ObservedOccurrences { get; } = [];

        /// <summary>Checks whether a second retained occurrence owns the same observation.</summary>
        /// <param name="item">The reference whose occurrence was removed.</param>
        /// <returns>Whether another old-list occurrence has the same reference.</returns>
        internal bool Observes(object item)
        {
            foreach (var retained in ObservedOccurrences.Values)
            {
                if (ReferenceEquals(retained, item))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tracks the current source order separately from the former admitted list.</summary>
        /// <param name="projection">The source occurrence snapshot.</param>
        /// <param name="source">The indexed source before the nested change.</param>
        internal void Align(CollectionViewProjection projection, IList source) =>
            SourceIdentity = projection.AlignResetSource(source, SourceIndex, Identity, item);
    }
}
