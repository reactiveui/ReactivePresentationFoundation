// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Reads, replaces, and formats a document text range.</summary>
public partial class TextRange
{
    /// <summary>The tolerance for equivalent brush opacity formatting.</summary>
    private const double OpacityTolerance = 1e-12;

    /// <summary>The distance in symbols from the closing edge of a paragraph to the opening edge of the next cell, which follows the closing edge of the cell.</summary>
    private const int NextCellOffset = 2;

    /// <summary>Stores typingFormatting.</summary>
    private readonly Dictionary<DependencyProperty, object?> _typingFormatting = [];

    /// <summary>Whether this range belongs to an editor selection.</summary>
    private readonly bool _isEditorSelection;

    /// <summary>Stores start.</summary>
    private TextPointer _start;

    /// <summary>Stores end.</summary>
    private TextPointer _end;

    /// <summary>The document generation whose live endpoints have been normalized.</summary>
    private long _normalizedGeneration;

    /// <summary>Initializes a new instance of the <see cref = "TextRange"/> class.</summary>
    /// <param name = "position1">The position1 value.</param>
    /// <param name = "position2">The position2 value.</param>
    public TextRange(TextPointer position1, TextPointer position2)
        : this(position1, position2, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextRange"/> class with editor-selection behavior.</summary>
    /// <param name="position1">The first position.</param>
    /// <param name="position2">The second position.</param>
    /// <param name="isEditorSelection">Whether the range belongs to an editor selection.</param>
    internal TextRange(TextPointer position1, TextPointer position2, bool isEditorSelection)
    {
        ArgumentNullException.ThrowIfNull(position1);
        ArgumentNullException.ThrowIfNull(position2);
        position1.EnsureSameDocument(position2);
        _isEditorSelection = isEditorSelection;
        (_start, _end) = NormalizeEndpoints(position1, position2);
        EnterCellRange(position1, position2);
        _normalizedGeneration = position1.Container.Generation;
    }

    /// <summary>Occurs after the selected boundaries or content change.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets the first boundary.</summary>
    public TextPointer Start
    {
        get
        {
            NormalizeLiveEndpoints();
            return _start;
        }
    }

    /// <summary>Gets the last boundary.</summary>
    public TextPointer End
    {
        get
        {
            NormalizeLiveEndpoints();
            return _end;
        }
    }

    /// <summary>Gets whether the range is empty.</summary>
    public bool IsEmpty => Start.CompareTo(End) == 0;

    /// <summary>Gets or sets the selected text.</summary>
    public string Text
    {
        get => ReadRangeText();
        set
        {
            ArgumentNullException.ThrowIfNull(value, _start.Container.TextBlock is null ? nameof(value) : "textData");
            ReplaceRangeText(value);
        }
    }

    /// <summary>Gets TypingFormatting.</summary>
    internal Dictionary<DependencyProperty, object?> TypingFormatting => _typingFormatting;

    /// <summary>Gets whether the current change only updates formatting.</summary>
    internal bool IsFormattingChange { get; private set; }

    /// <summary>Determines whether a position is within the range, including equivalent formatting boundaries.</summary>
    /// <param name="textPointer">The position to test.</param>
    /// <returns>Whether the position belongs to the range.</returns>
    public bool Contains(TextPointer textPointer)
    {
        ArgumentNullException.ThrowIfNull(textPointer);
        if (!ReferenceEquals(Start.Container, textPointer.Container))
        {
            throw new ArgumentException("The position belongs to a different document.", nameof(textPointer));
        }

        var offset = textPointer.SymbolOffset;
        var start = Start.SymbolOffset;
        var end = End.SymbolOffset;
        var snapshot = Start.Container.GetSnapshot();
        if (offset < start)
        {
            offset = snapshot.GetFormatNormalizedOffset(offset, LogicalDirection.Forward);
        }
        else if (offset > end)
        {
            offset = snapshot.GetFormatNormalizedOffset(offset, LogicalDirection.Backward);
        }

        return GetCellRange() is { } cells ? ContainsInCellRange(cells, offset) : offset >= start && offset <= end;
    }

    /// <summary>Changes the range boundaries.</summary>
    /// <param name = "position1">The first boundary.</param>
    /// <param name = "position2">The second boundary.</param>
    public void Select(TextPointer position1, TextPointer position2)
    {
        ArgumentNullException.ThrowIfNull(position1);
        ArgumentNullException.ThrowIfNull(position2);
        Start.EnsureSameDocument(position1);
        Start.EnsureSameDocument(position2);
        (_start, _end) = NormalizeEndpoints(position1, position2);
        EnterCellRange(position1, position2);
        _normalizedGeneration = position1.Container.Generation;
        if (_textBlockEditDepth != 0)
        {
            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Applies formatting to the selection or future caret input.</summary>
    /// <param name = "formattingProperty">The formatting property.</param>
    /// <param name = "value">The property value.</param>
    public void ApplyPropertyValue(DependencyProperty formattingProperty, object? value)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        if (!TextElement.IsEditorFormattingProperty(formattingProperty) && !IsParagraphProperty(formattingProperty))
        {
            throw new ArgumentException("The property is not supported text formatting.");
        }

        if (value is string text && formattingProperty.PropertyType != typeof(string))
        {
            value = RPF.RuntimeTypeRegistry.GetConverter(formattingProperty.PropertyType).ConvertFromString(text);
        }

        if (!formattingProperty.IsValidValue(value))
        {
            throw new ArgumentException("The value is not valid for this property.", nameof(value));
        }

        if (IsEmpty)
        {
            if (!ApplyCollapsedProperty(formattingProperty, value))
            {
                return;
            }
        }
        else
        {
            ApplyToRange(formattingProperty, value);
        }

        IsFormattingChange = true;
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            IsFormattingChange = false;
        }
    }

    /// <summary>Provides GetPropertyValue.</summary>
    /// <param name = "formattingProperty">The formattingProperty.</param>
    /// <returns>The operation result.</returns>
    public object? GetPropertyValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        if (IsEmpty)
        {
            if (_typingFormatting.TryGetValue(formattingProperty, out var typingValue))
            {
                return typingValue;
            }

            var segment = FlowDocument.FindCaretSegment(Start.Document.GetSegments(), Start.Utf16Offset);
            return segment is null ? Start.Document.GetValue(formattingProperty) : ReadSegmentValue(segment, formattingProperty);
        }

        return ReadSelectedProperty(formattingProperty);
    }

