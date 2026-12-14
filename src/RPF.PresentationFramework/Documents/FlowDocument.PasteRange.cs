// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs and TextRangeSerialization.cs.
namespace System.Windows.Documents;

/// <content>Gives the range of a paste the shape of WPF: it never cuts a floater or figure, and a range across parents is emptied first.</content>
public partial class FlowDocument
{
    /// <summary>Stores the generation of the content for which <see cref="_hasBlockStructure"/> was found, or a negative number.</summary>
    private long _blockStructureGeneration = -1;

    /// <summary>Stores whether a block of the document was no paragraph at <see cref="_blockStructureGeneration"/>.</summary>
    private bool _hasBlockStructure;

    /// <summary>Gets a value indicating whether a block of the document is no paragraph, which a flat rebuild of the paragraphs would destroy.</summary>
    private bool HasBlockStructure
    {
        get
        {
            var generation = LayoutGeneration;
            if (generation == _blockStructureGeneration && !HasActiveMutation)
            {
                return _hasBlockStructure;
            }

            var found = ContainsNonParagraphBlock();
            RememberBlockStructure(generation, found);
            return found;
        }
    }

    /// <summary>Widens a range that has one end inside a floater or figure to the whole block (TextRangeBase.NormalizeAnchoredBlockBoundaries).</summary>
    /// <param name="start">The first UTF-16 offset of the range, which moves in front of a block that the range starts in.</param>
    /// <param name="end">The UTF-16 offset after the range, which moves behind a block that the range ends in.</param>
    internal void NormalizeAnchoredRange(ref int start, ref int end)
    {
        if (end <= start)
        {
            return;
        }

        var segments = GetSegments();
        for (var index = 0; index < segments.Count && segments[index].Start < end; index++)
        {
            if (segments[index].Element is AnchoredBlock anchored)
            {
                WidenOver(segments[index].Start, GetBlockEnd(segments, index, anchored), ref start, ref end);
            }
        }
    }

    /// <summary>Gets the offset after the text of a floater or figure.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <param name="index">The index of the segment of the anchor.</param>
    /// <param name="anchored">The floater or figure.</param>
    /// <returns>The offset after its last segment.</returns>
    private static int GetBlockEnd(List<DocumentSegment> segments, int index, AnchoredBlock anchored)
    {
        var last = index;
        while (last + 1 < segments.Count && IsInsideAnchored(segments[last + 1], anchored))
        {
            last++;
        }

        return segments[last].Start + segments[last].Text.Length;
    }

    /// <summary>Moves the end of a range that lies inside a floater or figure out of it, when the other end lies outside.</summary>
    /// <param name="anchorStart">The offset of the anchor of the block.</param>
    /// <param name="blockEnd">The offset after the text of the block.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    private static void WidenOver(int anchorStart, int blockEnd, ref int start, ref int end)
    {
        var startInside = start > anchorStart && start < blockEnd;
        var endInside = end > anchorStart && end < blockEnd;
        if (startInside == endInside)
        {
            return;
        }

        if (startInside)
        {
            start = anchorStart;
        }
        else
        {
            end = blockEnd;
        }
    }

    /// <summary>Checks whether the two ends of a range are in paragraphs that have different parents, such as a list item and a paragraph of the document.</summary>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <returns>Whether both paragraphs were found and their parents differ.</returns>
    private bool EndsHaveDifferentParents(int start, int end) =>
        TryFindSpans(GetSegments(), start, end, out var first, out var last) && !ReferenceEquals(first.Paragraph.Parent, last.Paragraph.Parent);

    /// <summary>Empties a range whose ends are in different parents as a deletion does, then merges the content into the position that is left.</summary>
    /// <param name="start">The first replaced UTF-16 offset.</param>
    /// <param name="length">The replaced UTF-16 length.</param>
    /// <param name="fragment">The content to insert.</param>
    /// <param name="insertedLength">The UTF-16 length of the fragment that is inserted.</param>
    /// <returns>The inserted length.</returns>
    private int ReplaceAcrossParents(int start, int length, FlowDocument fragment, int insertedLength)
    {
        BeginChange();
        try
        {
            TextRangeEditParagraphs.DeleteRange(this, start, start + length);
            var merged = TryMergeFragment(start, 0, fragment, insertedLength);
            return merged >= 0 ? merged : ReplaceFlat(start, 0, fragment, insertedLength);
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Rebuilds the document as paragraphs from the text before the range, the fragment and the text after the range.</summary>
    /// <param name="start">The first replaced UTF-16 offset.</param>
    /// <param name="length">The replaced UTF-16 length.</param>
    /// <param name="fragment">The content to insert.</param>
    /// <param name="insertedLength">The UTF-16 length of the fragment that is inserted.</param>
    /// <returns>The inserted length.</returns>
    private int ReplaceFlat(int start, int length, FlowDocument fragment, int insertedLength)
    {
        var fragments = new List<DocumentFragment>();
        var destinationSegments = GetSegments();
        AddFragments(destinationSegments, 0, start, fragments, retainEmbedded: true);
        AddFragments(fragment.GetSegments(), 0, insertedLength, fragments, retainEmbedded: true);
        AddFragments(destinationSegments, start + length, PlainText.Length, fragments, retainEmbedded: true);
        BeginChange();
        try
        {
            Blocks.Clear();
            Rebuild(fragments);
        }
        finally
        {
            EndChange();
        }

        return insertedLength;
    }

    /// <summary>Finds a block of the document that is no paragraph.</summary>
    /// <returns>Whether a block is no paragraph.</returns>
    private bool ContainsNonParagraphBlock()
    {
        foreach (var block in Blocks)
        {
            if (block is not Paragraph)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps the structure found for the current content unless a mutation is active or the content changed while it was read.</summary>
    /// <param name="generation">The generation of the content that was read.</param>
    /// <param name="found">Whether a block was no paragraph.</param>
    private void RememberBlockStructure(long generation, bool found)
    {
        if (HasActiveMutation || generation != LayoutGeneration)
        {
            return;
        }

        _blockStructureGeneration = generation;
        _hasBlockStructure = found;
    }
}
