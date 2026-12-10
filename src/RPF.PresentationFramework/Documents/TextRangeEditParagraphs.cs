// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditLists.cs.
namespace System.Windows.Documents;

/// <summary>Deletes text and joins paragraphs in place, so that the tables, lists and sections around the text stay as they are.</summary>
internal static class TextRangeEditParagraphs
{
    /// <summary>Removes the text of a document between two offsets from the runs and inlines that hold it, and joins the paragraphs whose separator lies in the range.</summary>
    /// <param name="document">The document.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the last character of the range.</param>
    internal static void DeleteRange(FlowDocument document, int start, int end)
    {
        var segments = document.GetSegments();
        for (var index = segments.Count - 1; index >= 0; index--)
        {
            var segment = segments[index];
            var segmentEnd = segment.Start + segment.Text.Length;
            if (segment.Start >= end)
            {
                continue;
            }

            if (segmentEnd <= start)
            {
                break;
            }

            if (segment.IsParagraphBreak)
            {
                JoinWithNext(segments, index);
                continue;
            }

            DeleteSegmentText(segment, Math.Max(start, segment.Start) - segment.Start, Math.Min(end, segmentEnd) - segment.Start);
        }
    }

    /// <summary>Finds the run that takes text typed at an offset, creating an empty run where the paragraph holds none.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The paragraph, the run and the index in the run, or null when the document has no place for text at the offset.</returns>
    internal static (Paragraph Paragraph, Run Run, int Index)? FindInsertionTarget(List<FlowDocument.DocumentSegment> segments, int offset)
    {
        FlowDocument.DocumentSegment? following = null;
        foreach (var segment in segments)
        {
            if (!segment.IsParagraphBreak && segment.Element is not BlockUIContainer && segment.Start < offset && offset <= segment.Start + segment.Text.Length)
            {
                return ContainingTarget(segment, offset);
            }

            if (segment.Start >= offset)
            {
                following = segment;
                break;
            }
        }

        return following is null ? TrailingTarget(segments) : FollowingTarget(following);
    }

    /// <summary>Removes a part of the text of one segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="from">The index of the first removed character in the segment.</param>
    /// <param name="to">The index after the last removed character in the segment.</param>
    private static void DeleteSegmentText(FlowDocument.DocumentSegment segment, int from, int to)
    {
        if (segment.Element is BlockUIContainer container)
        {
            if (from == 0 && to == segment.Text.Length)
            {
                _ = TextEditorLists.BlocksOf(container.Parent)?.Remove(container);
            }

            return;
        }

        if (segment.Element is Run run)
        {
            run.ReplaceTextRange(from, to - from, string.Empty);
            return;
        }

        if (from != 0 || to != segment.Text.Length || segment.Element is not Inline inline)
        {
            return;
        }

        _ = inline.Parent switch
        {
            Paragraph paragraph => paragraph.Inlines.Remove(inline),
            Span span => span.Inlines.Remove(inline),
            _ => false,
        };
    }

    /// <summary>Joins the paragraph that ends at a separator with the paragraph that follows it, where both lie in the same block collection or in neighbouring items of one list.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <param name="index">The index of the separator segment.</param>
    private static void JoinWithNext(List<FlowDocument.DocumentSegment> segments, int index)
    {
        if (index + 1 >= segments.Count)
        {
            return;
        }

        var first = segments[index].Paragraph;
        var second = segments[index + 1].Paragraph;
        if (ReferenceEquals(first, second))
        {
            return;
        }

        if (ReferenceEquals(first.Parent, second.Parent))
        {
            JoinSiblings(first, second);
        }
        else
        {
            JoinListItems(first, second);
        }
    }

    /// <summary>Moves the inlines of the second of two neighbouring paragraphs to the end of the first and removes the second.</summary>
    /// <param name="first">The first paragraph.</param>
    /// <param name="second">The second paragraph.</param>
    private static void JoinSiblings(Paragraph first, Paragraph second)
    {
        var blocks = TextEditorLists.BlocksOf(first.Parent);
        if (blocks is null || blocks.IndexOf(second) != blocks.IndexOf(first) + 1)
        {
            return;
        }

        MoveInlines(second, first);
        _ = blocks.Remove(second);
    }

