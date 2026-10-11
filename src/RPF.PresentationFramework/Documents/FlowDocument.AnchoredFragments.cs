// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Keeps floaters and figures whole when a range is copied, pasted or edited around them.</content>
public partial class FlowDocument
{
    /// <summary>Adds a floater or figure to a copy as one element when the range holds all of its text, and skips it when the range holds none of it.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <param name="index">The index of the segment of the anchor, which receives the index of the last segment of the block when it was handled.</param>
    /// <param name="anchored">The floater or figure.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <param name="fragments">Receives the copy of the block.</param>
    /// <returns>Whether the block was handled; false when the range starts or ends inside the text of the block, which the caller copies as plain paragraphs.</returns>
    private static bool TryAddAnchored(List<DocumentSegment> segments, ref int index, AnchoredBlock anchored, int start, int end, List<DocumentFragment> fragments)
    {
        var anchor = segments[index];
        var last = index;
        while (last + 1 < segments.Count && IsInsideAnchored(segments[last + 1], anchored))
        {
            last++;
        }

        var extentEnd = last > index ? segments[last].Start + segments[last].Text.Length : anchor.Start;
        if (HoldsWholeBlock(segments, index, last, start, end))
        {
            var copy = CloneInline(anchored, effectiveFormatting: false);
            fragments.Add(new(copy, string.Empty, false, anchor.Paragraph.TextAlignment));
            index = last;
            return true;
        }

        if (extentEnd <= start || anchor.Start >= end)
        {
            index = last;
            return true;
        }

        return false;
    }

    /// <summary>Checks whether a range holds a whole floater or figure, also when it stops before the paragraph break that ends the block.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <param name="first">The index of the segment of the anchor.</param>
    /// <param name="last">The index of the last segment of the block.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    /// <returns>Whether the anchor and the text of the block lie in the range.</returns>
    private static bool HoldsWholeBlock(List<DocumentSegment> segments, int first, int last, int start, int end)
    {
        var anchor = segments[first].Start;
        if (anchor < start || anchor >= end)
        {
            return false;
        }

        var tail = segments[last];
        return tail.Start + tail.Text.Length <= end || (last > first && tail.IsParagraphBreak && end >= tail.Start);
    }

    /// <summary>Checks whether a segment belongs to the blocks of a floater or figure.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="anchored">The floater or figure.</param>
    /// <returns>Whether the paragraph or block container of the segment lies inside the block.</returns>
    private static bool IsInsideAnchored(DocumentSegment segment, AnchoredBlock anchored)
    {
        TextElement owner = segment.Element is BlockUIContainer ? segment.Element : segment.Paragraph;
        for (var parent = owner.Parent as TextElement; parent is not null; parent = parent.Parent as TextElement)
        {
            if (ReferenceEquals(parent, anchored))
            {
                return true;
            }
        }

        return false;
    }
}
