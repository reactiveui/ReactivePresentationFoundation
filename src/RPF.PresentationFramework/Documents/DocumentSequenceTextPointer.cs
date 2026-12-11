// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentSequenceTextPointer.cs.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>
/// A position in the text of a document sequence: a position in the text container of one document and the block of the list of documents that holds it.
/// The end of one document and the start of the next are one place, so comparing, measuring and walking skip the gap between them.
/// </summary>
internal sealed class DocumentSequenceTextPointer : ContentPosition, ITextPointer
{
    /// <summary>The position in the container of the document.</summary>
    private ITextPointer _childTp;

    /// <summary>Whether the position cannot move.</summary>
    private bool _isFrozen;

    /// <summary>Initializes a new instance of the <see cref="DocumentSequenceTextPointer"/> class.</summary>
    /// <param name="childBlock">The block of the document.</param>
    /// <param name="childPosition">The position in the container of the document; the pointer owns it.</param>
    internal DocumentSequenceTextPointer(ChildDocumentBlock childBlock, ITextPointer childPosition)
    {
        ChildBlock = childBlock;
        _childTp = childPosition;
    }

    /// <summary>Gets the container of the sequence.</summary>
    internal DocumentSequenceTextContainer AggregatedContainer => ChildBlock.AggregatedContainer;

    /// <summary>Gets or sets the block of the list of documents that holds the position.</summary>
    internal ChildDocumentBlock ChildBlock { get; set; }

    /// <summary>Gets or sets the position in the container of the document.</summary>
    internal ITextPointer ChildPointer
    {
        get => _childTp;
        set => _childTp = value;
    }

    /// <inheritdoc/>
    ITextContainer ITextPointer.TextContainer => AggregatedContainer;

    /// <inheritdoc/>
    bool ITextPointer.HasValidLayout => AggregatedContainer.TextView is { IsValid: true } view && view.Contains(this);

    /// <inheritdoc/>
    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            var view = AggregatedContainer.TextView!;
            var isAtBoundary = view.IsAtCaretUnitBoundary(this);
            if (!isAtBoundary && _childTp.LogicalDirection == LogicalDirection.Backward)
            {
                isAtBoundary = view.IsAtCaretUnitBoundary(((ITextPointer)this).CreatePointer(LogicalDirection.Forward));
            }

