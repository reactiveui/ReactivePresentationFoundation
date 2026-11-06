// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Retains native slots and notification currency during sorted source replacement.</summary>
public partial class ListCollectionView
{
    /// <summary>The smallest number of equal references with a registration ordering distinction.</summary>
    private const int MinimumDuplicateRegistrationCount = 2;

    /// <summary>Records whether slot replacement changed native observation registration order.</summary>
    private bool _liveSortHasReplacements;

    /// <summary>Records whether a representative source type has established native AddNew capability.</summary>
    private bool _isItemConstructorValid;

    /// <summary>The constructor discovered for the first available item type, including a missing constructor.</summary>
    private System.Reflection.ConstructorInfo? _itemConstructor;

    /// <summary>Restores duplicate notification registration order after native slot replacement.</summary>
    /// <param name="identities">The dirty occurrence identities.</param>
    /// <param name="first">The first occurrence of the current dirty reference.</param>
    private void SortLiveDuplicateRegistrations(List<long> identities, int first)
    {
        if (!_liveSortHasReplacements || identities.Count - first < MinimumDuplicateRegistrationCount)
        {
            return;
        }

        identities.Sort(first, identities.Count - first, Comparer<long>.Create((left, right) => _liveSortHandles[left].Identity.CompareTo(_liveSortHandles[right].Identity)));
    }

    /// <summary>Preserves native grouping observer registration order after source slot replacement.</summary>
    /// <param name="entries">The accepted grouping debt for one changed reference.</param>
    /// <returns>The debt ordered by retained native observation registration.</returns>
    private IReadOnlyList<CollectionViewProjection.Entry> OrderLiveGroupRegistrations(IReadOnlyList<CollectionViewProjection.Entry> entries)
    {
        if (!_liveSortHasReplacements || entries.Count < MinimumDuplicateRegistrationCount)
        {
            return entries;
        }

        foreach (var entry in entries)
        {
            if (!_liveSortHandles.ContainsKey(entry.Identity))
            {
                return entries;
            }
        }

        var ordered = new List<CollectionViewProjection.Entry>(entries);
        ordered.Sort((left, right) => _liveSortHandles[left.Identity].Identity.CompareTo(_liveSortHandles[right.Identity].Identity));
        return ordered;
    }

    /// <summary>Processes a replacement against the retained local list before generic projection reconciliation.</summary>
    /// <param name="args">The accepted source notification.</param>
    /// <param name="version">Its source generation.</param>
    /// <param name="retainedOccurrence">The replaced occurrence when an outer reset retains the old list.</param>
    /// <returns>Whether the native sorted replacement path handled this notification.</returns>
    private bool TryPublishSortedSourceReplace(NotifyCollectionChangedEventArgs args, long version, CollectionViewProjection.Entry? retainedOccurrence = null)
    {
        if (!CanPublishSortedSourceReplace(args, retainedOccurrence))
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            PrepareSortedReplacementPublication(state, retainedOccurrence is not null && UsesUngroupedLiveFilter);
            if (!state.IsCurrent())
            {
                return true;
            }

            if (retainedOccurrence is null)
            {
                PublishSortedSourceReplace(args, state);
            }
            else
            {
                PublishRetainedSortedSourceReplace(args, state, retainedOccurrence);
            }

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

    /// <summary>Determines whether a replacement can use the retained live list.</summary>
    /// <param name="args">The source notification.</param>
    /// <param name="retainedOccurrence">The old occurrence, if retained during reset.</param>
    /// <returns>Whether the replacement can be published by this path.</returns>
    private bool CanPublishSortedSourceReplace(NotifyCollectionChangedEventArgs args, CollectionViewProjection.Entry? retainedOccurrence) =>
        args.Action == NotifyCollectionChangedAction.Replace && args.NewItems?.Count == 1 && args.OldItems?.Count == 1 &&
        (Comparer is not null || (retainedOccurrence is not null && UsesUngroupedLiveFilter));

    /// <summary>Replaces an ordinary occurrence while an outer reset retains its former live list.</summary>
    /// <param name="args">The accepted replacement notification.</param>
    /// <param name="state">The original retained list.</param>
    /// <param name="occurrence">The positioned occurrence removed from the source.</param>
    private void PublishRetainedSortedSourceReplace(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, CollectionViewProjection.Entry occurrence)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        var included = PassesFilter(entry.Item);
        if (!state.IsCurrent())
        {
            return;
        }

        var boundary = included ? FindPendingRetainedAdditionBoundary(state, entry.Item, args.NewStartingIndex, true) : -1;
        if (!state.IsCurrent())
        {
            return;
        }

        var oldIndex = FindSortedSourceOccurrence(state, occurrence.Item);
        if (oldIndex < 0 || !included)
        {
            PublishRetainedSortedSourceMembershipChange(args, state, occurrence, entry, boundary);
            return;
        }

        var target = boundary > oldIndex ? boundary - 1 : boundary;
        if (Comparer is null)
        {
            target = oldIndex;
        }

        var same = ItemsEqual(occurrence.Item, entry.Item);
        if (!state.IsCurrent())
        {
            return;
        }

        MoveRetainedReplacementSlot(state, oldIndex, target);
        ObserveLiveResetReplacement(state, occurrence, entry);
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        PublishIncludedSortedSourceReplacement(args, state, oldIndex, target, same, true);
    }

