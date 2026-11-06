// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Preserves native outer add completion across reentrant transaction-end callbacks.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains outer completion coordinates while transaction-end callbacks mutate the view.</summary>
    private PendingCompletionContext? _pendingCompletion;

    /// <summary>Adds an item while the caller owns registered write access.</summary>
    /// <param name="newItem">The new item, which may be null.</param>
    /// <returns>The identity of the actual inserted occurrence.</returns>
    private long AddSourceItem(object? newItem)
    {
        _newItemIdentity = 0;
        _awaitingNewItem = true;
        if (!TryDeferPendingCompletionAddItem(newItem))
        {
            SetAddItem(true, newItem);
        }

        try
        {
            var sourceIndex = SourceList.Add(newItem);
            if (_awaitingNewItem)
            {
                CompleteSilentSourceAddition(newItem, sourceIndex);
            }

            return _newItemIdentity;
        }
        catch
        {
            _awaitingNewItem = false;
            if (!RollbackDeferredPendingCompletionAddition() && IsAddingNew)
            {
                SetAddItem(false, null);
            }

            throw;
        }
    }

    /// <summary>Verifies a silent source insertion and establishes its pending occurrence identity.</summary>
    /// <param name="item">The item inserted by AddNew.</param>
    /// <param name="sourceIndex">The index reported by the source list.</param>
    private void CompleteSilentSourceAddition(object? item, int sourceIndex)
    {
        var source = CaptureSourceSnapshot();
        if (sourceIndex < 0 || sourceIndex >= source.Count || !ItemsEqual(source[sourceIndex], item))
        {
            sourceIndex = SourceList.IndexOf(item);
        }

        if (sourceIndex < 0 || sourceIndex >= source.Count || !ItemsEqual(source[sourceIndex], item))
        {
            throw new InvalidOperationException("The item added by AddNew was not found in the source list.");
        }

        ReplaceSourceSnapshot(source);
        _newItemIdentity = _projection.SourceEntries[sourceIndex].Identity;
        _awaitingNewItem = false;
        if (TryPublishSilentPendingCompletionAddition(item, sourceIndex))
        {
            return;
        }

        RebuildProjectionWithDelta();
    }

    /// <summary>Begins a deferred nested transaction when its source does not publish collection changes.</summary>
    /// <param name="item">The item inserted into the silent source.</param>
    /// <param name="sourceIndex">Its verified source position.</param>
    /// <returns>Whether native special admission replaced generic projection rebuilding.</returns>
    private bool TryPublishSilentPendingCompletionAddition(object? item, int sourceIndex)
    {
        if (_pendingCompletion?.DeferredAdd != true)
        {
            return false;
        }

        PublishPendingCompletionSpecial(new(NotifyCollectionChangedAction.Add, item, sourceIndex), _projection.Version);
        return true;
    }

    /// <summary>Discards an unstarted deferred transaction without publishing a second end notification.</summary>
    /// <returns>Whether deferred state was rolled back before initialization began.</returns>
    private bool RollbackDeferredPendingCompletionAddition()
    {
        if (_pendingCompletion?.DeferredAdd != true)
        {
            return false;
        }

        _pendingCompletion.DeferredAdd = false;
        _pendingCompletion.DeferredItem = null;
        _pendingCompletion.FailedDeferredAdd = true;
        return true;
    }

    /// <summary>Defers nested AddNew transaction properties until its source notification arrives.</summary>
    /// <param name="item">The requested nested pending payload.</param>
    /// <returns>Whether outer completion owns deferred initialization.</returns>
    private bool TryDeferPendingCompletionAddItem(object? item)
    {
        if (_pendingCompletion?.Ending != true)
        {
            return false;
        }

        _pendingCompletion.DeferredItem = item;
        _pendingCompletion.DeferredAdd = true;
        return true;
    }

    /// <summary>Completes an add transaction whose native source slot now contains a replacement payload.</summary>
    /// <param name="cancel">Whether completion removes the retained source slot.</param>
    /// <returns>Whether the retired transaction was handled.</returns>
    private bool TryCompleteRetiredPendingNew(bool cancel)
    {
        if (!IsAddingNew || _pendingSourceAppearance is null || FindSourceOccurrence(_newItemIdentity) != int.MaxValue)
        {
            return false;
        }

        var item = CurrentAddItem;
        var appearance = _pendingSourceAppearance;
        var hadAppearance = !_pendingSourceAppearanceRemoved;
        var sourceIndex = _pendingRetiredSourceIndex;
        var previousCompletion = _pendingCompletion;
        _pendingCompletion = new(this, appearance);
        try
        {
            EndRetiredPendingItem(item, sourceIndex, cancel);
            FinishRetiredPendingAppearance(item, appearance, hadAppearance, cancel);
            if (!cancel && TryRecoverFailedPendingCompletion(item, appearance, sourceIndex))
            {
                return true;
            }
        }
        finally
        {
            _pendingCompletion = previousCompletion;
        }

        if (cancel)
        {
            return true;
        }

        throw new InvalidOperationException("The pending item no longer occupies its source slot.");
    }

    /// <summary>Preserves native grouped completion's pending-add signal after a nested source insertion fails.</summary>
    /// <param name="item">The outer pending payload.</param>
    /// <param name="appearance">Its retained special occurrence.</param>
    /// <param name="sourceIndex">The source slot remembered by the outer completion.</param>
    /// <returns>Whether native restarted the outer pending transaction.</returns>
    private bool TryRecoverFailedPendingCompletion(object? item, CollectionViewProjection.Entry appearance, int sourceIndex)
    {
        if (Groups is null || _pendingCompletion?.FailedDeferredAdd != true)
        {
            return false;
        }

        var completion = _pendingCompletion;
        completion.RecoveringDeferredFailure = true;
        completion.DeferredItem = item;
        completion.DeferredAdd = true;
        var version = _projection.Version;
        PublishPendingCompletionSpecial(new(NotifyCollectionChangedAction.Add, item, sourceIndex), version, appearance);
        _newItemIdentity = appearance.Identity;
        _pendingSourceAppearance = appearance;
        _pendingRetiredSourceIndex = sourceIndex;
        RepairRecoveredPendingCompletionCurrency(completion.OriginalPosition, version);
        completion.RecoveringDeferredFailure = false;
        return true;
    }

    /// <summary>Repairs the deleted-current debt retained by native grouped completion's restarted addition.</summary>
    /// <param name="originalPosition">The numeric currency before the enclosing grouped completion.</param>
    /// <param name="version">The owning source generation.</param>
    private void RepairRecoveredPendingCompletionCurrency(int originalPosition, long version)
    {
        var currency = new PendingCompletionCurrency(this);
        var position = Math.Min(originalPosition, _viewEntries.Count - 1);
        OnCurrentChanging();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        SetCurrent(position >= 0 ? _viewEntries[position].Item : null, position, _viewEntries.Count);
        OnCurrentChanged();
        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Ends native item initialization after optional cancellation of its retained source slot.</summary>
    /// <param name="item">The original pending payload.</param>
    /// <param name="sourceIndex">The retained native source slot.</param>
    /// <param name="cancel">Whether cancellation removes that slot.</param>
    private void EndRetiredPendingItem(object? item, int sourceIndex, bool cancel)
    {
        if (cancel && sourceIndex >= 0 && sourceIndex < SourceList.Count)
        {
            SourceList.RemoveAt(sourceIndex);
        }

        PreparePendingCompletionCallbacks();
        SetAddItem(false, null);
        if (cancel)
        {
            (item as IEditableObject)?.CancelEdit();
        }
        else
        {
            (item as IEditableObject)?.EndEdit();
        }

        (item as ISupportInitialize)?.EndInit();
    }

    /// <summary>Finishes the retired transaction's final special appearance independently of source removal.</summary>
    /// <param name="item">The old pending payload.</param>
    /// <param name="appearance">Its original occurrence identity.</param>
    /// <param name="hadAppearance">Whether the pending special remained visible.</param>
    /// <param name="cancel">Whether cancellation requires collection and currency notifications.</param>
    private void FinishRetiredPendingAppearance(object? item, CollectionViewProjection.Entry appearance, bool hadAppearance, bool cancel)
    {
        var version = _projection.Version;
        if (Groups is not null && (!cancel || hadAppearance))
        {
            FinishRetiredPendingGroupAppearance(item, version, cancel);
            return;
        }

        if (_pendingCompletion?.HiddenFlatAppearance == true)
        {
            FinishHiddenPendingAppearance(item, version, cancel);
            return;
        }

        var oldIndex = FindLiveOccurrence(appearance.Identity);
        if (oldIndex < 0)
        {
            return;
        }

        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(oldIndex);
        InstallPendingEntries(next);
        if (!cancel)
        {
            return;
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, oldIndex));
        RepairPendingDeletedCurrency(oldIndex, version);
    }

    /// <summary>Removes the native root slot used to end a retired grouped add transaction.</summary>
    /// <param name="item">The original pending notification payload.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="cancel">Whether cancellation repairs deleted-current currency.</param>
    private void FinishRetiredPendingGroupAppearance(object? item, long version, bool cancel)
    {
        var leading = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning;
        var trailing = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd ? 1 : 0;
        var rootIndex = ResolvePendingCompletionRootIndex(item, cancel, leading, trailing);
        if (!_grouping.TryGetRetiredPendingRootRemovalIndices(rootIndex, out var index, out var leafCount))
        {
            if (!cancel)
            {
                var absent = new List<object>();
                _ = absent[rootIndex];
            }

            return;
        }

        var currency = new PendingCompletionCurrency(this);
        var previousPosition = CurrentPosition;
        var removedCurrent = previousPosition == index;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveRange(index, leafCount);
        if (!_grouping.RemoveRetiredPendingRootItem(rootIndex, () => IsSourceVersionCurrent(version), () => InstallPendingEntries(next)))
        {
            return;
        }

        if (index < previousPosition)
        {
            SetCurrent(CurrentItem, previousPosition - 1, _viewEntries.Count);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, index));
        OnPropertyChanged(new(nameof(Count)));
        if (!cancel)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
            return;
        }

        if (removedCurrent)
        {
            RepairPendingDeletedCurrency(index, version);
        }

        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Publishes a new source item admitted during an outer pending completion callback.</summary>
    /// <param name="args">The callback's source addition.</param>
    /// <param name="special">Whether a nested AddNew transaction created the source item.</param>
    private void PublishPendingCompletionAddition(NotifyCollectionChangedEventArgs args, bool special)
    {
        var appearance = special ? _projection.SourceEntries[args.NewStartingIndex] : null;
        if (!_sourceCapabilityNotified)
        {
            OnPropertyChanged(new(nameof(CanAddNew)));
        }

        if (special)
        {
            PublishPendingCompletionSpecial(args, _projection.Version, appearance);
            return;
        }

        ValidatePendingCompletionAddition(args);

        // Native validates the original coordinate after constructor callbacks, then
        // continues against the local list those callbacks have already changed.
        var state = new SortedSourceMoveState(this, _projection.Version);
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        if (!PassesFilter(entry.Item) || !state.IsCurrent())
        {
            return;
        }

        var boundary = Comparer is null
            ? FindPendingFilteredBoundary(state, entry.Item, args.NewStartingIndex)
            : FindSortedSourceBoundary(state, entry.Item);
        if (Groups is not null)
        {
            AdmitPendingCompletionGroup(state, entry, boundary);
            return;
        }

        var index = boundary + LiveSortOffset;
        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.Insert(index, entry);
        InstallPendingEntries(next);
        PublishPendingCompletionAddChange(entry.Item, index, oldCount);
    }

    /// <summary>Publishes nested source changes while an outer retired transaction is ending.</summary>
    /// <param name="args">The nested source notification.</param>
    /// <param name="version">Its accepted source generation.</param>
    /// <param name="mutation">The source context captured before acceptance.</param>
    /// <returns>Whether callback publication handled the notification.</returns>
    private bool TryPublishPendingCompletionSourceChange(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        if (args.Action == NotifyCollectionChangedAction.Add)
        {
            PublishPendingCompletionAddition(args, mutation.IsSpecialAddition);
            return true;
        }

        if (args.Action != NotifyCollectionChangedAction.Remove)
        {
            return false;
        }

        PublishPendingCompletionRemoval(args, new(this, version), mutation.Previous);
        return true;
    }

    /// <summary>Removes only an admitted callback source occurrence, preserving unadmitted source payloads.</summary>
    /// <param name="args">The source removal.</param>
    /// <param name="state">The guarded accepted list.</param>
    /// <param name="previous">The original source payload.</param>
    private void PublishPendingCompletionRemoval(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, CollectionViewProjection.Entry previous)
    {
        var oldIndex = FindSortedSourceOccurrence(state, previous.Item);
        if (oldIndex < 0)
        {
            return;
        }

        if (Groups is null)
        {
            var index = oldIndex + LiveSortOffset;
            var oldCount = _viewEntries.Count;
            var next = new List<CollectionViewProjection.Entry>(_viewEntries);
            next.RemoveAt(index);
            InstallPendingEntries(next);
            PublishPendingCompletionRemoveChange(args.OldItems![0], index, oldCount);
            return;
        }

        var entry = state.Accepted[oldIndex];
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        backbone.RemoveAt(oldIndex);
        _grouping.AcceptSourceBackbone(backbone);
        var plan = _grouping.PrepareSourceRemoval(entry, state.IsPublicationCurrent);
        if (plan is null)
        {
            return;
        }

        var publication = new LiveGroupPublication();
        _ = _grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishPendingCompletionGroupStage(entry, step, publication),
            backbone);
    }

    /// <summary>Raises native callback removal and deferred deleted-current currency notifications.</summary>
    /// <param name="item">The removed payload.</param>
    /// <param name="index">The old flat rank.</param>
    /// <param name="oldCount">The count before removal.</param>
    private void PublishPendingCompletionRemoveChange(object? item, int index, int oldCount)
    {
        var version = _projection.Version;
        var currency = new PendingCompletionCurrency(this);
        var removedCurrent = index == CurrentPosition;
        if (index < CurrentPosition)
        {
            SetPendingCompletionNumericCurrent(CurrentItem, CurrentPosition - 1);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, index));
        OnPropertyChanged(new(nameof(Count)));
        if ((oldCount == 0) != (_viewEntries.Count == 0))
        {
            OnPropertyChanged(new(nameof(IsEmpty)));
        }

        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        if (removedCurrent && ReferenceEquals(currency.Item, CurrentItem))
        {
            RepairPendingDeletedCurrency(index, version);
        }

        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Retains native in-view flags for a non-null stale current item after numeric shifting.</summary>
    /// <param name="item">The retained current payload.</param>
    /// <param name="position">The shifted numeric rank.</param>
    private void SetPendingCompletionNumericCurrent(object? item, int position)
    {
        // Native SetCurrent treats any non-null payload as in-view even when its
        // stale numeric position equals the local-list count.
        var currencyCount = item is null ? _viewEntries.Count : Math.Max(_viewEntries.Count, position + 1);
        SetCurrent(item, position, currencyCount);
    }

    /// <summary>Validates a callback source addition after constructor-capability callbacks have run.</summary>
    /// <param name="args">The addition whose original source coordinate remains authoritative.</param>
    private void ValidatePendingCompletionAddition(NotifyCollectionChangedEventArgs args)
    {
        var index = args.NewStartingIndex;
        if (index == _projection.SourceEntries.Count)
        {
            _ = _projection.SourceEntries[index];
        }

        if (index >= 0 && index < _projection.SourceEntries.Count && ItemsEqual(args.NewItems![0], _projection.SourceEntries[index].Item))
        {
            return;
        }

        throw new InvalidOperationException("The added item no longer occupies the notified source index.");
    }

    /// <summary>Inserts a nested transaction's special item without rebuilding the outer local list.</summary>
    /// <param name="args">The nested AddNew source addition.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="appearance">The optional outer appearance restarted by native failed-add signaling.</param>
    private void PublishPendingCompletionSpecial(NotifyCollectionChangedEventArgs args, long version, CollectionViewProjection.Entry? appearance = null)
    {
        var entry = appearance ?? _projection.SourceEntries[args.NewStartingIndex];
        var leading = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning;
        var trailing = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd ? 1 : 0;
        var index = leading ? 1 : _viewEntries.Count - trailing;
        var rootIndex = ResolvePendingCompletionSpecialRootIndex(leading, trailing);
        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.Insert(index, entry);
        if (Groups is null)
        {
            InstallPendingEntries(next);
        }

        InitializeDeferredPendingCompletionItem();
        if (!IsAddingNew)
        {
            PublishCancelledPendingCompletionAdmission(entry);
            return;
        }

        RetainMissingPendingCompletionAppearance(entry, args.NewStartingIndex);
        InstallPendingEntries(next);
        if (Groups is not null && !_grouping.InsertLiveSpecialRootItem(rootIndex, entry.Item!, leading, () => IsSourceVersionCurrent(version)))
        {
            return;
        }

        PublishPendingCompletionAddChange(entry.Item, index, oldCount);
    }

    /// <summary>Resolves a nested pending special's root coordinate without requiring active grouping.</summary>
    /// <param name="leading">Whether the special is adjacent to a leading placeholder.</param>
    /// <param name="trailing">The trailing placeholder count.</param>
    /// <returns>The physical root insertion rank.</returns>
    private int ResolvePendingCompletionSpecialRootIndex(bool leading, int trailing) =>
        leading ? 1 : (_grouping.Groups?.Count ?? 0) - trailing;

    /// <summary>Resumes native pending admission after transaction-property callbacks cancelled its transaction.</summary>
    /// <param name="entry">The original AddNew payload and retired source occurrence.</param>
    private void PublishCancelledPendingCompletionAdmission(CollectionViewProjection.Entry entry)
    {
        var state = new SortedSourceMoveState(this, _projection.Version);
        if (Groups is not null && !UsesPendingLocalList)
        {
            AdmitPendingCompletionGroup(state, entry, state.Accepted.Count);
            return;
        }

        var oldCount = _viewEntries.Count;
        var index = ResolveCancelledPendingAdmissionIndex();
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        backbone.Insert(index, entry);
        AddTransactionEntries(backbone);
        InstallPendingEntries(backbone);
        var flatIndex = index + LiveSortOffset;
        PublishPendingCompletionAddChange(entry.Item, flatIndex, oldCount);
    }

    /// <summary>Translates the stale BeginAddNew position using transaction flags after callback cancellation.</summary>
    /// <returns>The native private-list insertion slot, including intentionally invalid coordinates.</returns>
    private int ResolveCancelledPendingAdmissionIndex()
    {
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            return Groups is null ? 0 : 1;
        }

        return _viewEntries.Count - (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd ? PendingTrailingSpecialCount : 1);
    }

    /// <summary>Retains a newly pending item whose admitted source occurrence was cleared by callbacks.</summary>
    /// <param name="entry">The originally admitted pending occurrence.</param>
    /// <param name="sourceIndex">Its original source coordinate.</param>
    private void RetainMissingPendingCompletionAppearance(CollectionViewProjection.Entry entry, int sourceIndex)
    {
        if (FindSourceOccurrence(entry.Identity) != int.MaxValue)
        {
            return;
        }

        _pendingSourceAppearance = entry;
        _pendingRetiredSourceIndex = sourceIndex;
    }

    /// <summary>Publishes a nested transaction's deferred item after its source mutation is accepted.</summary>
    private void InitializeDeferredPendingCompletionItem()
    {
        if (_pendingCompletion?.DeferredAdd != true)
        {
            return;
        }

        var deferred = _pendingCompletion.DeferredItem;
        _pendingCompletion.DeferredItem = null;
        _pendingCompletion.DeferredAdd = false;
        SetAddItem(true, deferred);
    }

    /// <summary>Adjusts numeric currency for a callback addition without a current-changing cycle.</summary>
    /// <param name="index">The new flat rank.</param>
    /// <param name="oldCount">The internal count before insertion.</param>
    private void AdjustPendingCompletionAdditionCurrency(int index, int oldCount)
    {
        if (oldCount == 0)
        {
            SetCurrent(null, -1, _viewEntries.Count);
            return;
        }

        if (index > CurrentPosition)
        {
            return;
        }

        var position = CurrentPosition + 1;
        var item = ResolvePendingCompletionAddedCurrency(position, oldCount);
        SetCurrent(item, position, _viewEntries.Count);
    }

    /// <summary>Resolves native ungrouped numeric currency while a callback adds an item.</summary>
    /// <param name="position">The shifted numeric rank.</param>
    /// <param name="oldCount">The count before insertion.</param>
    /// <returns>The newly indexed current item or after-last sentinel.</returns>
    private object? ResolvePendingCompletionAddedCurrency(int position, int oldCount) =>
        CurrentPosition >= oldCount ? null : _viewEntries[position].Item;

    /// <summary>Raises a callback addition and its native scalar notifications.</summary>
    /// <param name="item">The added payload.</param>
    /// <param name="index">The flat insertion rank.</param>
    /// <param name="oldCount">The count before insertion.</param>
    private void PublishPendingCompletionAddChange(object? item, int index, int oldCount)
    {
        var currency = new PendingCompletionCurrency(this);
        AdjustPendingCompletionAdditionCurrency(index, oldCount);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Add, item, index));
        OnPropertyChanged(new(nameof(Count)));
        if ((oldCount == 0) != (_viewEntries.Count == 0))
        {
            OnPropertyChanged(new(nameof(IsEmpty)));
        }

        if (_pendingCompletion?.RecoveringDeferredFailure == true)
        {
            return;
        }

        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Raises native scalar currency differences after collection and current events.</summary>
    /// <param name="previous">The state before numeric currency adjustment.</param>
    private void PublishPendingCompletionCurrency(PendingCompletionCurrency previous)
    {
        if (previous.After != IsCurrentAfterLast)
        {
            OnPropertyChanged(new(nameof(IsCurrentAfterLast)));
        }

        if (previous.Before != IsCurrentBeforeFirst)
        {
            OnPropertyChanged(new(nameof(IsCurrentBeforeFirst)));
        }

        if (previous.Position != CurrentPosition)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (ReferenceEquals(previous.Item, CurrentItem))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Admits callback groups using retained physical special items rather than transaction flags.</summary>
    /// <param name="state">The guarded source publication.</param>
    /// <param name="entry">The callback addition.</param>
    /// <param name="boundary">The accepted local-list boundary.</param>
    private void AdmitPendingCompletionGroup(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int boundary)
    {
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        backbone.Insert(boundary, entry);
        _grouping.AcceptSourceBackbone(backbone);
        var plan = _grouping.PrepareLiveGrouping(entry, Culture);
        if (plan is null || !state.IsPublicationCurrent())
        {
            return;
        }

        plan = ConfigurePendingSourceGroupPlan(plan, state, backbone);
        var publication = new LiveGroupPublication();
        _ = _grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishPendingCompletionGroupStage(entry, step, publication),
            backbone);
    }

    /// <summary>Installs callback-visible group stages while preserving actual special root slots.</summary>
    /// <param name="entry">The admitted callback item.</param>
    /// <param name="step">The native group publication boundary.</param>
    /// <param name="publication">The captured flat event state.</param>
    private void PublishPendingCompletionGroupStage(CollectionViewProjection.Entry entry, CollectionViewGrouping.LiveGroupingStep step, LiveGroupPublication publication)
    {
        if (step.Stage == CollectionViewGrouping.LiveGroupingStage.BeforeItems)
        {
            var entries = _grouping.GetLiveEntries();
            publication.OldCount = _viewEntries.Count;
            publication.Index = step.FlatIndex + PendingCompletionLeadingSpecialCount();
            if (step.Change.IsAddition)
            {
                entries.Insert(step.FlatIndex, entry);
            }
            else
            {
                entries.RemoveAt(step.FlatIndex);
            }

            _grouping.DecorateRetiredPendingEntries(entries, _viewEntries);
            if (step.Change.IsAddition)
            {
                publication.Index = entries.FindIndex(candidate => candidate.Identity == entry.Identity);
            }

            InstallPendingEntries(entries);
        }
        else if (step.Stage == CollectionViewGrouping.LiveGroupingStage.Completed)
        {
            if (step.Change.IsAddition)
            {
                PublishPendingCompletionAddChange(entry.Item, publication.Index, publication.OldCount);
            }
            else
            {
                PublishPendingCompletionRemoveChange(entry.Item, publication.Index, publication.OldCount);
            }
        }
    }

    /// <summary>Counts physically retained leading specials during transaction-end callbacks.</summary>
    /// <returns>The leading non-group root population.</returns>
    private int PendingCompletionLeadingSpecialCount()
    {
        if (NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
        {
            return 0;
        }

        var count = 0;
        foreach (var item in _grouping.Groups)
        {
            if (item is CollectionViewGroup)
            {
                break;
            }

            count++;
        }

        return count;
    }

    /// <summary>Switches the native ungrouped enumeration to ended-transaction mode before property callbacks.</summary>
    private void PreparePendingCompletionCallbacks()
    {
        var completion = _pendingCompletion!;
        completion.Ending = true;
        if (Groups is not null)
        {
            return;
        }

        var index = FindLiveOccurrence(completion.Appearance.Identity);
        completion.FlatIndex = index;
        if (index < 0)
        {
            return;
        }

        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        InstallPendingEntries(next);
        completion.HiddenFlatAppearance = true;
    }

    /// <summary>Publishes cancellation of an already hidden enumeration decoration.</summary>
    /// <param name="item">The outer pending notification payload.</param>
    /// <param name="version">The source generation after callbacks.</param>
    /// <param name="cancel">Whether cancellation requires a synthetic removal event.</param>
    private void FinishHiddenPendingAppearance(object? item, long version, bool cancel)
    {
        if (!cancel)
        {
            return;
        }

        var currency = new PendingCompletionCurrency(this);
        var index = _pendingCompletion!.FlatIndex;
        var localIndex = index - LiveSortOffset;
        if (localIndex < 0)
        {
            var absent = new List<CollectionViewProjection.Entry>();
            _ = absent[localIndex];
        }

        var removedCurrent = index == CurrentPosition;
        if (index < CurrentPosition)
        {
            SetCurrent(CurrentItem, CurrentPosition - 1, _viewEntries.Count);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, index));
        OnPropertyChanged(new(nameof(Count)));
        if (removedCurrent)
        {
            RepairPendingDeletedCurrency(index, version);
        }

        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Uses the pre-callback commit slot or the physically retained cancellation special.</summary>
    /// <param name="item">The original pending payload.</param>
    /// <param name="cancel">Whether completion is cancellation.</param>
    /// <param name="leading">Whether special roots precede named groups.</param>
    /// <param name="trailing">The trailing placeholder count.</param>
    /// <returns>The actual native root slot to remove.</returns>
    private int ResolvePendingCompletionRootIndex(object? item, bool cancel, bool leading, int trailing)
    {
        if (!cancel && _pendingCompletion is not null)
        {
            return _pendingCompletion.RootIndex;
        }

        for (var index = 0; index < _grouping.Groups.Count; index++)
        {
            if (ReferenceEquals(_grouping.Groups[index], item))
            {
                return index;
            }
        }

        return (cancel, leading) switch
        {
            (true, _) => -1,
            (_, true) => 1,
            _ => _grouping.Groups.Count - 1 - trailing,
        };
    }

    /// <summary>Retains outer native completion coordinates across transaction-end callback reentrancy.</summary>
    /// <param name="view">The completing view before transaction-end callbacks.</param>
    /// <param name="appearance">The original pending occurrence.</param>
    private sealed class PendingCompletionContext(ListCollectionView view, CollectionViewProjection.Entry appearance)
    {
        /// <summary>Gets the original pending source occurrence.</summary>
        internal CollectionViewProjection.Entry Appearance { get; } = appearance;

        /// <summary>Gets currency before the outer completion begins.</summary>
        internal int OriginalPosition { get; } = view.CurrentPosition;

        /// <summary>Gets the root slot captured before transaction-end callbacks.</summary>
        internal int RootIndex { get; } = CaptureRootIndex(view);

        /// <summary>Gets or sets the ungrouped removal rank captured immediately before ending.</summary>
        internal int FlatIndex { get; set; } = -1;

        /// <summary>Gets or sets a value indicating whether transaction-end property callbacks are active.</summary>
        internal bool Ending { get; set; }

        /// <summary>Gets or sets a value indicating whether native transaction flags already hid the special item.</summary>
        internal bool HiddenFlatAppearance { get; set; }

        /// <summary>Gets or sets the nested pending item awaiting its source notification.</summary>
        internal object? DeferredItem { get; set; }

        /// <summary>Gets or sets a value indicating whether a nested AddNew setter is deferred.</summary>
        internal bool DeferredAdd { get; set; }

        /// <summary>Gets or sets a value indicating whether source insertion retained the native pending-add signal.</summary>
        internal bool FailedDeferredAdd { get; set; }

        /// <summary>Gets or sets a value indicating whether restarted native admission owes deferred currency repair.</summary>
        internal bool RecoveringDeferredFailure { get; set; }

        /// <summary>Captures the pre-callback grouped root coordinate without requiring grouping.</summary>
        /// <param name="view">The completing view.</param>
        /// <returns>The grouped root slot, or minus one for an ungrouped view.</returns>
        private static int CaptureRootIndex(ListCollectionView view)
        {
            if (view.Groups is null)
            {
                return -1;
            }

            return view.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning
                ? 1
                : view._grouping.Groups.Count - 1 - (view.NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd ? 1 : 0);
        }
    }

    /// <summary>Captures scalar currency before native callback publication.</summary>
    /// <param name="view">The receiving view.</param>
    private sealed class PendingCompletionCurrency(ListCollectionView view)
    {
        /// <summary>Gets the original current payload.</summary>
        internal object? Item { get; } = view.CurrentItem;

        /// <summary>Gets the original current numeric rank.</summary>
        internal int Position { get; } = view.CurrentPosition;

        /// <summary>Gets the original before-first flag.</summary>
        internal bool Before { get; } = view.IsCurrentBeforeFirst;

        /// <summary>Gets the original after-last flag.</summary>
        internal bool After { get; } = view.IsCurrentAfterLast;
    }
}
