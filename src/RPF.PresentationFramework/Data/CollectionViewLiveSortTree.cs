// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// The block algorithms are adapted from dotnet/wpf v10.0.0 RBTree.cs, RBNode.cs,
// and LiveShapingBlock.cs, licensed to the .NET Foundation under the MIT license.
// https://github.com/dotnet/wpf/tree/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data

namespace System.Windows.Data;

/// <summary>Maintains occurrence order in persistent 64-slot, left-leaning red-black blocks.</summary>
/// <typeparam name="T">The value carried by each distinct occurrence.</typeparam>
/// <remarks>
/// Persistence here means retaining block topology across mutations, rather than immutable snapshots.
/// The owner supplies occurrence values and manages dirty batches, comparer lifetime and events.
/// Native sorting retains its block redistribution history; the owner selects sparse or dense restoration.
/// </remarks>
internal sealed partial class CollectionViewLiveSortTree<T>
{
    /// <summary>The native maximum number of occurrences in a data block.</summary>
    internal const int BlockCapacity = 64;

    /// <summary>The sentinel owns the root and the total left-subtree population.</summary>
    private readonly Block _sentinel = new(true);

    /// <summary>The next occurrence identity; identities are never recycled by a tree.</summary>
    private long _nextIdentity;

    /// <summary>Gets the number of attached occurrences.</summary>
    internal int Count => _sentinel.LeftSize;

    /// <summary>Gets the occurrence at a current rank.</summary>
    /// <param name="index">The zero-based rank.</param>
    /// <returns>The distinct occurrence.</returns>
    internal Occurrence this[int index]
    {
        get
        {
            VerifyIndex(index);
            var position = _sentinel.FindIndex(index, true);
            return position.Block.ItemAt(position.Offset);
        }
    }

    /// <summary>Appends a distinct occurrence without rebuilding earlier blocks.</summary>
    /// <param name="value">The value, which may already occur elsewhere.</param>
    /// <returns>The attached occurrence handle.</returns>
    internal Occurrence Append(T value) => Insert(Count, value);

    /// <summary>Inserts a distinct occurrence at a rank.</summary>
    /// <param name="index">The insertion rank, including the end.</param>
    /// <param name="value">The occurrence value.</param>
    /// <returns>The attached occurrence handle.</returns>
    internal Occurrence Insert(int index, T value)
    {
        VerifyIndex(index, true);
        _nextIdentity = checked(_nextIdentity + 1);
        var occurrence = new Occurrence(this, _nextIdentity, value);
        InsertOccurrence(index, occurrence);
        return occurrence;
    }

    /// <summary>Removes a current occurrence and detaches its rank handle.</summary>
    /// <param name="index">The current rank.</param>
    /// <returns>The removed occurrence.</returns>
    internal Occurrence RemoveAt(int index)
    {
        VerifyIndex(index);
        var position = _sentinel.FindIndex(index, true);
        var occurrence = position.Block.ItemAt(position.Offset);
        RemoveOccurrence(position);
        occurrence.Block = null;
        return occurrence;
    }

    /// <summary>Replaces one native slot without redistributing its block.</summary>
    /// <param name="index">The occupied rank.</param>
    /// <param name="value">The replacement occurrence value.</param>
    /// <returns>The fresh attached occurrence handle.</returns>
    internal Occurrence ReplaceAt(int index, T value)
    {
        VerifyIndex(index);
        var position = _sentinel.FindIndex(index, true);
        var previous = position.Block.ItemAt(position.Offset);
        _nextIdentity = checked(_nextIdentity + 1);
        var occurrence = new Occurrence(this, _nextIdentity, value) { Block = position.Block };
        position.Block.Data[position.Offset] = occurrence;
        previous.Block = null;
        return occurrence;
    }

    /// <summary>Changes the owner's identity while retaining a moved native occurrence and its observation history.</summary>
    /// <param name="index">The occupied rank.</param>
    /// <param name="value">The owner's replacement identity for the same item.</param>
    internal void RebindAt(int index, T value) => this[index].Value = value;

    /// <summary>Moves an occurrence using a destination rank after removal, as WPF does.</summary>
    /// <param name="oldIndex">The current rank.</param>
    /// <param name="newIndex">The final rank in the resulting sequence.</param>
    internal void Move(int oldIndex, int newIndex)
    {
        VerifyIndex(oldIndex);
        VerifyIndex(newIndex);
        var occurrence = RemoveAt(oldIndex);
        InsertOccurrence(newIndex, occurrence);
    }

    /// <summary>Gets an occurrence rank from its block, without item equality.</summary>
    /// <param name="occurrence">A handle created by this tree.</param>
    /// <returns>The current rank, or minus one for a detached or foreign handle.</returns>
    internal int IndexOf(Occurrence occurrence)
    {
        return ReferenceEquals(occurrence.Owner, this) && occurrence.Block is { } block
            ? block.BaseIndex + block.OffsetOf(occurrence)
            : -1;
    }