    /// <summary>Exposes the old item in its destination while the native tree's slot is reconstructed.</summary>
    /// <param name="state">The original retained list.</param>
    /// <param name="oldIndex">The original accepted rank.</param>
    /// <param name="target">The destination accepted rank.</param>
    private void MoveRetainedReplacementSlot(SortedSourceMoveState state, int oldIndex, int target)
    {
        if (oldIndex == target)
        {
            return;
        }

        state.Tree?.Move(oldIndex, target);
        var offset = LiveSortOffset;
        var interim = new List<CollectionViewProjection.Entry>(state.Entries);
        interim.RemoveAt(oldIndex + offset);
        interim.Insert(target + offset, state.Accepted[oldIndex]);
        InstallPendingEntries(interim);
    }

    /// <summary>Publishes a retained replacement with an old or new occurrence outside the admitted list.</summary>
    /// <param name="args">The accepted replacement notification.</param>
    /// <param name="state">The original retained list.</param>
    /// <param name="occurrence">The replaced source occurrence.</param>
    /// <param name="entry">The new source occurrence.</param>
    /// <param name="boundary">The admitted boundary, or minus one when the new item fails filtering.</param>
    private void PublishRetainedSortedSourceMembershipChange(
        NotifyCollectionChangedEventArgs args,
        SortedSourceMoveState state,
        CollectionViewProjection.Entry occurrence,
        CollectionViewProjection.Entry entry,
        int boundary)
    {
        if (boundary < 0)
        {
            ObserveLiveResetAddition(entry);
            if (state.IsPublicationCurrent())
            {
                PublishLiveResetSourceRemoval(occurrence, state.Version);
            }

            return;
        }

        ObserveLiveResetReplacement(state, occurrence, entry);
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        PublishSortedSourceMoveAddition(args, state, boundary);
    }

    /// <summary>Transfers old-list observation ownership before publishing replacement notifications.</summary>
    /// <param name="state">The retained source generation.</param>
    /// <param name="occurrence">The replaced source occurrence.</param>
    /// <param name="entry">The new source occurrence.</param>
    private void ObserveLiveResetReplacement(SortedSourceMoveState state, CollectionViewProjection.Entry occurrence, CollectionViewProjection.Entry entry)
    {
        if (ReferenceEquals(occurrence.Item, entry.Item))
        {
            ObserveLiveResetAddition(entry);
        }

        RetireLiveResetRemoval(occurrence);
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        ObserveLiveResetAddition(entry);
    }

    /// <summary>Publishes native source capability invalidation before grouped replacement callbacks.</summary>
    /// <param name="state">The captured grouped publication state.</param>
    /// <param name="retainsFilterList">Whether a pending reset retains the former filtered list.</param>
    private void PrepareSortedReplacementPublication(SortedSourceMoveState state, bool retainsFilterList)
    {
        if ((!state.IsGrouped && !retainsFilterList) || _sourceCapabilityNotified || _isItemConstructorValid)
        {
            return;
        }

        OnPropertyChanged(new(nameof(CanAddNew)));
    }

