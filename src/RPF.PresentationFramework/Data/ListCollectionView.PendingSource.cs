// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Retains pending transaction appearances independently of source replacement.</summary>
public partial class ListCollectionView
{
    /// <summary>The trailing placeholder and pending slots outside ordinary local-list entries.</summary>
    private const int PendingTrailingSpecialCount = 2;

    /// <summary>The pending appearance retained after its source identity is replaced.</summary>
    private CollectionViewProjection.Entry? _pendingSourceAppearance;

    /// <summary>Records removal of the special appearance while its transaction remains active.</summary>
    private bool _pendingSourceAppearanceRemoved;

    /// <summary>The source slot retained by native AddNew after its item has been replaced.</summary>
    private int _pendingRetiredSourceIndex = -1;

    /// <summary>Gets whether the active add transaction still has a special appearance.</summary>
    private bool PendingSourceAppearanceEnabled => IsAddingNew && !_pendingSourceAppearanceRemoved;

    /// <summary>Gets whether additions retain grouping or a pending source replacement's local-list history.</summary>
    private bool CapturesPendingSourceAdditions => IsAddingNew && !_awaitingNewItem
        && (Groups is not null || _pendingSourceAppearance is not null);

    /// <summary>Gets whether native shaping retains a private list outside the source.</summary>
    private bool UsesPendingLocalList => Comparer is not null || Filter is not null;

    /// <summary>Gets the native ungrouped count, which can exclude an enumerated retired decoration.</summary>
    private int PendingNativeCount => Groups is not null || UsesPendingLocalList
        ? _viewEntries.Count
        : PendingNativeSourceCount;

    /// <summary>Gets the native source-backed count including its optional placeholder.</summary>
    private int PendingNativeSourceCount => _projection.SourceEntries.Count
        + (NewItemPlaceholderPosition == NewItemPlaceholderPosition.None ? 0 : 1);

    /// <summary>Guards native matching-search equality against application reentrancy.</summary>
    /// <param name="state">The guarded local-list publication.</param>
    /// <param name="left">The first payload.</param>
    /// <param name="right">The second payload.</param>
    /// <returns>Whether both payloads compare equal.</returns>
    private static bool PendingFilteredItemsEqual(SortedSourceMoveState state, object? left, object? right)
    {
        var equal = ItemsEqual(left, right);
        return state.IsCurrent() ? equal : throw state.Interruption;
    }

    /// <summary>Resets appearance history when a transaction begins or ends.</summary>
    private void ResetPendingSourceAppearance()
    {
        _pendingSourceAppearance = null;
        _pendingSourceAppearanceRemoved = false;
        _pendingRetiredSourceIndex = -1;
    }

    /// <summary>Captures the targeted source identity before accepting its notification.</summary>
    /// <param name="args">The source mutation.</param>
    /// <returns>The immutable transaction context, or null for another operation.</returns>
    private PendingSourceMutation? CapturePendingSourceMutation(NotifyCollectionChangedEventArgs args)
    {
        TrackRetiredPendingSourceIndex(args);
        return CaptureRetiredPendingRemoval(args) ?? CapturePendingAdmissionOrPosition(args);
    }

    /// <summary>Captures an ordinary admission or an existing positioned transaction occurrence.</summary>
    /// <param name="args">The source notification.</param>
    /// <returns>The original transaction context.</returns>
    private PendingSourceMutation? CapturePendingAdmissionOrPosition(NotifyCollectionChangedEventArgs args)
    {
        return CapturesPendingSourceAdditions && args.Action == NotifyCollectionChangedAction.Add && args.NewItems?.Count == 1
            ? new(new(0, args.NewItems[0]), false, false)
            : CapturePendingPositionedMutation(args);
    }

    /// <summary>Captures a removed source occurrence while preserving a separate retired add transaction.</summary>
    /// <param name="args">The source removal notification.</param>
    /// <returns>The original source occurrence, or null for another notification.</returns>
    private PendingSourceMutation? CaptureRetiredPendingRemoval(NotifyCollectionChangedEventArgs args)
    {
        return _pendingSourceAppearance is null || args.Action != NotifyCollectionChangedAction.Remove
            || args.OldItems?.Count != 1 || args.OldStartingIndex < 0 || args.OldStartingIndex >= _projection.SourceEntries.Count
            ? null
            : new(_projection.SourceEntries[args.OldStartingIndex], false, false, args.OldStartingIndex);
    }

    /// <summary>Captures an existing source occurrence before its positioned mutation.</summary>
    /// <param name="args">The source notification.</param>
    /// <returns>The original source occurrence and transaction status.</returns>
    private PendingSourceMutation? CapturePendingPositionedMutation(NotifyCollectionChangedEventArgs args)
    {
        if (!IsAddingNew || args.Action is not (NotifyCollectionChangedAction.Move or NotifyCollectionChangedAction.Replace)
            || args.OldItems?.Count != 1 || args.NewItems?.Count != 1
            || args.OldStartingIndex < 0 || args.OldStartingIndex >= _projection.SourceEntries.Count)
        {
            return null;
        }

        var entry = _projection.SourceEntries[args.OldStartingIndex];
        return new(entry, entry.Identity == _newItemIdentity, args.Action == NotifyCollectionChangedAction.Replace, args.OldStartingIndex);
    }

