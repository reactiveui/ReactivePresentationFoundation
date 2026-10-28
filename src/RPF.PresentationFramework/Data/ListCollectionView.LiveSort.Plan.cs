// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Completes application comparisons before changing the published native sort blocks.</summary>
public partial class ListCollectionView
{
    /// <summary>Plans accepted mutations against retained blocks before applying callback-free changes.</summary>
    /// <param name="tree">The retained accepted blocks.</param>
    /// <param name="handles">The stable occurrence lookup.</param>
    /// <param name="accepted">The next accepted source occurrences.</param>
    /// <param name="editedItem">The item being explicitly committed.</param>
    /// <param name="comparison">The guarded current comparer.</param>
    private static void ReconcileLiveSortMembership(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> handles,
        List<CollectionViewProjection.Entry> accepted,
        object? editedItem,
        Comparison<CollectionViewProjection.Entry> comparison)
    {
        var retained = new HashSet<long>();
        foreach (var entry in accepted)
        {
            _ = retained.Add(entry.Identity);
        }

        var planned = new List<CollectionViewProjection.Entry>();
        for (var index = 0; index < tree.Count; index++)
        {
            if (retained.Contains(tree[index].Value.Identity))
            {
                planned.Add(tree[index].Value);
            }
        }

        var insertions = PlanLiveSortInsertions(tree, handles, accepted, planned, comparison);
        var edit = PlanCommittedLiveSortMove(tree, handles, retained, planned, editedItem, comparison);
        ApplyLiveSortMembershipPlan(tree, handles, retained, insertions);
        if (edit is not { } move || !handles.TryGetValue(move.Identity, out var occurrence))
        {
            return;
        }

        var oldIndex = tree.IndexOf(occurrence);
        if (oldIndex == move.Index)
        {
            return;
        }

        tree.Move(oldIndex, move.Index);
    }

    /// <summary>Resolves every new occurrence boundary without changing accepted handles.</summary>
    /// <param name="tree">The original native topology.</param>
    /// <param name="handles">The stable accepted lookup.</param>
    /// <param name="accepted">The next accepted source occurrences.</param>
    /// <param name="planned">The proposed accepted order.</param>
    /// <param name="comparison">The guarded application comparer.</param>
    /// <returns>The callback-free insertions in application order.</returns>
    private static List<LiveSortInsertion> PlanLiveSortInsertions(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> handles,
        List<CollectionViewProjection.Entry> accepted,
        List<CollectionViewProjection.Entry> planned,
        Comparison<CollectionViewProjection.Entry> comparison)
    {
        var insertions = new List<LiveSortInsertion>();
        foreach (var entry in accepted)
        {
            if (handles.ContainsKey(entry.Identity))
            {
                continue;
            }

            var boundary = tree.FindInsertionIndex(entry, comparison);
            var index = ResolvePlannedLiveSortBoundary(tree, handles, planned, entry, boundary, comparison);
            insertions.Add(new(entry, index));
            planned.Insert(index, entry);
        }

        return insertions;
    }

    /// <summary>Uses native immediate neighbors and bounded search for an explicit ungrouped edit.</summary>
    /// <param name="tree">The original accepted tree.</param>
    /// <param name="handles">The stable accepted lookup.</param>
    /// <param name="retained">The next accepted identities.</param>
    /// <param name="planned">The proposed order after membership changes.</param>
    /// <param name="editedItem">The committed edit item.</param>
    /// <param name="comparison">The guarded application comparer.</param>
    /// <returns>The moved identity and its final rank, or null for no displacement.</returns>
    private static (long Identity, int Index)? PlanCommittedLiveSortMove(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> handles,
        HashSet<long> retained,
        List<CollectionViewProjection.Entry> planned,
        object? editedItem,
        Comparison<CollectionViewProjection.Entry> comparison)
    {
        if (editedItem is null)
        {
            return null;
        }

        for (var index = 0; index < tree.Count; index++)
        {
            var entry = tree[index].Value;
            if (!ReferenceEquals(entry.Item, editedItem) || !retained.Contains(entry.Identity))
            {
                continue;
            }

            var boundary = FindCommittedLiveSortBoundary(tree, entry, index, comparison);
            if (boundary < 0)
            {
                return null;
            }

            _ = planned.Remove(entry);
            var destination = ResolvePlannedLiveSortBoundary(tree, handles, planned, entry, boundary, comparison);
            return (entry.Identity, destination);
        }

        return null;
    }

