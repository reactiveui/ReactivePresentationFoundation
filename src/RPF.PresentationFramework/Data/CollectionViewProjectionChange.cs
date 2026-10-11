// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Describes changes between collection-view occurrence projections.</summary>
#nullable disable annotations
internal static class CollectionViewProjectionChange
{
    /// <summary>Finds the corresponding reference occurrence after a rebuild.</summary>
    /// <param name="oldItems">The old projection.</param>
    /// <param name="newItems">The new projection.</param>
    /// <param name="oldPosition">The old current position.</param>
    /// <returns>The matching new position, or -1.</returns>
    internal static int FindEquivalentOccurrence(IReadOnlyList<object> oldItems, IReadOnlyList<object> newItems, int oldPosition)
    {
        if (oldPosition < 0 || oldPosition >= oldItems.Count)
        {
            return oldPosition == oldItems.Count && newItems.Count != 0 ? newItems.Count : -1;
        }

        var item = oldItems[oldPosition];
        var occurrence = 0;
        for (var index = 0; index < oldPosition; index++)
        {
            if (ReferenceEquals(oldItems[index], item))
            {
                occurrence++;
            }
        }

        for (var index = 0; index < newItems.Count; index++)
        {
            if (!ReferenceEquals(newItems[index], item))
            {
                continue;
            }

            if (occurrence == 0)
            {
                return index;
            }

            occurrence--;
        }

        return -1;
    }

    /// <summary>Resolves a valid currency position after a projection change.</summary>
    /// <param name="newCount">The new item count.</param>
    /// <param name="preferred">The preferred surviving position.</param>
    /// <param name="oldPosition">The previous position.</param>
    /// <returns>The new position or a boundary sentinel.</returns>
    internal static int ResolveCurrencyPosition(int newCount, int preferred, int oldPosition)
    {
        if (newCount == 0)
        {
            return -1;
        }

        if (preferred >= 0 && preferred <= newCount)
        {
            return preferred;
        }

        return oldPosition < 0 ? -1 : Math.Min(oldPosition, newCount - 1);
    }

    /// <summary>Creates an item list from occurrence entries.</summary>
    /// <param name="entries">The source occurrences.</param>
    /// <returns>The corresponding items.</returns>
    internal static List<object> CreateItemList(List<CollectionViewProjection.Entry> entries)
    {
        var items = new List<object>(entries.Count);
        foreach (var entry in entries)
        {
            items.Add(entry.Item);
        }

        return items;
    }

    /// <summary>Describes the narrowest faithful projected collection change.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <returns>The change, or null when the projection is unchanged.</returns>
    internal static NotifyCollectionChangedEventArgs Describe(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries)
    {
        if (HaveSameIdentities(oldEntries, newEntries))
        {
            return null;
        }

        if (newEntries.Count == oldEntries.Count + 1)
        {
            var added = FindSingleAddition(oldEntries, newEntries);
            return added >= 0 ? new(NotifyCollectionChangedAction.Add, newEntries[added].Item, added) : new(NotifyCollectionChangedAction.Reset);
        }

        if (oldEntries.Count == newEntries.Count + 1)
        {
            var removed = FindSingleAddition(newEntries, oldEntries);
            return removed >= 0 ? new(NotifyCollectionChangedAction.Remove, oldEntries[removed].Item, removed) : new(NotifyCollectionChangedAction.Reset);
        }

        return DescribeEqualCountChange(oldEntries, newEntries);
    }

    /// <summary>Describes an equal-count replacement or move.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <returns>The change or a reset.</returns>
    private static NotifyCollectionChangedEventArgs DescribeEqualCountChange(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries)
    {
        if (oldEntries.Count != newEntries.Count)
        {
            return new(NotifyCollectionChangedAction.Reset);
        }

        var changed = FindSingleMismatch(oldEntries, newEntries);
        if (changed >= 0 && MatchExcept(oldEntries, newEntries, changed))
        {
            return new(NotifyCollectionChangedAction.Replace, newEntries[changed].Item, oldEntries[changed].Item, changed);
        }

        return TryFindMove(oldEntries, newEntries, out var oldIndex, out var newIndex)
            ? new(NotifyCollectionChangedAction.Move, newEntries[newIndex].Item, newIndex, oldIndex)
            : new(NotifyCollectionChangedAction.Reset);
    }

