// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Pastes a fragment that holds lists, tables or block containers into a document, splitting the paragraph at the insertion point and keeping the blocks around it.</content>
public partial class FlowDocument
{
    /// <summary>Checks whether a segment keeps a document from being merged: a run that holds a line break character.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>Whether the document cannot be merged.</returns>
    private static bool IsUnmergeable(DocumentSegment segment) =>
        segment.Element is Run && segment.Text.AsSpan().IndexOfAny('\r', '\n') >= 0;

    /// <summary>Finds the paragraphs that hold the two ends of a range, among them the paragraphs inside floaters and figures.</summary>
    /// <param name="segments">The text segments of the document.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <param name="first">Receives the paragraph that holds the start.</param>
    /// <param name="last">Receives the paragraph that holds the end.</param>
    /// <returns>Whether both paragraphs were found and the document can be merged.</returns>
    private static bool TryFindSpans(List<DocumentSegment> segments, int start, int end, out ParagraphSpan first, out ParagraphSpan last)
    {
        var scan = new SpanScan(start, end);
        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (IsUnmergeable(segment))
            {
                break;
            }

            if (scan.Add(segment))
            {
                first = scan.First;
                last = scan.Last;
                return true;
            }
        }

        first = default;
        last = default;
        return false;
    }

    /// <summary>Gets the collection of blocks that an element holds.</summary>
    /// <param name="parent">The parent of a paragraph.</param>
    /// <returns>The collection, or null when the parent holds the paragraph in another way.</returns>
    private static BlockCollection? GetBlockCollection(DependencyObject? parent) => parent switch
    {
        FlowDocument document => document.Blocks,
        Section section => section.Blocks,
        ListItem item => item.Blocks,
        TableCell cell => cell.Blocks,
        AnchoredBlock anchored => anchored.Blocks,
        _ => null,
    };

    /// <summary>Builds a paragraph from a part of the text of another paragraph, keeping the elements that are embedded in it.</summary>
    /// <param name="target">The paragraphs and blocks of the range.</param>
    /// <param name="source">The paragraph.</param>
    /// <param name="from">The first offset of the part.</param>
    /// <param name="to">The offset after the part.</param>
    /// <returns>The new paragraph with the properties of the source.</returns>
    private static Paragraph CreatePiece(MergeTarget target, in ParagraphSpan source, int from, int to)
    {
        var fragments = new List<DocumentFragment>();
        AddFragments(target.Segments, from, to, fragments, retainEmbedded: true);
        var scratch = new FlowDocument();
        scratch.Rebuild(fragments);
        var piece = (Paragraph)scratch.Blocks[0];
        scratch.Blocks.Clear();
        CopyBlockShell(source.Paragraph, piece);
        return piece;
    }

    /// <summary>Replaces the blocks of a range by the two halves and the blocks of the fragment.</summary>
    /// <param name="merge">The halves and the place of the range.</param>
    /// <param name="fragment">The content to insert.</param>
    /// <param name="open">Whether the last paragraph of the fragment goes on in the text that follows the range.</param>
    private static void ApplyMerge(in MergePlacement merge, FlowDocument fragment, bool open)
    {
        var source = fragment.Blocks;
        var mergeFirst = MergeFirst(in merge, source);
        var placement = merge with { JoinsTail = mergeFirst && source.Count == 1 && open };
        if (placement.JoinsTail)
        {
            CopyInlinesTo(placement.Head, placement.Tail);
        }

        var mergeLast = MergeLast(in placement, source, open);
        var blocks = placement.Target.Blocks;
        var keepHead = placement.KeepsHead(mergeFirst);
        var keepTail = placement.KeepsTail(mergeLast);
        var at = RemoveCovered(in placement);
        if (keepHead && !placement.ReuseHead)
        {
            blocks.Insert(at, placement.Head);
            at++;
        }

        var inserted = at;
        at = InsertCopies(blocks, at, source, mergeFirst ? 1 : 0, mergeLast ? source.Count - 1 : source.Count);
        if (keepTail && !placement.ReuseTail)
        {
            blocks.Insert(at, placement.Tail);
        }

        MergeListsAround(blocks, inserted, at);
    }

    /// <summary>Merges the lists that were inserted with the lists that touch them, as TextRangeEditLists.MergeListsAroundNormalizedPosition does after a paste.</summary>
    /// <param name="blocks">The blocks that hold the inserted blocks.</param>
    /// <param name="first">The index of the first inserted block.</param>
    /// <param name="end">The index after the last inserted block.</param>
    private static void MergeListsAround(BlockCollection blocks, int first, int end)
    {
        if (end <= first)
        {
            return;
        }

        if (end < blocks.Count && blocks[end - 1] is List last && blocks[end] is List after)
        {
            TextEditorLists.MergeLists(last, after);
        }

        if (first > 0 && blocks[first - 1] is List before && blocks[first] is List inserted)
        {
            TextEditorLists.MergeLists(before, inserted);
        }
    }

    /// <summary>Joins the first paragraph of the fragment to the paragraph before the range.</summary>
    /// <param name="placement">The halves and the place of the range.</param>
    /// <param name="source">The blocks of the fragment.</param>
    /// <returns>Whether the first block is a paragraph, whose inlines now end the first half.</returns>
    private static bool MergeFirst(in MergePlacement placement, BlockCollection source)
    {
        if (source[0] is not Paragraph first)
        {
            return false;
        }

        CopyInlinesTo(placement.Head, first);
        return true;
    }

    /// <summary>Joins the last paragraph of the fragment to the paragraph after the range when it goes on in the text that follows.</summary>
    /// <param name="placement">The halves and the place of the range.</param>
    /// <param name="source">The blocks of the fragment.</param>
    /// <param name="open">Whether the last paragraph of the fragment goes on in the text that follows the range.</param>
    /// <returns>Whether the last block is a paragraph, whose inlines now start the second half.</returns>
    private static bool MergeLast(in MergePlacement placement, BlockCollection source, bool open)
    {
        if (source.Count < 2 || !open || source[source.Count - 1] is not Paragraph last)
        {
            return false;
        }

        PrependInlines(placement.Tail, last);
        return true;
    }

    /// <summary>Removes the blocks that the range covers, except the paragraphs that stay as they are.</summary>
    /// <param name="placement">The halves and the place of the range.</param>
    /// <returns>The index where the new blocks go.</returns>
    private static int RemoveCovered(in MergePlacement placement)
    {
        var removeFrom = placement.ReuseHead ? placement.Target.FirstIndex + 1 : placement.Target.FirstIndex;
        var removeTo = placement.ReuseTail ? placement.Target.LastIndex - 1 : placement.Target.LastIndex;
        for (var index = removeTo; index >= removeFrom; index--)
        {
            placement.Target.Blocks.RemoveAt(index);
        }

        return removeFrom;
    }

    /// <summary>Inserts copies of a part of the blocks of the fragment.</summary>
    /// <param name="blocks">The blocks that receive the copies.</param>
    /// <param name="at">The index of the first copy.</param>
    /// <param name="source">The blocks of the fragment.</param>
    /// <param name="from">The index of the first block to copy.</param>
    /// <param name="to">The index after the last block to copy.</param>
    /// <returns>The index after the last copy.</returns>
    private static int InsertCopies(BlockCollection blocks, int at, BlockCollection source, int from, int to)
    {
        for (var index = from; index < to; index++)
        {
            var clone = CloneBlock(source[index]);
            source[index].CopyFormattingTo(clone);
            blocks.Insert(at, clone);
            at++;
        }

        return at;
    }

    /// <summary>Adds copies of the inlines of a paragraph at the end of another paragraph.</summary>
    /// <param name="target">The paragraph that receives the copies.</param>
    /// <param name="source">The paragraph whose inlines are copied.</param>
    private static void CopyInlinesTo(Paragraph target, Paragraph source)
    {
        foreach (var inline in source.Inlines)
        {
            target.Inlines.Add(CloneInline(inline));
        }
    }

    /// <summary>Adds copies of the inlines of a paragraph at the start of another paragraph.</summary>
    /// <param name="target">The paragraph that receives the copies.</param>
    /// <param name="source">The paragraph whose inlines are copied.</param>
    private static void PrependInlines(Paragraph target, Paragraph source)
    {
        var existing = new List<Inline>(target.Inlines);
        target.Inlines.Clear();
        CopyInlinesTo(target, source);
        foreach (var inline in existing)
        {
            target.Inlines.Add(inline);
        }
    }

    /// <summary>Merges a fragment with structure into the document: the paragraph at the start of the range is split, the fragment goes between the halves.</summary>
    /// <param name="start">The first replaced UTF-16 offset.</param>
    /// <param name="length">The replaced UTF-16 length.</param>
    /// <param name="fragment">The content to insert.</param>
    /// <param name="insertedLength">The UTF-16 length of the fragment that is inserted.</param>
    /// <returns>The inserted length, or minus one when the document or the range cannot be merged and the caller flattens the content as before.</returns>
    private int TryMergeFragment(int start, int length, FlowDocument fragment, int insertedLength)
    {
        if (fragment.Blocks.Count == 0 || (!HasListContent(fragment) && !HasBlockStructure) || FindMergeTarget(start, start + length) is not { } target)
        {
            return -1;
        }

        var before = PlainText.Length;
        BeginChange();
        try
        {
            var head = target.First.BreakStart == start ? target.First.Paragraph : CreatePiece(target, target.First, target.First.Start, start);
            var reuseTail = start + length == target.Last.Start && !ReferenceEquals(target.Last.Paragraph, head);
            var tail = reuseTail ? target.Last.Paragraph : CreatePiece(target, target.Last, start + length, target.Last.BreakStart);
            ApplyMerge(new(target, head, tail), fragment, insertedLength < fragment.PlainText.Length);
        }
        finally
        {
            EndChange();
        }

        return PlainText.Length - before + length;
    }

    /// <summary>Finds the paragraphs that hold the two ends of a range and the blocks that hold the paragraphs.</summary>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <returns>The target, or null when the range cannot be merged: an anchored block or a line break character is in the text, or the ends are in different parents.</returns>
    private MergeTarget? FindMergeTarget(int start, int end)
    {
        var segments = GetSegments();
        if (!TryFindSpans(segments, start, end, out var first, out var last)
            || !ReferenceEquals(first.Paragraph.Parent, last.Paragraph.Parent)
            || GetBlockCollection(first.Paragraph.Parent) is not { } blocks)
        {
            return null;
        }

        var firstIndex = blocks.IndexOf(first.Paragraph);
        var lastIndex = blocks.IndexOf(last.Paragraph);
        return firstIndex < 0 || lastIndex < firstIndex ? null : new(segments, first, last, blocks, firstIndex, lastIndex);
    }

    /// <summary>A paragraph with the offsets of its text.</summary>
    /// <param name="Paragraph">The paragraph.</param>
    /// <param name="Start">The first UTF-16 offset of its text.</param>
    /// <param name="BreakStart">The offset of the paragraph break that ends it.</param>
    /// <param name="ExcludesStart">Whether the paragraph starts a floater or figure, whose first offset belongs to the paragraph that holds the block.</param>
    private readonly record struct ParagraphSpan(Paragraph Paragraph, int Start, int BreakStart, bool ExcludesStart = false)
    {
        /// <summary>Checks whether an offset is in the text of the paragraph or at its end.</summary>
        /// <param name="offset">The offset.</param>
        /// <returns>Whether the paragraph holds the offset.</returns>
        internal bool Holds(int offset) => (offset > Start || (offset == Start && !ExcludesStart)) && offset <= BreakStart;
    }

    /// <summary>The two halves of the paragraphs of a range, which a merge puts around the blocks of the fragment.</summary>
    /// <param name="Target">The paragraphs and blocks of the range.</param>
    /// <param name="Head">The paragraph before the range.</param>
    /// <param name="Tail">The paragraph after the range.</param>
    /// <param name="JoinsTail">Whether the fragment is one paragraph that goes on in the text after the range, so the second half is joined to the first half and not kept.</param>
    private readonly record struct MergePlacement(MergeTarget Target, Paragraph Head, Paragraph Tail, bool JoinsTail = false)
    {
        /// <summary>Gets a value indicating whether the first paragraph stays as it is, because the range starts at its end.</summary>
        internal bool ReuseHead => ReferenceEquals(Head, Target.First.Paragraph);

        /// <summary>Gets a value indicating whether the last paragraph stays as it is, because the range ends at its start.</summary>
        internal bool ReuseTail => !JoinsTail && ReferenceEquals(Tail, Target.Last.Paragraph);

        /// <summary>Checks whether the first half stays in the document: it is the first paragraph itself, it has text of the fragment or text of its own.</summary>
        /// <param name="mergedFirst">Whether the first paragraph of the fragment was joined to the first half.</param>
        /// <returns>Whether the first half is kept.</returns>
        internal bool KeepsHead(bool mergedFirst) => ReuseHead || mergedFirst || Head.Inlines.FirstInline is not null;

        /// <summary>Checks whether the second half stays in the document: it is the last paragraph itself, it has text, or it ends the blocks, where an empty paragraph keeps the caret.</summary>
        /// <param name="mergedLast">Whether the last paragraph of the fragment was joined to the second half.</param>
        /// <returns>Whether the second half is kept.</returns>
        internal bool KeepsTail(bool mergedLast) => !JoinsTail && (ReuseTail || mergedLast || Tail.Inlines.FirstInline is not null || Target.LastIndex == Target.Blocks.Count - 1);
    }

    /// <summary>The paragraphs that hold the two ends of a range and the blocks that hold the paragraphs.</summary>
    /// <param name="Segments">The text segments of the document.</param>
    /// <param name="First">The paragraph that holds the start of the range.</param>
    /// <param name="Last">The paragraph that holds the end of the range.</param>
    /// <param name="Blocks">The blocks of the parent of the two paragraphs.</param>
    /// <param name="FirstIndex">The index of the first paragraph among the blocks.</param>
    /// <param name="LastIndex">The index of the last paragraph among the blocks.</param>
    private sealed record MergeTarget(List<DocumentSegment> Segments, ParagraphSpan First, ParagraphSpan Last, BlockCollection Blocks, int FirstIndex, int LastIndex);
}