            return isAtBoundary;
        }
    }

    /// <inheritdoc/>
    LogicalDirection ITextPointer.LogicalDirection => _childTp.LogicalDirection;

    /// <inheritdoc/>
    Type ITextPointer.ParentType => _childTp.ParentType;

    /// <inheritdoc/>
    bool ITextPointer.IsFrozen => _isFrozen;

    /// <inheritdoc/>
    int ITextPointer.Offset => ((ITextContainer)AggregatedContainer).Start.GetOffsetToPosition(this);

    /// <inheritdoc/>
    void ITextPointer.SetLogicalDirection(LogicalDirection direction)
    {
        VerifyMovable();
        _childTp.SetLogicalDirection(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.CompareTo(ITextPointer position) => GapAwareCompareTo(this, AggregatedContainer.VerifyPosition(position));

    /// <inheritdoc/>
    int ITextPointer.GetOffsetToPosition(ITextPointer position)
    {
        var other = AggregatedContainer.VerifyPosition(position);
        var comparison = GapAwareCompareTo(this, other);
        if (comparison == 0)
        {
            return 0;
        }

        return comparison < 0 ? GapAwareGetDistance(this, other) : -GapAwareGetDistance(other, this);
    }

    /// <inheritdoc/>
    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return GetClingPointer(direction).ChildPointer.GetPointerContext(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return _childTp.GetTextRunLength(direction);
    }

    /// <inheritdoc/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return _childTp.GetTextInRun(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        ValidateDirection(direction);
        ArgumentNullException.ThrowIfNull(textBuffer);
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startIndex, textBuffer.Length);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, textBuffer.Length - startIndex);
        return _childTp.GetTextInRun(direction, textBuffer, startIndex, count);
    }

    /// <inheritdoc/>
    object? ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return GetClingPointer(direction).ChildPointer.GetAdjacentElement(direction);
    }

    /// <inheritdoc/>
    Type? ITextPointer.GetElementType(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return GetClingPointer(direction).ChildPointer.GetElementType(direction);
    }

    /// <inheritdoc/>
    bool ITextPointer.HasEqualScope(ITextPointer position)
    {
        var other = AggregatedContainer.VerifyPosition(position);
        return ReferenceEquals(_childTp.TextContainer, other.ChildPointer.TextContainer)
            ? _childTp.HasEqualScope(other.ChildPointer)
            : _childTp.ParentType == typeof(FixedDocument) && other.ChildPointer.ParentType == typeof(FixedDocument);
    }

    /// <inheritdoc/>
    object ITextPointer.GetValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        return _childTp.GetValue(formattingProperty);
    }

    /// <inheritdoc/>
    object ITextPointer.ReadLocalValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        return _childTp.ReadLocalValue(formattingProperty);
    }

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer() => ((ITextPointer)this).CreatePointer(0, _childTp.LogicalDirection);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset) => ((ITextPointer)this).CreatePointer(offset, _childTp.LogicalDirection);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity) => ((ITextPointer)this).CreatePointer(0, gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset, LogicalDirection gravity)
    {
        ValidateDirection(gravity);
        DocumentSequenceTextPointer pointer = new(ChildBlock, _childTp.CreatePointer(gravity));
        return offset == 0 || GapAwareScan(pointer, offset)
            ? pointer
            : throw new ArgumentException("Requested distance is outside the content of the associated document.", nameof(offset));
    }

    /// <inheritdoc/>
    void ITextPointer.Freeze() => _isFrozen = true;

    /// <inheritdoc/>
    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        if (_isFrozen && _childTp.LogicalDirection == logicalDirection)
        {
            return this;
        }

        var frozen = ((ITextPointer)this).CreatePointer(logicalDirection);
        frozen.Freeze();
        return frozen;
    }

    /// <inheritdoc/>
    ITextPointer? ITextPointer.GetNextContextPosition(LogicalDirection direction)
    {
        var pointer = ((ITextPointer)this).CreatePointer();
        if (!pointer.MoveToNextContextPosition(direction))
        {
            return null;
        }

        pointer.Freeze();
        return pointer;
    }

    /// <inheritdoc/>
    bool ITextPointer.MoveToNextContextPosition(LogicalDirection direction)
    {
        ValidateDirection(direction);
        VerifyMovable();
        return _childTp.MoveToNextContextPosition(direction) || GapAwareScan(this, direction == LogicalDirection.Forward ? 1 : -1);
    }

    /// <inheritdoc/>
    int ITextPointer.MoveByOffset(int offset)
    {
        VerifyMovable();
        return GapAwareScan(this, offset) ? offset : 0;
    }

    /// <inheritdoc/>
    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        var other = AggregatedContainer.VerifyPosition(position);
        VerifyMovable();
        var gravity = _childTp.LogicalDirection;
        ChildBlock = other.ChildBlock;
        if (ReferenceEquals(_childTp.TextContainer, other.ChildPointer.TextContainer))
        {
            _childTp.MoveToPosition(other.ChildPointer);
            return;
        }

        _childTp = other.ChildPointer.CreatePointer();
        _childTp.SetLogicalDirection(gravity);
    }

    /// <inheritdoc/>
    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        VerifyMovable();
        _childTp.MoveToElementEdge(edge);
    }

    /// <inheritdoc/>
    int ITextPointer.MoveToLineBoundary(int count)
    {
        VerifyMovable();
        var view = AggregatedContainer.TextView!;
        var position = view.GetPositionAtNextLine(this, double.NaN, count, out _, out count);
        var lineRange = view.GetLineRange(position);
        if (!lineRange.IsNull)
        {
            ((ITextPointer)this).MoveToPosition(lineRange.Start!);
            ((ITextPointer)this).SetLogicalDirection(lineRange.Start!.LogicalDirection);
        }
        else if (count > 0)
        {
            ((ITextPointer)this).MoveToPosition(position);
            ((ITextPointer)this).SetLogicalDirection(position.LogicalDirection);
        }

        return count;
    }

    /// <inheritdoc/>
    Rect ITextPointer.GetCharacterRect(LogicalDirection direction) => AggregatedContainer.TextView!.GetRectangleFromTextPosition(((ITextPointer)this).CreatePointer(direction));

    /// <inheritdoc/>
    void ITextPointer.InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        throw new InvalidOperationException("The document is read-only.");
    }

    /// <inheritdoc/>
    void ITextPointer.DeleteContentToPosition(ITextPointer limit) => throw new InvalidOperationException("The document is read-only.");

    /// <inheritdoc/>
    bool ITextPointer.ValidateLayout() => AggregatedContainer.TextView is { } view && view.Validate(this);

    /// <summary>Makes a movable position of the sequence for a position in the container of a document.</summary>
    /// <param name="block">The block of the document.</param>
    /// <param name="child">The position in the container of the document; it is copied.</param>
    /// <returns>The position, with the direction of the child position.</returns>
    internal static DocumentSequenceTextPointer FromChild(ChildDocumentBlock block, ITextPointer child) => new(block, child.CreatePointer(child.LogicalDirection));

    /// <summary>Compares two positions, which are equal when only empty documents lie between them.</summary>
    /// <param name="first">The first position.</param>
    /// <param name="second">The second position.</param>
    /// <returns>A negative number, zero or a positive number as the first position is before, at or after the second.</returns>
    private static int GapAwareCompareTo(DocumentSequenceTextPointer first, DocumentSequenceTextPointer second)
    {
        if (ReferenceEquals(first, second))
        {
            return 0;
        }

        var comparison = DocumentSequenceTextContainer.GetChildBlockDistance(first.ChildBlock, second.ChildBlock);
        if (comparison == 0)
        {
            return first._childTp.CompareTo(second._childTp);
        }

        if (comparison < 0)
        {
            return IsUnseparated(second, first) ? 0 : 1;
        }

        return IsUnseparated(first, second) ? 0 : -1;
    }

    /// <summary>Tells whether no symbol lies between two positions of different documents.</summary>
    /// <param name="earlier">The position that is in the earlier document.</param>
    /// <param name="later">The position that is in the later document.</param>
    /// <returns>True when the earlier position is at the end of its document, the later one is at the start of its document, and the documents between are empty.</returns>
    private static bool IsUnseparated(DocumentSequenceTextPointer earlier, DocumentSequenceTextPointer later)
    {
        if (earlier._childTp.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.None
            || later._childTp.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.None)
        {
            return false;
        }

        var block = earlier.ChildBlock.NextBlock;
        while (block is not null && !ReferenceEquals(block, later.ChildBlock))
        {
            if (block.ChildContainer.Start.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.None)
            {
                return false;
            }

            block = block.NextBlock;
        }

        return true;
    }

    /// <summary>Gets the number of symbols between two positions.</summary>
    /// <param name="first">The first position, which is not after the second.</param>
    /// <param name="second">The second position.</param>
    /// <returns>The distance.</returns>
    private static int GapAwareGetDistance(DocumentSequenceTextPointer first, DocumentSequenceTextPointer second)
    {
        if (ReferenceEquals(first, second))
        {
            return 0;
        }

        var count = 0;
        var block = first.ChildBlock;
        var pointer = first._childTp;
        while (!ReferenceEquals(block, second.ChildBlock))
        {
            count += pointer.GetOffsetToPosition(pointer.TextContainer.End);
            block = block.NextBlock!;
            pointer = block.ChildContainer.Start;
        }

        return count + pointer.GetOffsetToPosition(second._childTp);
    }

    /// <summary>Moves a position by symbols across the documents of the sequence.</summary>
    /// <param name="position">The position to move.</param>
    /// <param name="distance">The distance; negative to move backward.</param>
    /// <returns>True when the position moved the whole distance.</returns>
    private static bool GapAwareScan(DocumentSequenceTextPointer position, int distance)
    {
        var block = position.ChildBlock;
        var child = position._childTp;
        var direction = distance > 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        var remaining = Math.Abs(distance);
        while (remaining > 0)
        {
            var context = child.GetPointerContext(direction);
            if (context != TextPointerContext.None)
            {
                remaining -= MoveOverContext(child, context, direction, remaining);
            }
            else if (!TryEnterNextDocument(ref block, ref child, direction))
            {
                return false;
            }
        }

        position.ChildBlock = block;
        position._childTp = child;
        return true;
    }

    /// <summary>Moves a position over what lies next to it inside a document: a part of a run of text, or one tag or embedded element.</summary>
    /// <param name="child">The position in the container of the document.</param>
    /// <param name="context">What lies next to the position in the direction.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="remaining">The number of symbols that are left to move over.</param>
    /// <returns>The number of symbols that were moved over.</returns>
    private static int MoveOverContext(ITextPointer child, TextPointerContext context, LogicalDirection direction, int remaining)
    {
        if (context == TextPointerContext.Text)
        {
            var length = Math.Min(child.GetTextRunLength(direction), remaining);
            _ = child.MoveByOffset(direction == LogicalDirection.Backward ? -length : length);
            return length;
        }

        _ = child.MoveToNextContextPosition(direction);
        return 1;
    }

    /// <summary>Moves a position from the end of a document into the next document in a direction.</summary>
    /// <param name="block">The block of the document, which becomes the block of the next document.</param>
    /// <param name="child">The position, which becomes a position at the edge of the next document.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>False when there is no next document.</returns>
    private static bool TryEnterNextDocument(ref ChildDocumentBlock block, ref ITextPointer child, LogicalDirection direction)
    {
        if (direction == LogicalDirection.Forward)
        {
            if (block.IsTail)
            {
                return false;
            }

            block = block.NextBlock!;
            child = block.ChildContainer.Start.CreatePointer(child.LogicalDirection);
            return true;
        }

        if (block.IsHead)
        {
            return false;
        }

        block = block.PreviousBlock!;
        child = block.ChildContainer.End.CreatePointer(child.LogicalDirection);
        return true;
    }

    /// <summary>Checks that a direction is a defined value.</summary>
    /// <param name="direction">The direction.</param>
    private static void ValidateDirection(LogicalDirection direction)
    {
        if (direction is not (LogicalDirection.Backward or LogicalDirection.Forward))
        {
            throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(LogicalDirection));
        }
    }

    /// <summary>Gets the position that has something next to it in a direction: this position, or the nearest edge of a later or earlier document.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The position; the edge of the last or first document when nothing follows.</returns>
    private DocumentSequenceTextPointer GetClingPointer(LogicalDirection direction)
    {
        var context = _childTp.GetPointerContext(direction);
        if (context != TextPointerContext.None)
        {
            return this;
        }

        var block = ChildBlock;
        var pointer = _childTp;
        if (direction == LogicalDirection.Forward)
        {
            while (context == TextPointerContext.None && !block.IsTail)
            {
                block = block.NextBlock!;
                pointer = block.ChildContainer.Start;
                context = pointer.GetPointerContext(direction);
            }
        }
        else
        {
            while (context == TextPointerContext.None && !block.IsHead)
            {
                block = block.PreviousBlock!;
                pointer = block.ChildContainer.End;
                context = pointer.GetPointerContext(direction);
            }
        }

        return new(block, pointer);
    }

    /// <summary>Checks that the position is not frozen.</summary>
    private void VerifyMovable()
    {
        if (_isFrozen)
        {
            throw new InvalidOperationException("Frozen TextPointer cannot be repositioned.");
        }
    }
}
