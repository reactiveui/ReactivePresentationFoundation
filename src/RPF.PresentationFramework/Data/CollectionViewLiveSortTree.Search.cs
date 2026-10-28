// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0 LiveShapingBlock.cs, licensed to the .NET Foundation
// under the MIT license. See CollectionViewLiveSortTree.cs for source provenance.

namespace System.Windows.Data;

/// <summary>Maintains occurrence order in persistent native-sized blocks.</summary>
internal sealed partial class CollectionViewLiveSortTree<T>
{
    /// <summary>Searches the native topology while ignoring dirty occurrences.</summary>
    internal sealed partial class Block
    {
        /// <summary>The divisor for native midpoint calculations.</summary>
        internal const int MidpointDivisor = 2;

        /// <summary>The native transition from binary to linear search.</summary>
        private const int BinarySearchThreshold = 3;

        /// <summary>Gets a data parent, excluding the composed root sentinel.</summary>
        private Block? ParentBlock => Parent is { IsSentinel: false } ? Parent : null;

        /// <summary>Finds the current slot and its native insertion boundary among clean occurrences.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="oldPosition">The current occurrence position.</param>
        /// <param name="newPosition">The native insertion boundary.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        internal void FindPosition(Occurrence item, out Position oldPosition, out Position newPosition, Comparison<Occurrence> comparison)
        {
            var neighbors = ScanNeighbors(item);
            oldPosition = new(this, neighbors.Index, BaseIndex + neighbors.Index);
            newPosition = FindNewPosition(item, neighbors, oldPosition, comparison);
        }

        /// <summary>Explores pending subtrees in the original native stack order.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <param name="searchLeft">Whether to search earlier positions.</param>
        /// <param name="pending">The unexplored subtree roots in native order.</param>
        /// <param name="found">The best known insertion block.</param>
        /// <param name="offset">The slot offset within the block.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Position SearchSubtrees(Occurrence item, Comparison<Occurrence> comparison, bool searchLeft, List<Block?> pending, Block found, int offset)
        {
            var direction = searchLeft ? -1 : 1;
            var stack = new Stack<Block?>(pending);
            while (stack.Count > 0)
            {
                var block = stack.Pop();
                if (block is null)
                {
                    continue;
                }

                var range = block.CleanRange();
                if (range.First >= range.Size)
                {
                    stack.Push(Child(block, searchLeft));
                    stack.Push(Child(block, !searchLeft));
                    continue;
                }

                var relation = block.Relation(item, range, comparison, searchLeft);
                if (relation == 0)
                {
                    return block.LocalSearch(item, range.First + 1, range.Last, comparison);
                }

                if (relation == direction)
                {
                    found = block;
                    offset = searchLeft ? range.First : range.Last + 1;
                }
                else
                {
                    stack.Clear();
                }

                stack.Push(Child(block, relation < 0));
            }

            return new(found, offset, found.BaseIndex + offset);
        }

        /// <summary>Selects a directional child without changing native search order.</summary>
        /// <param name="block">The block being examined.</param>
        /// <param name="left">The left.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Block? Child(Block block, bool left) => left ? block.Left : block.Right;

        /// <summary>Compares with clean endpoints in the native directional evaluation order.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="range">The first and last clean slots.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <param name="searchLeft">Whether to search earlier positions.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private int Relation(Occurrence item, CleanEndpoints range, Comparison<Occurrence> comparison, bool searchLeft)
        {
            if (searchLeft)
            {
                if (comparison(item, ItemAt(range.Last)) > 0)
                {
                    return 1;
                }

                return comparison(item, ItemAt(range.First)) >= 0 ? 0 : -1;
            }

            if (comparison(item, ItemAt(range.First)) < 0)
            {
                return -1;
            }

            return comparison(item, ItemAt(range.Last)) <= 0 ? 0 : 1;
        }

        /// <summary>Maps the local clean neighbors to a local or directional native search.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="neighbors">The local clean-neighbor positions.</param>
        /// <param name="oldPosition">The current occurrence position.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position FindNewPosition(Occurrence item, Neighbors neighbors, Position oldPosition, Comparison<Occurrence> comparison)
        {
            if (neighbors.Left >= 0 && comparison(item, ItemAt(neighbors.Left)) < 0)
            {
                return FindEarlierPosition(item, neighbors, comparison);
            }

            if (neighbors.Right < Size && comparison(item, ItemAt(neighbors.Right)) > 0)
            {
                return FindLaterPosition(item, neighbors, comparison);
            }

            if (neighbors.Left >= 0)
            {
                return neighbors.Right < Size ? oldPosition : Search(item, neighbors.Index, comparison, false);
            }

            var position = Search(item, neighbors.Index, comparison, true);
            return neighbors.Right < Size || !ReferenceEquals(position.Block, this)
                ? position
                : Search(item, neighbors.Index, comparison, false);
        }

        /// <summary>Finds a native position before the nearest clean left neighbor.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="neighbors">The local clean-neighbor positions.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position FindEarlierPosition(Occurrence item, Neighbors neighbors, Comparison<Occurrence> comparison)
        {
            // FindNewPosition already established a strictly negative nearest comparison.
            var firstComparison = neighbors.First == neighbors.Left ? -1 : comparison(item, ItemAt(neighbors.First));
            return firstComparison >= 0
                ? LocalSearch(item, neighbors.First + 1, neighbors.Left, comparison)
                : Search(item, neighbors.First, comparison, true);
        }

