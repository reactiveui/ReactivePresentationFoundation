// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>
/// Expanding and moving a range by words and by paragraphs over <see cref="ITextPointer"/> positions, as the <c>TextRangeAdaptor</c> of WPF does for the text
/// of any container. The code reads only the text that it walks over, so a call on one page does not read the other pages of the document, and it follows the
/// WPF code step by step, including the way a move by paragraph counts a position that snaps to the end of a paragraph. While a range is edited its ends are
/// mutable positions that the range owns; they are frozen again when the call ends.
/// </content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <summary>The number of steps that a move to the next word boundary may take before the end of the text run counts as the boundary.</summary>
    private const int MaxWordSteps = 128;

    /// <summary>Tells whether a unit is expanded and moved over positions instead of the stops of the flat text.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>True for the units word and paragraph.</returns>
    private static bool IsPositionUnit(TextUnit unit) => unit is TextUnit.Word or TextUnit.Paragraph;

    /// <summary>Moves a position to the closest insertion position; a position at the edge of a hyperlink of a read-only text stays.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to look for an insertion position in first.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToInsertionPosition(ITextPointer position, LogicalDirection direction) =>
        (!position.TextContainer.IsReadOnly || (!TextPointerBase.IsAtNonMergeableInlineStart(position) && !TextPointerBase.IsAtNonMergeableInlineEnd(position)))
        && position.MoveToInsertionPosition(direction);

    /// <summary>Tells whether a position is at the boundary of a word; a position that is not at an insertion position never is.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a word starts at the position.</returns>
    private static bool IsAtWordBoundary(ITextPointer position) =>
        TextPointerBase.IsAtInsertionPosition(position) && TextPointerBase.IsAtWordBoundary(position, LogicalDirection.Forward);

    /// <summary>Moves a position to the next word boundary in a direction; the position then clings forward.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToNextWordBoundary(ITextPointer position, LogicalDirection direction)
    {
        var moveCounter = 0;
        var startPosition = position.CreatePointer();
        while (position.MoveToNextInsertionPosition(direction))
        {
            moveCounter++;
            if (IsAtWordBoundary(position))
            {
                break;
            }

            // A word that looks too long ends at the end of its text run.
            if (moveCounter > MaxWordSteps)
            {
                position.MoveToPosition(startPosition);
                _ = position.MoveToNextContextPosition(direction);
                break;
            }
        }

        if (moveCounter > 0)
        {
            position.SetLogicalDirection(LogicalDirection.Forward);
        }

        return moveCounter > 0;
    }

    /// <summary>Tells whether a position lies in a paragraph or at one of its ends, as the range of a paragraph does.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="position">The position.</param>
    /// <returns>True when the position is between the ends of the paragraph.</returns>
    private static bool Contains(TextSegment paragraph, ITextPointer position)
    {
        if (position.CompareTo(paragraph.Start!) < 0)
        {
            position = position.GetFormatNormalizedPosition(LogicalDirection.Forward);
        }
        else if (position.CompareTo(paragraph.End!) > 0)
        {
            position = position.GetFormatNormalizedPosition(LogicalDirection.Backward);
        }

        return paragraph.Start!.CompareTo(position) <= 0 && paragraph.End!.CompareTo(position) >= 0;
    }

    /// <summary>Moves a position to the closest boundary of a unit in a direction.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="isStart">Whether the position is the start of a range, which clings forward, or the end, which clings backward.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToUnitBoundary(ITextPointer position, bool isStart, LogicalDirection direction, TextUnit unit)
    {
        if (unit == TextUnit.Word)
        {
            return !IsAtWordBoundary(position) && MoveToNextWordBoundary(position, direction);
        }

        var paragraph = TextPointerBase.GetParagraphRange(position);
        var target = direction == LogicalDirection.Forward ? GetNextParagraphBoundary(paragraph, isStart) : GetPreviousParagraphBoundary(paragraph, isStart);
        if (position.CompareTo(target) == 0)
        {
            return false;
        }

        position.MoveToPosition(target);
        position.SetLogicalDirection(isStart ? LogicalDirection.Forward : LogicalDirection.Backward);
        return true;
    }

    /// <summary>Gets the boundary that a forward move of one end of a range goes to: the start of the next paragraph for a start, the end of the paragraph for an end.</summary>
    /// <param name="paragraph">The paragraph that holds the position.</param>
    /// <param name="isStart">Whether the end that moves is the start of the range.</param>
    /// <returns>The boundary.</returns>
    private static ITextPointer GetNextParagraphBoundary(TextSegment paragraph, bool isStart)
    {
        var target = paragraph.End!;
        if (!isStart)
        {
            return target;
        }

        var next = target.CreatePointer();
        return next.MoveToNextInsertionPosition(LogicalDirection.Forward) ? TextPointerBase.GetParagraphRange(next).Start! : target;
    }

    /// <summary>Gets the boundary that a backward move of one end of a range goes to: the end of the previous paragraph for an end, the start of the paragraph for a start.</summary>
    /// <param name="paragraph">The paragraph that holds the position.</param>
    /// <param name="isStart">Whether the end that moves is the start of the range.</param>
    /// <returns>The boundary.</returns>
    private static ITextPointer GetPreviousParagraphBoundary(TextSegment paragraph, bool isStart)
    {
        var target = paragraph.Start!;
        if (isStart)
        {
            return target;
        }

        var previous = target.CreatePointer();
        return previous.MoveToNextInsertionPosition(LogicalDirection.Backward) ? TextPointerBase.GetParagraphRange(previous).End! : target;
    }

    /// <summary>Moves a position by whole words or paragraphs; the position is expected to be at a boundary of the unit already.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the position moved by, negative when it moved back.</returns>
    private static int MovePositionByUnits(ITextPointer position, TextUnit unit, int count)
    {
        var absCount = count == int.MinValue ? int.MaxValue : Math.Abs(count);
        var direction = count > 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        var moved = unit == TextUnit.Word ? MoveByWords(position, direction, absCount) : MoveByParagraphs(position, direction, absCount);
        return direction == LogicalDirection.Forward ? moved : -moved;
    }

    /// <summary>Moves a position over word boundaries.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="count">The largest number of words to move over.</param>
    /// <returns>The number of words that the position moved over.</returns>
    private static int MoveByWords(ITextPointer position, LogicalDirection direction, int count)
    {
        var moved = 0;
        while (moved < count && MoveToNextWordBoundary(position, direction))
        {
            moved++;
        }

        return moved;
    }

    /// <summary>Moves a position over paragraphs; it comes to rest at the start of the paragraph that it entered.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="count">The largest number of paragraphs to move over.</param>
    /// <returns>The number of paragraphs that the position moved over.</returns>
    private static int MoveByParagraphs(ITextPointer position, LogicalDirection direction, int count)
    {
        var moved = 0;
        var paragraph = TextPointerBase.GetParagraphRange(position);
        while (moved < count)
        {
            position.MoveToPosition(direction == LogicalDirection.Forward ? paragraph.End! : paragraph.Start!);
            if (!position.MoveToNextInsertionPosition(direction))
            {
                break;
            }

            moved++;
            paragraph = TextPointerBase.GetParagraphRange(position);

            // The position is always at the beginning of the paragraph.
            position.MoveToPosition(paragraph.Start!);
        }

        return moved;
    }

    /// <summary>Tells whether a position has moved from where it was: it is somewhere else in the direction of the move, or clings the other way.</summary>
    /// <param name="position">The position after the move.</param>
    /// <param name="reference">The position before the move.</param>
    /// <param name="count">The number of units of the move, which is not zero; negative for a move back.</param>
    /// <returns>True when the position moved.</returns>
    private static bool HasMoved(ITextPointer position, ITextPointer reference, int count)
    {
        var comparison = position.CompareTo(reference);
        if (comparison == 0)
        {
            return position.LogicalDirection != reference.LogicalDirection;
        }

        return count > 0 ? comparison > 0 : comparison < 0;
    }

    /// <summary>Gets the sign of a number of units as a number of one unit.</summary>
    /// <param name="count">The number of units, which is not zero.</param>
    /// <returns>One for a positive number, minus one for a negative one.</returns>
    private static int Direction(int count) => count > 0 ? 1 : -1;

    /// <summary>Expands the range to the word or the paragraph that holds its start and, when asked, its end.</summary>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    private void ExpandByPositions(TextUnit unit)
    {
        BeginEdit();
        Normalize();

        // The end of the expanded range is the end of the unit that holds the start, whatever the end was.
        _end.MoveToPosition(_start);
        _ = _end.MoveToNextInsertionPosition(LogicalDirection.Forward);
        ExpandToEnclosingUnit(unit, true, true);
        EndEdit();
    }

    /// <summary>Moves the range by whole words or paragraphs.</summary>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the range moved by.</returns>
    private int MoveByPositions(TextUnit unit, int count)
    {
        BeginEdit();
        Normalize();

        // A move by paragraph does not expand first, because the paragraph range of a position takes care of it.
        if (unit != TextUnit.Paragraph)
        {
            ExpandToEnclosingUnit(unit, true, true);
        }

        var movedCount = count == 0 ? 0 : MoveStartByUnits(unit, count);
        EndEdit();
        return movedCount;
    }

    /// <summary>Moves one end of the range by whole words or paragraphs.</summary>
    /// <param name="endpoint">The end to move.</param>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the end moved by.</returns>
    private int MoveEndpointByPositions(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        BeginEdit();
        Normalize();
        var movedCount = count == 0 ? 0 : MoveEndpointByUnits(endpoint == TextPatternRangeEndpoint.Start, unit, count);
        EndEdit();
        return movedCount;
    }

    /// <summary>Moves the start of the range, and the range with it, by whole words or paragraphs.</summary>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="count">The number of units, which is not zero; negative to move back.</param>
    /// <returns>The number of units that the range moved by.</returns>
    private int MoveStartByUnits(TextUnit unit, int count)
    {
        var position = _start.CreatePointer();
        var movedCount = MovePositionByUnits(position, unit, count);
        if (!HasMoved(position, _start, count))
        {
            return movedCount;
        }

        // The move does not snap the position to the unit, so the range is made of the unit that the position is in.
        _start = position;
        _end = position.CreatePointer();
        _ = _end.MoveToNextInsertionPosition(LogicalDirection.Forward);
        ExpandToEnclosingUnit(unit, true, true);

        // A position that moved without crossing a whole unit snapped to the nearest boundary, which counts as a unit.
        return movedCount == 0 ? Direction(count) : movedCount;
    }

    /// <summary>Moves one end of the range by whole words or paragraphs.</summary>
    /// <param name="start">True to move the start, false to move the end.</param>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="count">The number of units, which is not zero; negative to move back.</param>
    /// <returns>The number of units that the end moved by.</returns>
    private int MoveEndpointByUnits(bool start, TextUnit unit, int count)
    {
        var reference = start ? _start : _end;
        var position = reference.CreatePointer();
        var movedCount = MoveToUnitBoundary(position, start, count < 0 ? LogicalDirection.Backward : LogicalDirection.Forward, unit) ? Direction(count) : 0;
        if (count != movedCount)
        {
            movedCount += MovePositionByUnits(position, unit, count - movedCount);
        }

        if (HasMoved(position, reference, count))
        {
            // The move does not snap the position to the unit, so the end is made the boundary of the unit that the position is in.
            if (start)
            {
                _start = position;
            }
            else
            {
                _end = position;
            }

            ExpandToEnclosingUnit(unit, start, !start);

            // A position that moved without crossing a whole unit snapped to the nearest boundary, which counts as a unit.
            movedCount = movedCount == 0 ? Direction(count) : movedCount;
        }

        KeepStartBeforeEnd(start);
        return movedCount;
    }

    /// <summary>Makes the end that was not moved follow the end that passed it, so the start stays before the end.</summary>
    /// <param name="startMoved">True when the start was moved.</param>
    private void KeepStartBeforeEnd(bool startMoved)
    {
        if (_start.CompareTo(_end) <= 0)
        {
            return;
        }

        if (startMoved)
        {
            _end = _start.CreatePointer();
        }
        else
        {
            _start = _end.CreatePointer();
        }
    }

    /// <summary>Gives the range mutable copies of its ends to work on.</summary>
    private void BeginEdit()
    {
        _start = _start.CreatePointer();
        _end = _end.CreatePointer();
    }

    /// <summary>Freezes the ends of the range after they were edited; the range does not move them again.</summary>
    private void EndEdit()
    {
        _start.Freeze();
        _end.Freeze();
    }

    /// <summary>Puts both ends at insertion positions, and the end at the start when the start is after it.</summary>
    private void Normalize()
    {
        _ = MoveToInsertionPosition(_start, _start.LogicalDirection);
        _ = MoveToInsertionPosition(_end, _end.LogicalDirection);
        if (_start.CompareTo(_end) > 0)
        {
            _end.MoveToPosition(_start);
        }
    }

    /// <summary>Expands the range to an integral number of words or paragraphs; a range that is one already stays.</summary>
    /// <param name="unit">The unit, which is a word or a paragraph.</param>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToEnclosingUnit(TextUnit unit, bool expandStart, bool expandEnd)
    {
        if (unit == TextUnit.Word)
        {
            ExpandToWords(expandStart, expandEnd);
        }
        else
        {
            ExpandToParagraphs(expandStart, expandEnd);
        }
    }

    /// <summary>Expands the range to the boundaries of the words that its ends are in.</summary>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToWords(bool expandStart, bool expandEnd)
    {
        if (expandStart && !IsAtWordBoundary(_start))
        {
            _ = MoveToNextWordBoundary(_start, LogicalDirection.Backward);
        }

        if (expandEnd && !IsAtWordBoundary(_end))
        {
            _ = MoveToNextWordBoundary(_end, LogicalDirection.Forward);
        }
    }

    /// <summary>Expands the range to the ends of the paragraphs that its ends are in.</summary>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToParagraphs(bool expandStart, bool expandEnd)
    {
        var paragraph = TextPointerBase.GetParagraphRange(_start);
        if (expandStart && _start.CompareTo(paragraph.Start!) != 0)
        {
            _start = paragraph.Start!.CreatePointer();
        }

        if (!expandEnd)
        {
            return;
        }

        if (!Contains(paragraph, _end))
        {
            paragraph = TextPointerBase.GetParagraphRange(_end);
        }

        if (_end.CompareTo(paragraph.End!) != 0)
        {
            _end = paragraph.End!.CreatePointer();
        }
    }
}
