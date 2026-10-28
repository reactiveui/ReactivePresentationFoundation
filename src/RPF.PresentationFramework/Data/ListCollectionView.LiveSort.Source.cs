// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Applies sorted source moves to retained accepted occurrences and native block history.</summary>
public partial class ListCollectionView
{
    /// <summary>Retains accepted source admissions whose grouping callback did not finish publishing appearances.</summary>
    private readonly HashSet<long> _unpublishedSourceGroupAdmissions = [];

    /// <summary>Finds the first accepted equal occurrence, as the native local-list IndexOf does.</summary>
    /// <param name="state">The guarded source move state.</param>
    /// <param name="item">The source move item.</param>
    /// <returns>The first matching accepted index, or minus one.</returns>
    private static int FindSortedSourceOccurrence(SortedSourceMoveState state, object? item)
    {
        for (var index = 0; index < state.Accepted.Count; index++)
        {
            var equal = ItemsEqual(state.Accepted[index].Item, item);
            if (!state.IsCurrent())
            {
                throw state.Interruption;
            }

            if (equal)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Uses native live-tree search or the ordinary local-array binary search.</summary>
    /// <param name="state">The guarded source move state.</param>
    /// <param name="item">The prospective moved occurrence.</param>
    /// <returns>The pre-removal insertion boundary.</returns>
    private static int FindSortedSourceBoundary(SortedSourceMoveState state, object? item)
    {
        CollectionViewProjection.Entry probe = new(0, item);
        if (state.Tree is { } tree)
        {
            return tree.FindInsertionIndex(probe, state.CompareEntries);
        }

        var boundary = state.Accepted.BinarySearch(probe, Comparer<CollectionViewProjection.Entry>.Create(state.CompareEntries));
        return boundary < 0 ? ~boundary : boundary;
    }

    /// <summary>Retains failed source grouping history through incremental updates, until a local-list rebuild.</summary>
    /// <param name="preserve">Whether the native local-list history survives this projection.</param>
    private void PrepareSourceGroupAdmissions(bool preserve)
    {
        if (!preserve)
        {
            _unpublishedSourceGroupAdmissions.Clear();
            return;
        }

        _ = _unpublishedSourceGroupAdmissions.RemoveWhere(IsSourceGroupAdmissionRemoved);
    }

    /// <summary>Checks whether a failed admission's source occurrence has been removed.</summary>
    /// <param name="identity">The accepted occurrence identity.</param>
    /// <returns>Whether its failed admission can be retired.</returns>
    private bool IsSourceGroupAdmissionRemoved(long identity) => FindSourceOccurrence(identity) == int.MaxValue;

    /// <summary>Processes one sorted source move without re-sorting unrelated keys.</summary>
    /// <param name="args">The already accepted source notification.</param>
    /// <param name="version">The accepted source generation.</param>
    /// <returns>Whether this move was handled, including abandoned stale proposals.</returns>
    private bool TryPublishSortedSourceMove(NotifyCollectionChangedEventArgs args, long version)
    {
        if (args.Action != NotifyCollectionChangedAction.Move || Comparer is null || args.NewItems?.Count != 1 || IsAddingNew)
        {
            return false;
        }

        var state = new SortedSourceMoveState(this, version);
        try
        {
            PublishSortedSourceMove(args, state);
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

    /// <summary>Completes source-move callbacks before changing accepted native slots.</summary>
    /// <param name="args">The accepted single-occurrence source move.</param>
    /// <param name="state">Its original accepted order and generation guard.</param>
    private void PublishSortedSourceMove(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state)
    {
        var item = args.NewItems![0];
        var included = PassesFilter(item);
        if (!state.IsCurrent())
        {
            return;
        }

        var boundary = included ? FindSortedSourceBoundary(state, item) : -1;
        var oldIndex = FindSortedSourceOccurrence(state, item);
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
        if (target == oldIndex)
        {
            return;
        }

        if (state.IsGrouped)
        {
            PublishGroupedSortedSourceMove(state, item, oldIndex, target);
            return;
        }

        var offset = LiveSortOffset;
        var next = new List<CollectionViewProjection.Entry>(state.Entries);
        var entry = next[oldIndex + offset];
        next.RemoveAt(oldIndex + offset);
        next.Insert(target + offset, entry);
        state.Tree?.Move(oldIndex, target);
        PublishSortedMoveEntries(state.Entries, next, new(NotifyCollectionChangedAction.Move, item, target + offset, oldIndex + offset), state.Version);
    }

    /// <summary>Removes the first native-equal accepted occurrence when the moved item now fails filtering.</summary>
    /// <param name="state">The comparison-complete source move state.</param>
    /// <param name="index">The accepted occurrence's original rank.</param>
    private void PublishSortedSourceMoveRemoval(SortedSourceMoveState state, int index)
    {
        _ = state.IsGrouped
            ? ApplyLiveGroupedFilterOccurrence(state.Accepted[index], false, state.Version, state.LiveVersion)
            : ApplyLiveFilterOccurrence(state.Accepted[index], false, state.Version, state.LiveVersion);
    }

    /// <summary>Moves retained group appearances while leaving native grouped currency untouched.</summary>
    /// <param name="state">The comparison-complete source move state.</param>
    /// <param name="item">The source move notification payload.</param>
    /// <param name="oldIndex">The old accepted backbone rank.</param>
    /// <param name="newIndex">The final accepted backbone rank.</param>
    private void PublishGroupedSortedSourceMove(SortedSourceMoveState state, object? item, int oldIndex, int newIndex)
    {
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        var entry = backbone[oldIndex];
        backbone.RemoveAt(oldIndex);
        backbone.Insert(newIndex, entry);
        state.Tree?.Move(oldIndex, newIndex);
        CollectionViewProjection.Entry publication = new(entry.Identity, item);
        var currency = new SourceGroupReplacementCurrency(this);
        if (!_grouping.ApplyLiveSorting(
            entry,
            backbone,
            oldIndex,
            newIndex,
            state.IsPublicationCurrent,
            step => PublishLiveGroupSortStage(publication, step)))
        {
            return;
        }

        CompleteGroupedReplacementCurrency(state, currency);
    }

    /// <summary>Admits a source-moved occurrence whose filter membership changed to accepted.</summary>
    /// <param name="args">The accepted source move.</param>
    /// <param name="state">The comparison-complete source move state.</param>
    /// <param name="boundary">Its native insertion boundary.</param>
    private void PublishSortedSourceMoveAddition(NotifyCollectionChangedEventArgs args, SortedSourceMoveState state, int boundary)
    {
        var entry = _projection.SourceEntries[args.NewStartingIndex];
        if (state.Tree is { } tree)
        {
            _liveSortHandles.Add(entry.Identity, tree.Insert(boundary, entry));
        }

        if (state.IsGrouped)
        {
            PublishGroupedSourceMoveAdmission(state, entry, boundary);
            return;
        }

        var next = new List<CollectionViewProjection.Entry>(state.Entries);
        var index = boundary + LiveSortOffset;
        next.Insert(index, entry);
        PublishEntries(state.Entries, next, new(NotifyCollectionChangedAction.Add, entry.Item, index));
    }

    /// <summary>Separates accepted private membership from callback-dependent public grouping admission.</summary>
    /// <param name="state">The comparison-complete source move state.</param>
    /// <param name="entry">The newly accepted source occurrence.</param>
    /// <param name="boundary">Its accepted native insertion rank.</param>
    /// <param name="useSortedComparison">Whether native source admission orders equal keys using the active comparer.</param>
    private void PublishGroupedSourceMoveAdmission(SortedSourceMoveState state, CollectionViewProjection.Entry entry, int boundary, bool useSortedComparison = false)
    {
        var backbone = new List<CollectionViewProjection.Entry>(state.Accepted);
        backbone.Insert(boundary, entry);
        _grouping.AcceptSourceBackbone(backbone);
        _ = _unpublishedSourceGroupAdmissions.Add(entry.Identity);
        var plan = _grouping.PrepareLiveGrouping(entry, Culture);
        if (plan is null || !state.IsPublicationCurrent() || !_grouping.IsLivePlanCurrent(plan))
        {
            return;
        }

        if (useSortedComparison)
        {
            plan = plan with { SourceComparison = state.CompareSourceGroupEntries };
        }

        var publication = new LiveGroupPublication();
        CollectionViewGrouping.SetSourceAdmissionState(plan, true);
        if (!_grouping.ApplyLiveGrouping(
            plan,
            backbone,
            Culture,
            state.IsPublicationCurrent,
            step => PublishLiveGroupStage(entry, step, publication),
            backbone))
        {
            return;
        }

        CollectionViewGrouping.SetSourceAdmissionState(plan, false);
        _ = _unpublishedSourceGroupAdmissions.Remove(entry.Identity);
    }

    /// <summary>Captures a source move without retaining native fingers across application callbacks.</summary>
    private sealed class SortedSourceMoveState
    {
        /// <summary>The receiving view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The shaping configuration generation.</summary>
        private readonly long _configurationVersion;

        /// <summary>Initializes a new instance of the <see cref="SortedSourceMoveState"/> class.</summary>
        /// <param name="view">The receiving view.</param>
        /// <param name="version">The accepted source generation.</param>
        internal SortedSourceMoveState(ListCollectionView view, long version)
        {
            _view = view;
            Version = version;
            LiveVersion = view._liveVersion;
            _configurationVersion = view._liveConfigurationVersion;
            Tree = view._liveSortTree;
            Entries = new(view._viewEntries);
            IsGrouped = view.Groups is not null;
            foreach (var entry in IsGrouped ? view._grouping.Backbone : Entries)
            {
                if (view.IsLiveSortable(entry))
                {
                    Accepted.Add(entry);
                }
            }
        }

        /// <summary>Gets the source generation.</summary>
        internal long Version { get; }

        /// <summary>Gets the live property generation.</summary>
        internal long LiveVersion { get; }

        /// <summary>Gets whether accepted occurrences have retained grouped appearances.</summary>
        internal bool IsGrouped { get; }

        /// <summary>Gets the native tree, or null for the ordinary local array.</summary>
        internal CollectionViewLiveSortTree<CollectionViewProjection.Entry>? Tree { get; }

        /// <summary>Gets the original decorated order.</summary>
        internal List<CollectionViewProjection.Entry> Entries { get; }

        /// <summary>Gets the accepted order without special decorations.</summary>
        internal List<CollectionViewProjection.Entry> Accepted { get; } = [];

        /// <summary>Gets the private signal, distinct from application exceptions.</summary>
        internal OperationCanceledException Interruption { get; } = new();

        /// <summary>Checks source, live, configuration and native-tree identity.</summary>
        /// <returns>Whether comparisons still have authority.</returns>
        internal bool IsCurrent() => _view.IsProjectionProposalCurrent(Version, LiveVersion, _configurationVersion) && ReferenceEquals(Tree, _view._liveSortTree);

        /// <summary>Accepts newly queued property debt while guarding source, configuration and native tree ownership.</summary>
        /// <returns>Whether the retained group move can publish its next appearance.</returns>
        internal bool IsPublicationCurrent() => _view.IsSourceVersionCurrent(Version)
            && _configurationVersion == _view._liveConfigurationVersion && ReferenceEquals(Tree, _view._liveSortTree);

        /// <summary>Guards both sides of application equality and comparer callbacks.</summary>
        /// <param name="left">The left occurrence.</param>
        /// <param name="right">The right occurrence.</param>
        /// <returns>The current native comparison.</returns>
        internal int CompareEntries(CollectionViewProjection.Entry left, CollectionViewProjection.Entry right)
        {
            if (!IsCurrent())
            {
                throw Interruption;
            }

            var equal = Tree is not null && ItemsEqual(left.Item, right.Item);
            if (!IsCurrent())
            {
                throw Interruption;
            }

            var comparison = equal ? 0 : _view.Compare(left.Item, right.Item);
            return IsCurrent() ? comparison : throw Interruption;
        }

        /// <summary>Guards native sorted group insertion while allowing newly queued live property debt.</summary>
        /// <param name="left">The admitted occurrence.</param>
        /// <param name="right">The reached existing group seed or leaf occurrence.</param>
        /// <returns>The native sorted comparison.</returns>
        internal int CompareSourceGroupEntries(CollectionViewProjection.Entry left, CollectionViewProjection.Entry right)
        {
            if (!IsPublicationCurrent())
            {
                throw Interruption;
            }

            var comparison = _view.Compare(left.Item, right.Item);
            return IsPublicationCurrent() ? comparison : throw Interruption;
        }
    }
}