        /// <summary>Finds a native position after the nearest clean right neighbor.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="neighbors">The local clean-neighbor positions.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position FindLaterPosition(Occurrence item, Neighbors neighbors, Comparison<Occurrence> comparison)
        {
            // FindNewPosition already established a strictly positive nearest comparison.
            var lastComparison = neighbors.Last == neighbors.Right ? 1 : comparison(item, ItemAt(neighbors.Last));
            return lastComparison <= 0
                ? LocalSearch(item, neighbors.Right + 1, neighbors.Last, comparison)
                : Search(item, neighbors.Last + 1, comparison, false);
        }

        /// <summary>Scans the occurrence's block for first, nearest and last clean neighbors.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Neighbors ScanNeighbors(Occurrence item)
        {
            var first = -1;
            var left = -1;
            var index = OffsetOf(item);
            for (var offset = 0; offset < index; offset++)
            {
                if (!ItemAt(offset).IsSortDirty)
                {
                    left = offset;
                    if (first < 0)
                    {
                        first = offset;
                    }
                }
            }

            var right = index + 1;
            while (right < Size && ItemAt(right).IsSortDirty)
            {
                right++;
            }

            var last = right;
            for (var offset = Size - 1; offset > last; offset--)
            {
                if (!ItemAt(offset).IsSortDirty)
                {
                    last = offset;
                }
            }

            return new(first, left, index, right, last);
        }

        /// <summary>Performs native binary and linear searches over a local dirty-tolerant interval.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="left">The left.</param>
        /// <param name="right">The right.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position LocalSearch(Occurrence item, int left, int right, Comparison<Occurrence> comparison)
        {
            while (right - left > BinarySearchThreshold)
            {
                var middle = (left + right) / MidpointDivisor;
                var clean = PreviousClean(middle, left);
                if (clean < left || comparison(ItemAt(clean), item) <= 0)
                {
                    left = middle + 1;
                }
                else
                {
                    right = clean;
                }
            }

            var offset = left;
            while (offset < right && (ItemAt(offset).IsSortDirty || comparison(item, ItemAt(offset)) > 0))
            {
                offset++;
            }

            return new(this, offset, BaseIndex + offset);
        }

        /// <summary>Finds the nearest clean slot at or before a midpoint.</summary>
        /// <param name="middle">The middle.</param>
        /// <param name="left">The left.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private int PreviousClean(int middle, int left)
        {
            while (middle >= left && ItemAt(middle).IsSortDirty)
            {
                middle--;
            }

            return middle;
        }

        /// <summary>Searches ancestors first, then the unexplored subtrees in native proximity order.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="offset">The slot offset within the block.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <param name="searchLeft">Whether to search earlier positions.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position Search(Occurrence item, int offset, Comparison<Occurrence> comparison, bool searchLeft)
        {
            var found = this;
            List<Block?> pending = [Child(this, searchLeft)];
            var position = SearchAncestors(item, comparison, searchLeft, pending, ref found, ref offset);
            return position ?? SearchSubtrees(item, comparison, searchLeft, pending, found, offset);
        }

        /// <summary>Searches directional ancestors while retaining unexplored subtree roots.</summary>
        /// <param name="item">The occurrence being located.</param>
        /// <param name="comparison">The current occurrence comparison.</param>
        /// <param name="searchLeft">Whether to search earlier positions.</param>
        /// <param name="pending">The unexplored subtree roots in native order.</param>
        /// <param name="found">The best known insertion block.</param>
        /// <param name="offset">The slot offset within the block.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Position? SearchAncestors(Occurrence item, Comparison<Occurrence> comparison, bool searchLeft, List<Block?> pending, ref Block found, ref int offset)
        {
            for (var block = this; block.ParentBlock is { } parent; block = parent)
            {
                if (!ReferenceEquals(Child(parent, !searchLeft), block))
                {
                    continue;
                }

                var range = parent.CleanRange();
                if (range.First >= range.Size)
                {
                    pending.Add(Child(parent, searchLeft));
                    continue;
                }

                var relation = parent.Relation(item, range, comparison, searchLeft);
                if (relation == 0)
                {
                    return parent.LocalSearch(item, range.First + 1, range.Last, comparison);
                }

                if (relation != (searchLeft ? -1 : 1))
                {
                    break;
                }

                pending.Clear();
                pending.Add(Child(parent, searchLeft));
                found = parent;
                offset = searchLeft ? range.First : range.Last + 1;
            }

            return null;
        }

        /// <summary>Finds both clean block endpoints without consulting sort keys.</summary>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private CleanEndpoints CleanRange()
        {
            var first = 0;
            while (first < Size && ItemAt(first).IsSortDirty)
            {
                first++;
            }

            var last = Size - 1;
            while (last > first && ItemAt(last).IsSortDirty)
            {
                last--;
            }

            return new(first, last, Size);
        }

        /// <summary>The native clean-neighbor offsets around one dirty occurrence.</summary>
        /// <param name="First">The  first.</param>
        /// <param name="Left">The  left.</param>
        /// <param name="Index">The  index.</param>
        /// <param name="Right">The  right.</param>
        /// <param name="Last">The  last.</param>
        private readonly record struct Neighbors(int First, int Left, int Index, int Right, int Last);

        /// <summary>The first and last clean slots, including off-end empty ranges.</summary>
        /// <param name="First">The  first.</param>
        /// <param name="Last">The  last.</param>
        /// <param name="Size">The  size.</param>
        private readonly record struct CleanEndpoints(int First, int Last, int Size);
    }
}