    /// <summary>Joins the last paragraph of a list item with the first paragraph of the next item, which takes the blocks of that item with it.</summary>
    /// <param name="first">The last paragraph of an item.</param>
    /// <param name="second">The first paragraph of the next item of the same list.</param>
    private static void JoinListItems(Paragraph first, Paragraph second)
    {
        if (first.Parent is not ListItem previous || second.Parent is not ListItem next || previous.List is not { } list ||
            !ReferenceEquals(list, next.List) || list.ListItems.IndexOf(next) != list.ListItems.IndexOf(previous) + 1 ||
            !ReferenceEquals(previous.Blocks.LastBlock, first) || !ReferenceEquals(next.Blocks.FirstBlock, second))
        {
            return;
        }

        MoveInlines(second, first);
        _ = next.Blocks.Remove(second);
        var rest = new List<Block>(next.Blocks);
        foreach (var block in rest)
        {
            _ = next.Blocks.Remove(block);
            previous.Blocks.Add(block);
        }

        _ = list.ListItems.Remove(next);
    }

    /// <summary>Moves every inline of a paragraph to the end of another paragraph.</summary>
    /// <param name="source">The paragraph that gives up its inlines.</param>
    /// <param name="target">The paragraph that takes them.</param>
    private static void MoveInlines(Paragraph source, Paragraph target)
    {
        var moved = new List<Inline>(source.Inlines);
        foreach (var inline in moved)
        {
            _ = source.Inlines.Remove(inline);
            target.Inlines.Add(inline);
        }
    }

    /// <summary>Takes the insertion target of an offset that lies after the first character and not after the last of a segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The paragraph, the run and the index in the run.</returns>
    private static (Paragraph Paragraph, Run Run, int Index) ContainingTarget(FlowDocument.DocumentSegment segment, int offset)
    {
        if (segment.Element is Run run)
        {
            return (segment.Paragraph, run, offset - segment.Start);
        }

        var created = new Run();
        InsertNear(segment.Element, created, true);
        return (segment.Paragraph, created, 0);
    }

    /// <summary>Takes the insertion target of an offset that lies in front of a segment, which is the separator of an empty paragraph, a run or another inline.</summary>
    /// <param name="segment">The segment that follows the offset.</param>
    /// <returns>The paragraph, the run and the index in the run.</returns>
    private static (Paragraph Paragraph, Run Run, int Index) FollowingTarget(FlowDocument.DocumentSegment segment)
    {
        if (segment.Element is BlockUIContainer container)
        {
            return NewParagraphTarget(container, false);
        }

        if (segment.IsParagraphBreak)
        {
            if (segment.Paragraph.Inlines.LastInline is Run last)
            {
                return (segment.Paragraph, last, last.PhysicalText.Length);
            }

            var appended = new Run();
            segment.Paragraph.Inlines.Add(appended);
            return (segment.Paragraph, appended, 0);
        }

        if (segment.Element is Run run)
        {
            return (segment.Paragraph, run, 0);
        }

        var created = new Run();
        InsertNear(segment.Element, created, false);
        return (segment.Paragraph, created, 0);
    }

    /// <summary>Takes the insertion target of an offset after the last segment of the document, which is a new paragraph when that segment is a block container.</summary>
    /// <param name="segments">The segments of the document.</param>
    /// <returns>The paragraph, the run and the index in the run, or null when the document has no place for text there.</returns>
    private static (Paragraph Paragraph, Run Run, int Index)? TrailingTarget(List<FlowDocument.DocumentSegment> segments) =>
        segments.Count > 0 && segments[^1].Element is BlockUIContainer container ? NewParagraphTarget(container, true) : null;

    /// <summary>Creates a paragraph with an empty run next to a block container, because a container takes no text.</summary>
    /// <param name="container">The block container.</param>
    /// <param name="after">Whether the paragraph follows the container, otherwise it precedes it.</param>
    /// <returns>The paragraph, the run and the index in the run.</returns>
    private static (Paragraph Paragraph, Run Run, int Index) NewParagraphTarget(BlockUIContainer container, bool after)
    {
        var paragraph = new Paragraph();
        var run = new Run();
        paragraph.Inlines.Add(run);
        var blocks = TextEditorLists.BlocksOf(container.Parent);
        if (after)
        {
            blocks?.InsertAfter(container, paragraph);
        }
        else
        {
            blocks?.InsertBefore(container, paragraph);
        }

        return (paragraph, run, 0);
    }

    /// <summary>Puts a run next to an inline, in the paragraph or span that holds it.</summary>
    /// <param name="neighbour">The inline.</param>
    /// <param name="run">The run.</param>
    /// <param name="after">Whether the run follows the inline, otherwise it precedes it.</param>
    private static void InsertNear(TextElement neighbour, Run run, bool after)
    {
        if (neighbour is not Inline inline)
        {
            return;
        }

        var inlines = inline.Parent switch
        {
            Paragraph paragraph => paragraph.Inlines,
            Span span => span.Inlines,
            _ => null,
        };
        if (inlines is null)
        {
            return;
        }

        if (after)
        {
            inlines.InsertAfter(inline, run);
        }
        else
        {
            inlines.InsertBefore(inline, run);
        }
    }
}