    /// <summary>Normalizes text units and block edges to ordered insertion boundaries.</summary>
    /// <param name="position1">The first supplied boundary.</param>
    /// <param name="position2">The second supplied boundary.</param>
    /// <returns>The ordered selection boundaries.</returns>
    private static (TextPointer Start, TextPointer End) NormalizeEndpoints(TextPointer position1, TextPointer position2)
    {
        var comparison = position1.CompareTo(position2);
        var start = comparison <= 0 ? position1 : position2;
        var end = comparison <= 0 ? position2 : position1;
        if (comparison == 0)
        {
            // The first argument controls caret gravity. A collapsed range
            // always shares one pointer, even when normalization moves it.
            // An empty formatting element has its own legal insertion point,
            // which WPF retains even though directional pointer navigation
            // skips across its formatting edges.
            if (IsEmptyInlinePosition(start))
            {
                return (start, start);
            }

            start = NormalizeBoundary(start, start.LogicalDirection);
            return (start, start);
        }

        start = NormalizeBoundary(start, LogicalDirection.Forward);
        if (!IsAfterLastParagraph(end))
        {
            end = NormalizeBoundary(end, LogicalDirection.Backward);
        }

        if (start.CompareTo(end) >= 0)
        {
            // Inward normalization can cross for a selection consisting only
            // of formatting or block edges. Retain the ordered start's gravity.
            if (start.LogicalDirection == LogicalDirection.Backward)
            {
                start = end.GetPositionAtOffset(0, LogicalDirection.Backward)!;
            }

            return (start, start);
        }

        // Native text segments gravitate outward while nonempty.
        return (start.GetPositionAtOffset(0, LogicalDirection.Backward)!, end.GetPositionAtOffset(0, LogicalDirection.Forward)!);
    }