    /// <summary>Determines whether two occurrence lists have identical identity order.</summary>
    /// <param name="left">The first occurrence list.</param>
    /// <param name="right">The second occurrence list.</param>
    /// <returns>Whether the identity order is equal.</returns>
    private static bool HaveSameIdentities(List<CollectionViewProjection.Entry> left, List<CollectionViewProjection.Entry> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (left[index].Identity != right[index].Identity)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the one occurrence present only in the longer list.</summary>
    /// <param name="shorter">The shorter occurrence list.</param>
    /// <param name="longer">The longer occurrence list.</param>
    /// <returns>The added position, or -1.</returns>
    private static int FindSingleAddition(List<CollectionViewProjection.Entry> shorter, List<CollectionViewProjection.Entry> longer)
    {
        for (var candidate = 0; candidate < longer.Count; candidate++)
        {
            if (MatchesWithInsertion(shorter, longer, candidate))
            {
                return candidate;
            }
        }

        return -1;
    }

    /// <summary>Determines whether one insertion explains the longer projection.</summary>
    /// <param name="shorter">The shorter occurrence list.</param>
    /// <param name="longer">The longer occurrence list.</param>
    /// <param name="candidate">The candidate insertion position.</param>
    /// <returns>Whether every other identity matches.</returns>
    private static bool MatchesWithInsertion(
        List<CollectionViewProjection.Entry> shorter,
        List<CollectionViewProjection.Entry> longer,
        int candidate)
    {
        for (var index = 0; index < shorter.Count; index++)
        {
            var longerIndex = index < candidate ? index : index + 1;
            if (shorter[index].Identity != longer[longerIndex].Identity)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the first identity mismatch between equally sized lists.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <returns>The mismatched position, or -1.</returns>
    private static int FindSingleMismatch(List<CollectionViewProjection.Entry> oldEntries, List<CollectionViewProjection.Entry> newEntries)
    {
        for (var index = 0; index < oldEntries.Count; index++)
        {
            if (oldEntries[index].Identity != newEntries[index].Identity)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Determines whether two occurrence lists match except at one position.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <param name="ignoredIndex">The position to ignore.</param>
    /// <returns>Whether all other identities match.</returns>
    private static bool MatchExcept(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        int ignoredIndex)
    {
        for (var index = 0; index < oldEntries.Count; index++)
        {
            if (index != ignoredIndex && oldEntries[index].Identity != newEntries[index].Identity)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Detects a single occurrence move.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <param name="oldIndex">The original position.</param>
    /// <param name="newIndex">The destination position.</param>
    /// <returns>Whether a single move explains the change.</returns>
    private static bool TryFindMove(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        out int oldIndex,
        out int newIndex)
    {
        for (oldIndex = 0; oldIndex < oldEntries.Count; oldIndex++)
        {
            for (newIndex = 0; newIndex < newEntries.Count; newIndex++)
            {
                if (IsMatchingMove(oldEntries, newEntries, oldIndex, newIndex))
                {
                    return true;
                }
            }
        }

        oldIndex = -1;
        newIndex = -1;
        return false;
    }

    /// <summary>Determines whether moving one occurrence recreates the new projection.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <param name="oldIndex">The candidate original position.</param>
    /// <param name="newIndex">The candidate destination position.</param>
    /// <returns>Whether the candidate move matches.</returns>
    private static bool IsMatchingMove(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        int oldIndex,
        int newIndex)
    {
        if (oldIndex == newIndex || oldEntries[oldIndex].Identity != newEntries[newIndex].Identity)
        {
            return false;
        }

        var reordered = new List<CollectionViewProjection.Entry>(oldEntries);
        var moved = reordered[oldIndex];
        reordered.RemoveAt(oldIndex);
        reordered.Insert(newIndex, moved);
        return HaveSameIdentities(reordered, newEntries);
    }
}
#nullable restore annotations