    /// <summary>Publishes pending source mutations without rebuilding unrelated grouping history.</summary>
    /// <param name="args">The accepted notification.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The source identity captured before acceptance.</param>
    /// <returns>Whether this mutation was handled.</returns>
    private bool TryPublishPendingSourceMutation(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation? mutation)
    {
        if (mutation is null || !IsAddingNew || !IsSourceVersionCurrent(version))
        {
            return false;
        }

        if (!mutation.IsPending)
        {
            return TryPublishPendingOrdinaryMutation(args, version, mutation);
        }

        _pendingSourceAppearance ??= mutation.Previous;
        _pendingRetiredSourceIndex = mutation.SourceIndex;
        return PublishCapturedPendingSourceMutation(args, version, mutation);
    }

    /// <summary>Routes ordinary source changes against the retained pending grouped state.</summary>
    /// <param name="args">The accepted source mutation.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The captured old source occurrence.</param>
    /// <returns>Whether incremental grouped publication handled the change.</returns>
    private bool TryPublishPendingOrdinaryMutation(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        if (args.Action == NotifyCollectionChangedAction.Remove)
        {
            return TryPublishRetiredPendingRemoval(args, version, mutation);
        }

        if (_pendingSourceAppearance is not null && TryPublishRetiredPendingContinuation(args, version))
        {
            return true;
        }

        if (Groups is null)
        {
            return TryPublishPendingRetainedLocalAddition(args, version);
        }

        return args.Action == NotifyCollectionChangedAction.Add && (Filter is null || Comparer is not null)
            ? TryPublishPendingUnfilteredGroupAddition(args, version)
            : Comparer is null && TryPublishPendingGroupedOrdinaryMutation(args, version, mutation);
    }

    /// <summary>Routes source-backed currency and missing-local-slot admissions after pending replacement.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="version">The owning source generation.</param>
    /// <returns>Whether the retired continuation was handled.</returns>
    private bool TryPublishRetiredPendingContinuation(NotifyCollectionChangedEventArgs args, long version)
    {
        return Groups is null && !UsesPendingLocalList
            ? PublishRetiredPlainContinuation(args, version)
            : TryPublishRetiredMissingLocalAdmission(args, version);
    }

