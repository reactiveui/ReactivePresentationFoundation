// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextContainer.cs (GetMultiHighlights)
// and FixedDocument.cs (OnHighlightChanged).
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Documents;

/// <content>
/// The highlights of the text between two positions: the parts of the glyph runs and images that the flow range covers, as <c>GetMultiHighlights</c> of WPF
/// gives them from the fixed nodes of the range (<see cref="FixedTextBuilder.GetFixedNodesForFlowRange"/>). The selection is drawn from them on each page that
/// it covers, and the bounding geometry of the view of a page, the rectangles of the text pattern and the annotation highlights take the part of a page.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The highlights of a selection by page while they are made, which <see cref="FixedDocument.SetSelectionHighlights"/> takes over.</summary>
    private readonly Dictionary<FixedPage, List<FixedHighlight>> _highlightScratch = [];

    /// <summary>Gets the highlights that the text between two positions makes on a page.</summary>
    /// <param name="start">One end of the text, a position of this container.</param>
    /// <param name="end">The other end of the text.</param>
    /// <param name="page">The page index, across the documents for a sequence.</param>
    /// <returns>The highlights, in the coordinates of their glyph elements, in the order of the text.</returns>
    internal List<FixedHighlight> GetHighlights(ITextPointer start, ITextPointer end, int page)
    {
        List<FixedHighlight> highlights = [];
        if (source is not FixedDocumentSequence sequence)
        {
            AddPageHighlights(VerifyPosition(start), VerifyPosition(end), page, highlights);
            return highlights;
        }

        var aggregate = sequence.TextContainer;
        if (Locate(page) is not { } located || aggregate.FindChildBlock(located.Document.FixedContainer) is not { } block)
        {
            return highlights;
        }

        var child = located.Document.FixedContainer;
        child.AddPageHighlights(ToChild(aggregate.VerifyPosition(start), block), ToChild(aggregate.VerifyPosition(end), block), located.Local, highlights);
        return highlights;
    }

    /// <summary>Gets the highlights that a range makes on a page.</summary>
    /// <param name="range">The range.</param>
    /// <param name="page">The page index, across the documents for a sequence.</param>
    /// <returns>The highlights, in the coordinates of their glyph elements.</returns>
    internal List<FixedHighlight> GetHighlights(FixedTextRange range, int page) => GetHighlights(range.Start, range.End, page);

    /// <summary>
    /// Adds the highlights of the text between two positions of this document to the lists of their pages, as <c>GetMultiHighlights</c> of WPF does: each fixed
    /// element that the flow range covers is highlighted from its first to its last character, the first from the start of the range and the last to its end.
    /// </summary>
    /// <param name="start">One end of the text.</param>
    /// <param name="end">The other end of the text.</param>
    /// <param name="highlights">The lists of the pages, which receive the highlights.</param>
    internal void GetMultiHighlights(FixedTextPointer start, FixedTextPointer end, Dictionary<FixedPage, List<FixedHighlight>> highlights) =>
        CollectHighlights(start, end, highlights, null);

    /// <summary>Gets the position of the container of a document that a position of a sequence stands for when the text of the document is looked at.</summary>
    /// <param name="position">The position of the sequence.</param>
    /// <param name="block">The block of the document.</param>
    /// <returns>The position itself in its document, or the start or the end of the document when the position lies before or after it.</returns>
    private static FixedTextPointer ToChild(DocumentSequenceTextPointer position, ChildDocumentBlock block)
    {
        var container = (FixedTextContainer)block.ChildContainer;
        if (ReferenceEquals(position.ChildBlock, block))
        {
            return container.VerifyPosition(position.ChildPointer);
        }

        var after = DocumentSequenceTextContainer.GetChildBlockDistance(block, position.ChildBlock) > 0;
        var edge = after ? ((ITextContainer)container).End : ((ITextContainer)container).Start;
        return container.VerifyPosition(edge);
    }

    /// <summary>Gets the later of two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>The position that is not before the other.</returns>
    private static FixedTextPointer Later(FixedTextPointer left, FixedTextPointer right) => left.CompareTo(right) >= 0 ? left : right;

    /// <summary>Gets the earlier of two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>The position that is not after the other.</returns>
    private static FixedTextPointer Earlier(FixedTextPointer left, FixedTextPointer right) => left.CompareTo(right) <= 0 ? left : right;

    /// <summary>Gets the list of the highlights of a page, which is added when the page has none.</summary>
    /// <param name="highlights">The lists of the pages.</param>
    /// <param name="page">The page.</param>
    /// <returns>The list.</returns>
    private static List<FixedHighlight> GetList(Dictionary<FixedPage, List<FixedHighlight>> highlights, FixedPage page)
    {
        ref var list = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(highlights, page, out _);
        return list ??= [];
    }

    /// <summary>Makes the highlight of the part of a run that a fixed element of a range covers.</summary>
    /// <param name="run">The run of the element.</param>
    /// <param name="element">The element.</param>
    /// <param name="startIndex">The index in the glyphs where the range starts, for the first element; -1 for every other element.</param>
    /// <param name="endIndex">The index in the glyphs where the range ends, for the last element; -1 for every other element and when the range ends after the glyphs.</param>
    /// <returns>The highlight, or null when the range covers nothing that is shown.</returns>
    private static FixedHighlight? CreateHighlight(FixedTextRun run, FixedSomElement element, int startIndex, int endIndex)
    {
        if (run.Glyphs is not { } glyphs)
        {
            // An image is one embedded object: highlighted unless the range only touches its edge.
            return startIndex > 0 || endIndex == 0 ? null : new(run.Element, FixedSomImage.GetArea(run.Element), run.Line);
        }

        // The range of the last element ends in the space that the flow text adds after its glyphs when the end index is not set.
        var from = Math.Max(startIndex, element.StartIndex);
        var to = endIndex >= 0 ? Math.Min(endIndex, element.EndIndex) : element.EndIndex;
        return GetSpan(glyphs, from, to) is { } bounds ? new(glyphs, bounds, run.Line) : null;
    }

    /// <summary>Gets whether a page lies before the page of the first character of the text between two positions or after the page of its last character.</summary>
    /// <param name="start">The start of the text.</param>
    /// <param name="end">The end of the text.</param>
    /// <param name="page">The page index in this document.</param>
    /// <returns>True when the page is outside the pages of the text; false when it is inside or a position is not next to text.</returns>
    private static bool IsOutsideText(FixedTextPointer start, FixedTextPointer end, int page) =>
        (FixedTextBuilder.GetFixedPosition(start.FlowPosition, LogicalDirection.Forward, out var first) && page < first.Page)
        || (FixedTextBuilder.GetFixedPosition(end.FlowPosition, LogicalDirection.Backward, out var last) && page > last.Page);

    /// <summary>Gets the fixed elements that the text between two positions covers.</summary>
    /// <param name="start">The start of the text.</param>
    /// <param name="end">The end of the text, which is not before its start.</param>
    /// <param name="elements">Receives the elements, in order.</param>
    /// <param name="startIndex">Receives the index in the glyphs of the first element where the text starts.</param>
    /// <param name="endIndex">Receives the index in the glyphs of the last element where the text ends.</param>
    /// <returns>True when the text is not empty and covers elements.</returns>
    private static bool TryGetFixedNodes(FixedTextPointer start, FixedTextPointer end, [NotNullWhen(true)] out FixedSomElement[]? elements, out int startIndex, out int endIndex)
    {
        elements = null;
        startIndex = 0;
        endIndex = 0;
        return start.CompareTo(end) != 0
            && FixedTextBuilder.GetFixedNodesForFlowRange(start.FlowPosition, end.FlowPosition, out elements, out startIndex, out endIndex)
            && elements is not null;
    }

    /// <summary>Adds the highlights that the text between two positions of this document makes on one of its pages.</summary>
    /// <param name="start">One end of the text.</param>
    /// <param name="end">The other end of the text.</param>
    /// <param name="page">The page index in this document.</param>
    /// <param name="highlights">The list that receives the highlights.</param>
    private void AddPageHighlights(FixedTextPointer start, FixedTextPointer end, int page, List<FixedHighlight> highlights)
    {
        if (start.CompareTo(end) > 0)
        {
            (start, end) = (end, start);
        }

        // A page before the first character or after the last one of the text has no highlight of it, and is not read.
        if (IsOutsideText(start, end, page) || GetPageText(page) is null)
        {
            return;
        }

        var view = GetTextView(page);
        CollectHighlights(Later(start, view.Start), Earlier(end, view.End), null, highlights);
    }

    /// <summary>Makes the highlights of the text between two positions of this document.</summary>
    /// <param name="start">One end of the text.</param>
    /// <param name="end">The other end of the text.</param>
    /// <param name="pages">The lists of the pages that receive the highlights, or null when <paramref name="list"/> receives them all.</param>
    /// <param name="list">The list that receives all highlights, or null.</param>
    private void CollectHighlights(FixedTextPointer start, FixedTextPointer end, Dictionary<FixedPage, List<FixedHighlight>>? pages, List<FixedHighlight>? list)
    {
        if (start.CompareTo(end) > 0)
        {
            (start, end) = (end, start);
        }

        if (!TryGetFixedNodes(start, end, out var elements, out var startIndex, out var endIndex))
        {
            return;
        }

        for (var index = 0; index < elements.Length; index++)
        {
            var element = elements[index];
            if (GetPageText(element.FixedNode.Page) is not { } text || (uint)element.RunIndex >= (uint)text.Runs.Count)
            {
                continue;
            }

            var from = index == 0 ? startIndex : -1;
            var to = index == elements.Length - 1 ? endIndex : -1;
            if (CreateHighlight(text.Runs[element.RunIndex], element, from, to) is { } highlight)
            {
                (list ?? GetList(pages!, text.Page)).Add(highlight);
            }
        }
    }

    /// <summary>Shows the selection as highlights on the pages it covers, and removes the highlights of the pages it left.</summary>
    /// <param name="selection">The selection, or null.</param>
    private void UpdateSelectionHighlights(FixedTextRange? selection)
    {
        if (source is FixedDocument document)
        {
            if (selection is { } range)
            {
                GetMultiHighlights(VerifyPosition(range.Start), VerifyPosition(range.End), _highlightScratch);
            }

            document.SetSelectionHighlights(_highlightScratch);
            _highlightScratch.Clear();
            return;
        }

        if (source is not FixedDocumentSequence sequence)
        {
            return;
        }

        var aggregate = sequence.TextContainer;
        DocumentSequenceTextPointer? start = selection is { } value ? aggregate.VerifyPosition(value.Start) : null;
        DocumentSequenceTextPointer? end = selection is { } other ? aggregate.VerifyPosition(other.End) : null;
        foreach (var child in GetDocuments())
        {
            if (start is not null && end is not null && aggregate.FindChildBlock(child.FixedContainer) is { } block)
            {
                child.FixedContainer.GetMultiHighlights(ToChild(start, block), ToChild(end, block), _highlightScratch);
            }

            child.SetSelectionHighlights(_highlightScratch);
            _highlightScratch.Clear();
        }
    }
}
