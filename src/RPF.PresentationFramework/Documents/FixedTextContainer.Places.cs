// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>
/// The mapping between the <see cref="ITextPointer"/> positions that ranges and the selection hold and the text places (page, text run and offset) that the container
/// measures, reads and highlights. A position that lies between structure symbols is normalized to the nearest place that has text, as WPF normalizes a text position
/// to an insertion position.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>Gets the word around a position, with the white space that follows it, limited to its paragraph.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the position is at the end of its paragraph or the document has no text.</returns>
    internal static FixedTextRange? GetWordRange(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var normalized = position.CreatePointer();
        _ = normalized.MoveToInsertionPosition(LogicalDirection.Backward);
        var word = TextPointerBase.GetWordRange(normalized);
        return word is { Start: { } start, End: { } end } && start.CompareTo(end) != 0 ? new FixedTextRange(start, end) : null;
    }

    /// <summary>Gets the paragraph around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the document has no text.</returns>
    internal static FixedTextRange? GetParagraphRange(ITextPointer position)
    {
        var paragraph = TextPointerBase.GetParagraphRange(position);
        return paragraph is { Start: { IsAtInsertionPosition: true } start, End: { } end } ? new FixedTextRange(start, end) : null;
    }

    /// <summary>Gets the place that a position starts: the character after it, or when there is none the character before it, or the nearest text in either direction.</summary>
    /// <param name="pointer">The position, which belongs to this container.</param>
    /// <returns>The place; the first place of the document when the document has no text.</returns>
    internal FixedTextPosition GetStartPlace(ITextPointer pointer) => ResolvePlace(pointer, LogicalDirection.Forward);

    /// <summary>Gets the place that a position ends: the character before it, or when there is none the character after it, or the nearest text in either direction.</summary>
    /// <param name="pointer">The position, which belongs to this container.</param>
    /// <returns>The place; the first place of the document when the document has no text.</returns>
    internal FixedTextPosition GetEndPlace(ITextPointer pointer) => ResolvePlace(pointer, LogicalDirection.Backward);

    /// <summary>
    /// Gets the place that a position stands at as a caret: the character that its direction clings to, which tells the end of one line from the start of the next
    /// when the two are the same position in the text of a joined run.
    /// </summary>
    /// <param name="pointer">The position, which belongs to this container.</param>
    /// <returns>The place; the first place of the document when the document has no text.</returns>
    internal FixedTextPosition GetPlace(ITextPointer pointer) => ResolvePlace(pointer, pointer.LogicalDirection);

    /// <summary>Gets the places that a range covers.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The span; an empty range gives an empty span at its start place.</returns>
    internal FixedTextSpan GetSpan(FixedTextRange range)
    {
        var start = GetStartPlace(range.Start);
        var end = range.IsEmpty ? start : GetEndPlace(range.End);
        return new(start, end) { IncludesFlowEnd = range.IncludesFlowEnd };
    }

    /// <summary>Makes the range of a span of places.</summary>
    /// <param name="span">The span.</param>
    /// <returns>The range, whose ends are frozen positions of this container.</returns>
    internal FixedTextRange CreateRange(FixedTextSpan span) =>
        new(CreateFrozenPointer(span.Start, LogicalDirection.Backward), CreateFrozenPointer(span.End, LogicalDirection.Forward)) { IncludesFlowEnd = span.IncludesFlowEnd };

    /// <summary>Makes the frozen position of a place.</summary>
    /// <param name="place">The place.</param>
    /// <param name="gravity">The direction in which the position clings.</param>
    /// <returns>The position; the start of the container when the place does not exist, as in a document without text.</returns>
    internal ITextPointer CreateFrozenPointer(FixedTextPosition place, LogicalDirection gravity)
    {
        ITextPointer? pointer = source is FixedDocumentSequence sequence ? CreateSequencePointer(sequence, place, gravity) : CreatePointer(place, gravity);
        if (pointer is null)
        {
            return ((ITextContainer)this).Start.GetFrozenPointer(gravity);
        }

        pointer.Freeze();
        return pointer;
    }

    /// <summary>Makes the frozen position of a place that clings to the character that the place is at: backward at the end of a run, forward elsewhere.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The position, which gives the place back through <see cref="GetPlace"/>.</returns>
    internal ITextPointer CreateFrozenPointer(FixedTextPosition place)
    {
        var runs = GetRuns(place.Page);
        var atRunEnd = place.Offset > 0 && place.Run < runs.Count && place.Offset == runs[place.Run].Text.Length;
        return CreateFrozenPointer(place, atRunEnd ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>
    /// Gets the position that a move leads to. A move by word or by paragraph walks the positions of the text as WPF's text editor does (the word boundary and the
    /// paragraph range of <see cref="TextPointerBase"/>), a move by character or to an edge of the document goes to an insertion position, and a move by line works on the
    /// places of the lines; each reads only the text it passes.
    /// </summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move.</param>
    /// <returns>The new position, or null when the document has no text.</returns>
    internal ITextPointer? Move(ITextPointer from, FixedTextMovement movement) => movement switch
    {
        FixedTextMovement.NextWord => MoveByWord(from, LogicalDirection.Forward),
        FixedTextMovement.PreviousWord => MoveByWord(from, LogicalDirection.Backward),
        FixedTextMovement.NextParagraph => MoveToNextParagraph(from),
        FixedTextMovement.PreviousParagraph => MoveToPreviousParagraph(from),
        _ => MoveByLayout(from, movement),
    };

    /// <summary>Gets the range of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The range from the start of the first run to the end of the last run, or null when the page has no text.</returns>
    internal FixedTextRange? GetPageRange(int page) => GetPageSpan(page) is { } span ? CreateRange(span) : null;

    /// <summary>Finds a text in a part of the document.</summary>
    /// <param name="pattern">The text to find.</param>
    /// <param name="flags">How to match; <see cref="FindFlags.FindInReverse"/> finds the last match.</param>
    /// <param name="culture">The culture that decides the case and the word boundaries.</param>
    /// <param name="start">The start of the part to search.</param>
    /// <param name="end">The end of the part to search.</param>
    /// <returns>The range of the match, or null when the part holds no match.</returns>
    internal FixedTextRange? Find(string pattern, FindFlags flags, Globalization.CultureInfo culture, ITextPointer start, ITextPointer end) =>
        FindSpan(pattern, flags, culture, GetStartPlace(start), GetEndPlace(end)) is { } span ? CreateRange(span) : null;

    /// <summary>Gets the highlights that a range makes on a page.</summary>
    /// <param name="range">The range.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The highlights, in the coordinates of their glyph elements.</returns>
    internal List<FixedHighlight> GetHighlights(FixedTextRange range, int page) => GetHighlights(GetSpan(range), page);

    /// <summary>Gets the rectangle of the caret at a position in the coordinates of an element that shows its page.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="element">The element, which is the page or one of its ancestors.</param>
    /// <param name="atEnd">Whether the position ends a range, so the character before it decides.</param>
    /// <returns>The rectangle, or an empty rectangle when the page is not shown in the element.</returns>
    internal Rect GetCaretRectangle(ITextPointer pointer, UIElement element, bool atEnd) =>
        GetCaretRectangle(atEnd ? GetEndPlace(pointer) : GetStartPlace(pointer), element);

    /// <summary>Gets the empty range at the start of the container, which a document without text has in place of a range of its text.</summary>
    /// <returns>The range.</returns>
    internal FixedTextRange GetEmptyRange()
    {
        var start = ((ITextContainer)this).Start;
        return new(start, start);
    }

    /// <summary>Gets the page that a place of a position is on.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="atEnd">Whether the position ends a range, so the character before it decides.</param>
    /// <returns>The page index.</returns>
    internal int GetPageOf(ITextPointer pointer, bool atEnd) => (atEnd ? GetEndPlace(pointer) : GetStartPlace(pointer)).Page;

    /// <summary>Moves a position to the next word boundary, as the selection commands of WPF's text editor do.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>The frozen position; the position itself when there is no boundary further on.</returns>
    private static ITextPointer MoveByWord(ITextPointer from, LogicalDirection direction)
    {
        var pointer = from.CreatePointer();
        _ = TextPointerBase.MoveToNextWordBoundary(pointer, direction);
        return pointer.GetFrozenPointer(direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>Moves a position to the start of the next paragraph, or to the end of the paragraph when it is the last one.</summary>
    /// <param name="from">The position to move from.</param>
    /// <returns>The frozen position.</returns>
    private static ITextPointer MoveToNextParagraph(ITextPointer from)
    {
        if (TextPointerBase.GetParagraphRange(from) is not { Start: not null, End: { } end })
        {
            return from.GetFrozenPointer(from.LogicalDirection);
        }

        var pointer = end.CreatePointer();
        return pointer.MoveToNextInsertionPosition(LogicalDirection.Forward)
            ? (TextPointerBase.GetParagraphRange(pointer).Start ?? pointer).GetFrozenPointer(LogicalDirection.Backward)
            : end.GetFrozenPointer(LogicalDirection.Backward);
    }

    /// <summary>Moves a position to the start of its paragraph, or to the start of the paragraph before it when it is at the start already.</summary>
    /// <param name="from">The position to move from.</param>
    /// <returns>The frozen position; the position itself when there is no paragraph before it.</returns>
    private static ITextPointer MoveToPreviousParagraph(ITextPointer from)
    {
        if (TextPointerBase.GetParagraphRange(from) is not { Start: { } start, End: not null })
        {
            return from.GetFrozenPointer(from.LogicalDirection);
        }

        if (from.CompareTo(start) > 0)
        {
            return start.GetFrozenPointer(LogicalDirection.Backward);
        }

        var pointer = start.CreatePointer();
        return pointer.MoveToNextInsertionPosition(LogicalDirection.Backward) && TextPointerBase.GetParagraphRange(pointer).Start is { } previous
            ? previous.GetFrozenPointer(LogicalDirection.Backward)
            : from.GetFrozenPointer(from.LogicalDirection);
    }

    /// <summary>Finds the place of a position of a document.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="preferred">The direction of the character that is looked at first.</param>
    /// <returns>The place; null when the document has no text.</returns>
    private static FixedTextPosition? TryResolvePlace(FixedTextPointer pointer, LogicalDirection preferred)
    {
        var other = preferred == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        return GetPlaceOfFlow(pointer.FlowPosition, preferred)
            ?? GetPlaceOfFlow(pointer.FlowPosition, other)
            ?? ScanForPlace(pointer.FlowPosition, preferred)
            ?? ScanForPlace(pointer.FlowPosition, other);
    }

    /// <summary>Scans over the symbols in a direction to the first one that is next to text or an image.</summary>
    /// <param name="start">The position to start from, which is not moved.</param>
    /// <param name="direction">The direction to scan in; the place is the one of the character that the scan reaches.</param>
    /// <returns>The place; null when there is no text in that direction.</returns>
    private static FixedTextPosition? ScanForPlace(FlowPosition start, LogicalDirection direction)
    {
        var scan = start.Clone();
        while (scan.Move(direction))
        {
            if (GetPlaceOfFlow(scan, direction) is { } place)
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>Gets the place of a flow position that lies in a text run or next to an image.</summary>
    /// <param name="flow">The flow position.</param>
    /// <param name="direction">The direction of the symbol to look at.</param>
    /// <returns>The place; null when the symbol is no text and no image.</returns>
    private static FixedTextPosition? GetPlaceOfFlow(FlowPosition flow, LogicalDirection direction)
    {
        flow.GetFlowNode(direction, out var node, out var offset);
        if (node.Type is not (FlowNodeType.Run or FlowNodeType.Object) || node.FixedSomElements is not { Length: > 0 } places)
        {
            return null;
        }

        var place = places[FindPlace(places, offset, direction)];
        return new(place.FixedNode.Page, place.RunIndex, offset - place.OffsetInFlowNode);
    }

    /// <summary>Finds the place of a position.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="preferred">The direction of the character that is looked at first.</param>
    /// <returns>The place.</returns>
    private FixedTextPosition ResolvePlace(ITextPointer pointer, LogicalDirection preferred) =>
        source is FixedDocumentSequence sequence
            ? ResolveSequencePlace(sequence, sequence.TextContainer.VerifyPosition(pointer), preferred)
            : TryResolvePlace(VerifyPosition(pointer), preferred) ?? default;
}
