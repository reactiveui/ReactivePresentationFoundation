// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0 RBNode.cs, licensed to the .NET Foundation
// under the MIT license. See CollectionViewLiveSortTree.cs for source provenance.

namespace System.Windows.Data;

/// <summary>Maintains occurrence order in persistent native-sized blocks.</summary>
internal sealed partial class CollectionViewLiveSortTree<T>
{
    /// <summary>A composed data block, or the non-data root sentinel.</summary>
    internal sealed partial class Block
    {
        /// <summary>The number of blocks used when splitting two full native blocks.</summary>
        private const int SplitBlockCount = 3;

        /// <summary>Initializes a new instance of the <see cref="Block"/> class.</summary>
        /// <param name="isSentinel">Whether this block is the non-data root sentinel.</param>
        internal Block(bool isSentinel = false)
        {
            IsSentinel = isSentinel;
            Size = isSentinel ? BlockCapacity : 0;
        }

        /// <summary>Gets the slots; unused slots are null.</summary>
        internal Occurrence?[] Data { get; } = new Occurrence?[BlockCapacity];

        /// <summary>Gets whether this block is the root sentinel.</summary>
        internal bool IsSentinel { get; }

        /// <summary>Gets or sets the left subtree.</summary>
        internal Block? Left { get; set; }

        /// <summary>Gets or sets the right subtree.</summary>
        internal Block? Right { get; set; }

        /// <summary>Gets or sets the parent, including the sentinel.</summary>
        internal Block? Parent { get; set; }

        /// <summary>Gets or sets whether the incoming link is red.</summary>
        internal bool IsRed { get; set; }

        /// <summary>Gets or sets the occupied slot population.</summary>
        internal int Size { get; set; }

        /// <summary>Gets or sets the left subtree occurrence population.</summary>
        internal int LeftSize { get; set; }

        /// <summary>Gets the current rank of this block's first slot.</summary>
        internal int BaseIndex
        {
            get
            {
                var index = LeftSize;
                for (var block = this; block.Parent is { } parent; block = parent)
                {
                    if (ReferenceEquals(block, parent.Right))
                    {
                        index += parent.LeftSize + parent.Size;
                    }
                }

                return index;
            }
        }

        /// <summary>Checks an incoming link's color, treating missing children as black.</summary>
        /// <param name="block">The block being examined.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal static bool Red(Block? block) => block is { IsRed: true };

        /// <summary>Copies native slot ranges and updates every destination occurrence attachment.</summary>
        /// <param name="source">The source.</param>
        /// <param name="sourceOffset">The source offset.</param>
        /// <param name="destination">The destination.</param>
        /// <param name="destinationOffset">The destination offset.</param>
        /// <param name="count">The count.</param>
        internal static void Copy(Block source, int sourceOffset, Block destination, int destinationOffset, int count)
        {
            Array.Copy(source.Data, sourceOffset, destination.Data, destinationOffset, count);
            if (ReferenceEquals(source, destination))
            {
                return;
            }

            for (var index = destinationOffset; index < destinationOffset + count; index++)
            {
                destination.ItemAt(index).Block = destination;
            }
        }

        /// <summary>Inserts an empty red block at an existing block boundary and restores native colors.</summary>
        /// <param name="parent">The parent block.</param>
        /// <param name="block">The block being examined.</param>
        /// <param name="index">The zero-based occurrence rank.</param>
        /// <param name="inserted">The newly created empty block.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal static Block InsertBlock(Block parent, Block? block, int index, out Block inserted)
        {
            if (block is null)
            {
                inserted = new Block { Parent = parent, IsRed = true };
                return inserted;
            }

            if (index <= block.LeftSize)
            {
                block.Left = InsertBlock(block, block.Left, index, out inserted);
            }
            else
            {
                block.Right = InsertBlock(block, block.Right, index - block.LeftSize - block.Size, out inserted);
            }

            return Fixup(block);
        }

