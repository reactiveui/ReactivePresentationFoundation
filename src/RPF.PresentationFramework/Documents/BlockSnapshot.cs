// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Holds detached copies of the top level blocks of a document for editor history, which a later snapshot shares for every block that an edit did not change.</summary>
/// <remarks>The blocks are held in chunks, so that replacing the blocks of one edit copies the table of chunks and the chunks it changes, not the whole list.</remarks>
internal sealed class BlockSnapshot
{
    /// <summary>The number of bits that the position in a chunk takes.</summary>
    private const int ChunkBits = 6;

    /// <summary>The number of blocks in a full chunk.</summary>
    private const int ChunkSize = 1 << ChunkBits;

    /// <summary>The mask that finds the position in a chunk.</summary>
    private const int ChunkMask = ChunkSize - 1;

    /// <summary>The chunks of blocks, all of them full except the last.</summary>
    private readonly Block[][] _chunks;

    /// <summary>Initializes a new instance of the <see cref="BlockSnapshot"/> class.</summary>
    /// <param name="shell">The document without blocks that holds the formatting of the document and the placeholders of its embedded elements.</param>
    /// <param name="chunks">The chunks of blocks.</param>
    /// <param name="count">The number of blocks.</param>
    private BlockSnapshot(FlowDocument shell, Block[][] chunks, int count)
    {
        Shell = shell;
        _chunks = chunks;
        Count = count;
    }

    /// <summary>Gets the document without blocks that holds the formatting of the document and the placeholders of its embedded elements.</summary>
    internal FlowDocument Shell { get; }

    /// <summary>Gets the number of blocks.</summary>
    internal int Count { get; }

    /// <summary>Gets a block.</summary>
    /// <param name="index">The index of the block.</param>
    /// <returns>The detached copy of the block.</returns>
    internal Block this[int index] => _chunks[index >> ChunkBits][index & ChunkMask];

    /// <summary>Creates a snapshot of blocks.</summary>
    /// <param name="shell">The document without blocks.</param>
    /// <param name="blocks">The detached copies of the blocks.</param>
    /// <returns>The snapshot.</returns>
    internal static BlockSnapshot Create(FlowDocument shell, Block[] blocks)
    {
        var chunks = new Block[(blocks.Length + ChunkMask) >> ChunkBits][];
        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            var first = chunk << ChunkBits;
            var items = new Block[Math.Min(ChunkSize, blocks.Length - first)];
            Array.Copy(blocks, first, items, 0, items.Length);
            chunks[chunk] = items;
        }

        return new(shell, chunks, blocks.Length);
    }

    /// <summary>Creates the snapshot in which blocks replace a range of the blocks of this snapshot, and every other block is shared.</summary>
    /// <param name="start">The index of the first replaced block.</param>
    /// <param name="removed">The number of replaced blocks.</param>
    /// <param name="inserted">The detached copies that take their place.</param>
    /// <returns>The snapshot.</returns>
    internal BlockSnapshot Replace(int start, int removed, Block[] inserted)
    {
        if (removed == 0 && inserted.Length == 0)
        {
            return this;
        }

        var count = Count - removed + inserted.Length;
        var chunks = new Block[(count + ChunkMask) >> ChunkBits][];
        var firstChanged = start >> ChunkBits;
        if (removed == inserted.Length)
        {
            Array.Copy(_chunks, chunks, chunks.Length);
            var lastChanged = (start + removed - 1) >> ChunkBits;
            for (var chunk = firstChanged; chunk <= lastChanged; chunk++)
            {
                chunks[chunk] = (Block[])_chunks[chunk].Clone();
            }

            for (var index = 0; index < inserted.Length; index++)
            {
                var position = start + index;
                chunks[position >> ChunkBits][position & ChunkMask] = inserted[index];
            }

            return new(Shell, chunks, count);
        }

        Array.Copy(_chunks, chunks, Math.Min(firstChanged, chunks.Length));
        for (var chunk = firstChanged; chunk < chunks.Length; chunk++)
        {
            var first = chunk << ChunkBits;
            var items = new Block[Math.Min(ChunkSize, count - first)];
            for (var offset = 0; offset < items.Length; offset++)
            {
                items[offset] = ItemAfterReplace(first + offset, start, removed, inserted);
            }

            chunks[chunk] = items;
        }

        return new(Shell, chunks, count);
    }

    /// <summary>Finds the block at an index of the snapshot that replaces a range.</summary>
    /// <param name="index">The index in the new snapshot.</param>
    /// <param name="start">The index of the first replaced block.</param>
    /// <param name="removed">The number of replaced blocks.</param>
    /// <param name="inserted">The blocks that take the place of the range.</param>
    /// <returns>The block.</returns>
    private Block ItemAfterReplace(int index, int start, int removed, Block[] inserted)
    {
        if (index < start)
        {
            return this[index];
        }

        return index < start + inserted.Length ? inserted[index - start] : this[index - inserted.Length + removed];
    }
}
