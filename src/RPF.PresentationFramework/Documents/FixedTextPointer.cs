// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextPointer.cs.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>
/// A position in the text of a fixed document: a flow position, the direction in which it clings to the symbol next to it, and whether it can move.
/// A position that cannot move is frozen. Positions of the elements of the document are frozen, the positions that code moves are not.
/// </summary>
internal sealed class FixedTextPointer : ContentPosition, ITextPointer
{
    /// <summary>The direction in which the position clings to the symbol next to it.</summary>
    private LogicalDirection _gravity;

    /// <summary>The place of the position in the flow order.</summary>
    private FlowPosition _flowPosition;

    /// <summary>Whether the position cannot move.</summary>
    private bool _isFrozen;

    /// <summary>Initializes a new instance of the <see cref="FixedTextPointer"/> class.</summary>
    /// <param name="mutable">Whether the position can move.</param>
    /// <param name="gravity">The direction in which the position clings to the symbol next to it.</param>
    /// <param name="flow">The place in the flow order; the position owns it.</param>
    internal FixedTextPointer(bool mutable, LogicalDirection gravity, FlowPosition flow)
    {
        _isFrozen = !mutable;
        _gravity = gravity;
        _flowPosition = flow;
    }

    /// <inheritdoc/>
    ITextContainer ITextPointer.TextContainer => FixedTextContainer;

    /// <inheritdoc/>
    bool ITextPointer.HasValidLayout => FixedTextContainer.TextView is { IsValid: true } view && view.Contains(this);

    /// <inheritdoc/>
    bool ITextPointer.IsAtCaretUnitBoundary
    {
        get
        {
            var view = FixedTextContainer.TextView;
            var isAtBoundary = view.IsAtCaretUnitBoundary(this);
            if (!isAtBoundary && _gravity == LogicalDirection.Backward)
            {
                isAtBoundary = view.IsAtCaretUnitBoundary(((ITextPointer)this).CreatePointer(LogicalDirection.Forward));
            }

            return isAtBoundary;
        }
    }

    /// <inheritdoc/>
    LogicalDirection ITextPointer.LogicalDirection => _gravity;

    /// <inheritdoc/>
    Type ITextPointer.ParentType
    {
        get
        {
            var element = _flowPosition.GetScopingElement();
            return element.IsTextElement ? element.Type : ((ITextContainer)FixedTextContainer).Parent!.GetType();
        }
    }

    /// <inheritdoc/>
    bool ITextPointer.IsFrozen => _isFrozen;

    /// <inheritdoc/>
    int ITextPointer.Offset => ((ITextPointer)this).TextContainer.Start.GetOffsetToPosition(this);

    /// <summary>Gets the place of the position in the flow order.</summary>
    internal FlowPosition FlowPosition => _flowPosition;

    /// <summary>Gets the container of the position.</summary>
    internal FixedTextContainer FixedTextContainer => _flowPosition.TextContainer;

    /// <summary>Gets or sets the direction in which the position clings to the symbol next to it; setting it moves the position to the node that it clings to.</summary>
    internal LogicalDirection LogicalDirection
    {
        get => _gravity;
        set
        {
            ValidateDirection(value);
            _flowPosition = _flowPosition.GetClingPosition(value);
            _gravity = value;
        }
    }

    /// <summary>Gets a value indicating whether the position is next to text or to an embedded object, as the positions of a read-only fixed document are.</summary>
    internal bool IsAtInsertionPosition => IsNextToText(_flowPosition);