    /// <summary>Retains equivalent live endpoint identity in a physically inserted root awaiting logical attachment.</summary>
    /// <param name="original">The existing live range endpoint.</param>
    /// <param name="normalized">The legal normalized endpoint.</param>
    /// <returns>The existing endpoint when its pending physical root and insertion semantics are unchanged.</returns>
    private static TextPointer PreservePendingPhysicalEndpoint(TextPointer original, TextPointer normalized)
    {
        if (original.Parent is not TextElement element)
        {
            return normalized;
        }

        var root = element.GetDetachedTextRoot();
        return root.Parent is null && root.PhysicalParent is TextBlock host &&
            ReferenceEquals(host, original.Container.TextBlock) && original.LogicalDirection == normalized.LogicalDirection &&
            original.CompareTo(normalized) == 0
            ? original
            : normalized;
    }

    /// <summary>Checks the insertion position inside an empty formatting inline.</summary>
    /// <param name="position">The supplied position.</param>
    /// <returns>Whether the position is the empty inline's content position.</returns>
    private static bool IsEmptyInlinePosition(TextPointer position) =>
        position.Parent is Run or Span && position.IsAtInsertionPosition &&
        position.Parent is TextElement inline && inline.ContentStart.CompareTo(inline.ContentEnd) == 0;

    /// <summary>Normalizes block tags before seeking a paragraph-local insertion boundary.</summary>
    /// <param name="position">The supplied boundary and its gravity.</param>
    /// <param name="direction">The preferred normalization direction.</param>
    /// <returns>The normalized boundary.</returns>
    private static TextPointer NormalizeBoundary(TextPointer position, LogicalDirection direction)
    {
        if (IsDetachedParagraphOuterBoundary(position))
        {
            return position;
        }

        var snapshot = position.Container.GetSnapshot();
        var offset = NormalizeBlockBoundary(snapshot, position.SymbolOffset, direction);
        var boundary = offset == position.SymbolOffset
            ? position
            : TextPointer.CreateSymbol(position.Container, offset, position.LogicalDirection);
        if (boundary.Paragraph is not { } paragraph)
        {
            return NormalizeNonParagraphBoundary(boundary, direction, snapshot.SymbolCount);
        }

        // General pointer navigation can search beyond closing block tags.
        // A range endpoint may normalize inline units only in this paragraph.
        var normalized = boundary.GetInsertionPosition(direction);
        if (ReferenceEquals(paragraph, normalized.Paragraph))
        {
            return normalized.CompareTo(boundary) == 0 ? boundary : normalized;
        }

        // ContentEnd can expose closing inline tags in the preferred direction.
        // Fall back inside the same paragraph instead of entering the next one.
        normalized = boundary.GetInsertionPosition(direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward);
        return ReferenceEquals(paragraph, normalized.Paragraph) && normalized.CompareTo(boundary) != 0 ? normalized : boundary;
    }

    /// <summary>Retains standalone paragraph boundaries outside its root tags.</summary>
    /// <param name="position">The supplied boundary.</param>
    /// <returns>Whether the boundary is a detached paragraph's outer edge.</returns>
    private static bool IsDetachedParagraphOuterBoundary(TextPointer position) =>
        position.Container.Document is null && position.Parent is null &&
        (position.GetAdjacentElement(LogicalDirection.Forward) is Paragraph ||
            position.GetAdjacentElement(LogicalDirection.Backward) is Paragraph);

    /// <summary>Normalizes an orphan inline or preserves an empty grouping boundary.</summary>
    /// <param name="boundary">The boundary.</param>
    /// <param name="direction">The preferred direction.</param>
    /// <param name="symbolCount">The number of symbols in the container.</param>
    /// <returns>The normalized boundary.</returns>
    private static TextPointer NormalizeNonParagraphBoundary(TextPointer boundary, LogicalDirection direction, int symbolCount)
    {
        if (boundary.Container.Document is null && symbolCount != 0)
        {
            return boundary.GetInsertionPosition(direction);
        }

        return symbolCount == 0 ? boundary : boundary.GetPositionAtOffset(0, boundary.LogicalDirection)!;
    }

