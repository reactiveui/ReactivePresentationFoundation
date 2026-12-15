// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorLists.cs.
namespace System.Windows.Documents;

/// <summary>Turns the paragraphs of a selection into list items, indents and outdents them, and removes list markers.</summary>
internal static partial class TextEditorLists
{
    /// <summary>Defines the width of one indentation step in device independent pixels.</summary>
    internal const double IndentStep = 20;

    /// <summary>Defines the length of the separator between two paragraphs in the plain text of a document.</summary>
    private const int ParagraphSeparatorLength = 2;

    /// <summary>Finds the paragraphs that a selection covers, where a selection that ends at the start of a paragraph does not include it.</summary>
    /// <param name="document">The document.</param>
    /// <param name="start">The first selected offset.</param>
    /// <param name="end">The offset after the last selected character.</param>
    /// <returns>The first and last paragraph, or null when the document has no paragraph.</returns>
    internal static ParagraphRange? FindParagraphs(FlowDocument document, int start, int end)
    {
        return TryFindLocal(document, start, end, out var first, out var last)
            ? new ParagraphRange(first.Paragraph, last.Paragraph, end >= last.End)
            : FindInSpans(Spans(document), start, end);
    }

    /// <summary>Finds the paragraph of an empty selection, and whether the caret is at the start of its paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="start">The offset of the selection.</param>
    /// <param name="caret">The offset of the caret, which is the offset of the selection unless the editor moved it.</param>
    /// <param name="range">Receives the paragraph, which is both ends of the range.</param>
    /// <returns>Whether the document has a paragraph for the selection and the caret is at the start of the paragraph of the caret.</returns>
    internal static bool TryFindAtParagraphStart(FlowDocument document, int start, int caret, out ParagraphRange range)
    {
        if (!TryFindLocal(document, start, start, out var first, out _))
        {
            range = default;
            if (FindInSpans(Spans(document), start, start) is not { } found)
            {
                return false;
            }

            range = found;
            return IsAtParagraphStart(document, caret);
        }

        range = new(first.Paragraph, first.Paragraph, start >= first.End);
        return caret == start ? first.Start == caret : IsAtParagraphStart(document, caret);
    }

