// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0 RBTree.cs, RBNode.cs, RBFinger.cs and LiveShapingTree.cs,
// licensed to the .NET Foundation under the MIT license. Source provenance:
// https://github.com/dotnet/wpf/tree/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data

namespace System.Windows.Data;

/// <summary>Maintains occurrence order in persistent native-sized blocks.</summary>
internal sealed partial class CollectionViewLiveSortTree<T>
{
    /// <summary>The native threshold below which the final insertion pass sorts a partition.</summary>
    private const int QuickSortThreshold = 15;

    /// <summary>Sorts occurrences using native three-way quicksort and its topology-changing insertion pass.</summary>
    /// <remarks>Comparer failure can leave a partially sorted tree, as in native WPF.</remarks>
    /// <param name="comparison">The value comparison.</param>
    internal void Sort(Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        if (Count <= 1)
        {
            return;
        }

        Comparison<Occurrence> compare = (left, right) => comparison(left.Value, right.Value);
        try
        {
            QuickSort(FingerAt(0, false), FingerAt(Count, false), compare);
            InsertionSort(compare);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("The comparer failed while sorting the live occurrences.", exception);
        }
    }

    /// <summary>Restores all live sort positions using the native dense insertion pass.</summary>
    /// <param name="comparison">The current value comparison.</param>
    /// <param name="raiseMove">The moved occurrence, its old rank and its new rank after each reinsertion.</param>
    /// <remarks>The owner selects the density mode and guards callback lifetime and reentrancy.</remarks>
    internal void RestoreByInsertionSort(Comparison<T> comparison, Action<Occurrence, int, int> raiseMove)
    {
        _ = TryRestoreByInsertionSort(comparison, static () => true, raiseMove);
    }

    /// <summary>Restores native dense positions until the owner's generation becomes stale.</summary>
    /// <param name="comparison">The current value comparison.</param>
    /// <param name="isCurrent">Whether the source and configuration generations still match the owner.</param>
    /// <param name="raiseMove">The moved occurrence and its old and new ranks, after tree reinsertion.</param>
    /// <returns>Whether the complete insertion pass finished with current generations.</returns>
    /// <remarks>
    /// Checks lifetime before and after each comparison and move callback, before advancing any
    /// retained finger. A stale pass returns false with completed native moves retained; it does
    /// not roll back dirty flags or topology. The owner must rebuild or schedule remaining work.
    /// Source mutations require the owner to invalidate its generation. This is a synchronous
    /// reentrancy guard, not synchronization for concurrent mutation. Application exceptions
    /// from the comparer, lifetime predicate and move callback retain their original identity.
    /// </remarks>
    internal bool TryRestoreByInsertionSort(Comparison<T> comparison, Func<bool> isCurrent, Action<Occurrence, int, int> raiseMove)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        ArgumentNullException.ThrowIfNull(isCurrent);
        ArgumentNullException.ThrowIfNull(raiseMove);
        var interruption = new OperationCanceledException("The live sort restoration became stale.");
        Comparison<Occurrence> compare = (left, right) =>
        {
            VerifyCurrentRestoration(isCurrent, interruption);
            var result = comparison(left.Value, right.Value);
            VerifyCurrentRestoration(isCurrent, interruption);
            return result;
        };

