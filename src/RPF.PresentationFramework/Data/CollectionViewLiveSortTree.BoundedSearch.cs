// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0 RBNode.cs BoundedSearch, licensed to the
// .NET Foundation under the MIT license. See CollectionViewLiveSortTree.cs for source provenance.

namespace System.Windows.Data;

/// <summary>Maintains occurrence order in persistent native-sized blocks.</summary>
internal sealed partial class CollectionViewLiveSortTree<T>
{
    /// <summary>Finds a native insertion boundary inside a sorted half-open occurrence range.</summary>
    /// <param name="value">The prospective occurrence value.</param>
    /// <param name="low">The inclusive first rank.</param>
    /// <param name="high">The exclusive last rank.</param>
    /// <param name="comparison">The owner's current guarded comparison.</param>
    /// <returns>The native raw finger index; see the restricted suffix precondition.</returns>
    /// <remarks>
    /// Uses native subtree pruning and block endpoint/equality rules without inspecting values
    /// outside the requested range. An empty range returns low without comparing. The owner
    /// guards comparer reentrancy and generation changes; application exceptions propagate.
    /// The search retains topology, attachments and occurrence identity allocation.
    /// As in native CommitEdit, a nonempty suffix search with low greater than zero requires
    /// value to compare greater than the first value in the suffix. Outside that precondition,
    /// native BoundedSearch can return a raw finger index below low when pruning a left subtree.
    /// Prefix searches starting at zero have no additional comparison precondition.
    /// </remarks>
    internal int FindInsertionIndexInRange(T value, int low, int high, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        ArgumentOutOfRangeException.ThrowIfNegative(low);
        ArgumentOutOfRangeException.ThrowIfLessThan(high, low);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(high, Count);
        if (low == high)
        {
            return low;
        }

        var probe = new Occurrence(this, 0, value);
        return _sentinel.BoundedFind(probe, low, high, (left, right) => comparison(left.Value, right.Value)).Index;
    }

    /// <summary>Provides native bounded searches without flattening the retained block tree.</summary>
    internal sealed partial class Block
    {
        /// <summary>Searches the intersecting left subtree or the permitted block slots.</summary>
        /// <param name="item">The prospective occurrence.</param>
        /// <param name="low">The inclusive rank relative to this subtree.</param>
        /// <param name="high">The exclusive rank relative to this subtree.</param>
        /// <param name="comparison">The guarded occurrence comparison.</param>
        /// <returns>The native boundary relative to this subtree.</returns>
        internal Finger BoundedFind(Occurrence item, int low, int high, Comparison<Occurrence> comparison)
        {
            var leftChild = Left;
            var left = 0;
            var leftComparison = -1;
            if (high > LeftSize)
            {
                if (low >= LeftSize)
                {
                    leftChild = null;
                    left = low - LeftSize;
                }

                leftComparison = left < Size ? comparison(item, ItemAt(left)) : 1;
            }

            if (leftComparison > 0)
            {
                return BoundedFindRight(item, low, high, left, comparison);
            }

            if (leftChild is null)
            {
                return new(this, left, left, leftComparison == 0);
            }

            var found = leftChild.BoundedFind(item, low, high, comparison);
            return leftComparison == 0 && !found.Found ? new(this, 0, LeftSize, true) : found;
        }

        /// <summary>Searches the permitted block tail or the intersecting right subtree.</summary>
        /// <param name="item">The prospective occurrence.</param>
        /// <param name="low">The inclusive rank relative to this subtree.</param>
        /// <param name="high">The exclusive rank relative to this subtree.</param>
        /// <param name="left">The first permitted block slot.</param>
        /// <param name="comparison">The guarded occurrence comparison.</param>
        /// <returns>The native boundary relative to this subtree.</returns>
        private Finger BoundedFindRight(Occurrence item, int low, int high, int left, Comparison<Occurrence> comparison)
        {
            var rightChild = Right;
            var right = Size;
            var rightComparison = 1;
            var delta = LeftSize + Size;
            if (delta > low)
            {
                if (delta >= high)
                {
                    rightChild = null;
                    right = high - LeftSize;
                }

                rightComparison = comparison(item, ItemAt(right - 1));
            }

            if (rightComparison <= 0)
            {
                var offset = BinarySearch(item, left + 1, right - 1, comparison, rightComparison, out var equal);
                return new(this, offset, LeftSize + offset, equal);
            }

            if (rightChild is null)
            {
                return new(this, right, LeftSize + right);
            }

            var found = rightChild.BoundedFind(item, low - delta, high - delta, comparison);
            return found with { Index = found.Index + delta };
        }
    }
}