    /// <summary>Publishes a source-backed move or replacement using native numeric currency.</summary>
    /// <param name="args">The next source notification.</param>
    /// <param name="version">The owning source generation.</param>
    /// <returns>Whether the notification was a retained move or replacement.</returns>
    private bool PublishRetiredPlainContinuation(NotifyCollectionChangedEventArgs args, long version)
    {
        if (args.Action is not (NotifyCollectionChangedAction.Move or NotifyCollectionChangedAction.Replace))
        {
            return false;
        }

        var offset = NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? PendingTrailingSpecialCount : 0;
        var oldIndex = args.OldStartingIndex + offset;
        var newIndex = args.NewStartingIndex + offset;
        var oldPosition = CurrentPosition;
        var oldItem = CurrentItem;
        var next = new List<CollectionViewProjection.Entry>(_projection.SourceEntries);
        AddTransactionEntries(next);
        InstallPendingEntries(next);
        if (args.Action == NotifyCollectionChangedAction.Replace)
        {
            OnCollectionChanged(new(NotifyCollectionChangedAction.Replace, args.NewItems![0], args.OldItems![0], oldIndex));
            RepairPendingDeletedCurrency(oldIndex, version);
            return true;
        }

        var position = FindSortedMoveCurrencyPosition(oldIndex, newIndex);
        var item = oldPosition == oldIndex ? PendingNativeCurrencyItem(newIndex) : oldItem;
        SetCurrent(item, position, PendingNativeCount);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Move, args.NewItems![0], newIndex, oldIndex));
        return true;
    }

    /// <summary>Admits a replacement or moved payload whose earlier pending replacement never entered the local list.</summary>
    /// <param name="args">The accepted notification.</param>
    /// <param name="version">The owning source generation.</param>
    /// <returns>Whether missing-local-slot admission was handled.</returns>
    private bool TryPublishRetiredMissingLocalAdmission(NotifyCollectionChangedEventArgs args, long version)
    {
        if (!UsesPendingLocalList || args.Action is not (NotifyCollectionChangedAction.Move or NotifyCollectionChangedAction.Replace))
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            var included = PassesFilter(args.NewItems![0]);
            if (!state.IsCurrent())
            {
                return true;
            }

            if (FindSortedSourceOccurrence(state, args.OldItems![0]) >= 0)
            {
                return false;
            }

            if (!included)
            {
                return true;
            }

            PublishRetiredPendingAdmission(args, state);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Installs one newly accepted payload before its native collection notification.</summary>
    /// <param name="args">The admitted source payload.</param>
    /// <param name="state">The guarded retained publication.</param>
    private void PublishRetiredPendingAdmission(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var boundary = Comparer is null
            ? FindPendingFilteredBoundary(state, entry.Item, args.NewStartingIndex)
            : FindSortedSourceBoundary(state, entry.Item);
        if (state.Tree is { } tree)
        {
            _liveSortHandles.Add(entry.Identity, tree.Insert(boundary, entry));
        }

        if (Groups is not null)
        {
            var currency = new SourceGroupReplacementCurrency(this);
            var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
            backbone.Insert(boundary, entry);
            if (!AdmitPendingSourceGroup(state, entry, backbone))
            {
                return;
            }

            CompleteGroupedReplacementCurrency(state, currency);
            return;
        }

        var index = boundary + LiveSortOffset;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.Insert(index, entry);
        InstallPendingEntries(next);
        if (index <= CurrentPosition)
        {
            SetCurrent(CurrentItem, CurrentPosition + 1, PendingNativeCount);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Add, entry.Item, index));
    }

    /// <summary>Admits only the new source item after an earlier pending replacement failed.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="version">The owning source generation.</param>
    /// <returns>Whether the retained private list handled the admission.</returns>
    private bool TryPublishPendingRetainedLocalAddition(NotifyCollectionChangedEventArgs args, long version)
    {
        if (args.Action != NotifyCollectionChangedAction.Add || !UsesPendingLocalList || _pendingSourceAppearance is null)
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            var included = PassesFilter(args.NewItems![0]);
            if (!state.IsCurrent() || !included)
            {
                return true;
            }

            var boundary = Comparer is null
                ? FindPendingFilteredBoundary(state, args.NewItems[0], args.NewStartingIndex)
                : FindSortedSourceBoundary(state, args.NewItems[0]);
            PublishSortedSourceMoveAddition(args, state, boundary);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Admits a following source addition without recreating a retired pending appearance.</summary>
    /// <param name="args">The accepted single source addition.</param>
    /// <param name="version">The owning source generation.</param>
    /// <returns>Whether the incremental admission completed or became stale.</returns>
    private bool TryPublishPendingUnfilteredGroupAddition(NotifyCollectionChangedEventArgs args, long version)
    {
        var state = new SortedSourceMoveState(this, version);
        try
        {
            var entry = _projection.SourceEntries[args.NewStartingIndex];
            var included = PassesFilter(entry.Item);
            if (!state.IsCurrent() || !included)
            {
                return true;
            }

            var currency = new SourceGroupReplacementCurrency(this);
            var backbone = Comparer is null
                ? CreatePendingSourceBackbone(state.Accepted, entry)
                : CreatePendingSortedReplacementBackbone(state, entry);
            if (!AdmitPendingSourceGroup(state, entry, backbone))
            {
                return true;
            }

            CompleteGroupedReplacementCurrency(state, currency);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Publishes a captured pending occurrence after ordinary source routing.</summary>
    /// <param name="args">The accepted payload.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The pending occurrence captured before acceptance.</param>
    /// <returns>Whether the pending operation was handled.</returns>
    private bool PublishCapturedPendingSourceMutation(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        if (args.Action == NotifyCollectionChangedAction.Replace)
        {
            return PublishInitialPendingReplacement(args, version, mutation);
        }

        if (Comparer is not null && args.Action == NotifyCollectionChangedAction.Move)
        {
            return true;
        }

        if (Groups is null)
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            PublishPendingGroupedSpecialMutation(args, state, mutation);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Applies filtering before native pending replacement's special local-slot rules.</summary>
    /// <param name="args">The source replacement.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The retired pending occurrence.</param>
    /// <returns>Whether publication completed or was abandoned.</returns>
    private bool PublishInitialPendingReplacement(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        var included = PassesFilter(args.NewItems![0]);
        if (!IsSourceVersionCurrent(version))
        {
            return true;
        }

        if (!included)
        {
            return PublishExcludedPendingReplacement(args, version, mutation);
        }

        if (!UsesPendingLocalList)
        {
            PublishUnshapedPendingReplacement(args, version, mutation);
            return true;
        }

        if (Groups is null || NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
        {
            var absent = new List<CollectionViewProjection.Entry>();
            _ = absent[0];
        }

        PublishPendingGroupedSpecialMutation(args, new(this, version), mutation);
        return true;
    }

    /// <summary>Publishes a source-backed replacement with optional grouping and no private local list.</summary>
    /// <param name="args">The accepted replacement.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The retired pending source occurrence.</param>
    private void PublishUnshapedPendingReplacement(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        if (Groups is null)
        {
            PublishPlainPendingReplacement(args, version);
            return;
        }

        PublishPendingGroupedSpecialMutation(args, new(this, version), mutation);
    }

    /// <summary>Removes a pending appearance when its replacement fails filtering.</summary>
    /// <param name="args">The accepted replacement.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The pending occurrence captured before replacement.</param>
    /// <returns>Whether publication completed.</returns>
    private bool PublishExcludedPendingReplacement(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        if (Groups is not null)
        {
            PublishPendingGroupedSpecialMutation(args, new(this, version), mutation);
            return true;
        }

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            var absent = new List<CollectionViewProjection.Entry>();
            _ = absent[0];
        }

        var index = FindLiveOccurrence(mutation.Previous.Identity);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, mutation.Previous.Item, index));
        RepairPendingDeletedCurrency(index, version);
        return true;
    }

    /// <summary>Publishes native source replacement while the pending item remains an enumeration decoration.</summary>
    /// <param name="args">The accepted replacement.</param>
    /// <param name="version">The owning source generation.</param>
    private void PublishPlainPendingReplacement(NotifyCollectionChangedEventArgs args, long version)
    {
        var next = new List<CollectionViewProjection.Entry>(_projection.SourceEntries);
        AddTransactionEntries(next);
        InstallPendingEntries(next);
        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            var absent = new List<CollectionViewProjection.Entry>();
            _ = absent[0];
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Replace, args.NewItems![0], args.OldItems![0], args.OldStartingIndex));
        RepairPendingDeletedCurrency(args.OldStartingIndex, version);
    }

    /// <summary>Installs a retained pending projection without rebuilding source admission history.</summary>
    /// <param name="entries">The decorated accepted occurrences.</param>
    private void InstallPendingEntries(List<CollectionViewProjection.Entry> entries)
    {
        _viewEntries = entries;
        _viewItems = CollectionViewProjectionChange.CreateItemList(entries);
        SetProjectionSilently(_viewItems);
    }

    /// <summary>Repairs deleted-current currency using native internal indexing rather than enumeration identity.</summary>
    /// <param name="index">The removed or replaced numeric rank.</param>
    /// <param name="version">The owning source generation.</param>
    private void RepairPendingDeletedCurrency(int index, long version)
    {
        if (!IsSourceVersionCurrent(version) || CurrentPosition != index)
        {
            return;
        }

        var position = Math.Min(index, PendingNativeCount - 1);
        OnCurrentChanging();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        SetCurrent(position < 0 ? null : PendingNativeCurrencyItem(position), position, PendingNativeCount);
        OnCurrentChanged();
    }

    /// <summary>Resolves native current-item indexing after the pending source identity has disappeared.</summary>
    /// <param name="position">The numeric internal rank.</param>
    /// <returns>The native current payload.</returns>
    private object? PendingNativeCurrencyItem(int position)
    {
        if (Groups is not null || UsesPendingLocalList || !IsAddingNew)
        {
            return _viewEntries[position].Item;
        }

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.None)
        {
            return _projection.SourceEntries[position].Item;
        }

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtEnd)
        {
            if (position == PendingNativeCount - 1)
            {
                return NewItemPlaceholder;
            }

            if (position == PendingNativeCount - PendingTrailingSpecialCount)
            {
                return CurrentAddItem;
            }

            var sourceIndex = position >= _pendingRetiredSourceIndex ? position + 1 : position;
            return _projection.SourceEntries[sourceIndex].Item;
        }

        return _viewEntries[position].Item;
    }

    /// <summary>Maintains native AddNew's source slot after its original occurrence has been retired.</summary>
    /// <param name="args">The next source notification.</param>
    private void TrackRetiredPendingSourceIndex(NotifyCollectionChangedEventArgs args)
    {
        if (_pendingRetiredSourceIndex < 0)
        {
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Add && args.NewStartingIndex <= _pendingRetiredSourceIndex)
        {
            _pendingRetiredSourceIndex++;
        }
        else if (args.Action == NotifyCollectionChangedAction.Remove && args.OldStartingIndex < _pendingRetiredSourceIndex)
        {
            _pendingRetiredSourceIndex--;
        }
        else if (args.Action == NotifyCollectionChangedAction.Move)
        {
            TrackRetiredPendingSourceMove(args);
        }
    }

    /// <summary>Relocates the retained native AddNew source slot across a source move.</summary>
    /// <param name="args">The accepted source move coordinates.</param>
    private void TrackRetiredPendingSourceMove(NotifyCollectionChangedEventArgs args)
    {
        if (args.OldStartingIndex == _pendingRetiredSourceIndex)
        {
            _pendingRetiredSourceIndex = args.NewStartingIndex;
        }
        else if (args.OldStartingIndex < _pendingRetiredSourceIndex && _pendingRetiredSourceIndex <= args.NewStartingIndex)
        {
            _pendingRetiredSourceIndex--;
        }
        else if (args.NewStartingIndex <= _pendingRetiredSourceIndex && _pendingRetiredSourceIndex < args.OldStartingIndex)
        {
            _pendingRetiredSourceIndex++;
        }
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
        EndRetiredPendingItem(item, sourceIndex, cancel);
        FinishRetiredPendingAppearance(item, appearance, hadAppearance, cancel);
        if (cancel)
        {
            return true;
        }

        throw new InvalidOperationException("The pending item no longer occupies its source slot.");
    }

    /// <summary>Ends native item initialization after optional cancellation of its retained source slot.</summary>
    /// <param name="item">The original pending payload.</param>
    /// <param name="sourceIndex">The retained native source slot.</param>
    /// <param name="cancel">Whether cancellation removes that slot.</param>
    private void EndRetiredPendingItem(object? item, int sourceIndex, bool cancel)
    {
        if (cancel && sourceIndex >= 0 && sourceIndex < _sourceList.Count)
        {
            _sourceList.RemoveAt(sourceIndex);
        }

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
        var rootIndex = leading ? 1 : _grouping.Groups.Count - 1 - trailing;
        var index = leading ? 1 : _viewEntries.Count - 1 - trailing;
        var previousPosition = CurrentPosition;
        if (!_grouping.RemoveRetiredPendingRootItem(rootIndex, () => IsSourceVersionCurrent(version), InstallRetiredPendingGroupEntries))
        {
            return;
        }

        if (index < previousPosition)
        {
            SetCurrent(CurrentItem, previousPosition - 1, _viewEntries.Count);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, item, index));
        if (!cancel)
        {
            return;
        }

        RepairPendingDeletedCurrency(index, version);
    }

    /// <summary>Installs actual retained groups and the placeholder after the add transaction has ended.</summary>
    private void InstallRetiredPendingGroupEntries()
    {
        var entries = _grouping.GetLiveEntries();
        AddTransactionEntries(entries);
        InstallPendingEntries(entries);
    }

    /// <summary>Removes a source payload against retained native admission history.</summary>
    /// <param name="args">The accepted source removal.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The original source occurrence.</param>
    /// <returns>Whether the retained removal was processed.</returns>
    private bool TryPublishRetiredPendingRemoval(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        var state = new SortedSourceMoveState(this, version);
        try
        {
            var oldIndex = FindSortedSourceOccurrence(state, mutation.Previous.Item);
            if (oldIndex < 0)
            {
                return true;
            }

            if (Groups is null)
            {
                PublishRetiredPendingFlatRemoval(args, state, oldIndex);
                return true;
            }

            var currency = new SourceGroupReplacementCurrency(this);
            var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
            backbone.RemoveAt(oldIndex);
            AcceptLiveSortMembership(backbone);
            _grouping.AcceptSourceBackbone(backbone);
            if (!RemoveReplacedSourceGroups(state, state.Accepted[oldIndex], backbone))
            {
                return true;
            }

            CompleteGroupedReplacementCurrency(state, currency);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Publishes an ungrouped removal before repairing deleted-current currency.</summary>
    /// <param name="args">The original source payload.</param>
    /// <param name="state">The guarded retained publication.</param>
    /// <param name="oldIndex">The accepted ordinary rank.</param>
    private void PublishRetiredPendingFlatRemoval(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, int oldIndex)
    {
        var index = oldIndex + LiveSortOffset;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.RemoveAt(index);
        AcceptLiveSortMembership(next);
        InstallPendingEntries(next);
        if (index < CurrentPosition)
        {
            SetCurrent(CurrentItem, CurrentPosition - 1, PendingNativeCount);
        }

        OnCollectionChanged(new(NotifyCollectionChangedAction.Remove, args.OldItems![0], index));
        RepairPendingDeletedCurrency(index, state.Version);
    }

    /// <summary>Moves or replaces an ordinary grouped item while a separate add remains pending.</summary>
    /// <param name="args">The accepted source payload.</param>
    /// <param name="version">The owning source generation.</param>
    /// <param name="mutation">The previous positioned source occurrence.</param>
    /// <returns>Whether the mutation was processed.</returns>
    private bool TryPublishPendingGroupedOrdinaryMutation(NotifyCollectionChangedEventArgs args, long version, PendingSourceMutation mutation)
    {
        var state = new SortedSourceMoveState(this, version);
        try
        {
            if (Filter is not null)
            {
                PublishPendingFilteredOrdinaryMutation(args, state, mutation);
                return true;
            }

            var currency = new SourceGroupReplacementCurrency(this);
            var oldIndex = FindSortedSourceOccurrence(state, mutation.Previous.Item);
            if (!state.IsCurrent())
            {
                return true;
            }

            if (args.Action == NotifyCollectionChangedAction.Move)
            {
                PublishPendingOrdinaryGroupMove(args, state, oldIndex);
                return true;
            }

            PublishPendingOrdinaryGroupReplacement(args, state, oldIndex, currency);
            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, state.Interruption))
        {
            return true;
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception.InnerException, state.Interruption))
        {
            return true;
        }
    }

    /// <summary>Applies native filtered local-list membership before publishing group appearances.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="state">The guarded source publication.</param>
    /// <param name="mutation">The positioned old source payload.</param>
    private void PublishPendingFilteredOrdinaryMutation(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, PendingSourceMutation mutation)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var included = PassesFilter(entry.Item);
        if (!state.IsCurrent())
        {
            return;
        }

        var boundary = included ? FindPendingFilteredBoundary(state, entry.Item, args.NewStartingIndex) : -1;
        var oldIndex = args.Action == NotifyCollectionChangedAction.Add ? -1 : FindSortedSourceOccurrence(state, mutation.Previous.Item);
        var target = boundary > oldIndex && oldIndex >= 0 ? boundary - 1 : boundary;
        if (TryPublishPendingFilteredMove(args, state, entry, oldIndex, target, included))
        {
            return;
        }

        PublishPendingFilteredMembership(state, entry, oldIndex, target, included);
    }

    /// <summary>Moves an existing filtered occurrence without evaluating its grouping again.</summary>
    /// <param name="args">The source notification.</param>
    /// <param name="state">The guarded publication.</param>
    /// <param name="entry">The source payload and identity.</param>
    /// <param name="oldIndex">The old accepted rank.</param>
    /// <param name="target">The new accepted rank.</param>
    /// <param name="included">Whether the payload passes the current filter.</param>
    /// <returns>Whether the mutation is a retained filtered move.</returns>
    private bool TryPublishPendingFilteredMove(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, CollectionViewProjection.Entry entry, int oldIndex, int target, bool included)
    {
        if (args.Action != NotifyCollectionChangedAction.Move || !included || oldIndex < 0)
        {
            return false;
        }

        if (target == oldIndex)
        {
            return true;
        }

        PublishGroupedSortedSourceMove(state, entry.Item, oldIndex, target);
        return true;
    }

    /// <summary>Publishes filtered removal and admission around the retained local-list change.</summary>
    /// <param name="state">The guarded publication.</param>
    /// <param name="entry">The new source occurrence.</param>
    /// <param name="oldIndex">The old accepted rank, or minus one.</param>
    /// <param name="target">The final insertion rank.</param>
    /// <param name="included">Whether the new payload passes filtering.</param>
    private void PublishPendingFilteredMembership(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int oldIndex, int target, bool included)
    {
        var currency = new SourceGroupReplacementCurrency(this);
        var backbone = CreatePendingFilteredBackbone(state, entry, oldIndex, target, included);
        if (oldIndex >= 0 && !RemoveReplacedSourceGroups(state, state.Accepted[oldIndex], backbone))
        {
            return;
        }

        if (included && !AdmitPendingSourceGroup(state, entry, backbone))
        {
            return;
        }

        CompleteGroupedReplacementCurrency(state, currency);
    }

    /// <summary>Changes only the filtered local slots selected by native first-equal search.</summary>
    /// <param name="state">The retained accepted slots.</param>
    /// <param name="entry">The new source occurrence.</param>
    /// <param name="oldIndex">The first equal old slot, or minus one.</param>
    /// <param name="target">The final insertion rank.</param>
    /// <param name="included">Whether the new item passes filtering.</param>
    /// <returns>The newly accepted filtered list.</returns>
    private List<CollectionViewProjection.Entry> CreatePendingFilteredBackbone(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int oldIndex, int target, bool included)
    {
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        if (oldIndex >= 0)
        {
            backbone.RemoveAt(oldIndex);
        }

        if (included)
        {
            backbone.Insert(target, entry);
        }

        if (oldIndex >= 0)
        {
            RebindRetainedSourceDuplicate(state, oldIndex, backbone);
        }

        _grouping.AcceptSourceBackbone(backbone);
        return backbone;
    }

    /// <summary>Matches the native filtered local-list cursor against the already changed source.</summary>
    /// <param name="state">The original filtered accepted list.</param>
    /// <param name="item">The newly accepted payload.</param>
    /// <param name="sourceIndex">Its source destination.</param>
    /// <returns>The pre-removal local insertion boundary.</returns>
    private int FindPendingFilteredBoundary(SortedSourceMoveState state, object? item, int sourceIndex)
    {
        var fullIndex = 0;
        var localIndex = 0;
        while (fullIndex < sourceIndex && localIndex < state.Accepted.Count)
        {
            var local = state.Accepted[localIndex].Item;
            if (PendingFilteredItemsEqual(state, _projection.SourceEntries[fullIndex].Item, local))
            {
                fullIndex++;
                localIndex++;
            }
            else if (PendingFilteredItemsEqual(state, item, local))
            {
                localIndex++;
            }
            else
            {
                fullIndex++;
            }
        }

        return localIndex;
    }

    /// <summary>Moves a retained ordinary group occurrence using its accepted source rank.</summary>
    /// <param name="args">The source move.</param>
    /// <param name="state">The captured publication.</param>
    /// <param name="oldIndex">The previous accepted rank.</param>
    private void PublishPendingOrdinaryGroupMove(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, int oldIndex)
    {
        if (oldIndex < 0)
        {
            return;
        }

        var next = CreatePendingSourceBackbone(state.Accepted);
        var target = next.FindIndex(entry => entry.Identity == state.Accepted[oldIndex].Identity);
        if (target < 0 || target == oldIndex)
        {
            return;
        }

        PublishGroupedSortedSourceMove(state, args.NewItems![0], oldIndex, target);
    }

    /// <summary>Replaces ordinary group appearances without rebuilding the pending item.</summary>
    /// <param name="args">The replacement source payload.</param>
    /// <param name="state">The guarded publication.</param>
    /// <param name="oldIndex">The old accepted rank.</param>
    /// <param name="currency">The original grouped currency.</param>
    private void PublishPendingOrdinaryGroupReplacement(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, int oldIndex, SourceGroupReplacementCurrency currency)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var included = PassesFilter(entry.Item);
        if (!state.IsCurrent())
        {
            return;
        }

        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        if (oldIndex >= 0)
        {
            var previous = backbone[oldIndex];
            backbone.RemoveAt(oldIndex);
            _grouping.AcceptSourceBackbone(backbone);
            if (!RemoveReplacedSourceGroups(state, previous, backbone))
            {
                return;
            }
        }

        if (included && state.IsPublicationCurrent())
        {
            backbone = CreatePendingSourceBackbone(backbone, entry);
            if (!AdmitPendingSourceGroup(state, entry, backbone))
            {
                return;
            }
        }

        CompleteGroupedReplacementCurrency(state, currency);
    }

    /// <summary>Removes a pending special appearance before its native replacement admission.</summary>
    /// <param name="args">The accepted payload.</param>
    /// <param name="state">The guarded transaction publication.</param>
    /// <param name="mutation">The pending occurrence before source acceptance.</param>
    private void PublishPendingGroupedSpecialMutation(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, PendingSourceMutation mutation)
    {
        if (args.Action == NotifyCollectionChangedAction.Move && NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning)
        {
            return;
        }

        var currency = new SourceGroupReplacementCurrency(this);
        var oldIndex = FindLiveOccurrence(mutation.Previous.Identity);
        if (oldIndex < 0)
        {
            return;
        }

        _pendingSourceAppearanceRemoved = true;
        if (!RemoveGroupedSpecial(mutation.Previous.Item!, oldIndex, state.Version, state.LiveVersion) || !state.IsPublicationCurrent())
        {
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Move)
        {
            RestorePendingSpecialAppearance(state, mutation.Previous);
        }
        else if (!AdmitPendingSpecialReplacement(args, state))
        {
            return;
        }

        CompleteGroupedReplacementCurrency(state, currency);
    }

    /// <summary>Admits the ordinary replacement after removing its pending special appearance.</summary>
    /// <param name="args">The accepted replacement payload.</param>
    /// <param name="state">The guarded publication.</param>
    /// <returns>Whether admission remains current.</returns>
    private bool AdmitPendingSpecialReplacement(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var included = PassesFilter(entry.Item);
        if (!state.IsCurrent())
        {
            return false;
        }

        if (!included)
        {
            return true;
        }

        var backbone = UsesPendingLocalList
            ? CreatePendingSpecialLocalBackbone(args, state, entry)
            : CreatePendingSourceBackbone(state.Accepted, entry);
        return AdmitPendingSourceGroup(state, entry, backbone);
    }

    /// <summary>Retains native pending replacement's adjusted local slot independently of its source slot.</summary>
    /// <param name="args">The source replacement.</param>
    /// <param name="state">The original accepted ordinary list.</param>
    /// <param name="entry">The ordinary replacement occurrence.</param>
    /// <returns>The native local list after its adjusted replacement or insertion.</returns>
    private List<CollectionViewProjection.Entry> CreatePendingSpecialLocalBackbone(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, CollectionViewProjection.Entry entry)
    {
        var boundary = Comparer is null
            ? FindPendingFilteredBoundary(state, entry.Item, args.NewStartingIndex)
            : FindSortedSourceBoundary(state, entry.Item);
        const int oldIndex = 1;
        var target = boundary > oldIndex ? boundary - 1 : boundary;
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        if (target == oldIndex)
        {
            backbone[oldIndex] = entry;
            ReplaceSortedSourceSlot(state, entry, oldIndex, target, false);
            return backbone;
        }

        backbone.Insert(target, entry);
        if (state.Tree is { } tree)
        {
            _liveSortHandles.Add(entry.Identity, tree.Insert(target, entry));
        }

        return backbone;
    }

    /// <summary>Accepts a sorted pending replacement in the retained ordinary local list.</summary>
    /// <param name="state">The guarded publication.</param>
    /// <param name="entry">The new ordinary occurrence.</param>
    /// <returns>The accepted sorted backbone.</returns>
    private List<CollectionViewProjection.Entry> CreatePendingSortedReplacementBackbone(SortedSourceMoveState state, CollectionViewProjection.Entry entry)
    {
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        var boundary = FindSortedSourceBoundary(state, entry.Item);
        backbone.Insert(boundary, entry);
        if (state.Tree is { } tree)
        {
            _liveSortHandles.Add(entry.Identity, tree.Insert(boundary, entry));
        }

        return backbone;
    }

    /// <summary>Reinserts a leading pending special item with separate observable removal and addition.</summary>
    /// <param name="state">The guarded publication.</param>
    /// <param name="entry">The unchanged pending source occurrence.</param>
    private void RestorePendingSpecialAppearance(SortedSourceMoveState state, CollectionViewProjection.Entry entry)
    {
        var oldCount = _viewEntries.Count;
        var next = new List<CollectionViewProjection.Entry>(_viewEntries);
        next.Insert(1, entry);
        _pendingSourceAppearanceRemoved = false;
        _viewEntries = next;
        _viewItems = CollectionViewProjectionChange.CreateItemList(next);
        SetProjectionSilently(_viewItems);
        if (!_grouping.InsertLiveSpecialRootItem(1, entry.Item!, true, state.IsPublicationCurrent))
        {
            return;
        }

        PublishLiveGroupChange(entry.Item, true, new() { Index = 1, OldCount = oldCount });
    }

    /// <summary>Orders retained accepted occurrences by their updated source positions.</summary>
    /// <param name="accepted">The previously accepted ordinary occurrences.</param>
    /// <param name="addition">The optional newly admitted source occurrence.</param>
    /// <returns>The accepted source backbone without its pending special item.</returns>
    private List<CollectionViewProjection.Entry> CreatePendingSourceBackbone(IReadOnlyList<CollectionViewProjection.Entry> accepted, CollectionViewProjection.Entry? addition = null)
    {
        var identities = new HashSet<long>();
        foreach (var entry in accepted)
        {
            _ = identities.Add(entry.Identity);
        }

        if (addition is not null)
        {
            _ = identities.Add(addition.Identity);
        }

        var result = new List<CollectionViewProjection.Entry>();
        foreach (var entry in _projection.SourceEntries)
        {
            if (identities.Contains(entry.Identity))
            {
                result.Add(entry);
            }
        }

        return result;
    }

    /// <summary>Admits an ordinary replacement with native source comparison and special root bounds.</summary>
    /// <param name="state">The guarded publication.</param>
    /// <param name="entry">The replacement occurrence.</param>
    /// <param name="backbone">The accepted ordinary local list.</param>
    /// <returns>Whether all admission stages remained current.</returns>
    private bool AdmitPendingSourceGroup(SortedSourceMoveState state, CollectionViewProjection.Entry entry, List<CollectionViewProjection.Entry> backbone)
    {
        _grouping.AcceptSourceBackbone(backbone);
        _ = _unpublishedSourceGroupAdmissions.Add(entry.Identity);
        var plan = _grouping.PrepareLiveGrouping(entry, Culture);
        if (plan is null || !state.IsPublicationCurrent() || !_grouping.IsLivePlanCurrent(plan))
        {
            return false;
        }

        plan = ConfigurePendingSourceGroupPlan(plan, state, backbone);
        CollectionViewGrouping.SetSourceAdmissionState(plan, true);
        var publication = new LiveGroupPublication();
        if (!_grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishLiveGroupStage(entry, step, publication),
            backbone))
        {
            return false;
        }

        CollectionViewGrouping.SetSourceAdmissionState(plan, false);
        _ = _unpublishedSourceGroupAdmissions.Remove(entry.Identity);
        return true;
    }

    /// <summary>Assigns native local-list comparison and transaction-based root search bounds.</summary>
    /// <param name="plan">The prepared admission.</param>
    /// <param name="state">The owning source publication.</param>
    /// <param name="backbone">The retained accepted ordinary list.</param>
    /// <returns>The configured native admission plan.</returns>
    private CollectionViewGrouping.LiveGroupingPlan ConfigurePendingSourceGroupPlan(
        CollectionViewGrouping.LiveGroupingPlan plan,
        SortedSourceMoveState state,
        List<CollectionViewProjection.Entry> backbone)
    {
        var comparer = new PendingSourceGroupComparer(this, state, Comparer is null && Filter is null ? _projection.SourceEntries : backbone);
        return plan with
        {
            SourceComparison = comparer.Compare,
            SourceComparisonReset = comparer.Reset,
            SourceRootLowSkip = _pendingSourceAppearanceRemoved && NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning ? 1 : 0,
            SourceRootHighSkip = _pendingSourceAppearanceRemoved && NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtBeginning ? 1 : 0,
        };
    }

    /// <summary>Implements the native resetting source cursor used separately for each group insertion scan.</summary>
    /// <param name="view">The owning view.</param>
    /// <param name="state">The guarded source publication.</param>
    /// <param name="source">The native comparison list.</param>
    private sealed class PendingSourceGroupComparer(ListCollectionView view, SortedSourceMoveState state, IReadOnlyList<CollectionViewProjection.Entry> source)
    {
        /// <summary>The monotone source cursor for one seed or leaf insertion search.</summary>
        private int _index;

        /// <summary>Restarts the native scan for a new seed or leaf insertion search.</summary>
        internal void Reset() => _index = 0;

        /// <summary>Compares sorted keys or advances the native source cursor to the first equal payload.</summary>
        /// <param name="left">The admitted occurrence.</param>
        /// <param name="right">The reached seed or leaf.</param>
        /// <returns>The native insertion comparison.</returns>
        internal int Compare(CollectionViewProjection.Entry left, CollectionViewProjection.Entry right)
        {
            if (view.Comparer is not null)
            {
                return state.CompareSourceGroupEntries(left, right);
            }

            if (Equal(left.Item, right.Item))
            {
                return 0;
            }

            for (; _index < source.Count; _index++)
            {
                if (Equal(left.Item, source[_index].Item))
                {
                    return -1;
                }

                if (Equal(right.Item, source[_index].Item))
                {
                    return 1;
                }
            }

            return 1;
        }

        /// <summary>Guards native application equality against source and configuration reentrancy.</summary>
        /// <param name="left">The first payload.</param>
        /// <param name="right">The second payload.</param>
        /// <returns>Whether the payloads compare equal.</returns>
        private bool Equal(object? left, object? right)
        {
            if (!state.IsPublicationCurrent())
            {
                throw state.Interruption;
            }

            var equal = ItemsEqual(left, right);
            return state.IsPublicationCurrent() ? equal : throw state.Interruption;
        }
    }

    /// <summary>Captures a positioned mutation before its source occurrence is retired.</summary>
    /// <param name="Previous">The original source occurrence.</param>
    /// <param name="IsPending">Whether it is the pending transaction occurrence.</param>
    /// <param name="IsReplacement">Whether the mutation replaces rather than moves.</param>
    /// <param name="SourceIndex">The previous positioned source rank.</param>
    private sealed record PendingSourceMutation(CollectionViewProjection.Entry Previous, bool IsPending, bool IsReplacement, int SourceIndex = -1)
    {
        /// <summary>Gets whether native retains an add transaction whose source occurrence is replaced.</summary>
        internal bool IsPendingReplacement => IsPending && IsReplacement;
    }
}