        /// <summary>Deletes an empty block using native top-down color borrowing.</summary>
        /// <param name="block">The block.</param>
        /// <param name="index">The index.</param>
        /// <returns>The resulting block, position or range.</returns>
        internal static Block? DeleteBlock(Block block, int index)
        {
            if (index < block.LeftSize || (index == block.LeftSize && block.Size > 0))
            {
                if (!Red(block.Left) && !Red(block.Left!.Left))
                {
                    block = MoveRedLeft(block);
                }

                block.Left = DeleteBlock(block.Left!, index);
                return Fixup(block);
            }

            var result = DeleteAtOrRight(block, index);
            return result is null ? null : Fixup(result);
        }

        /// <summary>Gets an occupied slot.</summary>
        /// <param name="offset">The slot offset within the block.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal Occurrence ItemAt(int offset) => Data[offset]!;

        /// <summary>Gets a handle's position by reference; values never participate.</summary>
        /// <param name="occurrence">The distinct occurrence handle.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal int OffsetOf(Occurrence occurrence) => Array.IndexOf(Data, occurrence, 0, Size);

        /// <summary>Finds an existing slot or a predecessor-side insertion boundary.</summary>
        /// <param name="index">The zero-based occurrence rank.</param>
        /// <param name="exists">The exists.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal Position FindIndex(int index, bool exists)
        {
            var delta = exists ? 1 : 0;
            if (index + delta <= LeftSize)
            {
                return Left is null ? new(this, 0, 0) : Left.FindIndex(index, exists);
            }

            if (index < LeftSize + Size)
            {
                return new(this, index - LeftSize, index);
            }

            if (Right is null)
            {
                return new(this, Size, LeftSize + Size);
            }

            var position = Right.FindIndex(index - LeftSize - Size, exists);
            return position with { Index = position.Index + LeftSize + Size };
        }

        /// <summary>Finds the next in-order block, including the terminal sentinel.</summary>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        internal Block Successor()
        {
            if (Right is { } right)
            {
                while (right.Left is not null)
                {
                    right = right.Left;
                }

                return right;
            }

            var block = this;
            var parent = block.Parent!;
            while (ReferenceEquals(parent.Right, block))
            {
                block = parent;
                parent = block.Parent!;
            }

            return parent;
        }

        /// <summary>Inserts into this block, splitting and redistributing exactly at native boundaries.</summary>
        /// <param name="offset">The slot offset within the block.</param>
        /// <param name="occurrence">The distinct occurrence handle.</param>
        /// <param name="successor">The successor.</param>
        /// <param name="following">The following.</param>
        internal void InsertAt(int offset, Occurrence occurrence, Block? successor = null, Block? following = null)
        {
            if (Size < BlockCapacity)
            {
                Copy(this, offset, this, offset + 1, Size - offset);
                SetItem(offset, occurrence);
                ChangeSize(1);
                return;
            }

            if (successor is null)
            {
                throw new InvalidOperationException("A full block requires a successor with room.");
            }

            if (successor.Size == 0)
            {
                if (following is null)
                {
                    // Appending keeps the preceding block full, rather than dividing it in half.
                    if (offset < BlockCapacity)
                    {
                        successor.InsertAt(0, ItemAt(BlockCapacity - 1));
                        Copy(this, offset, this, offset + 1, BlockCapacity - offset - 1);
                        SetItem(offset, occurrence);
                    }
                    else
                    {
                        successor.InsertAt(0, occurrence);
                    }
                }
                else
                {
                    SplitThree(offset, occurrence, successor, following);
                }

                return;
            }

            Redistribute(offset, occurrence, successor);
        }

        /// <summary>Propagates a population change through every ancestor's affected left subtree.</summary>
        /// <param name="delta">The delta.</param>
        internal void ChangeSize(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            for (var index = Size + delta; index < Size; index++)
            {
                Data[index] = null;
            }

            Size += delta;
            for (var block = this; block.Parent is { } parent; block = parent)
            {
                if (ReferenceEquals(parent.Left, block))
                {
                    parent.LeftSize += delta;
                }
            }
        }