        try
        {
            VerifyCurrentRestoration(isCurrent, interruption);
            for (var finger = FingerAt(0); !ReferenceEquals(finger.Block, _sentinel); finger++)
            {
                VerifyCurrentRestoration(isCurrent, interruption);
                var occurrence = finger.Item;
                occurrence.IsSortDirty = false;
                var destination = LocateItem(finger, compare);
                var oldIndex = finger.Index;
                var newIndex = destination.Index;
                if (oldIndex != newIndex)
                {
                    Reinsert(ref finger, destination);
                    raiseMove(occurrence, oldIndex, newIndex);
                    VerifyCurrentRestoration(isCurrent, interruption);
                }
            }

            return true;
        }
        catch (OperationCanceledException exception) when (ReferenceEquals(exception, interruption))
        {
            return false;
        }
    }

    /// <summary>Abandons retained fingers after an owner generation changes.</summary>
    /// <param name="isCurrent">The owner's generation validation.</param>
    /// <param name="interruption">The private invocation signal, distinct from application exceptions.</param>
    private static void VerifyCurrentRestoration(Func<bool> isCurrent, OperationCanceledException interruption)
    {
        if (isCurrent())
        {
            return;
        }

        throw interruption;
    }

    /// <summary>Swaps two occurrence slots while updating occurrence block ownership.</summary>
    /// <param name="first">The first.</param>
    /// <param name="second">The second.</param>
    private static void Exchange(Finger first, Finger second)
    {
        var item = first.Item;
        first.Block!.SetItem(first.Offset, second.Item);
        second.Block!.SetItem(second.Offset, item);
    }

    /// <summary>Trades adjacent native color regions without imposing equal-key stability.</summary>
    /// <param name="left">The left.</param>
    /// <param name="middle">The middle.</param>
    /// <param name="right">The right.</param>
    private static void Trade(Finger left, Finger middle, Finger right)
    {
        var count = Math.Min(middle - left, right - middle);
        for (var index = 0; index < count; index++)
        {
            right--;
            Exchange(left, right);
            left++;
        }
    }

    /// <summary>Advances the left native partition boundary across red and green items.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="pivot">The pivot.</param>
    /// <param name="comparison">The comparison.</param>
    private static void AdvanceLeft(Partition partition, Occurrence pivot, Comparison<Occurrence> comparison)
    {
        while (partition.Left.Index < partition.Right.Index)
        {
            var result = comparison(partition.Left.Item, pivot);
            if (result > 0)
            {
                break;
            }

            if (result < 0)
            {
                Trade(partition.GreenLeft, partition.Red, partition.Left);
                partition.GreenLeft += partition.Left - partition.Red;
                partition.Left++;
                partition.Red = partition.Left;
            }
            else
            {
                partition.Left++;
            }
        }
    }

    /// <summary>Advances the right native partition boundary across green and blue items.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="pivot">The pivot.</param>
    /// <param name="comparison">The comparison.</param>
    private static void AdvanceRight(Partition partition, Occurrence pivot, Comparison<Occurrence> comparison)
    {
        while (partition.Left.Index < partition.Right.Index)
        {
            var finger = partition.Right - 1;
            var result = comparison(finger.Item, pivot);
            if (result < 0)
            {
                break;
            }

            if (result > 0)
            {
                Trade(partition.Right, partition.Blue, partition.GreenRight);
                partition.GreenRight -= partition.Blue - partition.Right;
                partition.Right--;
                partition.Blue = partition.Right;
            }
            else
            {
                partition.Right--;
            }
        }
    }

    /// <summary>Places outer equal-key regions between the final red and blue regions.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="low">The low.</param>
    /// <param name="high">The high.</param>
    /// <param name="twoRemain">The twoRemain.</param>
    private static void FinishPartition(Partition partition, Finger low, Finger high, bool twoRemain)
    {
        Trade(low, partition.GreenLeft, partition.Red);
        partition.Red += low - partition.GreenLeft;
        if (twoRemain)
        {
            partition.Red++;
            Exchange(partition.Red - 1, partition.Left + 1);
            if (partition.Red.Index > partition.Left.Index)
            {
                partition.Left++;
            }
        }

        Trade(partition.Blue, partition.GreenRight, high);
        partition.Blue += high - partition.GreenRight;
        if (!twoRemain)
        {
            return;
        }

        partition.Blue--;
        Exchange(partition.Left, partition.Blue);
    }

    /// <summary>Selects the median pivot while reproducing native equal-edge assignments.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="low">The low.</param>
    /// <param name="middle">The middle.</param>
    /// <param name="comparison">The comparison.</param>
    private static void SelectPivot(Partition partition, Finger low, Finger middle, Comparison<Occurrence> comparison)
    {
        var result = comparison(low.Item, middle.Item);
        if (result < 0)
        {
            SelectPivotWhenLowIsLess(partition, low, middle, comparison);
        }
        else if (result == 0)
        {
            SelectPivotWhenLowIsEqual(partition, low, comparison);
        }
        else
        {
            SelectPivotWhenLowIsGreater(partition, low, middle, comparison);
        }
    }

    /// <summary>Handles the low-less-than-middle pivot cases.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="low">The low.</param>
    /// <param name="middle">The middle.</param>
    /// <param name="comparison">The comparison.</param>
    private static void SelectPivotWhenLowIsLess(Partition partition, Finger low, Finger middle, Comparison<Occurrence> comparison)
    {
        var result = comparison(middle.Item, partition.Blue.Item);
        if (result < 0)
        {
            return;
        }

        if (result == 0)
        {
            partition.GreenRight = partition.Blue;
            return;
        }

        result = comparison(low.Item, partition.Blue.Item);
        if (result <= 0)
        {
            Exchange(middle, partition.Blue);
            if (result == 0)
            {
                partition.GreenLeft = partition.Red;
            }
        }
        else
        {
            Exchange(low, middle);
            Exchange(low, partition.Blue);
        }
    }

    /// <summary>Handles the low-equal-to-middle pivot cases.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="low">The low.</param>
    /// <param name="comparison">The comparison.</param>
    private static void SelectPivotWhenLowIsEqual(Partition partition, Finger low, Comparison<Occurrence> comparison)
    {
        var result = comparison(low.Item, partition.Blue.Item);
        if (result <= 0)
        {
            partition.GreenLeft = partition.Red;
        }
        else
        {
            Exchange(low, partition.Blue);
        }

        if (result < 0)
        {
            return;
        }

        partition.GreenRight = partition.Blue;
    }

    /// <summary>Handles the low-greater-than-middle pivot cases.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="low">The low.</param>
    /// <param name="middle">The middle.</param>
    /// <param name="comparison">The comparison.</param>
    private static void SelectPivotWhenLowIsGreater(Partition partition, Finger low, Finger middle, Comparison<Occurrence> comparison)
    {
        var result = comparison(low.Item, partition.Blue.Item);
        if (result <= 0)
        {
            Exchange(low, middle);
            if (result == 0)
            {
                partition.GreenRight = partition.Blue;
            }

            return;
        }

        result = comparison(middle.Item, partition.Blue.Item);
        if (result < 0)
        {
            Exchange(low, middle);
            Exchange(middle, partition.Blue);
        }
        else
        {
            Exchange(low, partition.Blue);
            if (result == 0)
            {
                partition.GreenLeft = partition.Red;
            }
        }
    }

    /// <summary>Partitions red, green and blue items using the native exchange and trade sequence.</summary>
    /// <param name="partition">The partition.</param>
    /// <param name="pivot">The pivot.</param>
    /// <param name="low">The low.</param>
    /// <param name="high">The high.</param>
    /// <param name="comparison">The comparison.</param>
    private static void PartitionItems(Partition partition, Occurrence pivot, Finger low, Finger high, Comparison<Occurrence> comparison)
    {
        while (true)
        {
            AdvanceLeft(partition, pivot, comparison);
            AdvanceRight(partition, pivot, comparison);
            var remaining = partition.Right - partition.Left;
            if (remaining is 0 or Block.MidpointDivisor)
            {
                FinishPartition(partition, low, high, remaining == Block.MidpointDivisor);
                break;
            }

            Exchange(partition.Left, partition.Right - 1);
            Trade(partition.GreenLeft, partition.Red, partition.Left);
            partition.GreenLeft += partition.Left - partition.Red;
            partition.Left++;
            partition.Red = partition.Left;
            Trade(partition.Right, partition.Blue, partition.GreenRight);
            partition.GreenRight -= partition.Blue - partition.Right;
            partition.Right--;
            partition.Blue = partition.Right;
        }
    }

    /// <summary>Locates an insertion-sort item first within its block, then in earlier blocks.</summary>
    /// <param name="finger">The finger.</param>
    /// <param name="comparison">The comparison.</param>
    /// <returns>The resulting native position, block or boundary.</returns>
    private static Finger LocateItem(Finger finger, Comparison<Occurrence> comparison)
    {
        var block = finger.Block!;
        var baseIndex = finger.Index - finger.Offset;
        var item = finger.Item;
        for (var offset = finger.Offset - 1; offset >= 0; offset--)
        {
            if (comparison(item, block.ItemAt(offset)) >= 0)
            {
                return new(block, offset + 1, baseIndex + offset + 1);
            }
        }

        return LocateEarlierBlock(block, item, baseIndex, comparison);
    }

    /// <summary>Locates an insertion-sort item between left ancestors or in an unexplored left subtree.</summary>
    /// <param name="starting">The starting.</param>
    /// <param name="item">The item.</param>
    /// <param name="baseIndex">The baseIndex.</param>
    /// <param name="comparison">The comparison.</param>
    /// <returns>The resulting native position, block or boundary.</returns>
    private static Finger LocateEarlierBlock(Block starting, Occurrence item, int baseIndex, Comparison<Occurrence> comparison)
    {
        var block = starting;
        var parent = block.Parent;
        while (parent is not null)
        {
            while (parent is not null && ReferenceEquals(block, parent.Left))
            {
                block = parent;
                parent = block.Parent;
            }

            if (parent is null || comparison(item, parent.ItemAt(parent.Size - 1)) >= 0)
            {
                break;
            }

            baseIndex -= starting.LeftSize + parent.Size;
            if (comparison(item, parent.ItemAt(0)) >= 0)
            {
                var offset = parent.BinarySearch(item, 1, parent.Size - 1, comparison, -1, out _);
                return new(parent, offset, baseIndex + offset);
            }

            block = parent;
            starting = block;
            parent = block.Parent;
        }

        if (starting.Left is null)
        {
            return new(starting, 0, baseIndex);
        }

        var found = starting.Left.Find(item, comparison);
        return found.Offset == found.Block!.Size ? new(found.Block.Successor(), 0, found.Index) : found;
    }

    /// <summary>Finds a native short-lived finger for an existing rank or insertion boundary.</summary>
    /// <param name="index">The index.</param>
    /// <param name="exists">The exists.</param>
    /// <returns>The resulting native position, block or boundary.</returns>
    private Finger FingerAt(int index, bool exists = true)
    {
        var position = _sentinel.FindIndex(index, exists);
        return new(position.Block, position.Offset, position.Index);
    }

    /// <summary>Runs the native smaller-partition-first three-way quicksort.</summary>
    /// <param name="low">The low.</param>
    /// <param name="high">The high.</param>
    /// <param name="comparison">The comparison.</param>
    private void QuickSort(Finger low, Finger high, Comparison<Occurrence> comparison)
    {
        while (high - low > QuickSortThreshold)
        {
            var partition = new Partition(low, high);
            var middle = FingerAt((low.Index + high.Index) / Block.MidpointDivisor);
            SelectPivot(partition, low, middle, comparison);
            partition.Left = partition.Red;
            partition.Right = partition.Blue;
            PartitionItems(partition, middle.Item, low, high, comparison);
            if (partition.Red - low < high - partition.Blue)
            {
                QuickSort(low, partition.Red, comparison);
                low = partition.Blue;
            }
            else
            {
                QuickSort(partition.Blue, high, comparison);
                high = partition.Red;
            }
        }
    }

    /// <summary>Finishes native sorting by moving each item earlier without rebuilding its blocks.</summary>
    /// <param name="comparison">The comparison.</param>
    private void InsertionSort(Comparison<Occurrence> comparison)
    {
        for (var finger = FingerAt(1); !ReferenceEquals(finger.Block, _sentinel); finger++)
        {
            var destination = LocateItem(finger, comparison);
            Reinsert(ref finger, destination);
        }
    }

    /// <summary>Moves an insertion-sort item earlier using the native block redistribution cases.</summary>
    /// <param name="oldFinger">The oldFinger.</param>
    /// <param name="destination">The destination.</param>
    private void Reinsert(ref Finger oldFinger, Finger destination)
    {
        var oldBlock = oldFinger.Block!;
        var newBlock = destination.Block!;
        var item = oldFinger.Item;
        if (ReferenceEquals(oldBlock, newBlock))
        {
            var count = oldFinger.Offset - destination.Offset;
            if (count != 0)
            {
                Block.Copy(oldBlock, destination.Offset, oldBlock, destination.Offset + 1, count);
                oldBlock.SetItem(destination.Offset, item);
            }

            return;
        }

        if (newBlock.Size < BlockCapacity)
        {
            newBlock.InsertAt(destination.Offset, item);
            RemoveFromFinger(ref oldFinger);
            return;
        }

        ReinsertIntoFullBlock(ref oldFinger, destination, item);
    }

    /// <summary>Handles the adjacent, partial-successor and three-block reinsertion cases.</summary>
    /// <param name="oldFinger">The oldFinger.</param>
    /// <param name="destination">The destination.</param>
    /// <param name="item">The item.</param>
    private void ReinsertIntoFullBlock(ref Finger oldFinger, Finger destination, Occurrence item)
    {
        var oldBlock = oldFinger.Block!;
        var newBlock = destination.Block!;
        var successor = newBlock.Successor();
        if (ReferenceEquals(successor, oldBlock))
        {
            var shifted = newBlock.ItemAt(BlockCapacity - 1);
            Block.Copy(newBlock, destination.Offset, newBlock, destination.Offset + 1, BlockCapacity - destination.Offset - 1);
            newBlock.SetItem(destination.Offset, item);
            Block.Copy(oldBlock, 0, oldBlock, 1, oldFinger.Offset);
            oldBlock.SetItem(0, shifted);
            return;
        }

        if (successor.Size < BlockCapacity)
        {
            newBlock.InsertAt(destination.Offset, item, successor);
        }
        else
        {
            var following = successor;
            successor = InsertBlock(newBlock.BaseIndex + newBlock.Size);
            newBlock.InsertAt(destination.Offset, item, successor, following);
        }

        RemoveFromFinger(ref oldFinger);
    }

    /// <summary>Removes a displaced slot and retains the native insertion-sort finger position.</summary>
    /// <param name="finger">The finger.</param>
    private void RemoveFromFinger(ref Finger finger)
    {
        var block = finger.Block!;
        Block.Copy(block, finger.Offset + 1, block, finger.Offset, block.Size - finger.Offset - 1);
        block.ChangeSize(-1);
        if (block.Size == 0)
        {
            finger.Block = block.Successor();
            finger.Offset = 0;
            _sentinel.Left = Block.DeleteBlock(_sentinel.Left!, block.BaseIndex);
            _sentinel.Left?.IsRed = false;
        }

        finger.Offset--;
    }

    /// <summary>A short-lived native sorting finger, including off-end sentinels.</summary>
    /// <param name="Block">The Block.</param>
    /// <param name="Offset">The Offset.</param>
    /// <param name="Index">The Index.</param>
    /// <param name="Found">The Found.</param>
    internal record struct Finger(Block? Block, int Offset, int Index, bool Found = false)
    {
        /// <summary>Gets the current occurrence.</summary>
        internal readonly Occurrence Item => Block!.ItemAt(Offset);

        /// <summary>Advances by a signed number of slots across the block topology.</summary>
        public static Finger operator +(Finger finger, int delta)
        {
            while (delta > 0 && finger.Block is { IsSentinel: false })
            {
                finger++;
                delta--;
            }

            while (delta < 0 && finger.Block is { IsSentinel: false })
            {
                finger--;
                delta++;
            }

            return finger;
        }

        /// <summary>Moves left by the requested number of slots.</summary>
        public static Finger operator -(Finger finger, int delta) => finger + -delta;

        /// <summary>Gets the signed distance between two fingers.</summary>
        public static int operator -(Finger left, Finger right) => left.Index - right.Index;

        /// <summary>Advances to the next native slot or terminal sentinel.</summary>
        public static Finger operator ++(Finger finger)
        {
            finger.Offset++;
            finger.Index++;
            if (finger.Offset == finger.Block!.Size)
            {
                finger.Block = finger.Block.Successor();
                finger.Offset = 0;
            }

            return finger;
        }

        /// <summary>Moves to the preceding native slot.</summary>
        public static Finger operator --(Finger finger)
        {
            finger.Offset--;
            finger.Index--;
            if (finger.Offset < 0)
            {
                finger.Block = finger.Block!.Predecessor();
                if (finger.Block is not null)
                {
                    finger.Offset = finger.Block.Size - 1;
                }
            }

            return finger;
        }
    }

    /// <summary>Provides native block sorting searches and predecessor traversal.</summary>
    internal sealed partial class Block
    {
        /// <summary>Finds the preceding in-order block, or null before the sequence.</summary>
        /// <returns>The resulting native position, block or boundary.</returns>
        internal Block? Predecessor()
        {
            if (Left is { } left)
            {
                while (left.Right is not null)
                {
                    left = left.Right;
                }

                return left;
            }

            var block = this;
            var parent = block.Parent;
            while (parent is not null && ReferenceEquals(parent.Left, block))
            {
                block = parent;
                parent = block.Parent;
            }

            return parent;
        }

        /// <summary>Finds a native lower-bound slot by endpoint and local comparisons.</summary>
        /// <param name="item">The item.</param>
        /// <param name="comparison">The comparison.</param>
        /// <returns>The resulting native position, block or boundary.</returns>
        internal Finger Find(Occurrence item, Comparison<Occurrence> comparison)
        {
            var leftComparison = IsSentinel ? -1 : comparison(item, ItemAt(0));
            if (leftComparison <= 0)
            {
                return FindLeft(item, comparison, leftComparison);
            }

            var rightComparison = comparison(item, ItemAt(Size - 1));
            if (rightComparison <= 0)
            {
                var offset = BinarySearch(item, 1, Size - 1, comparison, rightComparison, out var equal);
                return new(this, offset, LeftSize + offset, equal);
            }

            if (Right is null)
            {
                return new(this, Size, LeftSize + Size);
            }

            var found = Right.Find(item, comparison);
            return found with { Index = found.Index + LeftSize + Size };
        }

        /// <summary>Performs the native bounded lower-bound search without dirty filtering.</summary>
        /// <param name="item">The item.</param>
        /// <param name="low">The low.</param>
        /// <param name="high">The high.</param>
        /// <param name="comparison">The comparison.</param>
        /// <param name="highComparison">The highComparison.</param>
        /// <param name="found">The found.</param>
        /// <returns>The resulting native position, block or boundary.</returns>
        internal int BinarySearch(Occurrence item, int low, int high, Comparison<Occurrence> comparison, int highComparison, out bool found)
        {
            while (high - low > BinarySearchThreshold)
            {
                var middle = (high + low) / MidpointDivisor;
                var result = comparison(item, ItemAt(middle));
                if (result <= 0)
                {
                    highComparison = result;
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            var lastComparison = 0;
            for (; low < high; low++)
            {
                lastComparison = comparison(item, ItemAt(low));
                if (lastComparison <= 0)
                {
                    break;
                }
            }

            if (low == high)
            {
                lastComparison = highComparison;
            }

            found = lastComparison == 0;
            return low;
        }

        /// <summary>Searches a native left subtree, retaining the first equal boundary when needed.</summary>
        /// <param name="item">The item.</param>
        /// <param name="comparison">The comparison.</param>
        /// <param name="leftComparison">The leftComparison.</param>
        /// <returns>The resulting native position, block or boundary.</returns>
        private Finger FindLeft(Occurrence item, Comparison<Occurrence> comparison, int leftComparison)
        {
            if (Left is null)
            {
                return new(this, 0, 0, leftComparison == 0);
            }

            var found = Left.Find(item, comparison);
            return leftComparison == 0 && !found.Found ? new(this, 0, LeftSize, true) : found;
        }
    }

    /// <summary>The native red/green/blue boundaries for one quicksort partition.</summary>
    /// <param name="low">The low.</param>
    /// <param name="high">The high.</param>
    private sealed class Partition(Finger low, Finger high)
    {
        /// <summary>Gets or sets the first green region's right boundary.</summary>
        internal Finger GreenLeft { get; set; } = low;

        /// <summary>Gets or sets the red region's right boundary.</summary>
        internal Finger Red { get; set; } = low + 1;

        /// <summary>Gets or sets the blue region's left boundary.</summary>
        internal Finger Blue { get; set; } = high - 1;

        /// <summary>Gets or sets the last green region's left boundary.</summary>
        internal Finger GreenRight { get; set; } = high;

        /// <summary>Gets or sets the left unclassified boundary.</summary>
        internal Finger Left { get; set; }

        /// <summary>Gets or sets the right unclassified boundary.</summary>
        internal Finger Right { get; set; }
    }
}