    /// <summary>Finds the native insertion boundary for a new accepted occurrence.</summary>
    /// <param name="value">The value to insert.</param>
    /// <param name="comparison">The current value comparison.</param>
    /// <returns>The insertion rank before adding the occurrence.</returns>
    /// <remarks>
    /// The existing sequence must be sorted. This uses native block endpoint and equality rules,
    /// including the retained topology after sorting, rather than a flattened binary search.
    /// The search does not attach a handle or consume an occurrence identity. The owner guards
    /// its comparer against source or configuration changes; application exceptions propagate.
    /// </remarks>
    internal int FindInsertionIndex(T value, Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        var probe = new Occurrence(this, 0, value);
        return _sentinel.Find(probe, (left, right) => comparison(left.Value, right.Value)).Index;
    }

    /// <summary>Finds a dirty occurrence's native insertion boundary, ignoring other dirty occurrences.</summary>
    /// <param name="occurrence">An attached occurrence.</param>
    /// <param name="comparison">The current value comparison.</param>
    /// <param name="oldIndex">The current rank.</param>
    /// <param name="insertionIndex">The boundary before removal; subtract one when greater than the old rank.</param>
    internal void FindPosition(Occurrence occurrence, Comparison<T> comparison, out int oldIndex, out int insertionIndex)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        if (IndexOf(occurrence) < 0)
        {
            throw new ArgumentException("The occurrence is not attached to this tree.", nameof(occurrence));
        }

