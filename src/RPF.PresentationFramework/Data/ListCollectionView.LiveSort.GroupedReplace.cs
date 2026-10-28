// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Publishes native grouped source replacement as retained moves or exhaustive removal and admission.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains native deleted-current debt until the next enclosing sorted publication repairs it.</summary>
    private bool _groupCurrentElementWasRemoved;

    /// <summary>Retains native removed-current debt after the corresponding grouped view removal is reached.</summary>
    /// <param name="added">Whether the group event adds an appearance.</param>
    /// <param name="index">The event's flattened rank.</param>
    /// <param name="position">The current rank before currency adjustment.</param>
    private void RecordGroupedCurrentRemoval(bool added, int index, int position) =>
        _groupCurrentElementWasRemoved |= !added && index == position;

    /// <summary>Mutates the accepted native slot before changing public group appearances.</summary>
    /// <param name="state">The comparison-complete source generation.</param>
    /// <param name="entry">The replacement source occurrence.</param>
    /// <param name="oldIndex">The original accepted rank.</param>
    /// <param name="target">The destination accepted rank.</param>
    /// <param name="same">Whether native equality identifies a simple item move.</param>
    private void PublishGroupedSortedSourceReplace(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int oldIndex, int target, bool same)
    {
        var previous = state.Accepted[oldIndex];
        var publication = new SourceGroupReplacementCurrency(this);
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        backbone.RemoveAt(oldIndex);
        backbone.Insert(target, entry);
        ReplaceSortedSourceSlot(state, entry, oldIndex, target, same);
        if (same && oldIndex != target)
        {
            _grouping.RebindSourceOccurrence(previous.Identity, entry);
            RebindRetainedSourceDuplicate(state, oldIndex, backbone);
            if (_grouping.ApplyLiveSorting(entry, backbone, oldIndex, target, state.IsPublicationCurrent, step => PublishLiveGroupSortStage(entry, step)))
            {
                CompleteGroupedReplacementCurrency(state, publication);
            }

            return;
        }

        RebindRetainedSourceDuplicate(state, oldIndex, backbone);
        _grouping.AcceptSourceBackbone(backbone);
        _ = _unpublishedSourceGroupAdmissions.Add(entry.Identity);
        if (!RemoveReplacedSourceGroups(state, previous, backbone)
            || !AdmitReplacementSourceGroups(state, entry, backbone))
        {
            return;
        }

        CompleteGroupedReplacementCurrency(state, publication);
    }

    /// <summary>Removes the first equal appearance in every reached leaf, in native reverse subgroup order.</summary>
    /// <param name="state">The accepted source generation.</param>
    /// <param name="previous">The old native local occurrence.</param>
    /// <param name="backbone">The already accepted replacement list.</param>
    /// <returns>Whether every removal remained authoritative.</returns>
    private bool RemoveReplacedSourceGroups(
        SortedSourceMoveState state,
        CollectionViewProjection.Entry previous,
        List<CollectionViewProjection.Entry> backbone)
    {
        var plan = _grouping.PrepareSourceRemoval(previous, state.IsPublicationCurrent);
        var stage = new LiveGroupPublication();
        return plan is not null && _grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishLiveGroupStage(previous, step, stage),
            backbone);
    }

    /// <summary>Admits fresh appearances using native sorted group comparisons rather than accepted equal-key rank.</summary>
    /// <param name="state">The accepted source generation.</param>
    /// <param name="entry">The newly accepted source occurrence.</param>
    /// <param name="backbone">The final native local list.</param>
    /// <returns>Whether all grouping callbacks and publications completed.</returns>
    private bool AdmitReplacementSourceGroups(
        SortedSourceMoveState state,
        CollectionViewProjection.Entry entry,
        List<CollectionViewProjection.Entry> backbone)
    {
        var plan = _grouping.PrepareLiveGrouping(entry, Culture);
        if (plan is null || !state.IsPublicationCurrent() || !_grouping.IsLivePlanCurrent(plan))
        {
            return false;
        }

        plan = plan with { SourceComparison = state.CompareSourceGroupEntries };
        CollectionViewGrouping.SetSourceAdmissionState(plan, true);
        var stage = new LiveGroupPublication();
        if (!_grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishLiveGroupStage(entry, step, stage),
            backbone))
        {
            return false;
        }

        CollectionViewGrouping.SetSourceAdmissionState(plan, false);
        _ = _unpublishedSourceGroupAdmissions.Remove(entry.Identity);
        return true;
    }

    /// <summary>Repairs deleted-current currency only after replacement admission has finished.</summary>
    /// <param name="state">The source generation that owns the repair.</param>
    /// <param name="publication">The original currency and removed-current flag.</param>
    private void CompleteGroupedReplacementCurrency(SortedSourceMoveState state, SourceGroupReplacementCurrency publication)
    {
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        var beforeRepair = new SourceGroupReplacementCurrency(this);
        if (!_groupCurrentElementWasRemoved)
        {
            PublishGroupedReplacementCurrencyChanges(state, publication, beforeRepair);
            return;
        }

        _groupCurrentElementWasRemoved = false;
        var position = Math.Min(publication.Position, Count - 1);
        OnCurrentChanging();
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        SetCurrent(position >= 0 ? GetItemAt(position) : null, position, Count);
        OnCurrentChanged();
        if (!state.IsPublicationCurrent())
        {
            return;
        }

        PublishGroupedReplacementCurrencyChanges(state, publication, beforeRepair);
    }

    /// <summary>Publishes native scalar changes caused either by group events or the final deleted-current repair.</summary>
    /// <param name="state">The owning source and configuration generations.</param>
    /// <param name="original">Currency before the enclosing sorted publication.</param>
    /// <param name="beforeRepair">Currency immediately before deleted-current repair.</param>
    private void PublishGroupedReplacementCurrencyChanges(SortedSourceMoveState state, SourceGroupReplacementCurrency original, SourceGroupReplacementCurrency beforeRepair)
    {
        if (original.After != beforeRepair.After || beforeRepair.After != IsCurrentAfterLast)
        {
            OnPropertyChanged(new(nameof(IsCurrentAfterLast)));
        }

        if (!state.IsPublicationCurrent())
        {
            return;
        }

        if (original.Before != beforeRepair.Before || beforeRepair.Before != IsCurrentBeforeFirst)
        {
            OnPropertyChanged(new(nameof(IsCurrentBeforeFirst)));
        }

        if (!state.IsPublicationCurrent())
        {
            return;
        }

        PublishGroupedReplacementCurrentChanges(state, original, beforeRepair);
    }

    /// <summary>Publishes numeric and item changes across native group mutation and current-item repair.</summary>
    /// <param name="state">The owning source and configuration generations.</param>
    /// <param name="original">Currency before the enclosing sorted publication.</param>
    /// <param name="beforeRepair">Currency immediately before deleted-current repair.</param>
    private void PublishGroupedReplacementCurrentChanges(SortedSourceMoveState state, SourceGroupReplacementCurrency original, SourceGroupReplacementCurrency beforeRepair)
    {
        if (original.Position != beforeRepair.Position || beforeRepair.Position != CurrentPosition)
        {
            OnPropertyChanged(new(nameof(CurrentPosition)));
        }

        if (!state.IsPublicationCurrent() || (ReferenceEquals(original.Item, beforeRepair.Item) && ReferenceEquals(beforeRepair.Item, CurrentItem)))
        {
            return;
        }

        OnPropertyChanged(new(nameof(CurrentItem)));
    }

    /// <summary>Retains original grouped replacement currency across all removal and admission appearances.</summary>
    /// <param name="view">The receiving view before group mutation.</param>
    private sealed class SourceGroupReplacementCurrency(ListCollectionView view)
    {
        /// <summary>Gets the original current item.</summary>
        internal object? Item { get; } = view.CurrentItem;

        /// <summary>Gets the original flattened position.</summary>
        internal int Position { get; } = view.CurrentPosition;

        /// <summary>Gets the original before-first flag.</summary>
        internal bool Before { get; } = view.IsCurrentBeforeFirst;

        /// <summary>Gets the original after-last flag.</summary>
        internal bool After { get; } = view.IsCurrentAfterLast;
    }
}