    /// <summary>Completes filtering, equality and comparison callbacks before altering accepted slots.</summary>
    /// <param name="args">The accepted source replacement.</param>
    /// <param name="state">Its guarded original local list.</param>
    private void PublishSortedSourceReplace(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state)
    {
        var item = args.NewItems![0];
        var included = PassesFilter(item);
        if (!state.IsCurrent())
        {
            return;
        }

        var boundary = included ? FindSortedSourceBoundary(state, item) : -1;
        var oldIndex = FindSortedSourceOccurrence(state, args.OldItems![0]);
        if (oldIndex < 0)
        {
            if (included)
            {
                PublishSortedSourceMoveAddition(args, state, boundary);
            }

            return;
        }

        if (!included)
        {
            PublishSortedSourceMoveRemoval(state, oldIndex);
            return;
        }

        var target = boundary > oldIndex ? boundary - 1 : boundary;
        var same = ItemsEqual(args.OldItems![0], item);
        if (!state.IsCurrent())
        {
            return;
        }

        PublishIncludedSortedSourceReplacement(args, state, oldIndex, target, same);
    }

    /// <summary>Publishes a comparison-complete accepted source replacement using the appropriate group path.</summary>
    /// <param name="args">The source payloads.</param>
    /// <param name="state">The original accepted list and generations.</param>
    /// <param name="oldIndex">The original accepted rank.</param>
    /// <param name="target">The destination accepted rank.</param>
    /// <param name="same">Whether native equality identifies a simple move.</param>
    /// <param name="alreadyMoved">Whether the old slot was exposed at the destination during observer callbacks.</param>
    private void PublishIncludedSortedSourceReplacement(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, int oldIndex, int target, bool same, bool alreadyMoved = false)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        if (state.IsGrouped)
        {
            PublishGroupedSortedSourceReplace(state, entry, oldIndex, target, same);
            return;
        }