        /// <summary>Assigns a slot and attaches the occurrence to this block.</summary>
        /// <param name="offset">The slot offset within the block.</param>
        /// <param name="occurrence">The distinct occurrence handle.</param>
        internal void SetItem(int offset, Occurrence occurrence)
        {
            Data[offset] = occurrence;
            occurrence.Block = this;
        }

        /// <summary>Deletes the current empty block or descends right with native color borrowing.</summary>
        /// <param name="block">The block.</param>
        /// <param name="index">The index.</param>
        /// <returns>The resulting block, position or range.</returns>
        private static Block? DeleteAtOrRight(Block block, int index)
        {
            var deleteHere = index == block.LeftSize;
            if (Red(block.Left))
            {
                block = block.RotateRight();
                deleteHere = false;
            }

            if (deleteHere && block.Right is null)
            {
                return null;
            }

            if (!Red(block.Right) && !Red(block.Right!.Left))
            {
                var previous = block;
                block = MoveRedRight(block);
                deleteHere = deleteHere && ReferenceEquals(previous, block);
            }

            if (deleteHere)
            {
                block.Right = DeleteLeftmost(block.Right!, out var substitute);
                return Substitute(block, substitute);
            }

            block.Right = DeleteBlock(block.Right!, index - block.LeftSize - block.Size);
            return block;
        }

        /// <summary>Substitutes an intact successor block without copying its occurrence slots.</summary>
        /// <param name="block">The block.</param>
        /// <param name="substitute">The substitute.</param>
        /// <returns>The resulting block, position or range.</returns>
        private static Block Substitute(Block block, Block substitute)
        {
            substitute.Left = block.Left;
            substitute.Right = block.Right;
            substitute.LeftSize = block.LeftSize;
            substitute.Parent = block.Parent;
            substitute.IsRed = block.IsRed;
            if (substitute.Left is not null)
            {
                substitute.Left.Parent = substitute;
            }

            if (substitute.Right is not null)
            {
                substitute.Right.Parent = substitute;
            }

            return substitute;
        }

        /// <summary>Deletes the leftmost block and returns its intact data as a substitution.</summary>
        /// <param name="block">The block being examined.</param>
        /// <param name="leftmost">The removed leftmost block.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Block? DeleteLeftmost(Block block, out Block leftmost)
        {
            if (block.Left is null)
            {
                leftmost = block;
                return null;
            }

            if (!Red(block.Left) && !Red(block.Left.Left))
            {
                block = MoveRedLeft(block);
            }

            block.Left = DeleteLeftmost(block.Left!, out leftmost);
            block.LeftSize -= leftmost.Size;
            return Fixup(block);
        }

        /// <summary>Restores left-leaning links after an insertion or deletion.</summary>
        /// <param name="block">The block being examined.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Block Fixup(Block block)
        {
            if (!Red(block.Left) && Red(block.Right))
            {
                block = block.RotateLeft();
            }

            if (Red(block.Left) && Red(block.Left!.Left))
            {
                block = block.RotateRight();
            }

            if (Red(block.Left) && Red(block.Right))
            {
                block.ColorFlip();
            }

            return block;
        }

        /// <summary>Borrows red links for a rightward deletion step.</summary>
        /// <param name="block">The block being examined.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Block MoveRedRight(Block block)
        {
            block.ColorFlip();
            if (Red(block.Left!.Left))
            {
                block = block.RotateRight();
                block.ColorFlip();
            }

            return block;
        }

        /// <summary>Borrows red links for a leftward deletion step.</summary>
        /// <param name="block">The block being examined.</param>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private static Block MoveRedLeft(Block block)
        {
            block.ColorFlip();
            if (Red(block.Right!.Left))
            {
                block.Right = block.Right.RotateRight();
                block = block.RotateLeft();
                block.ColorFlip();
            }

            return block;
        }

