// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Lists the segments of the top level blocks around an offset, so that an edit at the caret does not list the segments of the whole document.</summary>
public partial class FlowDocument
{
    /// <summary>Gets the topology of the document when it holds a chunk for each top level block, which tells where the text of each block starts.</summary>
    /// <returns>The snapshot, or null when the document has no block.</returns>
    internal TextSymbolSnapshot? GetBlockSnapshot()
    {
        var snapshot = GetSymbolSnapshot();
        return snapshot.BlockCount > 0 && snapshot.BlockCount == BlockItems.Count ? snapshot : null;
    }

    /// <summary>Adds the segments of one top level block to a list.</summary>
    /// <param name="snapshot">The topology of the document, from <see cref="GetBlockSnapshot"/>.</param>
    /// <param name="block">The index of the block.</param>
    /// <param name="segments">The list that receives the segments.</param>
    /// <returns>Whether the segments end where the topology says that the text of the block ends, which they do unless the topology and the blocks disagree.</returns>
    internal bool TryAppendBlockSegments(TextSymbolSnapshot snapshot, int block, List<DocumentSegment> segments)
    {
        var offset = snapshot.GetBlockTextStart(block);
        AppendBlock(BlockItems[block], segments, ref offset);
        return offset == snapshot.GetBlockTextStart(block + 1);
    }

    /// <summary>Lists the segments of the top level blocks that hold a range of text, and the first segment after them, with their offsets in the whole document.</summary>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <returns>The segments, or null when the document has no block or its topology and its blocks disagree.</returns>
    /// <remarks>A pass that visits only the segments that touch the range and the one after them cannot tell this list from the list of the whole document.</remarks>
    internal List<DocumentSegment>? TryGetSegmentsAround(int start, int end)
    {
        if (GetBlockSnapshot() is not { } snapshot)
        {
            return null;
        }

        var first = snapshot.FindBlockAt(start);
        var last = end > start ? snapshot.FindBlockAt(end - 1) : first;
        var segments = new List<DocumentSegment>();
        for (var block = first; block <= last; block++)
        {
            if (!TryAppendBlockSegments(snapshot, block, segments))
            {
                return null;
            }
        }

        var inRange = segments.Count;
        for (var block = last + 1; block < snapshot.BlockCount && segments.Count == inRange; block++)
        {
            if (!TryAppendBlockSegments(snapshot, block, segments))
            {
                return null;
            }
        }

        return segments;
    }
}