        var next = new List<CollectionViewProjection.Entry>(state.Entries);
        next.RemoveAt(oldIndex + LiveSortOffset);
        next.Insert(target + LiveSortOffset, entry);
        ReplaceSortedSourceSlot(state, entry, oldIndex, target, same, alreadyMoved);
        RebindRetainedSourceDuplicate(state, oldIndex, next);
        PublishSortedReplacement(state, next, args, oldIndex + LiveSortOffset, target + LiveSortOffset, same);
    }

    /// <summary>Transfers the surviving duplicate's source ownership after native first-equal replacement.</summary>
    /// <param name="state">The original native accepted list.</param>
    /// <param name="oldIndex">The first native-equal occurrence that was replaced.</param>
    /// <param name="next">The final accepted or decorated list to rebind.</param>
    private void RebindRetainedSourceDuplicate(SortedSourceMoveState state, int oldIndex, List<CollectionViewProjection.Entry> next)
    {
        var displaced = state.Accepted[oldIndex];
        var sourceIndex = FindSourceOccurrence(displaced.Identity);
        if (sourceIndex == int.MaxValue)
        {
            return;
        }

        foreach (var candidate in state.Accepted)
        {
            if (candidate.Identity != displaced.Identity && ReferenceEquals(candidate.Item, displaced.Item)
                && FindSourceOccurrence(candidate.Identity) == int.MaxValue)
            {
                RebindRetainedSourceIdentity(state, candidate.Identity, _projection.SourceEntries[sourceIndex], next);
                return;
            }
        }
    }

    /// <summary>Rebinds a source alias without changing the retained native slot or observation registration.</summary>
    /// <param name="state">The retained native tree and grouping mode.</param>
    /// <param name="identity">The source identity retired by the actual positioned replacement.</param>
    /// <param name="entry">The surviving source identity displaced from the first equal native slot.</param>
    /// <param name="next">The prepared accepted list.</param>
    private void RebindRetainedSourceIdentity(SortedSourceMoveState state, long identity, CollectionViewProjection.Entry entry, List<CollectionViewProjection.Entry> next)
    {
        if (state.Tree is { } tree && _liveSortHandles.Remove(identity, out var handle))
        {
            tree.RebindAt(tree.IndexOf(handle), entry);
            _liveSortHandles.Add(entry.Identity, handle);
        }

        for (var index = 0; index < next.Count; index++)
        {
            if (next[index].Identity == identity)
            {
                next[index] = entry;
            }
        }

        if (!state.IsGrouped)
        {
            return;
        }

        _grouping.RebindSourceOccurrence(identity, entry);
    }

    /// <summary>Moves once and overwrites only the slots that native replacement reconstructs.</summary>
    /// <param name="state">The comparison-complete original list.</param>
    /// <param name="entry">The new source occurrence identity.</param>
    /// <param name="oldIndex">The old accepted rank.</param>
    /// <param name="target">The accepted destination rank.</param>
    /// <param name="same">Whether native equality treats this as a simple move.</param>
    /// <param name="alreadyMoved">Whether the tree already holds the old slot at the destination.</param>
    private void ReplaceSortedSourceSlot(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int oldIndex, int target, bool same, bool alreadyMoved = false)
    {
        if (state.Tree is not { } tree)
        {
            return;
        }

        _ = _liveSortHandles.Remove(state.Accepted[oldIndex].Identity);
        if (oldIndex != target && !alreadyMoved)
        {
            tree.Move(oldIndex, target);
        }

        if (oldIndex != target && same)
        {
            tree.RebindAt(target, entry);
            _liveSortHandles.Add(entry.Identity, tree[target]);
            return;
        }

        _liveSortHandles.Add(entry.Identity, tree.ReplaceAt(target, entry));
        _liveSortHasReplacements = true;
    }

    /// <summary>Publishes replacement events against the already-final local list.</summary>
    /// <param name="state">The accepted replacement generation.</param>
    /// <param name="next">The final decorated local list.</param>
    /// <param name="args">The source payloads.</param>
    /// <param name="oldIndex">The old decorated rank.</param>
    /// <param name="target">The final decorated rank.</param>
    /// <param name="same">Whether this is a native simple move.</param>
    private void PublishSortedReplacement(
        SortedSourceMoveState state,
        List<CollectionViewProjection.Entry> next,
        NotifyCollectionChangedEventArgs args,
        int oldIndex,
        int target,
        bool same)
    {
        if (oldIndex == target)
        {
            PublishSortedSlotReplacement(state, next, args, target);
            return;
        }

        var previousItem = CurrentItem;
        var previousPosition = CurrentPosition;
        var position = FindSortedMoveCurrencyPosition(oldIndex, target);
        SetCurrent(previousPosition == oldIndex ? next[target].Item : previousItem, position, next.Count);
        NotifyCollectionChangedEventArgs change = same
            ? new(NotifyCollectionChangedAction.Move, args.OldItems![0], target, oldIndex)
            : new(NotifyCollectionChangedAction.Remove, args.OldItems![0], oldIndex);
        PublishEntries(state.Entries, next, change, preserveCurrency: true);
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        if (!same)
        {
            OnCollectionChanged(new(NotifyCollectionChangedAction.Add, args.NewItems![0], target));
        }

        PublishSortedReplacementCurrency(state, previousItem, previousPosition);
    }

    /// <summary>Raises Replace with old currency, then moves currency off the replaced element.</summary>
    /// <param name="state">The guarded source generation.</param>
    /// <param name="next">The final decorated list.</param>
    /// <param name="args">The source payloads.</param>
    /// <param name="index">The replaced decorated rank.</param>
    private void PublishSortedSlotReplacement(SortedSourceMoveState state, List<CollectionViewProjection.Entry> next, NotifyCollectionChangedEventArgs args, int index)
    {
        var previousItem = CurrentItem;
        var previousPosition = CurrentPosition;
        PublishEntries(state.Entries, next, new(NotifyCollectionChangedAction.Replace, args.NewItems![0], args.OldItems![0], index), preserveCurrency: true);
        if (!state.IsPublicationCurrent() || CurrentPosition != index)
        {
            return;
        }

        OnCurrentChanging();
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        SetCurrent(GetItemAt(index), index, next.Count);
        OnCurrentChanged();
        PublishSortedReplacementCurrency(state, previousItem, previousPosition);
    }

    /// <summary>Completes scalar currency notifications after native collection and currency events.</summary>
    /// <param name="state">The accepted source generation.</param>
    /// <param name="item">The previous current item.</param>
    /// <param name="position">The previous current position.</param>
    private void PublishSortedReplacementCurrency(SortedSourceMoveState state, object? item, int position)
    {
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        if (position != CurrentPosition)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (!state.IsPublicationCurrent() || ReferenceEquals(item, CurrentItem))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }
}