        occurrence.Block!.FindPosition(occurrence, out var oldPosition, out var newPosition, (left, right) => comparison(left.Value, right.Value));
        oldIndex = oldPosition.Index;
        insertionIndex = newPosition.Index;
    }

    /// <summary>Detaches every handle and clears the root without recycling occurrence identities.</summary>
    internal void Clear()
    {
        for (var index = 0; index < Count; index++)
        {
            this[index].Block = null;
        }

        _sentinel.Left = null;
        _sentinel.LeftSize = 0;
    }

    /// <summary>Checks links, occurrence ownership, ranks, cleared slots, colors and black heights.</summary>
    /// <remarks>
    /// This diagnostic validates structure independently of mutable sort keys. Native initial sorting
    /// can retain a red root after reinsertion; ordinary insertions and removals normalize its color.
    /// </remarks>
    internal void ValidateStructure()
    {
        var occurrences = new HashSet<Occurrence>();
        var (_, count) = ValidateBlock(_sentinel.Left, _sentinel, occurrences);
        if (count == Count)
        {
            return;
        }

        throw new InvalidOperationException("The sentinel population is incorrect.");
    }

    /// <summary>Gets data-block populations in order for topology diagnostics.</summary>
    /// <returns>The block populations.</returns>
    internal int[] GetBlockSizes()
    {
        var sizes = new List<int>();
        var block = _sentinel.Left;
        if (block is null)
        {
            return [.. sizes];
        }

        while (block.Left is not null)
        {
            block = block.Left;
        }

        while (!block.IsSentinel)
        {
            sizes.Add(block.Size);
            block = block.Successor();
        }

        return [.. sizes];
    }

    /// <summary>Validates one subtree and returns its black height and population.</summary>
    /// <param name="block">The block being examined.</param>
    /// <param name="parent">The parent block.</param>
    /// <param name="occurrences">The occurrences.</param>
    /// <returns>The resulting block, position or validated subtree information.</returns>
    private static (int BlackHeight, int Count) ValidateBlock(Block? block, Block parent, HashSet<Occurrence> occurrences)
    {
        if (block is null)
        {
            return (1, 0);
        }

        ValidateLinks(block, parent);

        var left = ValidateBlock(block.Left, block, occurrences);
        var right = ValidateBlock(block.Right, block, occurrences);
        if (left.BlackHeight != right.BlackHeight || left.Count != block.LeftSize)
        {
            throw new InvalidOperationException("Invalid black height or subtree population.");
        }

        ValidateOccurrences(block, occurrences);

        return (left.BlackHeight + (block.IsRed ? 0 : 1), left.Count + block.Size + right.Count);
    }

    /// <summary>Checks parent links, block populations and native red-link rules.</summary>
    /// <param name="block">The block.</param>
    /// <param name="parent">The parent.</param>
    private static void ValidateLinks(Block block, Block parent)
    {
        var valid = ReferenceEquals(block.Parent, parent) && block.Size > 0 && block.Size <= BlockCapacity &&
            (!Block.Red(block.Right) || Block.Red(block.Left)) &&
            (!block.IsRed || (!Block.Red(block.Left) && !Block.Red(block.Right)));
        if (valid)
        {
            return;
        }

        throw new InvalidOperationException("Invalid block links, population or red links.");
    }

    /// <summary>Checks every occupied handle and every unoccupied slot.</summary>
    /// <param name="block">The block.</param>
    /// <param name="occurrences">The occurrences.</param>
    private static void ValidateOccurrences(Block block, HashSet<Occurrence> occurrences)
    {
        for (var offset = 0; offset < block.Size; offset++)
        {
            var occurrence = block.ItemAt(offset);
            if (!ReferenceEquals(occurrence.Block, block) || !occurrences.Add(occurrence))
            {
                throw new InvalidOperationException("Invalid or duplicate occurrence attachment.");
            }
        }

        for (var offset = block.Size; offset < BlockCapacity; offset++)
        {
            if (block.Data[offset] is not null)
            {
                throw new InvalidOperationException("An unused block slot retains an occurrence.");
            }
        }
    }

    /// <summary>Inserts a handle using the native predecessor-boundary and successor redistribution rules.</summary>
    /// <param name="index">The zero-based occurrence rank.</param>
    /// <param name="occurrence">The distinct occurrence handle.</param>
    private void InsertOccurrence(int index, Occurrence occurrence)
    {
        var position = _sentinel.FindIndex(index, false);
        var block = position.Block;
        if (block.IsSentinel)
        {
            block = InsertBlock(0);
            block.InsertAt(0, occurrence);
        }
        else if (block.Size < BlockCapacity)
        {
            block.InsertAt(position.Offset, occurrence);
        }
        else
        {
            var successor = block.Successor();
            Block? following = null;
            if (successor.Size >= BlockCapacity)
            {
                if (!successor.IsSentinel)
                {
                    following = successor;
                }

                successor = InsertBlock(position.Index + block.Size - position.Offset);
            }

            block.InsertAt(position.Offset, occurrence, successor, following);
        }

        _sentinel.Left!.IsRed = false;
    }

    /// <summary>Adds an empty red block between existing blocks.</summary>
    /// <param name="index">The zero-based occurrence rank.</param>
    /// <returns>The resulting block, position or validated subtree information.</returns>
    private Block InsertBlock(int index)
    {
        _sentinel.Left = Block.InsertBlock(_sentinel, _sentinel.Left, index, out var inserted);
        return inserted;
    }

    /// <summary>Removes a slot and deletes its block only when that block becomes empty.</summary>
    /// <param name="position">The position.</param>
    private void RemoveOccurrence(Position position)
    {
        var block = position.Block;
        Block.Copy(block, position.Offset + 1, block, position.Offset, block.Size - position.Offset - 1);
        block.ChangeSize(-1);
        if (block.Size == 0)
        {
            _sentinel.Left = Block.DeleteBlock(_sentinel.Left!, block.BaseIndex);
        }

        _sentinel.Left?.IsRed = false;
    }

    /// <summary>Rejects a rank outside the current sequence.</summary>
    /// <param name="index">The zero-based occurrence rank.</param>
    /// <param name="allowEnd">Whether the one-past-end rank is accepted.</param>
    private void VerifyIndex(int index, bool allowEnd = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, allowEnd ? Count : Count - 1);
    }

    /// <summary>A short-lived block position; structural mutations invalidate it.</summary>
    /// <param name="Block">The containing block.</param>
    /// <param name="Offset">The slot offset.</param>
    /// <param name="Index">The sequence rank.</param>
    internal readonly record struct Position(Block Block, int Offset, int Index);

    /// <summary>A stable handle identifying one slot independently of value equality.</summary>
    internal sealed class Occurrence
    {
        /// <summary>Initializes a new instance of the <see cref="Occurrence"/> class.</summary>
        /// <param name="owner">The creating tree.</param>
        /// <param name="identity">The unique occurrence identity.</param>
        /// <param name="value">The value carried by the occurrence.</param>
        internal Occurrence(CollectionViewLiveSortTree<T> owner, long identity, T value)
        {
            Owner = owner;
            Identity = identity;
            Value = value;
        }

        /// <summary>Gets the creating tree.</summary>
        internal CollectionViewLiveSortTree<T> Owner { get; }

        /// <summary>Gets the identity, unique within the creating tree.</summary>
        internal long Identity { get; }

        /// <summary>Gets or sets the owner value carried by this occurrence.</summary>
        internal T Value { get; set; }

        /// <summary>Gets or sets whether native position searches must ignore this occurrence.</summary>
        internal bool IsSortDirty { get; set; }

        /// <summary>Gets or sets the containing data block, or null when detached.</summary>
        internal Block? Block { get; set; }
    }
}