    /// <summary>Checks the special document-end position that includes the final terminator.</summary>
    /// <param name="position">The endpoint to inspect.</param>
    /// <returns>Whether the endpoint is immediately after the last block.</returns>
    private static bool IsAfterLastParagraph(TextPointer position)
        => position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.None
            && position.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementEnd
            && position.GetAdjacentElement(LogicalDirection.Backward) is not Inline;

    /// <summary>Compares formatting collections by their decoration locations.</summary>
    /// <param name="first">The first formatting value.</param>
    /// <param name="second">The second formatting value.</param>
    /// <returns>Whether both values describe the same formatting.</returns>
    private static bool FormattingEquals(object? first, object? second)
    {
        if (first is SolidColorBrush firstBrush && second is SolidColorBrush secondBrush)
        {
            return firstBrush.Color == secondBrush.Color && Math.Abs(firstBrush.Opacity - secondBrush.Opacity) < OpacityTolerance;
        }

        if (first is not TextDecorationCollection firstDecorations || second is not TextDecorationCollection secondDecorations)
        {
            return Equals(first, second);
        }

        if (firstDecorations.Count != secondDecorations.Count)
        {
            return false;
        }

        for (var index = 0; index < firstDecorations.Count; index++)
        {
            if (firstDecorations[index].Location != secondDecorations[index].Location)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads a segment's formatting.</summary>
    /// <param name="segment">The source segment.</param>
    /// <param name="property">The formatting property.</param>
    /// <returns>The segment's formatting value.</returns>
    private static object? ReadSegmentValue(FlowDocument.DocumentSegment segment, DependencyProperty property)
        => (IsParagraphProperty(property) ? segment.Paragraph : segment.Element).GetValue(property);

    /// <summary>Checks whether a segment of the document text is selected by the range.</summary>
    /// <param name = "segment">The segment.</param>
    /// <param name = "property">The property.</param>
    /// <param name = "selected">The offsets of the text that the range selects.</param>
    /// <returns>Whether the segment overlaps the selected text and is of the kind the property applies to.</returns>
    private static bool IsSelectedSegment(FlowDocument.DocumentSegment segment, DependencyProperty property, (int Start, int End)[] selected)
    {
        if (segment.IsParagraphBreak && !IsParagraphProperty(property))
        {
            return false;
        }

        var segmentEnd = segment.Start + segment.Text.Length;
        for (var index = 0; index < selected.Length; index++)
        {
            if (segmentEnd > selected[index].Start && segment.Start < selected[index].End)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a property is applied to the paragraphs of a range and not to its runs.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property is the text alignment or the flow direction of a block.</returns>
    private static bool IsParagraphProperty(DependencyProperty property) =>
        ReferenceEquals(property, Block.TextAlignmentProperty) || ReferenceEquals(property, Block.FlowDirectionProperty);

    /// <summary>Normalizes block edges without changing inline or Unicode positions.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The preferred normalization direction.</param>
    /// <returns>A boundary inside the adjoining paragraph when available.</returns>
    private static int NormalizeBlockBoundary(TextSymbolSnapshot snapshot, int offset, LogicalDirection direction)
    {
        return FindParagraphBoundary(snapshot, offset, direction)
            ?? FindParagraphBoundary(snapshot, offset, direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward)
            ?? offset;
    }

    /// <summary>Crosses only block tags that lead into paragraph content.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="offset">The original boundary.</param>
    /// <param name="direction">The search direction.</param>
    /// <returns>The paragraph boundary, or null when a block edge prevents entry.</returns>
    private static int? FindParagraphBoundary(TextSymbolSnapshot snapshot, int offset, LogicalDirection direction)
    {
        while (true)
        {
            if (IsInParagraph(snapshot, offset))
            {
                return offset;
            }

            var context = snapshot.GetPointerContext(offset, direction);

            // An empty section has no paragraph position to enter. WPF skips
            // both of its edges while seeking the next usable paragraph.
            if (snapshot.GetAdjacentElement(offset, direction) is Section section && IsEmptySection(section))
            {
                offset += direction == LogicalDirection.Forward ? 1 : -1;
            }
            else if (direction == LogicalDirection.Forward && context == TextPointerContext.ElementStart)
            {
                offset++;
            }
            else if (direction == LogicalDirection.Backward && context == TextPointerContext.ElementEnd)
            {
                offset--;
            }
            else
            {
                return null;
            }
        }
    }

    /// <summary>Checks whether a position belongs to a paragraph or its inlines.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="offset">The symbol position.</param>
    /// <returns>Whether the position is inside a paragraph.</returns>
    private static bool IsInParagraph(TextSymbolSnapshot snapshot, int offset)
    {
        for (var parent = snapshot.GetParent(offset); parent is TextElement element; parent = element.Parent)
        {
            if (element is Paragraph)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a section contains only empty grouping sections.</summary>
    /// <param name="section">The grouping section.</param>
    /// <returns>Whether it contains no content-bearing blocks.</returns>
    private static bool IsEmptySection(Section section)
    {
        foreach (var child in section.Children)
        {
            if (child is not Section nested || !IsEmptySection(nested))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Projects embedded objects without changing the editor text projection.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="plainText">The editor text projection.</param>
    /// <param name="start">The first included symbol boundary.</param>
    /// <param name="end">The last included symbol boundary.</param>
    /// <returns>The native range text projection.</returns>
    private static string ProjectRangeText(TextSymbolSnapshot snapshot, string plainText, int start, int end)
    {
        var textStart = snapshot.ToUtf16Offset(start);
        var textEnd = snapshot.ToUtf16Offset(end);
        System.Text.StringBuilder? result = null;
        var pendingStart = textStart;
        for (var offset = start; offset < end; offset++)
        {
            var context = snapshot.GetPointerContext(offset, LogicalDirection.Forward);
            if (context == TextPointerContext.Text)
            {
                offset += Math.Min(snapshot.GetTextRunLength(offset, LogicalDirection.Forward), end - offset) - 1;
                continue;
            }

            var projected = GetProjectedObjectText(snapshot, offset, context);
            if (projected is null)
            {
                continue;
            }

            // Editor text retains an object placeholder even for an empty
            // container. Native range text emits a space only for an actual
            // embedded object, and a paragraph break at the end of a block
            // container (TextRangeBase.GetTextInternal); keep that projection
            // local to this getter.
            result ??= new System.Text.StringBuilder(textEnd - textStart);
            var objectStart = snapshot.ToUtf16Offset(offset);
            _ = result.Append(plainText, pendingStart, objectStart - pendingStart).Append(projected);
            pendingStart = snapshot.ToUtf16Offset(offset + 1);
        }

        return result is null
            ? plainText.Substring(textStart, textEnd - textStart)
            : result.Append(plainText, pendingStart, textEnd - pendingStart).ToString();
    }

    /// <summary>Checks whether the end of a paragraph is written as a tab, as WPF writes the end of the only paragraph of a table cell when another cell of the row follows.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="offset">The symbol boundary before the closing edge of the paragraph.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>Whether the end of the paragraph separates two cells of a row.</returns>
    private static bool IsCellSeparator(TextSymbolSnapshot snapshot, int offset, Paragraph paragraph) =>
        paragraph.Parent is TableCell cell
        && ReferenceEquals(cell.Blocks.FirstBlock, paragraph)
        && snapshot.GetPointerContext(offset + 1, LogicalDirection.Forward) == TextPointerContext.ElementEnd
        && snapshot.GetPointerContext(offset + NextCellOffset, LogicalDirection.Forward) == TextPointerContext.ElementStart;

    /// <summary>Gets the native range text that replaces the object placeholder or the closing edge at a symbol.</summary>
    /// <param name="snapshot">The document topology.</param>
    /// <param name="offset">The symbol boundary.</param>
    /// <param name="context">The context of the symbol after the boundary.</param>
    /// <returns>A space for an embedded object, a paragraph break for the end of a block container,
    /// an empty string for the placeholder of an empty inline container, or null when the symbol adds nothing.</returns>
    private static string? GetProjectedObjectText(TextSymbolSnapshot snapshot, int offset, TextPointerContext context)
    {
        if (context == TextPointerContext.EmbeddedElement)
        {
            return " ";
        }

        if (context != TextPointerContext.ElementEnd)
        {
            return null;
        }

        var ended = snapshot.GetAdjacentElement(offset, LogicalDirection.Forward);
        if (ended is BlockUIContainer)
        {
            return "\r\n";
        }

        if (ended is Paragraph paragraph && IsCellSeparator(snapshot, offset, paragraph))
        {
            return "\t";
        }

        return ended is InlineUIContainer && snapshot.ToUtf16Offset(offset + 1) > snapshot.ToUtf16Offset(offset) ? string.Empty : null;
    }

    /// <summary>Replaces owned endpoints after document edits while keeping previously returned pointers independent.</summary>
    private void NormalizeLiveEndpoints()
    {
        var container = _start.Container;
        if (_normalizedGeneration == container.Generation)
        {
            return;
        }

        if (RefreshCellRange())
        {
            _normalizedGeneration = container.Generation;
            return;
        }

        var hostedReplacement = _textBlockEditDepth != 0 && container.TextBlock is not null;
        if (hostedReplacement && container.TextBlock!.Inlines.Count == 0)
        {
            _start = TextPointer.CreateSymbol(container, 0, LogicalDirection.Backward);
            _end = _start;
            _normalizedGeneration = container.Generation;
            return;
        }

        var normalized = container.TextBlock is not null ? NormalizeTextBlockReplacementEndpoints() : NormalizeEndpoints(_start, _end);
        normalized = (PreservePendingPhysicalEndpoint(_start, normalized.Start), PreservePendingPhysicalEndpoint(_end, normalized.End));
        if (hostedReplacement &&
            ReferenceEquals(normalized.Start, normalized.End) && normalized.Start.CompareTo(_start) == 0)
        {
            _end = _start;
        }
        else
        {
            (_start, _end) = normalized;
        }

        _normalizedGeneration = container.Generation;
    }

    /// <summary>Applies formatting to the text of the range, or to the text of each row of the cells of a table cell range.</summary>
    /// <param name="property">The formatting property.</param>
    /// <param name="value">The value.</param>
    private void ApplyToRange(DependencyProperty property, object? value)
    {
        if (GetCellRange() is { } cells)
        {
            ApplyToCellRange(cells, property, value);
            return;
        }

        var document = Start.Document;
        var start = Start.Utf16Offset;
        var end = End.Utf16Offset;
        document.ApplyProperty(start, end - start, property, value);
        _start = TextPointer.FromTextOffset(document, start, Start.LogicalDirection);
        _end = TextPointer.FromTextOffset(document, end, End.LogicalDirection);
    }

    /// <summary>Applies paragraph formatting or an editor typing override at a caret.</summary>
    /// <param name="property">The formatting property.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether to raise the editor's formatting notification.</returns>
    private bool ApplyCollapsedProperty(DependencyProperty property, object? value)
    {
        if (property == Block.FlowDirectionProperty)
        {
            Start.Document.ApplyParagraphFlowDirection(Start.Utf16Offset, 0, (FlowDirection)value!);
            return true;
        }

        var validation = new Run();
        validation.SetValue(property, value);
        if (property == Block.TextAlignmentProperty && Start.Paragraph is { } paragraph)
        {
            paragraph.SetValue(property, value);
        }
        else if (_isEditorSelection || property == Block.TextAlignmentProperty)
        {
            _typingFormatting[property] = value;
        }

        return _isEditorSelection || property == Block.TextAlignmentProperty;
    }

    /// <summary>Provides ReadSelectedProperty.</summary>
    /// <param name = "property">The property.</param>
    /// <returns>The operation result.</returns>
    private object? ReadSelectedProperty(DependencyProperty property)
    {
        object? result = null;
        var found = false;
        var selected = GetSelectedUtf16Ranges();
        foreach (var segment in Start.Document.GetSegments())
        {
            if (!IsSelectedSegment(segment, property, selected))
            {
                continue;
            }

            var value = ReadSegmentValue(segment, property);
            if (found && !FormattingEquals(result, value))
            {
                return DependencyProperty.UnsetValue;
            }

            result = value;
            found = true;
        }

        return found ? result : Start.Document.GetValue(property);
    }

    /// <summary>Gets the UTF-16 offsets of the text that the range selects: one pair for a text range, or one for each row of a table cell range.</summary>
    /// <returns>The first offset and the offset after the text of each part.</returns>
    private (int Start, int End)[] GetSelectedUtf16Ranges()
    {
        if (GetCellRange() is not { } cells)
        {
            return [(Start.Utf16Offset, End.Utf16Offset)];
        }

        var segments = cells.Segments;
        var ranges = new (int Start, int End)[segments.Count];
        for (var index = 0; index < ranges.Length; index++)
        {
            ranges[index] = (segments[index].Start.Utf16Offset, segments[index].End.Utf16Offset);
        }

        return ranges;
    }

    /// <summary>Reads text after normalizing structural edges to insertion boundaries.</summary>
    /// <returns>The selected plain text.</returns>
    private string ReadRangeText()
    {
        if (GetCellRange() is { } cells)
        {
            return ReadCellRangeText(cells);
        }

        var start = Start.SymbolOffset;
        var end = End.SymbolOffset;
        if (start == end)
        {
            return string.Empty;
        }

        var container = Start.Container;
        var snapshot = container.GetSnapshot();
        start = NormalizeBlockBoundary(snapshot, start, LogicalDirection.Forward);

        // WPF permits the outer document end to include the final paragraph
        // terminator. Other closing block edges normalize back into content.
        if (end != snapshot.SymbolCount)
        {
            end = NormalizeBlockBoundary(snapshot, end, LogicalDirection.Backward);
        }

        return start >= end ? string.Empty : ProjectRangeText(snapshot, container.Document?.PlainText ?? snapshot.GetPlainText(), start, end);
    }

    /// <summary>Normalizes and publishes replacement text for this range.</summary>
    /// <param name="value">The replacement text.</param>
    private void ReplaceRangeText(string value)
    {
        if (TryReplaceAccessTextRange(value))
        {
            return;
        }

        if (TryReplaceTextBlockRange(value))
        {
            return;
        }

        if (TryClearCellRange(value))
        {
            return;
        }

        var normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\n", "\r\n", StringComparison.Ordinal);
        if (TryInsertIntoEmptyCellParagraph(normalized))
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        var start = Start.Utf16Offset;
        if (!TryReplaceTextStructurally(normalized, out var unchanged))
        {
            ReplaceWithoutStructure(start, normalized);
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (unchanged)
        {
            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces the text of the range in place when the document has structure, and else by rebuilding the document from the flat text.</summary>
    /// <param name="start">The text offset of the start of the range.</param>
    /// <param name="normalized">The normalized replacement text.</param>
    private void ReplaceWithoutStructure(int start, string normalized)
    {
        if (TryReplaceInPlace(normalized))
        {
            return;
        }

        Start.Document.ReplaceText(start, End.Utf16Offset - start, normalized, _typingFormatting);
        _start = TextPointer.FromTextOffset(Start.Document, start);
        _end = TextPointer.FromTextOffset(Start.Document, start + normalized.Length);
    }

    /// <summary>Replaces the entire access text mnemonic range when applicable.</summary>
    /// <param name="value">The replacement text.</param>
    /// <returns>Whether the range was replaced.</returns>
    private bool TryReplaceAccessTextRange(string value)
    {
        if (Start.Parent is not Run mnemonic || !ReferenceEquals(End.Parent, mnemonic) ||
            Start.CompareTo(mnemonic.ContentStart) != 0 || End.CompareTo(mnemonic.ContentEnd) != 0 ||
            !mnemonic.TryReplaceAccessTextMnemonicRange(value))
        {
            return false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