    /// <summary>Moves the position to the nearest position that is next to text or an embedded object, looking first in a direction and then the other way.</summary>
    /// <param name="direction">The direction to look in first.</param>
    /// <returns>True when the position is at such a position afterwards.</returns>
    /// <remarks>WPF normalizes positions by the text schema of the container (paragraph and inline boundaries, caret units); this moves by symbols to a position next to text.</remarks>
    internal bool MoveToInsertionPosition(LogicalDirection direction)
    {
        if (IsAtInsertionPosition)
        {
            return true;
        }

        return MoveToNextInsertionPosition(direction) || MoveToNextInsertionPosition(direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>Moves the position by symbols to the next position that is next to text or an embedded object.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>True when the position moved; otherwise it stays where it was.</returns>
    internal bool MoveToNextInsertionPosition(LogicalDirection direction)
    {
        VerifyMovable();
        var scan = _flowPosition.Clone();
        var step = direction == LogicalDirection.Forward ? 1 : -1;
        while (scan.Move(step))
        {
            if (IsNextToText(scan))
            {
                _flowPosition = scan;
                return true;
            }
        }

        return false;
    }

    /// <summary>Compares the position with another one of the same container.</summary>
    /// <param name="position">The other position.</param>
    /// <returns>A negative number, zero or a positive number as this position is before, at or after the other.</returns>
    internal int CompareTo(ITextPointer position) => _flowPosition.CompareTo(FixedTextContainer.VerifyPosition(position).FlowPosition);

    /// <inheritdoc/>
    int ITextPointer.CompareTo(ITextPointer position) => CompareTo(position);

    /// <inheritdoc/>
    int ITextPointer.GetOffsetToPosition(ITextPointer position) => _flowPosition.GetDistance(FixedTextContainer.VerifyPosition(position).FlowPosition);

    /// <inheritdoc/>
    TextPointerContext ITextPointer.GetPointerContext(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return _flowPosition.GetPointerContext(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.GetTextRunLength(LogicalDirection direction)
    {
        ValidateDirection(direction);
        return _flowPosition.GetPointerContext(direction) == TextPointerContext.Text ? _flowPosition.GetTextRunLength(direction) : 0;
    }

    /// <inheritdoc/>
    string ITextPointer.GetTextInRun(LogicalDirection direction)
    {
        return ((ITextPointer)this).GetTextRunLength(direction) == 0 ? string.Empty : _flowPosition.GetTextInRun(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.GetTextInRun(LogicalDirection direction, char[] textBuffer, int startIndex, int count)
    {
        ValidateDirection(direction);
        ArgumentNullException.ThrowIfNull(textBuffer);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return _flowPosition.GetPointerContext(direction) == TextPointerContext.Text ? _flowPosition.GetTextInRun(direction, count, textBuffer, startIndex) : 0;
    }

    /// <inheritdoc/>
    object? ITextPointer.GetAdjacentElement(LogicalDirection direction)
    {
        ValidateDirection(direction);
        var context = _flowPosition.GetPointerContext(direction);
        return context is TextPointerContext.EmbeddedElement or TextPointerContext.ElementStart or TextPointerContext.ElementEnd
            ? _flowPosition.GetAdjacentElement(direction)
            : null;
    }

    /// <inheritdoc/>
    Type? ITextPointer.GetElementType(LogicalDirection direction)
    {
        ValidateDirection(direction);
        var context = _flowPosition.GetPointerContext(direction);
        if (context is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
        {
            var element = _flowPosition.GetElement(direction)!;
            return element.IsTextElement ? element.Type : null;
        }

        return null;
    }

    /// <inheritdoc/>
    bool ITextPointer.HasEqualScope(ITextPointer position) =>
        ReferenceEquals(_flowPosition.GetScopingElement(), FixedTextContainer.VerifyPosition(position).FlowPosition.GetScopingElement());

    /// <inheritdoc/>
    object ITextPointer.GetValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        return _flowPosition.GetScopingElement().GetValue(formattingProperty);
    }

    /// <inheritdoc/>
    object ITextPointer.ReadLocalValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        var element = _flowPosition.GetScopingElement();
        return element.IsTextElement ? element.ReadLocalValue(formattingProperty) : throw new InvalidOperationException("No element is adjacent to this TextPointer in the specified direction.");
    }

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer() => ((ITextPointer)this).CreatePointer(0, _gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset) => ((ITextPointer)this).CreatePointer(offset, _gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(LogicalDirection gravity) => ((ITextPointer)this).CreatePointer(0, gravity);

    /// <inheritdoc/>
    ITextPointer ITextPointer.CreatePointer(int offset, LogicalDirection gravity)
    {
        ValidateDirection(gravity);
        var flow = _flowPosition.Clone();
        return flow.Move(offset)
            ? new FixedTextPointer(true, gravity, flow)
            : throw new ArgumentException("Requested distance is outside the content of the associated document.", nameof(offset));
    }

    /// <inheritdoc/>
    void ITextPointer.SetLogicalDirection(LogicalDirection direction) => LogicalDirection = direction;

    /// <inheritdoc/>
    void ITextPointer.Freeze() => _isFrozen = true;

    /// <inheritdoc/>
    ITextPointer ITextPointer.GetFrozenPointer(LogicalDirection logicalDirection)
    {
        if (_isFrozen && _gravity == logicalDirection)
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
        return _flowPosition.Move(direction);
    }

    /// <inheritdoc/>
    int ITextPointer.MoveByOffset(int offset)
    {
        VerifyMovable();
        return _flowPosition.Move(offset) ? offset : throw new ArgumentException("Requested distance is outside the content of the associated document.", nameof(offset));
    }

    /// <inheritdoc/>
    void ITextPointer.MoveToPosition(ITextPointer position)
    {
        var other = FixedTextContainer.VerifyPosition(position);
        VerifyMovable();
        _flowPosition.MoveTo(other.FlowPosition);
    }

    /// <inheritdoc/>
    void ITextPointer.MoveToElementEdge(ElementEdge edge)
    {
        if (!IsSingleEdge(edge))
        {
            throw new ArgumentException("The element edge is not valid.", nameof(edge));
        }

        VerifyMovable();
        var element = _flowPosition.GetScopingElement();
        if (!element.IsTextElement)
        {
            throw new InvalidOperationException("No element is adjacent to this TextPointer in the specified direction.");
        }

        var inside = edge is ElementEdge.AfterStart or ElementEdge.BeforeEnd;
        _flowPosition = (edge is ElementEdge.BeforeStart or ElementEdge.AfterStart ? element.Start : element.End).FlowPosition.Clone();
        if (!inside)
        {
            _ = _flowPosition.Move(edge == ElementEdge.BeforeStart ? -1 : 1);
        }
    }

    /// <inheritdoc/>
    int ITextPointer.MoveToLineBoundary(int count)
    {
        VerifyMovable();
        var view = FixedTextContainer.TextView;
        var position = view.GetPositionAtNextLine(this, double.NaN, count, out _, out count);
        var lineRange = view.GetLineRange(position);
        if (!lineRange.IsNull)
        {
            ((ITextPointer)this).MoveToPosition(lineRange.Start!);
            LogicalDirection = lineRange.Start!.LogicalDirection;
        }
        else if (count > 0)
        {
            ((ITextPointer)this).MoveToPosition(position);
            LogicalDirection = position.LogicalDirection;
        }

        return count;
    }

    /// <inheritdoc/>
    Rect ITextPointer.GetCharacterRect(LogicalDirection direction)
    {
        var view = FixedTextContainer.TextView;
        return view.GetRectangleFromTextPosition(((ITextPointer)this).CreatePointer(direction));
    }

    /// <inheritdoc/>
    void ITextPointer.InsertTextInRun(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        throw new InvalidOperationException("The document is read-only.");
    }

    /// <inheritdoc/>
    void ITextPointer.DeleteContentToPosition(ITextPointer limit) => throw new InvalidOperationException("The document is read-only.");

    /// <inheritdoc/>
    bool ITextPointer.ValidateLayout() => FixedTextContainer.TextView is { } view && view.Validate(this);

    /// <summary>Tells whether text or an embedded object is next to a flow position on either side.</summary>
    /// <param name="flow">The flow position.</param>
    /// <returns>True when it is.</returns>
    private static bool IsNextToText(FlowPosition flow) =>
        flow.GetPointerContext(LogicalDirection.Forward) is TextPointerContext.Text or TextPointerContext.EmbeddedElement
        || flow.GetPointerContext(LogicalDirection.Backward) is TextPointerContext.Text or TextPointerContext.EmbeddedElement;

    /// <summary>Tells whether an edge is exactly one of the four edges of an element.</summary>
    /// <param name="edge">The edge.</param>
    /// <returns>True when it is.</returns>
    private static bool IsSingleEdge(ElementEdge edge) => edge is ElementEdge.BeforeStart or ElementEdge.AfterStart or ElementEdge.BeforeEnd or ElementEdge.AfterEnd;

    /// <summary>Checks that a direction is a defined value.</summary>
    /// <param name="direction">The direction.</param>
    private static void ValidateDirection(LogicalDirection direction)
    {
        if (direction is not (LogicalDirection.Backward or LogicalDirection.Forward))
        {
            throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(LogicalDirection));
        }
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