    /// <summary>Finds a committed edit's bounded native boundary before any slot is removed.</summary>
    /// <param name="tree">The retained accepted tree.</param>
    /// <param name="entry">The edited occurrence.</param>
    /// <param name="index">Its original native rank.</param>
    /// <param name="comparison">The guarded application comparer.</param>
    /// <returns>The pre-removal boundary, or minus one when immediate neighbors remain ordered.</returns>
    private static int FindCommittedLiveSortBoundary(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        CollectionViewProjection.Entry entry,
        int index,
        Comparison<CollectionViewProjection.Entry> comparison)
    {
        if (index > 0 && comparison(tree[index - 1].Value, entry) > 0)
        {
            return tree.FindInsertionIndexInRange(entry, 0, index, comparison);
        }

        return index < tree.Count - 1 && comparison(entry, tree[index + 1].Value) > 0
            ? tree.FindInsertionIndexInRange(entry, index + 1, tree.Count, comparison)
            : -1;
    }

    /// <summary>Translates a native boundary through removals and already planned insertions.</summary>
    /// <param name="tree">The original native tree.</param>
    /// <param name="handles">The original accepted lookup.</param>
    /// <param name="planned">The proposed order.</param>
    /// <param name="entry">The occurrence being placed.</param>
    /// <param name="boundary">Its boundary in the original tree.</param>
    /// <param name="comparison">The guarded comparer for earlier new occurrences.</param>
    /// <returns>The insertion rank in the proposed order.</returns>
    private static int ResolvePlannedLiveSortBoundary(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> handles,
        List<CollectionViewProjection.Entry> planned,
        CollectionViewProjection.Entry entry,
        int boundary,
        Comparison<CollectionViewProjection.Entry> comparison)
    {
        var rank = 0;
        foreach (var candidate in planned)
        {
            var before = handles.TryGetValue(candidate.Identity, out var occurrence)
                ? tree.IndexOf(occurrence) < boundary
                : comparison(candidate, entry) < 0;
            if (!before)
            {
                break;
            }

            rank++;
        }

        return rank;
    }

    /// <summary>Applies a comparison-complete membership plan without invoking application code.</summary>
    /// <param name="tree">The accepted native tree.</param>
    /// <param name="handles">The stable accepted lookup.</param>
    /// <param name="retained">The next accepted identities.</param>
    /// <param name="insertions">The prepared new occurrences.</param>
    private static void ApplyLiveSortMembershipPlan(
        CollectionViewLiveSortTree<CollectionViewProjection.Entry> tree,
        Dictionary<long, CollectionViewLiveSortTree<CollectionViewProjection.Entry>.Occurrence> handles,
        HashSet<long> retained,
        List<LiveSortInsertion> insertions)
    {
        for (var index = tree.Count - 1; index >= 0; index--)
        {
            var entry = tree[index].Value;
            if (!retained.Contains(entry.Identity))
            {
                _ = tree.RemoveAt(index);
                _ = handles.Remove(entry.Identity);
            }
        }

        foreach (var insertion in insertions)
        {
            handles.Add(insertion.Entry.Identity, tree.Insert(insertion.Index, insertion.Entry));
        }
    }

    /// <summary>A new accepted occurrence whose comparisons have completed.</summary>
    /// <param name="Entry">The new source occurrence.</param>
    /// <param name="Index">Its insertion rank after preceding planned mutations.</param>
    private sealed record LiveSortInsertion(CollectionViewProjection.Entry Entry, int Index);
}