    /// <summary>Finds every paragraph from the first to the last of a range in reading order.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The range.</param>
    /// <returns>The paragraphs.</returns>
    internal static List<Paragraph> ParagraphsOf(FlowDocument document, ParagraphRange range)
    {
        var result = new List<Paragraph>();
        var inside = false;
        foreach (var span in Spans(document))
        {
            inside |= ReferenceEquals(span.Paragraph, range.First);
            if (inside)
            {
                result.Add(span.Paragraph);
            }

            if (ReferenceEquals(span.Paragraph, range.Last))
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Gets whether an offset is the first offset of its paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>Whether the offset is at a paragraph start.</returns>
    internal static bool IsAtParagraphStart(FlowDocument document, int offset)
    {
        if (TryFindLocal(document, offset, offset, out var first, out _))
        {
            return first.Start == offset;
        }

        var spans = Spans(document);
        var index = IndexAt(spans, offset);
        return index >= 0 && spans[index].Start == offset;
    }

    /// <summary>Gets whether a list command applies to the range, which it does within one list or among sibling blocks.</summary>
    /// <param name="range">The paragraphs.</param>
    /// <returns>Whether the operation applies.</returns>
    internal static bool IsApplicable(ParagraphRange range) =>
        IsRangeWithinSingleList(range) || ReferenceEquals(range.First.Parent, range.Last.Parent);

    /// <summary>Switches the paragraphs between a list of a marker style and plain paragraphs, or changes the marker style of their list.</summary>
    /// <param name="range">The paragraphs.</param>
    /// <param name="style">The marker style that the command stands for.</param>
    internal static void ToggleMarker(ParagraphRange range, TextMarkerStyle style)
    {
        var parent = ParentListItem(range.First);
        var immediate = ImmediateListItem(range.First);
        var list = parent?.List;
        if (immediate is not null && list is not null && IsSameKind(list.MarkerStyle, style))
        {
            if (list.Parent is ListItem)
            {
                _ = UnindentListItems(range);
                ConvertListItemsToParagraphs(range);
            }
            else
            {
                _ = UnindentListItems(range);
            }
        }
        else if (immediate is not null && list is not null)
        {
            list.MarkerStyle = style;
        }
        else if (parent is not null)
        {
            _ = ConvertParagraphsToListItems(range, style);
            IndentListItems(range);
        }
        else
        {
            _ = ConvertParagraphsToListItems(range, style);
        }
    }

    /// <summary>Indents list items, or the paragraphs that are no list items, by one step.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The paragraphs.</param>
    /// <param name="isEmpty">Whether the selection is empty.</param>
    internal static void IncreaseIndentation(FlowDocument document, ParagraphRange range, bool isEmpty)
    {
        if (ImmediateListItem(range.First) is not null)
        {
            IndentListItems(range);
        }
        else if (ParentListItem(range.First) is not null)
        {
            _ = ConvertParagraphsToListItems(range, TextMarkerStyle.Decimal);
            IndentListItems(range);
        }
        else if (isEmpty)
        {
            IndentParagraph(document, range.First, true);
        }
        else
        {
            ShiftMargins(document, range, IndentStep);
        }
    }

    /// <summary>Outdents list items, or the paragraphs that are no list items, by one step.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The paragraphs.</param>
    /// <param name="isEmpty">Whether the selection is empty.</param>
    internal static void DecreaseIndentation(FlowDocument document, ParagraphRange range, bool isEmpty)
    {
        if (ImmediateListItem(range.First) is not null)
        {
            _ = UnindentListItems(range);
        }
        else if (ParentListItem(range.First) is not null)
        {
            _ = ConvertParagraphsToListItems(range, TextMarkerStyle.Disc);
            _ = UnindentListItems(range);
        }
        else if (isEmpty)
        {
            IndentParagraph(document, range.First, false);
        }
        else
        {
            ShiftMargins(document, range, -IndentStep);
        }
    }

    /// <summary>Finds the list item that a paragraph starts.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The list item whose first block the paragraph is, or null.</returns>
    internal static ListItem? StartsListItem(Paragraph paragraph) => ImmediateListItem(paragraph) is { List: not null } item ? item : null;

    /// <summary>Creates an empty list item that follows a list item in its list, with the formatting of that item.</summary>
    /// <param name="item">The list item.</param>
    /// <returns>The new list item.</returns>
    internal static ListItem CreateItemAfter(ListItem item)
    {
        var tail = new ListItem();
        CopyItemShell(item, tail);
        item.List!.ListItems.InsertAfter(item, tail);
        return tail;
    }

    /// <summary>Moves the blocks that follow the first block of a list item to the end of another list item.</summary>
    /// <param name="item">The list item that is split.</param>
    /// <param name="tail">The list item that takes the blocks.</param>
    internal static void MoveTrailingBlocks(ListItem item, ListItem tail)
    {
        if (item.Blocks.Count <= 1)
        {
            return;
        }

        MoveBlocks(item.Blocks, 1, tail.Blocks);
    }

    /// <summary>Gets whether a paragraph is the first block of a list item, which gives the item its marker.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the paragraph carries a marker.</returns>
    internal static bool IsListItemStart(Paragraph paragraph) => ImmediateListItem(paragraph) is not null;

    /// <summary>Gets whether a paragraph is a block of a list item but not its first.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the paragraph continues a list item.</returns>
    internal static bool IsListItemChild(Paragraph paragraph) => paragraph.Parent is ListItem && ImmediateListItem(paragraph) is null;

    /// <summary>Gets whether a paragraph is empty and belongs to a list item directly, as TextEditorTyping.IsAtListItemChildStart with an empty child decides.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the paragraph is an empty list item child.</returns>
    internal static bool IsEmptyListItemChild(Paragraph paragraph) => paragraph.Parent is ListItem && HasNoTextContent(paragraph);

    /// <summary>Gets whether a paragraph holds no text, line break or embedded element, though it may hold inlines without content (Paragraph.HasNoTextContent).</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the paragraph has no content.</returns>
    internal static bool HasNoTextContent(Paragraph paragraph) => HasNoTextContent(paragraph.Inlines);

    /// <summary>Gets whether a paragraph has an indentation that Backspace at its start reduces.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the paragraph is indented.</returns>
    internal static bool IsIndented(Paragraph paragraph) =>
        (paragraph.FlowDirection == FlowDirection.LeftToRight && paragraph.Margin.Left > 0)
        || (paragraph.FlowDirection == FlowDirection.RightToLeft && paragraph.Margin.Right > 0)
        || paragraph.TextIndent > 0;

    /// <summary>Removes the marker of the list item at the start of a range, which leaves its paragraphs without a bullet or number.</summary>
    /// <param name="range">The paragraphs.</param>
    internal static void RemoveListMarkers(ParagraphRange range) => ConvertListItemsToParagraphs(range);

    /// <summary>Gets whether inlines hold no text, line break or embedded element.</summary>
    /// <param name="inlines">The inlines.</param>
    /// <returns>Whether they have no content.</returns>
    private static bool HasNoTextContent(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Run run)
            {
                if (run.Text.Length > 0)
                {
                    return false;
                }
            }
            else if (inline is not Span span || !HasNoTextContent(span.Inlines))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the paragraphs that a selection covers in the list of the paragraphs of the whole document.</summary>
    /// <param name="spans">The paragraphs of the document with their offsets.</param>
    /// <param name="start">The first selected offset.</param>
    /// <param name="end">The offset after the last selected character.</param>
    /// <returns>The first and last paragraph, or null when the document has no paragraph.</returns>
    private static ParagraphRange? FindInSpans(List<ParagraphSpan> spans, int start, int end)
    {
        var first = IndexAt(spans, start);
        if (first < 0)
        {
            return null;
        }

        var last = first;
        if (end > start)
        {
            for (var index = first + 1; index < spans.Count && spans[index].Start < end; index++)
            {
                last = index;
            }
        }

        return new(spans[first].Paragraph, spans[last].Paragraph, end >= spans[last].End);
    }

    /// <summary>Finds the paragraphs that a selection covers from the segments of the top level blocks, from the block that holds the start of the selection on.</summary>
    /// <param name="document">The document.</param>
    /// <param name="start">The first selected offset.</param>
    /// <param name="end">The offset after the last selected character.</param>
    /// <param name="first">Receives the first paragraph that ends at or after the start, or the last paragraph of the document when none does.</param>
    /// <param name="last">Receives the last paragraph that starts in front of the end.</param>
    /// <returns>Whether the paragraphs were found, which they are unless the document has no block, its topology disagrees with its blocks or no paragraph lies from the start on.</returns>
    /// <remarks>It finds what <see cref="FindInSpans"/> finds in the list of the paragraphs of the whole document.</remarks>
    private static bool TryFindLocal(FlowDocument document, int start, int end, out ParagraphSpan first, out ParagraphSpan last)
    {
        first = default;
        last = default;
        if (document.GetBlockSnapshot() is not { } snapshot)
        {
            return false;
        }

        var segments = new List<FlowDocument.DocumentSegment>();
        var block = snapshot.FindBlockAt(start);
        var scan = new ParagraphScan(start, end, snapshot.GetBlockTextStart(block));
        for (; block < snapshot.BlockCount && !scan.IsComplete; block++)
        {
            segments.Clear();
            if (!document.TryAppendBlockSegments(snapshot, block, segments))
            {
                return false;
            }

            scan.Add(segments);
        }

        return scan.TryGetResult(out first, out last);
    }

    /// <summary>Lists the paragraphs of a document with their offsets.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The spans in reading order.</returns>
    private static List<ParagraphSpan> Spans(FlowDocument document)
    {
        var spans = new List<ParagraphSpan>();
        var start = 0;
        foreach (var segment in document.GetSegments())
        {
            if (segment.Element is BlockUIContainer)
            {
                start = segment.Start + segment.Text.Length;
                continue;
            }

            if (!segment.IsParagraphBreak)
            {
                continue;
            }

            spans.Add(new(segment.Paragraph, start, segment.Start));
            start = segment.Start + ParagraphSeparatorLength;
        }

        return spans;
    }

    /// <summary>Finds the paragraph that contains an offset.</summary>
    /// <param name="spans">The spans.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The index of the span, or minus one when there is none.</returns>
    private static int IndexAt(List<ParagraphSpan> spans, int offset)
    {
        for (var index = 0; index < spans.Count; index++)
        {
            if (spans[index].End >= offset)
            {
                return index;
            }
        }

        return spans.Count - 1;
    }

    /// <summary>Gets whether two marker styles are both bullets or both numbers.</summary>
    /// <param name="current">The marker style of the list.</param>
    /// <param name="requested">The marker style of the command.</param>
    /// <returns>Whether the list already has the kind of marker that the command toggles.</returns>
    private static bool IsSameKind(TextMarkerStyle current, TextMarkerStyle requested) =>
        (IsBullet(current) && IsBullet(requested)) || (IsNumber(current) && IsNumber(requested));

    /// <summary>Gets whether a marker style is one of the bullets.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>Whether it is a bullet.</returns>
    private static bool IsBullet(TextMarkerStyle style) => style is >= TextMarkerStyle.Disc and <= TextMarkerStyle.Box;

    /// <summary>Gets whether a marker style numbers the items.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>Whether it is a numbering.</returns>
    private static bool IsNumber(TextMarkerStyle style) => style is >= TextMarkerStyle.LowerRoman and <= TextMarkerStyle.Decimal;
}
