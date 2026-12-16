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

    /// <summary>Brings the copy that an earlier pagination laid out up to date with the document: the blocks at the start that did not change stay, and the others are copied again.</summary>
    /// <param name="source">The document that is paginated.</param>
    /// <param name="copy">The copy that an earlier pagination holds in its editor.</param>
    /// <param name="beforeChange">Called once before the copy changes, or when no block changes and the layout of the copy is used again.</param>
    /// <param name="sameBlocks">Receives the number of top level blocks at the start that stay as they are.</param>
    /// <returns>Whether the copy is up to date; false when it cannot be kept, which leaves it as it was, and the document is copied as a whole.</returns>
    internal static bool TryUpdateCopy(FlowDocument source, FlowDocument copy, Action beforeChange, out int sameBlocks)
    {
        sameBlocks = 0;

        // The text of a user interface element in the text is a snapshot that the copy of the editor does not keep apart from the document, so such a document is copied whole.
        if (HasInlineContainers(source) || !HaveSameShell(source, copy))
        {
            return false;
        }

        var same = CountSameBlocks(source.Blocks, copy.Blocks, out var pending);
        sameBlocks = same;
        beforeChange();
        if (same == source.Blocks.Count && same == copy.Blocks.Count)
        {
            return true;
        }

        ReplaceBlocks(source.Blocks, copy, same, pending);
        return true;
    }

    /// <summary>Counts the top level blocks at the start of the document that the copy holds as they are.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="kept">The blocks of the copy.</param>
    /// <param name="pending">Receives the copy of the first block that differs when it was made to compare it, or null.</param>
    /// <returns>The number of blocks at the start that are the same.</returns>
    private static int CountSameBlocks(BlockCollection blocks, BlockCollection kept, out Block? pending)
    {
        pending = null;
        var same = 0;
        var common = Math.Min(blocks.Count, kept.Count);
        while (same < common && !DiffersFromCopy(blocks[same], kept[same], out pending))
        {
            same++;
        }

        return same;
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
        var fresh = FlowDocument.CloneTopLevelBlock(block);
        ReplaceElements(fresh);
        _copiedBlockCount++;
        if (FlowCloneMatcher.MatchBlock(fresh, kept))
        {
            return false;
        }

        pending = fresh;
        return true;
    }

    /// <summary>Replaces the blocks of the copy from an index to the end with copies of the blocks of the document from the same index.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <param name="copy">The copy.</param>
    /// <param name="same">The number of blocks at the start that stay.</param>
    /// <param name="pending">The copy of the first block that is replaced when it was made already, or null.</param>
    private static void ReplaceBlocks(BlockCollection blocks, FlowDocument copy, int same, Block? pending)
    {
        var replacements = new List<Block>(blocks.Count - same);
        for (var index = same; index < blocks.Count; index++)
        {
            if (index == same && pending is not null)
            {
                replacements.Add(pending);
                continue;
            }

            var block = FlowDocument.CloneTopLevelBlock(blocks[index]);
            ReplaceElements(block);
            replacements.Add(block);
            _copiedBlockCount++;
        }

        copy.BeginTailEdit(same);
        try
        {
            copy.Blocks.ReplaceFrom(same, replacements);

            // The layout reads the topology of the copy next, which takes the symbols of the blocks that stayed from the topology before while the edit is open.
            _ = copy.GetSymbolSnapshot();
        }
        finally
        {
            copy.EndBlockEdit();
        }
    }

    /// <summary>Checks whether a document holds a user interface element inside its text, or a container for one.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether an inline container is in the document.</returns>
    private static bool HasInlineContainers(FlowDocument document)
    {
        var segments = document.GetSegments();
        for (var index = 0; index < segments.Count; index++)
        {
            if (segments[index].Element is InlineUIContainer)
            {
                return true;
            }
        }

        return false;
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