        /// <summary>Splits two full blocks into three, moving one Third from each outer block.</summary>
        /// <param name="offset">The slot offset within the block.</param>
        /// <param name="occurrence">The distinct occurrence handle.</param>
        /// <param name="successor">The successor.</param>
        /// <param name="following">The following.</param>
        private void SplitThree(int offset, Occurrence occurrence, Block successor, Block following)
        {
            const int Third = BlockCapacity / SplitBlockCount;
            Copy(successor, 0, successor, Third, successor.Size);
            Copy(this, BlockCapacity - Third, successor, 0, Third);
            Copy(following, 0, successor, Third + successor.Size, Third);
            Copy(following, Third, following, 0, BlockCapacity - Third);
            if (offset <= BlockCapacity - Third)
            {
                Copy(this, offset, this, offset + 1, BlockCapacity - Third - offset);
                SetItem(offset, occurrence);
                ChangeSize(1 - Third);
                successor.ChangeSize(Third + Third);
            }
            else
            {
                var destination = offset - (BlockCapacity - Third);
                Copy(successor, destination, successor, destination + 1, successor.Size + Third + Third - destination);
                successor.SetItem(destination, occurrence);
                ChangeSize(-Third);
                successor.ChangeSize(Third + Third + 1);
            }

            following.ChangeSize(-Third);
        }

        /// <summary>Redistributes a full block and its occupied successor into two balanced populations.</summary>
        /// <param name="offset">The slot offset within the block.</param>
        /// <param name="occurrence">The distinct occurrence handle.</param>
        /// <param name="successor">The successor.</param>
        private void Redistribute(int offset, Occurrence occurrence, Block successor)
        {
            var size = (Size + successor.Size + 1) / MidpointDivisor;
            if (offset < size)
            {
                Copy(successor, 0, successor, BlockCapacity - size + 1, successor.Size);
                Copy(this, size - 1, successor, 0, BlockCapacity - size + 1);
                Copy(this, offset, this, offset + 1, size - 1 - offset);
                SetItem(offset, occurrence);
            }
            else
            {
                Copy(successor, 0, successor, BlockCapacity - size, successor.Size);
                Copy(this, size, successor, 0, BlockCapacity - size);
                Copy(successor, offset - size, successor, offset - size + 1, successor.Size + BlockCapacity - offset);
                successor.SetItem(offset - size, occurrence);
            }

            ChangeSize(size - BlockCapacity);
            successor.ChangeSize(BlockCapacity - size + 1);
        }

        /// <summary>Rotates a red right link left and adjusts both rank populations and parent links.</summary>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Block RotateLeft()
        {
            var block = Right!;
            block.LeftSize += LeftSize + Size;
            block.IsRed = IsRed;
            block.Parent = Parent;
            Right = block.Left;
            if (Right is not null)
            {
                Right.Parent = this;
            }

            block.Left = this;
            IsRed = true;
            Parent = block;
            return block;
        }

        /// <summary>Rotates a red left link right and adjusts both rank populations and parent links.</summary>
        /// <returns>The resulting block, position or validated subtree information.</returns>
        private Block RotateRight()
        {
            var block = Left!;
            LeftSize -= block.LeftSize + block.Size;
            block.IsRed = IsRed;
            block.Parent = Parent;
            Left = block.Right;
            if (Left is not null)
            {
                Left.Parent = this;
            }

            block.Right = this;
            IsRed = true;
            Parent = block;
            return block;
        }

        /// <summary>Flips a populated node family while borrowing or returning a red link.</summary>
        private void ColorFlip()
        {
            IsRed = !IsRed;
            Left!.IsRed = !Left.IsRed;
            Right!.IsRed = !Right.IsRed;
        }
    }
}
