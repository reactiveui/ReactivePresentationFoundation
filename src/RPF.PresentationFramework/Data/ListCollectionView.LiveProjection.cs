// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Applies live changes to accepted occurrences without refreshing unrelated shaping modes.</summary>
public partial class ListCollectionView
{
    /// <summary>The dirty occurrence ratio that selects dense restoration.</summary>
    private const double DenseLiveSortThreshold = 0.8;

    /// <summary>Tracks an expected synchronous grouped pending-item removal.</summary>
    private LiveGroupCancellation? _liveGroupCancellation;

    /// <summary>Tracks dirty-sort enumeration while move callbacks are published.</summary>
    private LiveSortRestoration? _liveSortRestoration;

    /// <summary>Tracks an accepted source notification while it completes on the dispatcher.</summary>
    private bool _processingSourceNotification;

    /// <summary>Tracks an accepted live-shaping restoration while it completes on the dispatcher.</summary>
    private bool _processingLiveRestoration;

    /// <summary>Gets the number of placeholder and pending-new-item decorations.</summary>
    private int LiveDecorationCount => (NewItemPlaceholderPosition == NewItemPlaceholderPosition.None ? 0 : 1) + (PendingSourceAppearanceEnabled ? 1 : 0);

    /// <inheritdoc/>
    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var previous = _sourceCapabilityNotified;
        var previousProcessing = _processingSourceNotification;
        _processingSourceNotification = true;
        _sourceCapabilityNotified = false;
        try
        {
            if (NotifySynchronizedConstructorChange(args.Action) && !TryRefreshLiveSource(args.Action))
            {
                ProcessSourceChange(args);
            }
        }
        finally
        {
            _sourceCapabilityNotified = previous;
            _processingSourceNotification = previousProcessing;
        }
    }

    /// <inheritdoc/>
    private protected override bool IsExpectedSynchronousSourceChange(NotifyCollectionChangedEventArgs args)
    {
        var cancellation = _synchronizedNewCancellation;
        return cancellation is not null && IsSourceVersionCurrent(cancellation.Version)
            && args.Action == NotifyCollectionChangedAction.Remove && args.OldItems?.Count == 1
            && args.OldStartingIndex == cancellation.SourceIndex
            && (_refreshingLivePendingAdd || ReferenceEquals(args.OldItems[0], cancellation.Item))
            && FindLiveResetPendingSourceIndex(cancellation.Identity) == cancellation.SourceIndex;
    }

    /// <summary>Preserves the native ordering of duplicate occurrences restored in one batch.</summary>
    /// <param name="comparison">The ordering comparison.</param>
    /// <param name="other">The existing occurrence.</param>
    /// <param name="entry">The occurrence being inserted.</param>
    /// <param name="settled">The occurrences already restored in this batch.</param>
    /// <returns>Whether insertion should occur before the existing occurrence.</returns>
    private static bool ShouldInsertBefore(int comparison, CollectionViewProjection.Entry other, CollectionViewProjection.Entry entry, HashSet<long>? settled) =>
        comparison > 0 || (comparison == 0 && settled?.Contains(other.Identity) == true && ReferenceEquals(other.Item, entry.Item));

    /// <summary>Publishes a prepared source change while preserving synchronized pending-item currency.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="version">The source generation after applying the notification.</param>
    /// <param name="pendingMutation">The positioned source occurrence captured before transaction reconciliation.</param>
    private void PublishSourceChange(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation? pendingMutation)
    {
        if (TryPublishPendingSourceMutation(args, version, pendingMutation) || TryPublishStreamingSourceChange(args)
            || TryPublishSortedSourceReplace(args, version) || TryPublishSortedSourceAdd(args, version) || TryPublishSortedSourceMove(args, version))
        {
            return;
        }

        var oldEntries = _viewEntries;
        var incremental = args.Action != NotifyCollectionChangedAction.Reset;
        var newEntries = CreateProjection(incremental, incremental);
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        NotifyCollectionChangedEventArgs? change = args.Action == NotifyCollectionChangedAction.Reset
            ? new(NotifyCollectionChangedAction.Reset)
            : CollectionViewProjectionChange.Describe(oldEntries, newEntries);
        change = PreserveUnshapedReplacementPayload(args, change);
        var preservePendingCurrency = ShouldPreservePendingCurrency(args, change);
        var previousPendingAddition = _publishingSynchronizedPendingAddition;
        _publishingSynchronizedPendingAddition = preservePendingCurrency;
        try
        {
            PublishEntries(oldEntries, newEntries, change, preserveCurrency: preservePendingCurrency);
        }
        finally
        {
            _publishingSynchronizedPendingAddition = previousPendingAddition;
        }
    }

    /// <summary>Reconciles transaction state using the source identity captured before replacement.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="mutation">The previously captured pending source identity.</param>
    private void ReconcilePendingSourceTransaction(NotifyCollectionChangedEventArgs args, PendingSourceMutation? mutation)
    {
        var preserve = mutation?.IsPendingReplacement == true ||
            (args.Action != NotifyCollectionChangedAction.Reset && _pendingSourceAppearance is not null);
        ReconcileAddTransactionAfterSourceChange(args, preserve);
    }

    /// <summary>Identifies unshaped additions that retain the current pending item.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="change">The projected notification, if any.</param>
    /// <returns>Whether the pending-item currency is preserved.</returns>
    private bool ShouldPreservePendingCurrency(NotifyCollectionChangedEventArgs args, NotifyCollectionChangedEventArgs? change) =>
        AllowsCrossThreadChanges && Groups is null && Filter is null && Comparer is null
        && IsAddingNew && args.Action == NotifyCollectionChangedAction.Add && change?.Action == NotifyCollectionChangedAction.Add
        && ReferenceEquals(CurrentItem, _currentAddItem);

    /// <summary>Identifies a pending item that uses synchronized cancellation.</summary>
    /// <returns>Whether the current projection supports synchronized cancellation.</returns>
    private bool CanCancelSynchronizedNew() => AllowsCrossThreadChanges && Groups is null && Filter is null && Comparer is null;

    /// <summary>Checks whether cancellation uses the source-first path.</summary>
    /// <returns>Whether synchronized cancellation applies.</returns>
    private bool CanUseSynchronizedNewCancellation() => _refreshingLivePendingAdd || CanCancelSynchronizedNew();

    /// <summary>Identifies a pending item that uses grouped cancellation.</summary>
    /// <returns>Whether the current projection supports grouped cancellation.</returns>
    private bool CanCancelGroupedNew() => Groups is not null && Filter is null && Comparer is null;

    /// <summary>Gets an item from the in-flight grouped hierarchy.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The item.</returns>
    private object? LiveGroupItemAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            if (index == 0)
            {
                return NewItemPlaceholder;
            }

            index--;
            if (PendingSourceAppearanceEnabled && index == 0)
            {
                return CurrentAddItem;
            }

            index -= PendingSourceAppearanceEnabled ? 1 : 0;
        }

        var count = _grouping.LiveItemCount;
        return index < count ? _grouping.LiveItemAt(index) : LiveTrailingItem(index - count);
    }

    /// <summary>Resolves decorations after the live grouped leaves.</summary>
    /// <param name="index">The index after the grouped leaves.</param>
    /// <returns>The trailing decoration.</returns>
    private object LiveTrailingItem(int index)
    {
        if (NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
        {
            if (PendingSourceAppearanceEnabled && index == 0)
            {
                return CurrentAddItem;
            }

            index -= PendingSourceAppearanceEnabled ? 1 : 0;

            if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd && index == 0)
            {
                return NewItemPlaceholder;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Restores grouped changes while retaining the previous occurrence memberships.</summary>
    /// <param name="dirty">The affected items and modes.</param>
    private void RestoreLiveGrouping(IReadOnlyList<LiveDirty> dirty)
    {
        // Only this pass's filter removals invalidate grouping debt; older edit debt can still publish.
        HashSet<long> filteredOut = [];
        if ((Comparer is null || RestoreLiveSort(dirty)) && RestoreLiveGroupedFilters(dirty, filteredOut) && RestoreLiveGroupedMemberships(dirty, filteredOut))
        {
            return;
        }

        RefreshOrDefer();
    }

    /// <summary>Restores filtering before evaluating dirty group memberships.</summary>
    /// <param name="dirty">The current dirty batch.</param>
    /// <param name="filteredOut">Receives identities removed by this filtering pass.</param>
    /// <returns>Whether the batch remains current.</returns>
    private bool RestoreLiveGroupedFilters(IReadOnlyList<LiveDirty> dirty, HashSet<long> filteredOut)
    {
        foreach (var change in dirty)
        {
            if ((change.Modes & LiveModes.Filtering) != 0 && Filter is not null && !RestoreLiveGroupedFilter(change.Item, filteredOut))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Restores dirty group memberships after filtering.</summary>
    /// <param name="dirty">The current dirty batch.</param>
    /// <param name="filteredOut">Identities removed by this filtering pass.</param>
    /// <returns>Whether the batch remains current.</returns>
    private bool RestoreLiveGroupedMemberships(IReadOnlyList<LiveDirty> dirty, HashSet<long> filteredOut)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        List<CollectionViewGrouping.LiveGroupingPlan> abandoned = [];
        foreach (var change in dirty)
        {
            if ((change.Modes & LiveModes.Grouping) != 0 && !RestoreLiveGroupMembership(change, abandoned, filteredOut))
            {
                return false;
            }
        }

        // The old appearances remain seeds for every addition in this batch.
        // Native grouping removes abandoned memberships only after all additions.
        foreach (var previous in abandoned)
        {
            var plan = _grouping.PrepareAbandonedLiveGrouping(previous, () => version == _projection.Version && liveVersion == _liveVersion);
            if (plan is null || !ApplyLiveGroupPlan(plan, new(_grouping.Backbone), version, liveVersion))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Restores each accepted occurrence of a dirty grouped item.</summary>
    /// <param name="change">The grouping debt captured while its occurrences were accepted.</param>
    /// <param name="abandoned">Receives old appearances to remove after all batch additions.</param>
    /// <param name="filteredOut">Identities removed by this filtering pass.</param>
    /// <returns>Whether the batch remained current.</returns>
    private bool RestoreLiveGroupMembership(LiveDirty change, List<CollectionViewGrouping.LiveGroupingPlan> abandoned, HashSet<long> filteredOut)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var backbone = new List<CollectionViewProjection.Entry>(_grouping.Backbone);
        foreach (var entry in OrderLiveGroupRegistrations(change.Grouping))
        {
            if (FindSourceOccurrence(entry.Identity) == int.MaxValue || filteredOut.Contains(entry.Identity))
            {
                continue;
            }

            var ordering = CreateLiveGroupingOrder(backbone);
            _ = ordering.Remove(entry);
            var index = FindLiveInsertionIndex(ordering, entry);
            if (version != _projection.Version || liveVersion != _liveVersion)
            {
                return false;
            }

            ordering.Insert(index, entry);
            if (!ApplyLiveGroupOccurrence(entry, backbone, true, version, liveVersion, ordering, abandoned))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Includes published grouping debt in placement order without restoring filter admission.</summary>
    /// <param name="backbone">The retained accepted occurrence order.</param>
    /// <returns>The order used solely to place newly discovered group appearances.</returns>
    private List<CollectionViewProjection.Entry> CreateLiveGroupingOrder(List<CollectionViewProjection.Entry> backbone)
    {
        var ordering = new List<CollectionViewProjection.Entry>(backbone);
        foreach (var appearance in _grouping.GetLiveEntries())
        {
            if (ordering.Exists(entry => entry.Identity == appearance.Identity))
            {
                continue;
            }

            var index = FindLiveInsertionIndex(ordering, appearance);
            ordering.Insert(index, appearance);
        }

        return ordering;
    }

    /// <summary>Removes a pending item's special group and flat-view appearance.</summary>
    /// <param name="item">The pending item.</param>
    /// <param name="index">Its flat-view position.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <returns>Whether the removal remained current.</returns>
    private bool RemoveGroupedSpecial(object item, int index, long version, long liveVersion)
    {
        var leading = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning;
        var rootIndex = leading ? 1 : _grouping.Groups.Count - 1 - (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd ? 1 : 0);
        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        _viewEntries = next;
        _viewItems = CollectionViewProjectionChange.CreateItemList(next);
        SetProjectionSilently(_viewItems);
        if (!_grouping.RemoveLiveSpecialRootItem(rootIndex, leading, () => version == _projection.Version && liveVersion == _liveVersion))
        {
            return false;
        }

        var groupGeneration = _grouping.Generation;
        PublishLiveGroupChange(item, false, new() { Index = index, OldCount = oldCount });
        return version == _projection.Version && liveVersion == _liveVersion && groupGeneration == _grouping.Generation;
    }

    /// <summary>Removes a grouped pending item without refreshing unrelated dirty groups.</summary>
    /// <param name="item">The canceled item.</param>
    /// <param name="identity">The pending occurrence identity.</param>
    /// <param name="oldPosition">The current position before cancellation.</param>
    /// <param name="wasCurrent">Whether the pending item was current.</param>
    private void CancelGroupedNew(object item, long identity, int oldPosition, bool wasCurrent)
    {
        var cancellation = new LiveGroupCancellation(item, identity, oldPosition, wasCurrent);
        _liveGroupCancellation = cancellation;
        try
        {
            RemoveSourceOccurrence(identity);
        }
        finally
        {
            if (ReferenceEquals(_liveGroupCancellation, cancellation))
            {
                _liveGroupCancellation = null;
            }
        }
    }

    /// <summary>Removes a synchronized pending occurrence before ending its add transaction.</summary>
    /// <param name="item">The pending item.</param>
    /// <param name="identity">Its stable source occurrence.</param>
    /// <param name="oldPosition">The currency position before cancellation.</param>
    /// <param name="wasCurrent">Whether the pending item was current.</param>
    private void CancelSynchronizedNew(object item, long identity, int oldPosition, bool wasCurrent)
    {
        if (_synchronizedNewCancellation is not null)
        {
            return;
        }

        AccessSourceCollection(
            () =>
            {
                ProcessPendingChanges();
                if (!IsAddingNew || _newItemIdentity != identity || !ReferenceEquals(_currentAddItem, item) || IsSourceDetached)
                {
                    return;
                }

                var sourceIndex = FindLiveResetPendingSourceIndex(identity);
                if (sourceIndex < 0 || sourceIndex >= SourceList.Count
                    || (!_refreshingLivePendingAdd && !ReferenceEquals(SourceList[sourceIndex], item)))
                {
                    return;
                }

                var notifying = SourceList is INotifyCollectionChanged;
                var removedItem = notifying ? null : SourceList[sourceIndex];
                var cancellation = new SynchronizedNewCancellation(item, identity, sourceIndex, _projection.Version, oldPosition, wasCurrent);
                _synchronizedNewCancellation = cancellation;
                try
                {
                    SourceList.RemoveAt(sourceIndex);
                    if (!notifying && ReferenceEquals(cancellation, _synchronizedNewCancellation)
                        && IsSourceVersionCurrent(cancellation.Version))
                    {
                        ProcessCollectionChanged(new(NotifyCollectionChangedAction.Remove, removedItem, sourceIndex));
                    }

                    if (_refreshingLivePendingAdd && ReferenceEquals(cancellation, _synchronizedNewCancellation)
                        && IsAddingNew && _newItemIdentity == identity && ReferenceEquals(_currentAddItem, item))
                    {
                        CompleteSynchronizedNewCancellation(cancellation, _projection.Version);
                    }
                }
                finally
                {
                    if (ReferenceEquals(cancellation, _synchronizedNewCancellation))
                    {
                        _synchronizedNewCancellation = null;
                    }
                }
            },
            true);
    }

    /// <summary>Publishes the expected pending-item removal before its source notification returns.</summary>
    /// <param name="cancellation">The matching source transaction.</param>
    /// <param name="version">The accepted source generation after removal.</param>
    private void CompleteSynchronizedNewCancellation(SynchronizedNewCancellation cancellation, long version)
    {
        _synchronizedNewCancellation = null;
        var index = FindViewIdentity(cancellation.Identity);
        if (TryCompleteLiveResetNewCancellation(cancellation, index))
        {
            return;
        }

        SetAddItem(false, null);
        (cancellation.Item as IEditableObject)?.CancelEdit();
        (cancellation.Item as ISupportInitialize)?.EndInit();
        if (index < 0 || !IsSourceVersionCurrent(version))
        {
            RefreshOrDefer();
            return;
        }

        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        _viewEntries = next;
        _viewItems = CollectionViewProjectionChange.CreateItemList(next);
        SetProjectionSilently(_viewItems);
        PublishLiveGroupChange(cancellation.Item, false, new() { Index = index, OldCount = oldCount });
        if (!IsSourceVersionCurrent(version) || !cancellation.WasCurrent
            || !ReferenceEquals(CurrentItem, cancellation.Item) || CurrentPosition != cancellation.OldPosition)
        {
            return;
        }

        RestoreCurrentAfterGroupedCancellation(cancellation.OldPosition);
    }

    /// <summary>Identifies the exact source notification belonging to grouped cancellation.</summary>
    /// <param name="cancellation">The expected cancellation, if any.</param>
    /// <param name="args">The source notification.</param>
    /// <returns>Whether this is the expected positioned removal.</returns>
    private bool IsExpectedGroupedCancellation(LiveGroupCancellation? cancellation, NotifyCollectionChangedEventArgs args) =>
        cancellation is not null && args.Action == NotifyCollectionChangedAction.Remove && args.OldItems?.Count == 1
        && args.OldStartingIndex >= 0 && args.OldStartingIndex == FindSourceIndex(cancellation.Identity) && ReferenceEquals(args.OldItems[0], cancellation.Item);

    /// <summary>Applies an equivalent indexed notification for a silent source cancellation.</summary>
    /// <param name="identity">The removed source occurrence identity.</param>
    /// <param name="item">The removed source item.</param>
    /// <param name="sourceIndex">The original source index.</param>
    /// <param name="version">The source generation before the source removal.</param>
    /// <returns>Whether the synthetic notification handled the removal.</returns>
    private bool TryPublishSilentGroupedCancellation(long identity, object? item, int sourceIndex, long version)
    {
        var cancellation = _liveGroupCancellation;
        if (cancellation is null || cancellation.Identity != identity || !ReferenceEquals(cancellation.Item, item) || !IsSourceVersionCurrent(version))
        {
            return false;
        }

        ProcessCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, sourceIndex));
        return true;
    }

    /// <summary>Checks whether currency identifies the given projected occurrence.</summary>
    /// <param name="identity">The source occurrence identity.</param>
    /// <returns>Whether that exact occurrence is current.</returns>
    private bool IsCurrentOccurrence(long identity) => CurrentPosition >= 0 && CurrentPosition < _viewEntries.Count && _viewEntries[CurrentPosition].Identity == identity;

    /// <summary>Consumes the expected cancellation after the source mirror is current.</summary>
    /// <param name="cancellation">The captured cancellation, if any.</param>
    /// <param name="isExpected">Whether the incoming notification matches it.</param>
    /// <param name="version">The accepted source generation.</param>
    /// <returns>Whether the notification was consumed.</returns>
    private bool TryCompleteGroupedCancellation(LiveGroupCancellation? cancellation, bool isExpected, long version)
    {
        if (!isExpected || cancellation is null || !ReferenceEquals(cancellation, _liveGroupCancellation))
        {
            return false;
        }

        _liveGroupCancellation = null;
        CompleteGroupedCancellation(cancellation, version);
        return true;
    }

    /// <summary>Publishes the canceled special item after the source occurrence was removed.</summary>
    /// <param name="cancellation">The captured cancellation.</param>
    /// <param name="version">The accepted source generation.</param>
    private void CompleteGroupedCancellation(LiveGroupCancellation cancellation, long version)
    {
        var index = FindLiveOccurrence(cancellation.Identity);
        var liveVersion = _liveVersion;
        if (index < 0 || !RemoveGroupedSpecial(cancellation.Item, index, version, liveVersion))
        {
            RefreshOrDefer();
            return;
        }

        if (!cancellation.WasCurrent)
        {
            return;
        }

        RestoreCurrentAfterGroupedCancellation(cancellation.OldPosition);
    }

    /// <summary>Moves currency off the canceled item without publishing transient boundary changes.</summary>
    /// <param name="oldPosition">The current position before cancellation.</param>
    private void RestoreCurrentAfterGroupedCancellation(int oldPosition)
    {
        var previousItem = CurrentItem;
        var count = _viewEntries.Count;
        var position = Math.Min(oldPosition, count - 1);
        OnCurrentChanging();
        SetCurrent(position >= 0 ? _viewEntries[position].Item : null, position, count);
        OnCurrentChanged();
        if (oldPosition != position)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (ReferenceEquals(previousItem, CurrentItem))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Restores currency after the removed special item has been regrouped.</summary>
    /// <param name="oldPosition">The current position before the transaction ended.</param>
    private void RestoreCurrentAfterGroupedNew(int oldPosition)
    {
        var previousItem = CurrentItem;
        var previousPosition = CurrentPosition;
        var wasAfterLast = IsCurrentAfterLast;
        var wasBeforeFirst = IsCurrentBeforeFirst;
        var count = _viewEntries.Count;
        var position = Math.Min(oldPosition, count - 1);
        OnCurrentChanging();
        SetCurrent(position >= 0 ? _viewEntries[position].Item : null, position, count);
        OnCurrentChanged();
        if (wasAfterLast != IsCurrentAfterLast)
        {
            OnPropertyChanged(new(nameof(IsCurrentAfterLast)));
        }

        if (wasBeforeFirst != IsCurrentBeforeFirst)
        {
            OnPropertyChanged(new(nameof(IsCurrentBeforeFirst)));
        }

        if (previousPosition != CurrentPosition)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (ReferenceEquals(previousItem, CurrentItem))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Restores filter membership without reevaluating retained group names.</summary>
    /// <param name="item">The item whose filtering properties changed.</param>
    /// <param name="filteredOut">Receives identities removed by this filtering pass.</param>
    /// <returns>Whether the batch remained current.</returns>
    private bool RestoreLiveGroupedFilter(object item, HashSet<long> filteredOut)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        foreach (var entry in new List<CollectionViewProjection.Entry>(_projection.SourceEntries))
        {
            if (!ReferenceEquals(entry.Item, item) || (IsAddingNew && entry.Identity == _newItemIdentity))
            {
                continue;
            }

            var included = PassesFilter(entry.Item);
            if (version != _projection.Version || liveVersion != _liveVersion
                || !ApplyLiveGroupedFilterOccurrence(entry, included, version, liveVersion, filteredOut))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies one grouped filter transition to its accepted occurrence backbone.</summary>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="included">Whether the predicate accepts it.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <param name="filteredOut">Receives identities removed by this filtering pass.</param>
    /// <returns>Whether the proposal remains current.</returns>
    private bool ApplyLiveGroupedFilterOccurrence(CollectionViewProjection.Entry entry, bool included, long version, long liveVersion, HashSet<long>? filteredOut = null)
    {
        var backbone = new List<CollectionViewProjection.Entry>(_grouping.Backbone);
        var index = backbone.FindIndex(candidate => candidate.Identity == entry.Identity);
        if (included == (index >= 0))
        {
            return true;
        }

        if (included)
        {
            ValidateLiveFilterAdmissionSource();
            index = FindLiveInsertionIndex(backbone, entry);
            if (version != _projection.Version || liveVersion != _liveVersion)
            {
                return false;
            }

            backbone.Insert(index, entry);
        }
        else
        {
            backbone.RemoveAt(index);
            _ = filteredOut?.Add(entry.Identity);
        }

        return ApplyLiveGroupOccurrence(entry, backbone, included, version, liveVersion);
    }

    /// <summary>Prepares and applies the grouped appearances of one source occurrence.</summary>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="backbone">The accepted filtered and sorted occurrences.</param>
    /// <param name="included">Whether the occurrence remains accepted.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <param name="ordering">The temporary group insertion order, independent of accepted membership.</param>
    /// <param name="abandoned">Optionally defers old appearances until the batch additions complete.</param>
    /// <returns>Whether the accepted plan remained current.</returns>
    private bool ApplyLiveGroupOccurrence(
        CollectionViewProjection.Entry entry,
        List<CollectionViewProjection.Entry> backbone,
        bool included,
        long version,
        long liveVersion,
        IReadOnlyList<CollectionViewProjection.Entry>? ordering = null,
        List<CollectionViewGrouping.LiveGroupingPlan>? abandoned = null)
    {
        var plan = _grouping.PrepareLiveGrouping(entry, Culture, included);
        if (plan is null || version != _projection.Version || liveVersion != _liveVersion || !_grouping.IsLivePlanCurrent(plan))
        {
            return false;
        }

        if (abandoned is not null)
        {
            var additions = new List<CollectionViewGrouping.LiveMembershipChange>();
            var hasRemovals = false;
            foreach (var change in plan.Changes)
            {
                if (change.IsAddition)
                {
                    additions.Add(change);
                }
                else
                {
                    hasRemovals = true;
                }
            }

            if (hasRemovals)
            {
                abandoned.Add(plan);
                plan = plan with { Changes = additions.AsReadOnly() };
            }
        }

        return ApplyLiveGroupPlan(plan, backbone, version, liveVersion, ordering);
    }

    /// <summary>Publishes a prepared membership phase while guarding source and live generations.</summary>
    /// <param name="plan">The prepared additions or removals.</param>
    /// <param name="backbone">The retained accepted occurrence order.</param>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The captured live generation.</param>
    /// <param name="ordering">The optional temporary insertion order.</param>
    /// <returns>Whether the phase remained current.</returns>
    private bool ApplyLiveGroupPlan(
        CollectionViewGrouping.LiveGroupingPlan plan,
        List<CollectionViewProjection.Entry> backbone,
        long version,
        long liveVersion,
        IReadOnlyList<CollectionViewProjection.Entry>? ordering = null)
    {
        var state = new LiveGroupPublication();
        if (version != _projection.Version || liveVersion != _liveVersion)
        {
            return false;
        }

        AcceptLiveSortMembership(backbone);
        if (!_grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            () => version == _projection.Version && liveVersion == _liveVersion,
            step => PublishLiveGroupStage(plan.Entry, step, state),
            ordering ?? backbone))
        {
            return false;
        }

        _ = _unpublishedSourceGroupAdmissions.Remove(plan.Entry.Identity);
        return true;
    }

    /// <summary>Installs the transient flat projection and publishes the corresponding group change.</summary>
    /// <param name="entry">The affected source occurrence.</param>
    /// <param name="step">The group publication boundary.</param>
    /// <param name="state">The current membership's publication state.</param>
    private void PublishLiveGroupStage(CollectionViewProjection.Entry entry, CollectionViewGrouping.LiveGroupingStep step, LiveGroupPublication state)
    {
        if (step.Stage == CollectionViewGrouping.LiveGroupingStage.BeforeItems)
        {
            var entries = _grouping.GetLiveEntries();
            state.OldCount = _viewEntries.Count;
            state.Index = step.FlatIndex + (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 + (PendingSourceAppearanceEnabled ? 1 : 0) : 0);
            if (step.Change.IsAddition)
            {
                entries.Insert(step.FlatIndex, entry);
            }
            else
            {
                entries.RemoveAt(step.FlatIndex);
            }

            AddTransactionEntries(entries);
            _viewEntries = entries;
            _viewItems = CollectionViewProjectionChange.CreateItemList(entries);
            SetProjectionSilently(_viewItems);
        }
        else if (step.Stage == CollectionViewGrouping.LiveGroupingStage.Completed)
        {
            PublishLiveGroupChange(entry.Item, step.Change.IsAddition, state);
        }
    }

    /// <summary>Raises one native-style grouped view change after the group collections change.</summary>
    /// <param name="item">The affected item.</param>
    /// <param name="added">Whether an appearance was added.</param>
    /// <param name="state">The captured flat position and count.</param>
    private void PublishLiveGroupChange(object? item, bool added, LiveGroupPublication state)
    {
        var count = _viewEntries.Count;
        var position = CurrentPosition;
        RecordGroupedCurrentRemoval(added, state.Index, position);
        if (added && state.OldCount == 0)
        {
            SetCurrent(null, -1, count);
        }
        else if (added && state.Index <= position)
        {
            if (position >= state.OldCount)
            {
                SetCurrent(null, count, count);
            }
            else
            {
                SetCurrent(InternalItemAt(position + 1), position + 1, count);
            }
        }
        else if (!added && state.Index < position)
        {
            SetCurrent(CurrentItem, position - 1, count);
        }

        var action = added ? NotifyCollectionChangedAction.Add : NotifyCollectionChangedAction.Remove;
        OnCollectionChanged(new(action, item, state.Index));
        OnPropertyChanged(new(nameof(Count)));
        if ((state.OldCount == 0) == (count == 0))
        {
            return;
        }

        OnPropertyChanged(new(nameof(IsEmpty)));
    }

    /// <summary>Rebuilds the local array after a live configuration change without view notifications.</summary>
    private void RebuildLiveConfiguration()
    {
        if (IsRefreshDeferred)
        {
            RefreshOrDefer();
            return;
        }

        _excludedLiveFilterAdds.Clear();
        var version = _projection.Version;
        var entries = CreateProjection();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        _viewEntries = entries;
        _viewItems = CollectionViewProjectionChange.CreateItemList(entries);
        SetProjectionSilently(_viewItems);
        _ = PublishGrouping();
    }

    /// <summary>Publishes named groups with their native special root items.</summary>
    /// <returns>Whether grouping became active or inactive.</returns>
    private bool PublishGrouping()
    {
        List<object> leading = [];
        List<object> trailing = [];
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            leading.Add(NewItemPlaceholder);
            if (PendingSourceAppearanceEnabled)
            {
                leading.Add(CurrentAddItem);
            }
        }
        else
        {
            if (PendingSourceAppearanceEnabled)
            {
                trailing.Add(CurrentAddItem);
            }

            if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd)
            {
                trailing.Add(NewItemPlaceholder);
            }
        }

        return _grouping.Publish(leading, trailing, SynchronizePublishedGroupEntries);
    }

    /// <summary>Installs the actual retained hierarchy during old-group reset callbacks and final root replacement.</summary>
    private void SynchronizePublishedGroupEntries()
    {
        var entries = _grouping.GetLiveEntries();
        AddTransactionEntries(entries);
        _viewEntries = entries;
        _viewItems = CollectionViewProjectionChange.CreateItemList(entries);
        SetProjectionSilently(_viewItems);
    }

    /// <summary>Restores the modes dirtied by the current dispatcher batch.</summary>
    /// <param name="dirty">The source identities and modes whose watched values changed.</param>
    private void RestoreLiveDirty(IReadOnlyList<LiveDirty> dirty)
    {
        if (Groups is not null)
        {
            RestoreLiveGrouping(dirty);
            return;
        }

        if (Comparer is not null && !RestoreLiveSort(dirty))
        {
            return;
        }

        foreach (var change in dirty)
        {
            if ((change.Modes & LiveModes.Filtering) != 0 && Filter is not null)
            {
                RestoreLiveFilter(change.Item);
            }
        }
    }

    /// <summary>Restores dirty occurrences in notification order, ignoring pending dirty keys.</summary>
    /// <param name="dirty">The changed source references and shaping modes.</param>
    /// <returns>Whether the batch remains current.</returns>
    private bool RestoreLiveSort(IReadOnlyList<LiveDirty> dirty)
    {
        List<long> identities = [];
        HashSet<long> pending = [];
        var entries = new List<CollectionViewProjection.Entry>(Groups is null ? _viewEntries : _grouping.Backbone);
        var sortableCount = CountLiveSortableOccurrences(entries);
        CollectLiveSortIdentities(dirty, entries, identities, pending);
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var previousRestoration = _liveSortRestoration;
        var dense = (double)pending.Count / (sortableCount + 1) >= DenseLiveSortThreshold;
        var tree = _liveSortTree;
        if (tree is null)
        {
            return true;
        }

        foreach (var handle in _liveSortHandles.Values)
        {
            handle.IsSortDirty = pending.Contains(handle.Value.Identity);
        }

        _liveSortRestoration = new(entries, pending, liveVersion, !dense, tree);
        try
        {
            return dense
                ? RestoreDenseLiveSort(entries, version, liveVersion)
                : RestoreSparseLiveSort(entries, identities, pending, version, liveVersion);
        }
        finally
        {
            _liveSortRestoration = previousRestoration;
        }
    }

    /// <summary>Accepts notifications from completed move callbacks while rejecting stale comparison proposals.</summary>
    /// <param name="version">The captured source generation.</param>
    /// <param name="liveVersion">The live generation before restoration.</param>
    /// <returns>Whether the sort proposal remains current.</returns>
    private bool IsLiveSortCurrent(long version, long liveVersion) =>
        version == _projection.Version && (_liveSortRestoration?.LiveVersion ?? liveVersion) == _liveVersion
        && (_liveSortRestoration is null || ReferenceEquals(_liveSortRestoration.Tree, _liveSortTree));

    /// <summary>Counts occurrences whose order is controlled by the live comparer.</summary>
    /// <param name="entries">The accepted occurrence order being restored.</param>
    /// <returns>The sortable occurrence count.</returns>
    private int CountLiveSortableOccurrences(List<CollectionViewProjection.Entry> entries)
    {
        var count = 0;
        foreach (var entry in entries)
        {
            if (IsLiveSortable(entry))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Collects dirty occurrence identities in notification order.</summary>
    /// <param name="dirty">The dirty source references and modes.</param>
    /// <param name="entries">The accepted occurrence order being restored.</param>
    /// <param name="identities">The ordered occurrence identities.</param>
    /// <param name="pending">The identities still awaiting restoration.</param>
    private void CollectLiveSortIdentities(IReadOnlyList<LiveDirty> dirty, List<CollectionViewProjection.Entry> entries, List<long> identities, HashSet<long> pending)
    {
        foreach (var change in dirty)
        {
            if ((change.Modes & LiveModes.Sorting) == 0)
            {
                continue;
            }

            var first = identities.Count;
            foreach (var entry in entries)
            {
                if (IsLiveSortable(entry) && ReferenceEquals(entry.Item, change.Item) && pending.Add(entry.Identity))
                {
                    identities.Add(entry.Identity);
                }
            }

            SortLiveDuplicateRegistrations(identities, first);
        }
    }

    /// <summary>Restores dense batches with insertion sort, including clean occurrences.</summary>
    /// <param name="entries">The accepted occurrence order being restored.</param>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live generation.</param>
    /// <returns>Whether callbacks preserved the batch generation.</returns>
    private bool RestoreDenseLiveSort(List<CollectionViewProjection.Entry> entries, long version, long liveVersion)
    {
        var tree = _liveSortTree!;
        var current = true;
        return tree.TryRestoreByInsertionSort(
            (left, right) => Compare(left.Item, right.Item),
            () => current && IsLiveSortCurrent(version, liveVersion),
            (occurrence, oldIndex, newIndex) =>
            {
                _ = _liveSortRestoration?.Pending.Remove(occurrence.Value.Identity);
                var offset = LiveSortOffset;
                current = MoveLiveSortOccurrence(entries, oldIndex + offset, newIndex + offset, version, liveVersion);
            });
    }

    /// <summary>Restores sparse dirty occurrences while skipping pending keys.</summary>
    /// <param name="entries">The accepted occurrence order being restored.</param>
    /// <param name="identities">The ordered dirty occurrences.</param>
    /// <param name="pending">The occurrences still awaiting restoration.</param>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live generation.</param>
    /// <returns>Whether callbacks preserved the batch generation.</returns>
    private bool RestoreSparseLiveSort(List<CollectionViewProjection.Entry> entries, List<long> identities, HashSet<long> pending, long version, long liveVersion)
    {
        var tree = _liveSortTree!;
        foreach (var identity in identities)
        {
            _ = pending.Remove(identity);
            if (!_liveSortHandles.TryGetValue(identity, out var occurrence))
            {
                continue;
            }

            occurrence.IsSortDirty = false;
            int index;
            int target;
            var interruption = new OperationCanceledException();
            try
            {
                tree.FindPosition(
                    occurrence,
                    (left, right) =>
                    {
                        if (!IsLiveSortCurrent(version, liveVersion))
                        {
                            throw interruption;
                        }

                        var comparison = Compare(left.Item, right.Item);
                        return IsLiveSortCurrent(version, liveVersion) ? comparison : throw interruption;
                    },
                    out index,
                    out target);
            }
            catch (OperationCanceledException exception) when (ReferenceEquals(exception, interruption))
            {
                return false;
            }

            if (target == index)
            {
                continue;
            }

            if (target > index)
            {
                target--;
            }

            if (!IsLiveSortCurrent(version, liveVersion))
            {
                return false;
            }

            tree.Move(index, target);
            var offset = LiveSortOffset;
            if (!MoveLiveSortOccurrence(entries, index + offset, target + offset, version, liveVersion))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Publishes one move after all application comparisons have completed.</summary>
    /// <param name="entries">The accepted occurrence order being restored.</param>
    /// <param name="oldIndex">The original index.</param>
    /// <param name="newIndex">The final index after removal.</param>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live generation.</param>
    /// <returns>Whether callbacks preserved the batch generation.</returns>
    private bool MoveLiveSortOccurrence(List<CollectionViewProjection.Entry> entries, int oldIndex, int newIndex, long version, long liveVersion)
    {
        if (oldIndex == newIndex)
        {
            return IsLiveSortCurrent(version, liveVersion);
        }

        return Groups is not null
            ? MoveGroupedLiveSortOccurrence(entries, oldIndex, newIndex, version, liveVersion)
            : MoveUngroupedLiveSortOccurrence(entries, oldIndex, newIndex, version, liveVersion);
    }

    /// <summary>Moves a retained occurrence through each grouped appearance.</summary>
    /// <param name="entries">The accepted occurrence order.</param>
    /// <param name="oldIndex">The original backbone index.</param>
    /// <param name="newIndex">The target backbone index.</param>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live generation.</param>
    /// <returns>Whether callbacks preserved the batch generation.</returns>
    private bool MoveGroupedLiveSortOccurrence(List<CollectionViewProjection.Entry> entries, int oldIndex, int newIndex, long version, long liveVersion)
    {
        var currency = new SourceGroupReplacementCurrency(this);
        var publication = new SortedSourceMoveState(this, version);
        var entry = entries[oldIndex];
        entries.RemoveAt(oldIndex);
        entries.Insert(newIndex, entry);
        var configurationVersion = _liveConfigurationVersion;
        var restoration = _liveSortRestoration;
        if (restoration is not null)
        {
            restoration.Publishing = true;
        }

        try
        {
            if (!_grouping.ApplyLiveSorting(
                entry,
                entries,
                oldIndex,
                newIndex,
                () => version == _projection.Version && configurationVersion == _liveConfigurationVersion,
                step => PublishLiveGroupSortStage(entry, step)))
            {
                return false;
            }

            CompleteGroupedReplacementCurrency(publication, currency);
            ThrowIfLiveSortCollectionChanged(restoration);
            return IsLiveSortCurrent(version, liveVersion);
        }
        finally
        {
            if (restoration is not null)
            {
                restoration.Publishing = false;
            }
        }
    }

    /// <summary>Moves an ungrouped occurrence and publishes its view notification.</summary>
    /// <param name="entries">The accepted occurrence order.</param>
    /// <param name="oldIndex">The original index.</param>
    /// <param name="newIndex">The target index.</param>
    /// <param name="version">The source generation.</param>
    /// <param name="liveVersion">The live generation.</param>
    /// <returns>Whether callbacks preserved the batch generation.</returns>
    private bool MoveUngroupedLiveSortOccurrence(List<CollectionViewProjection.Entry> entries, int oldIndex, int newIndex, long version, long liveVersion)
    {
        var oldEntries = _viewEntries;
        var next = new List<CollectionViewProjection.Entry>(oldEntries);
        var entry = next[oldIndex];
        next.RemoveAt(oldIndex);
        next.Insert(newIndex, entry);
        var restoration = _liveSortRestoration;
        if (restoration is not null)
        {
            restoration.Publishing = true;
        }

        try
        {
            PublishSortedMoveEntries(oldEntries, next, new(NotifyCollectionChangedAction.Move, entry.Item, newIndex, oldIndex), version);
            ThrowIfLiveSortCollectionChanged(restoration);
        }
        finally
        {
            if (restoration is not null)
            {
                restoration.Publishing = false;
            }
        }

        entries.Clear();
        entries.AddRange(next);
        return IsLiveSortCurrent(version, liveVersion);
    }

    /// <summary>Reproduces the native dirty-enumerator failure after a move completes.</summary>
    /// <param name="restoration">The active live-sort restoration.</param>
    private void ThrowIfLiveSortCollectionChanged(LiveSortRestoration? restoration)
    {
        if (restoration?.DirtyCollectionChanged != true)
        {
            return;
        }

        _liveDirtyItems.Clear();
        _liveGroupDebt.Clear();
        _liveRestoreTicket = null;
        throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
    }

    /// <summary>Installs a moved leaf before publishing its native grouped view notification.</summary>
    /// <param name="entry">The moved source occurrence.</param>
    /// <param name="step">The leaf publication boundary.</param>
    private void PublishLiveGroupSortStage(CollectionViewProjection.Entry entry, CollectionViewGrouping.LiveSortingStep step)
    {
        if (!step.Completed)
        {
            var entries = _grouping.GetLiveEntries();
            AddTransactionEntries(entries);
            _viewEntries = entries;
            _viewItems = CollectionViewProjectionChange.CreateItemList(entries);
            SetProjectionSilently(_viewItems);
            return;
        }

        var offset = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 + (PendingSourceAppearanceEnabled ? 1 : 0) : 0;
        OnCollectionChanged(new(NotifyCollectionChangedAction.Move, entry.Item, step.NewFlatIndex + offset, step.OldFlatIndex + offset));
    }

    /// <summary>Identifies regular entries whose order is controlled by the comparer.</summary>
    /// <param name="entry">The projected occurrence.</param>
    /// <returns>Whether the entry participates in sorting.</returns>
    private bool IsLiveSortable(CollectionViewProjection.Entry entry) => entry.Identity != PlaceholderIdentity && (!IsAddingNew || entry.Identity != _newItemIdentity);

    /// <summary>Adds or removes dirty occurrences according to the active filter without re-sorting existing items.</summary>
    /// <param name="item">The source item whose filtering path changed.</param>
    private void RestoreLiveFilter(object item)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        foreach (var entry in new List<CollectionViewProjection.Entry>(_projection.SourceEntries))
        {
            if (!ReferenceEquals(entry.Item, item) || (IsAddingNew && entry.Identity == _newItemIdentity) || IsExcludedLiveFilterAdd(entry.Identity))
            {
                continue;
            }

            var included = PassesFilter(entry.Item);
            if (version != _projection.Version || liveVersion != _liveVersion
                || !ApplyLiveFilterOccurrence(entry, included, version, liveVersion))
            {
                return;
            }
        }
    }

    /// <summary>Publishes a filter transition for one occurrence.</summary>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="included">Whether the active predicate accepts it.</param>
    /// <param name="version">The source generation at evaluation.</param>
    /// <param name="liveVersion">The live-property generation at evaluation.</param>
    /// <returns>Whether the proposal remains current.</returns>
    private bool ApplyLiveFilterOccurrence(CollectionViewProjection.Entry entry, bool included, long version, long liveVersion)
    {
        var oldIndex = FindLiveOccurrence(entry.Identity);
        if (included == (oldIndex >= 0))
        {
            return true;
        }

        var oldEntries = _viewEntries;
        var next = new List<CollectionViewProjection.Entry>(oldEntries);
        if (included)
        {
            ValidateLiveFilterAdmissionSource();
            var newIndex = FindLiveInsertionIndex(next, entry);
            if (version != _projection.Version || liveVersion != _liveVersion)
            {
                return false;
            }

            next.Insert(newIndex, entry);
            PublishEntries(oldEntries, next, new(NotifyCollectionChangedAction.Add, entry.Item, newIndex));
        }
        else
        {
            next.RemoveAt(oldIndex);
            PublishEntries(oldEntries, next, new(NotifyCollectionChangedAction.Remove, entry.Item, oldIndex));
        }

        return version == _projection.Version && liveVersion == _liveVersion;
    }

    /// <summary>Reads the native backing-list count before an unsorted live-filter admission.</summary>
    private void ValidateLiveFilterAdmissionSource()
    {
        if (Comparer is not null)
        {
            return;
        }

        var source = AllowsCrossThreadChanges ? _shadowCollection : SourceList;
        _ = source.Count;
    }

    /// <summary>Finds the current index of a stable occurrence.</summary>
    /// <param name="identity">The occurrence identity.</param>
    /// <returns>The projected index, or -1.</returns>
    private int FindLiveOccurrence(long identity)
    {
        for (var index = 0; index < _viewEntries.Count; index++)
        {
            if (_viewEntries[index].Identity == identity)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Finds an insertion point while retaining existing occurrence order.</summary>
    /// <param name="entries">The currently accepted entries without the moving occurrence.</param>
    /// <param name="entry">The occurrence being inserted.</param>
    /// <param name="settled">Dirty occurrences already restored in this batch.</param>
    /// <returns>The insertion index.</returns>
    private int FindLiveInsertionIndex(List<CollectionViewProjection.Entry> entries, CollectionViewProjection.Entry entry, HashSet<long>? settled = null)
    {
        if (settled is null && FindLiveTreeInsertionIndex(entries, entry) is { } nativeIndex)
        {
            return nativeIndex;
        }

        var index = 0;
        var sourcePosition = FindSourceOccurrence(entry.Identity);
        while (index < entries.Count)
        {
            var other = entries[index];
            if (!IsLiveSortable(other))
            {
                if (index == 0 && NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
                {
                    index++;
                    continue;
                }

                break;
            }

            var comparison = Comparer is null ? FindSourceOccurrence(other.Identity).CompareTo(sourcePosition) : Compare(other.Item, entry.Item);
            if (ShouldInsertBefore(comparison, other, entry, settled))
            {
                break;
            }

            index++;
        }

        return index;
    }

    /// <summary>Resolves an occurrence's current unshaped position.</summary>
    /// <param name="identity">The occurrence identity.</param>
    /// <returns>The source index, or the largest value when absent.</returns>
    private int FindSourceOccurrence(long identity)
    {
        for (var index = 0; index < _projection.SourceEntries.Count; index++)
        {
            if (_projection.SourceEntries[index].Identity == identity)
            {
                return index;
            }
        }

        return int.MaxValue;
    }

    /// <summary>Retains occurrence dirtiness until its sort publication starts.</summary>
    /// <param name="entries">The accepted sort occurrences.</param>
    /// <param name="pending">The occurrences not yet restored.</param>
    /// <param name="liveVersion">The last accepted live generation.</param>
    /// <param name="enumeratingDirty">Whether sparse restoration enumerates the dirty occurrence list.</param>
    /// <param name="tree">The native tree owned by this restoration.</param>
    private sealed class LiveSortRestoration(
        List<CollectionViewProjection.Entry> entries,
        HashSet<long> pending,
        long liveVersion,
        bool enumeratingDirty,
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree)
    {
        /// <summary>Gets the exact native tree owned by this restoration.</summary>
        internal CollectionViewLiveSortTree<CollectionViewProjection.Entry> Tree { get; } = tree;

        /// <summary>Gets the accepted occurrences, including repeated source references.</summary>
        internal List<CollectionViewProjection.Entry> Entries { get; } = entries;

        /// <summary>Gets the dirty occurrences awaiting restoration.</summary>
        internal HashSet<long> Pending { get; } = pending;

        /// <summary>Gets a value indicating whether dirty-list appends invalidate the active enumeration.</summary>
        internal bool EnumeratingDirty { get; } = enumeratingDirty;

        /// <summary>Gets or sets the generation accepted from move callbacks.</summary>
        internal long LiveVersion { get; set; } = liveVersion;

        /// <summary>Gets or sets a value indicating whether a move is being published.</summary>
        internal bool Publishing { get; set; }

        /// <summary>Gets or sets a value indicating whether a callback appended a dirty sort occurrence.</summary>
        internal bool DirtyCollectionChanged { get; set; }
    }

    /// <summary>Captures a grouped appearance's flat position and prior count.</summary>
    private sealed class LiveGroupPublication
    {
        /// <summary>Gets or sets the prior flat view count.</summary>
        internal int OldCount { get; set; }

        /// <summary>Gets or sets the flat view position.</summary>
        internal int Index { get; set; }
    }

    /// <summary>Captures the source and currency identity of one pending grouped cancellation.</summary>
    /// <param name="Item">The canceled source item.</param>
    /// <param name="Identity">The source occurrence identity.</param>
    /// <param name="OldPosition">The current position before cancellation.</param>
    /// <param name="WasCurrent">Whether the pending item was current.</param>
    private sealed record LiveGroupCancellation(object Item, long Identity, int OldPosition, bool WasCurrent);

    /// <summary>Identifies one positioned synchronized removal and the pending currency it can retire.</summary>
    /// <param name="Item">The pending item reference.</param>
    /// <param name="Identity">The source occurrence identity.</param>
    /// <param name="SourceIndex">The source index immediately before removal.</param>
    /// <param name="Version">The source generation immediately before removal.</param>
    /// <param name="OldPosition">The currency position before cancellation.</param>
    /// <param name="WasCurrent">Whether the pending item was current.</param>
    private sealed record SynchronizedNewCancellation(object Item, long Identity, int SourceIndex, long Version, int OldPosition, bool WasCurrent);
}
