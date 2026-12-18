// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Brings the copy of the document that an earlier pagination laid out up to date, so that only the blocks from the first change on are copied and attached again.</content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>Stores the number of top level blocks that were copied on the current thread, which the tests of the cost of a repagination read.</summary>
    [ThreadStatic]
    private static long _copiedBlockCount;

    /// <summary>Gets the number of top level blocks that were copied on the current thread, for a whole document or for a copy that was updated.</summary>
    internal static long CopiedBlockCount => _copiedBlockCount;

    /// <summary>Brings the copy that an earlier pagination laid out up to date: the blocks at the start and at the end that did not change stay, the others are copied again.</summary>
    /// <param name="source">The document that is paginated.</param>
    /// <param name="copy">The copy that an earlier pagination holds in its editor.</param>
    /// <param name="beforeChange">Called once before the copy changes, or when no block changes and the layout of the copy is used again.</param>
    /// <param name="sameBlocks">Receives the number of top level blocks at the start that stay as they are.</param>
    /// <param name="tailBlocks">Receives the number of top level blocks at the end that stay as they are, after the blocks at the start.</param>
    /// <returns>Whether the copy is up to date; false when it cannot be kept, which leaves it as it was, and the document is copied as a whole.</returns>
    internal static bool TryUpdateCopy(FlowDocument source, FlowDocument copy, Action beforeChange, out int sameBlocks, out int tailBlocks)
    {
        sameBlocks = 0;
        tailBlocks = 0;
        if (!HaveSameShell(source, copy))
        {
            return false;
        }

        // The blocks that equal their copy as they are come first, so that a block is copied to compare it only where no such block can take its place.
        var blocks = source.Blocks;
        var kept = copy.Blocks;
        var common = Math.Min(blocks.Count, kept.Count);
        var same = CountMatchingBlocks(blocks, kept, common);
        var tail = CountMatchingTail(blocks, kept, common - same);
        same = CountSameBlocks(blocks, kept, same, common - tail, out var pending);
        tail = CountSameTail(blocks, kept, same, tail, out var pendingLast);
        sameBlocks = same;
        tailBlocks = tail;
        beforeChange();
        if (same == blocks.Count && same == kept.Count)
        {
            return true;
        }

        ReplaceBlocks(blocks, copy, same, tail, pending, pendingLast);
        return true;
    }

    /// <summary>Counts the top level blocks at the start of the document that equal the blocks of the copy as they are.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="kept">The blocks of the copy.</param>
    /// <param name="limit">The number of blocks that both have.</param>
    /// <returns>The number of blocks at the start that equal their copy.</returns>
    private static int CountMatchingBlocks(BlockCollection blocks, BlockCollection kept, int limit)
    {
        var same = 0;
        while (same < limit && FlowCloneMatcher.MatchBlock(blocks[same], kept[same]))
        {
            same++;
        }

        return same;
    }

    /// <summary>Counts the top level blocks at the end of the document that equal the blocks at the end of the copy as they are.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="kept">The blocks of the copy.</param>
    /// <param name="limit">The number of blocks that can be counted.</param>
    /// <returns>The number of blocks at the end that equal their copy.</returns>
    private static int CountMatchingTail(BlockCollection blocks, BlockCollection kept, int limit)
    {
        var tail = 0;
        while (tail < limit && FlowCloneMatcher.MatchBlock(blocks[blocks.Count - 1 - tail], kept[kept.Count - 1 - tail]))
        {
            tail++;
        }

        return tail;
    }

    /// <summary>Counts the top level blocks at the start of the document that the copy holds as they are, also when a block equals only a new copy of itself.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="kept">The blocks of the copy.</param>
    /// <param name="same">The number of blocks at the start that equal their copy as they are.</param>
    /// <param name="limit">The number of blocks that can be counted, which leaves out the blocks at the end that equal their copy.</param>
    /// <param name="pending">Receives the copy of the first block that differs when it was made to compare it, or null.</param>
    /// <returns>The number of blocks at the start that are the same.</returns>
    private static int CountSameBlocks(BlockCollection blocks, BlockCollection kept, int same, int limit, out Block? pending)
    {
        pending = null;
        while (same < limit && !DiffersFromCopy(blocks[same], kept[same], out pending))
        {
            same++;
        }

        return same;
    }

    /// <summary>Counts the top level blocks at the end of the document that the copy holds as they are, after the blocks at the start that are the same.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="kept">The blocks of the copy.</param>
    /// <param name="same">The number of blocks at the start that are the same.</param>
    /// <param name="tail">The number of blocks at the end that equal their copy as they are.</param>
    /// <param name="pending">Receives the copy of the last block that differs when it was made to compare it, or null.</param>
    /// <returns>The number of blocks at the end that are the same.</returns>
    private static int CountSameTail(BlockCollection blocks, BlockCollection kept, int same, int tail, out Block? pending)
    {
        pending = null;
        var limit = Math.Min(blocks.Count, kept.Count) - same;

        // When both have as many blocks, the last pair that can be counted is the first pair that differs, which was compared already.
        var known = blocks.Count == kept.Count ? limit - 1 : -1;
        while (tail < limit && tail != known && !DiffersFromCopy(blocks[blocks.Count - 1 - tail], kept[kept.Count - 1 - tail], out pending))
        {
            tail++;
        }

        return tail;
    }

    /// <summary>Checks whether a block of the copy differs from the block of the document.</summary>
    /// <param name="block">The block of the document.</param>
    /// <param name="kept">The block of the copy.</param>
    /// <param name="pending">Receives the new copy of the block when it differs from the block of the copy and had to be made to find out.</param>
    /// <returns>Whether the blocks differ.</returns>
    private static bool DiffersFromCopy(Block block, Block kept, out Block? pending)
    {
        pending = null;
        if (FlowCloneMatcher.MatchBlock(block, kept))
        {
            return false;
        }

        // A block that sets what a copy does not copy is never equal to its copy, so the copy that it would be is compared instead.
        var fresh = FlowDocument.CloneTopLevelBlock(block, InlineStandIn);
        ReplaceElements(fresh);
        _copiedBlockCount++;
        if (FlowCloneMatcher.MatchBlock(fresh, kept))
        {
            return false;
        }

        pending = fresh;
        return true;
    }

    /// <summary>Replaces the blocks of the copy between the blocks at the start and at the end that stay with copies of the blocks of the document between them.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="copy">The copy.</param>
    /// <param name="same">The number of blocks at the start that stay.</param>
    /// <param name="tail">The number of blocks at the end that stay.</param>
    /// <param name="pending">The copy of the first block that is replaced when it was made already, or null.</param>
    /// <param name="pendingLast">The copy of the last block that is replaced when it was made already, or null.</param>
    private static void ReplaceBlocks(BlockCollection blocks, FlowDocument copy, int same, int tail, Block? pending, Block? pendingLast)
    {
        var end = blocks.Count - tail;
        var replacements = new List<Block>(end - same);
        for (var index = same; index < end; index++)
        {
            if (index == same && pending is not null)
            {
                replacements.Add(pending);
                continue;
            }

            if (index == end - 1 && pendingLast is not null)
            {
                replacements.Add(pendingLast);
                continue;
            }

            var block = FlowDocument.CloneTopLevelBlock(blocks[index], InlineStandIn);
            ReplaceElements(block);
            replacements.Add(block);
            _copiedBlockCount++;
        }

        var span = copy.Blocks.Count - tail - same;
        copy.BeginRangeEdit(same, span);
        try
        {
            copy.Blocks.ReplaceRange(same, span, replacements);

            // The layout reads the topology of the copy next, which takes the symbols of the blocks that stayed from the topology before while the edit is open.
            _ = copy.GetSymbolSnapshot();
        }
        finally
        {
            copy.EndBlockEdit();
        }
    }

    /// <summary>Checks whether the copy has the values that a new copy of the document has: what the document sets itself and the text options it inherits from its viewer.</summary>
    /// <param name="source">The document.</param>
    /// <param name="copy">The copy.</param>
    /// <returns>Whether a new copy of the document would have the values of the copy.</returns>
    private static bool HaveSameShell(FlowDocument source, FlowDocument copy)
    {
        var shell = source.CreateShell();
        CopyInheritedTextOptions(source, shell);
        return FlowCloneMatcher.HaveSameValues(shell, copy);
    }
}
