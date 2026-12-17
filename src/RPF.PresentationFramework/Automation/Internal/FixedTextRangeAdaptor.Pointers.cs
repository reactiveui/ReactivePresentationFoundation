// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>
/// Expanding and moving a range by units of text over <see cref="ITextPointer"/> positions, as the <c>TextRangeAdaptor</c> of WPF does for the text of any
/// container: characters are insertion positions, words and paragraphs come from <see cref="TextPointerBase"/>, formatting runs are the text between element
/// tags, and lines and pages come from the text view of the container. The code reads only the text and the pages that it walks over, so a call on one page
/// does not read the other pages of the document, and it follows the WPF code step by step, including the way a move counts a position that snaps to a unit
/// boundary. While a range is edited its ends are mutable positions that the range owns; they are frozen again when the call ends.
/// </content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <summary>The number of steps that a move to the next word boundary may take before the end of the text run counts as the boundary.</summary>
    private const int MaxWordSteps = 128;

    /// <summary>Moves a position to the closest insertion position; a position at the edge of a hyperlink of a read-only text stays.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to look for an insertion position in first.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToInsertionPosition(ITextPointer position, LogicalDirection direction) =>
        (!position.TextContainer.IsReadOnly || (!TextPointerBase.IsAtNonMergeableInlineStart(position) && !TextPointerBase.IsAtNonMergeableInlineEnd(position)))
        && position.MoveToInsertionPosition(direction);

    /// <summary>Gets the closest insertion position of a position in a direction.</summary>
    /// <param name="position">The position, which stays where it is.</param>
    /// <param name="direction">The direction to look for an insertion position in first.</param>
    /// <returns>The position itself when it is at an insertion position, else a mutable copy moved to the insertion position.</returns>
    private static ITextPointer GetInsertionPosition(ITextPointer position, LogicalDirection direction)
    {
        if (TextPointerBase.IsAtInsertionPosition(position))
        {
            return position;
        }

        var copy = position.CreatePointer();
        _ = MoveToInsertionPosition(copy, direction);
        return copy;
    }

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

    /// <summary>Moves a position to a target when it is not there yet and makes it cling into the range it bounds.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="target">The target.</param>
    /// <param name="isStart">Whether the position is the start of a range, which clings forward, or the end, which clings backward.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToBoundary(ITextPointer position, ITextPointer target, bool isStart)
    {
        if (position.CompareTo(target) == 0)
        {
            return false;
        }

        position.MoveToPosition(target);
        position.SetLogicalDirection(isStart ? LogicalDirection.Forward : LogicalDirection.Backward);
        return true;
    }

    /// <summary>Moves a position to the closest boundary of a formatting run in a direction: over the text, then, forward, over the tags to the next text.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToFormatBoundary(ITextPointer position, LogicalDirection direction)
    {
        var moved = false;
        while (position.GetPointerContext(direction) == TextPointerContext.Text)
        {
            moved |= position.MoveToNextContextPosition(direction);
        }

        if (!moved || direction != LogicalDirection.Forward)
        {
            return moved;
        }

        // The position ends with text on its right, so that a later expansion finds the run that follows.
        while (position.GetPointerContext(LogicalDirection.Forward) is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
        {
            _ = position.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        return true;
    }

    /// <summary>Moves the start of a range back to the start of its formatting run: over the text before it, and over the tags when it is not before text.</summary>
    /// <param name="start">The start, which must not be frozen.</param>
    private static void MoveToFormatStart(ITextPointer start)
    {
        var forwardContext = start.GetPointerContext(LogicalDirection.Forward);
        while (start.GetPointerContext(LogicalDirection.Backward) is var backwardContext and not TextPointerContext.None
            && (forwardContext != TextPointerContext.Text || backwardContext == TextPointerContext.Text))
        {
            forwardContext = backwardContext;
            _ = start.MoveToNextContextPosition(LogicalDirection.Backward);
        }
    }

    /// <summary>Moves the end of a range forward to the start of the text of the next formatting run: over the text after it and the tags up to the next text.</summary>
    /// <param name="end">The end, which must not be frozen.</param>
    private static void MoveToFormatEnd(ITextPointer end)
    {
        var backwardContext = end.GetPointerContext(LogicalDirection.Backward);
        while (end.GetPointerContext(LogicalDirection.Forward) is var forwardContext and not TextPointerContext.None
            && (forwardContext != TextPointerContext.Text || backwardContext == TextPointerContext.Text))
        {
            backwardContext = forwardContext;
            _ = end.MoveToNextContextPosition(LogicalDirection.Forward);
        }
    }

    /// <summary>Moves a position by whole characters, which are the steps between insertion positions.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="count">The largest number of characters to move over.</param>
    /// <returns>The number of characters that the position moved over.</returns>
    private static int MoveByCharacters(ITextPointer position, LogicalDirection direction, int count)
    {
        var moved = 0;
        while (moved < count && TextPointerBase.MoveToNextInsertionPosition(position, direction))
        {
            moved++;
        }

        return moved;
    }

    /// <summary>Moves a position by whole words.</summary>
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

    /// <summary>Moves a position by whole formatting runs; a run is the text between two element tags.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="count">The largest number of runs to move over.</param>
    /// <returns>The number of runs that the position moved over.</returns>
    private static int MoveByFormats(ITextPointer position, LogicalDirection direction, int count)
    {
        var moved = 0;
        while (moved < count)
        {
            var original = position.CreatePointer();

            // Skip the text in the direction, step over the tag after it and over the tags up to the next text.
            SkipContext(position, direction, true);
            if (!position.MoveToNextContextPosition(direction))
            {
                break;
            }

            SkipContext(position, direction, false);

            // Backward, the position stops at the start of the run that it entered.
            if (direction == LogicalDirection.Backward)
            {
                SkipContext(position, LogicalDirection.Backward, true);
            }

            if (position.GetPointerContext(direction) == TextPointerContext.None)
            {
                position.MoveToPosition(original);
                break;
            }

            moved++;
        }

        // The position clings forward to the text that follows, so a later move does not normalize it back into the run that it left.
        position.SetLogicalDirection(LogicalDirection.Forward);
        return moved;
    }

    /// <summary>Moves a position over the symbols of one kind in a direction.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="text">True to move over text, false to move over everything that is not text.</param>
    private static void SkipContext(ITextPointer position, LogicalDirection direction, bool text)
    {
        var moved = true;
        while (moved && (position.GetPointerContext(direction) == TextPointerContext.Text) == text)
        {
            moved = position.MoveToNextContextPosition(direction);
        }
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

    /// <summary>Gets the range of the page that a position is on, as the text segments of the page view of WPF's multi page text view are.</summary>
    /// <param name="textView">The view of the container.</param>
    /// <param name="position">The position.</param>
    /// <returns>The range of the page; the range of the view when it is a view of one page; null when there is none.</returns>
    private static TextSegment GetPageSegment(ITextView textView, ITextPointer position) => textView switch
    {
        FixedTextContainerView pages => pages.GetPageSegment(position),
        DocumentSequenceContainerView sequence => sequence.GetPageSegment(position),
        _ => textView.TextSegments is { Count: > 0 } segments ? new(segments[0].Start!, segments[^1].End!, true) : TextSegment.Null,
    };

    /// <summary>Tells whether a view shows several pages, so a position moves from page to page through it.</summary>
    /// <param name="textView">The view.</param>
    /// <returns>True for the views of a whole fixed document or document sequence.</returns>
    private static bool IsMultiPage(ITextView textView) => textView is FixedTextContainerView or DocumentSequenceContainerView;

    /// <summary>Moves a position by whole lines; it comes to rest at the start of the line that it reached.</summary>
    /// <param name="textView">The view that lays out the lines.</param>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="count">The number of lines; negative to move up.</param>
    /// <returns>The number of lines that the position moved over, not negative.</returns>
    private static int MoveByLines(ITextView? textView, ITextPointer position, int count)
    {
        if (textView is null || !textView.Contains(position))
        {
            return 0;
        }

        // A line boundary cannot be found at the end of a table row, so the position moves into the cell before it, as the caret does.
        if (TextPointerBase.IsAtRowEnd(position))
        {
            _ = position.MoveToNextInsertionPosition(LogicalDirection.Backward);
        }

        var moved = position.MoveToLineBoundary(count);
        _ = MoveToInsertionPosition(position, LogicalDirection.Forward);
        return Math.Abs(moved);
    }

    /// <summary>Moves a position by whole pages; it comes to rest at the edge of the page that it left, at an insertion position.</summary>
    /// <param name="textView">The view that shows the pages.</param>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="count">The largest number of pages to move over.</param>
    /// <returns>The number of pages that the position moved over.</returns>
    private static int MoveByPages(ITextView? textView, ITextPointer position, LogicalDirection direction, int count)
    {
        if (textView is null || !textView.Contains(position) || !IsMultiPage(textView))
        {
            return 0;
        }

        var moved = 0;
        var page = GetPageSegment(textView, position);
        while (moved < count && !page.IsNull && StepToNextPage(textView, position, direction, page) is { } next)
        {
            page = GetPageSegment(textView, next);
            moved++;
        }

        return moved;
    }

    /// <summary>Moves a position to the edge of its page in a direction and finds the insertion position after that edge, which is on the next page.</summary>
    /// <param name="textView">The view that shows the pages.</param>
    /// <param name="position">The position, which must not be frozen; it moves to the edge of its page.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="page">The page of the position.</param>
    /// <returns>The insertion position on the next page; null when there is none, or when the move to it went the other way.</returns>
    private static ITextPointer? StepToNextPage(ITextView textView, ITextPointer position, LogicalDirection direction, TextSegment page)
    {
        position.MoveToPosition(direction == LogicalDirection.Backward ? page.Start! : page.End!);
        _ = MoveToInsertionPosition(position, direction);
        var next = position.CreatePointer();
        if (!next.MoveToNextInsertionPosition(direction))
        {
            return null;
        }

        var comparison = next.CompareTo(position);
        return (direction == LogicalDirection.Forward ? comparison > 0 : comparison < 0) && textView.Contains(next) ? next : null;
    }

    /// <summary>Moves a position by whole units; the position is expected to be at a boundary of the unit already.</summary>
    /// <param name="textView">The view of the container, for the lines and the pages; null when the layout is not valid.</param>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the position moved by, negative when it moved back.</returns>
    private static int MovePositionByUnits(ITextView? textView, ITextPointer position, TextUnit unit, int count)
    {
        var absCount = count == int.MinValue ? int.MaxValue : Math.Abs(count);
        var direction = count > 0 ? LogicalDirection.Forward : LogicalDirection.Backward;
        var moved = unit switch
        {
            TextUnit.Character => MoveByCharacters(position, direction, absCount),
            TextUnit.Word => MoveByWords(position, direction, absCount),
            TextUnit.Format => MoveByFormats(position, direction, absCount),
            TextUnit.Line => MoveByLines(textView, position, count),
            TextUnit.Paragraph => MoveByParagraphs(position, direction, absCount),
            TextUnit.Page => MoveByPages(textView, position, direction, absCount),
            _ => 0,
        };
        return direction == LogicalDirection.Forward ? moved : -moved;
    }

    /// <summary>Moves a position to the closest line boundary in a direction: forward to the start of the next line for a start, to the end of its line for an end.</summary>
    /// <param name="textView">The view that lays out the lines.</param>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="isStart">Whether the position is the start of a range.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToLineBoundary(ITextView? textView, ITextPointer position, bool isStart, LogicalDirection direction)
    {
        if (textView is null || !textView.Contains(position) || textView.GetLineRange(position) is not { IsNull: false } lineRange)
        {
            return false;
        }

        var forward = direction == LogicalDirection.Forward;
        var linesMoved = 0;
        ITextPointer? next = null;

        // A start moves forward to the start of the next line and an end back to the end of the line before; the other ends stay on their line.
        if (isStart == forward)
        {
            next = textView.GetPositionAtNextLine(forward ? lineRange.End! : lineRange.Start!, double.NaN, forward ? 1 : -1, out _, out linesMoved);
        }

        ITextPointer target;
        if (linesMoved != 0)
        {
            var nextLine = textView.GetLineRange(next!);
            target = forward ? nextLine.Start! : nextLine.End!;
        }
        else
        {
            target = forward ? lineRange.End! : lineRange.Start!;
        }

        return MoveToBoundary(position, GetInsertionPosition(target, direction), isStart);
    }

    /// <summary>Moves a position to the closest boundary of a paragraph in a direction.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="isStart">Whether the position is the start of a range.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToParagraphBoundary(ITextPointer position, bool isStart, LogicalDirection direction)
    {
        var paragraph = TextPointerBase.GetParagraphRange(position);
        var target = direction == LogicalDirection.Forward ? GetNextParagraphBoundary(paragraph, isStart) : GetPreviousParagraphBoundary(paragraph, isStart);
        return MoveToBoundary(position, target, isStart);
    }

    /// <summary>Moves a position to the edge of its page in a direction, over the closing or opening tags that lie between it and the edge.</summary>
    /// <param name="textView">The view that shows the pages.</param>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToPageBoundary(ITextView? textView, ITextPointer position, LogicalDirection direction)
    {
        if (textView is null || !textView.Contains(position) || GetPageSegment(textView, position) is not { IsNull: false } page)
        {
            return false;
        }

        var forward = direction == LogicalDirection.Forward;
        var edge = forward ? page.End! : page.Start!;
        var tag = forward ? TextPointerContext.ElementEnd : TextPointerContext.ElementStart;
        var moved = false;

        // A position that is only tags away from the edge is at the edge already, as normalization leaves it.
        while (position.CompareTo(edge) != 0)
        {
            if (position.GetPointerContext(direction) != tag)
            {
                position.MoveToPosition(edge);
                moved = true;
                break;
            }

            if (!position.MoveToNextContextPosition(direction))
            {
                break;
            }
        }

        _ = MoveToInsertionPosition(position, direction);
        return moved;
    }

    /// <summary>Moves a position to the edge of the text in a direction, unless it is at the insertion position next to that edge.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    private static bool MoveToDocumentBoundary(ITextPointer position, LogicalDirection direction)
    {
        var container = position.TextContainer;
        var forward = direction == LogicalDirection.Forward;
        var edge = forward ? container.End : container.Start;
        if (position.CompareTo(GetInsertionPosition(edge, forward ? LogicalDirection.Backward : LogicalDirection.Forward)) == 0)
        {
            return false;
        }

        position.MoveToPosition(edge);
        return true;
    }

    /// <summary>Expands the range, moves it and moves its ends with the text view that the call starts with.</summary>
    /// <returns>The view of the container; null when its layout is not valid, so the lines and the pages do not move.</returns>
    private ITextView? GetUpdatedTextView()
    {
        var textView = _adaptor.Container.TextView;
        return textView.IsValid || (textView.Validate() && textView.IsValid) ? textView : null;
    }

    /// <summary>Moves a position to the closest boundary of a unit in a direction.</summary>
    /// <param name="position">The position, which must not be frozen.</param>
    /// <param name="isStart">Whether the position is the start of a range, which clings forward, or the end, which clings backward.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>True when the position moved.</returns>
    private bool MoveToUnitBoundary(ITextPointer position, bool isStart, LogicalDirection direction, TextUnit unit) => unit switch
    {
        TextUnit.Character => !TextPointerBase.IsAtInsertionPosition(position) && TextPointerBase.MoveToNextInsertionPosition(position, direction),
        TextUnit.Word => !IsAtWordBoundary(position) && MoveToNextWordBoundary(position, direction),
        TextUnit.Format => MoveToFormatBoundary(position, direction),
        TextUnit.Line => MoveToLineBoundary(GetUpdatedTextView(), position, isStart, direction),
        TextUnit.Paragraph => MoveToParagraphBoundary(position, isStart, direction),
        TextUnit.Page => MoveToPageBoundary(GetUpdatedTextView(), position, direction),
        TextUnit.Document => MoveToDocumentBoundary(position, direction),
        _ => false,
    };

    /// <summary>Expands the range to the unit that holds its start; the end of the range is the end of that unit, whatever the end was.</summary>
    /// <param name="unit">The unit.</param>
    private void ExpandToUnitOfStart(TextUnit unit)
    {
        BeginEdit();
        Normalize();
        _end.MoveToPosition(_start);
        _ = _end.MoveToNextInsertionPosition(LogicalDirection.Forward);
        ExpandToEnclosingUnit(unit, true, true);
        EndEdit();
    }

    /// <summary>Moves the range by whole units.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the range moved by.</returns>
    private int MoveByUnits(TextUnit unit, int count)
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

    /// <summary>Moves one end of the range by whole units.</summary>
    /// <param name="endpoint">The end to move.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The number of units that the end moved by.</returns>
    private int MoveEndpointByUnits(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        BeginEdit();
        Normalize();
        var movedCount = count == 0 ? 0 : MoveEndByUnits(endpoint == TextPatternRangeEndpoint.Start, unit, count);
        EndEdit();
        return movedCount;
    }

    /// <summary>Moves the start of the range, and the range with it, by whole units.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units, which is not zero; negative to move back.</param>
    /// <returns>The number of units that the range moved by.</returns>
    private int MoveStartByUnits(TextUnit unit, int count)
    {
        var position = _start.CreatePointer();
        var movedCount = MovePositionByUnits(GetUpdatedTextView(), position, unit, count);
        if (!HasMoved(position, _start, count))
        {
            return movedCount;
        }

        // The move does not snap the position to the unit, so the range is made of the unit that the position is in.
        _start = position;
        _end = position.CreatePointer();
        if (unit != TextUnit.Page)
        {
            _ = _end.MoveToNextInsertionPosition(LogicalDirection.Forward);
        }

        ExpandToEnclosingUnit(unit, true, true);

        // A position that moved without crossing a whole unit snapped to the nearest boundary, which counts as a unit.
        return movedCount == 0 ? Direction(count) : movedCount;
    }

    /// <summary>Moves one end of the range by whole units.</summary>
    /// <param name="start">True to move the start, false to move the end.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="count">The number of units, which is not zero; negative to move back.</param>
    /// <returns>The number of units that the end moved by.</returns>
    private int MoveEndByUnits(bool start, TextUnit unit, int count)
    {
        var reference = start ? _start : _end;
        var position = reference.CreatePointer();
        var movedCount = MoveToUnitBoundary(position, start, count < 0 ? LogicalDirection.Backward : LogicalDirection.Forward, unit) ? Direction(count) : 0;
        if (count != movedCount)
        {
            movedCount += MovePositionByUnits(GetUpdatedTextView(), position, unit, count - movedCount);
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

            if (unit != TextUnit.Page)
            {
                ExpandToEnclosingUnit(unit, start, !start);
            }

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

    /// <summary>Gets the ends of the range at insertion positions without changing the range, as <see cref="Normalize"/> would put them.</summary>
    /// <returns>The start and the end; the end is the start when the start is after it.</returns>
    private (ITextPointer Start, ITextPointer End) GetNormalizedEnds()
    {
        var start = GetInsertionPosition(_start, _start.LogicalDirection);
        var end = GetInsertionPosition(_end, _end.LogicalDirection);
        return (start, start.CompareTo(end) > 0 ? start : end);
    }

    /// <summary>Expands the range to an integral number of units; a range that is one already stays.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToEnclosingUnit(TextUnit unit, bool expandStart, bool expandEnd)
    {
        if (unit == TextUnit.Character)
        {
            ExpandToCharacters(expandStart, expandEnd);
        }
        else if (unit == TextUnit.Word)
        {
            ExpandToWords(expandStart, expandEnd);
        }
        else if (unit == TextUnit.Format)
        {
            ExpandToFormats(expandStart, expandEnd);
        }
        else if (unit == TextUnit.Line)
        {
            ExpandToLines(GetUpdatedTextView(), expandStart, expandEnd);
        }
        else if (unit == TextUnit.Paragraph)
        {
            ExpandToParagraphs(expandStart, expandEnd);
        }
        else if (unit == TextUnit.Page)
        {
            ExpandToPages(GetUpdatedTextView(), expandStart, expandEnd);
        }
        else if (unit == TextUnit.Document)
        {
            ExpandToDocument(expandStart, expandEnd);
        }
    }

    /// <summary>Expands the range to the insertion positions around its ends.</summary>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToCharacters(bool expandStart, bool expandEnd)
    {
        if (expandStart && !TextPointerBase.IsAtInsertionPosition(_start))
        {
            _ = TextPointerBase.MoveToNextInsertionPosition(_start, LogicalDirection.Backward);
        }

        if (expandEnd && !TextPointerBase.IsAtInsertionPosition(_end))
        {
            _ = TextPointerBase.MoveToNextInsertionPosition(_end, LogicalDirection.Forward);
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

    /// <summary>
    /// Expands the range to the formatting runs that its ends are in: back to the start of the text after a tag, and forward to the start of the next text
    /// after a tag. The ends then cling forward, so a later normalization does not move them over a formatting boundary.
    /// </summary>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToFormats(bool expandStart, bool expandEnd)
    {
        if (expandStart)
        {
            MoveToFormatStart(_start);
        }

        if (expandEnd)
        {
            MoveToFormatEnd(_end);
        }

        _start.SetLogicalDirection(LogicalDirection.Forward);
        _end.SetLogicalDirection(LogicalDirection.Forward);
    }

    /// <summary>Expands the range to the lines that its ends are in; an end outside of the view or of a line stays.</summary>
    /// <param name="textView">The view that lays out the lines; null when the layout is not valid.</param>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToLines(ITextView? textView, bool expandStart, bool expandEnd)
    {
        if (textView is null)
        {
            return;
        }

        // The end that lies on the line of the start went to the end of that line already.
        var snapEnd = !expandStart || !ExpandStartToLine(textView);
        if (expandEnd && snapEnd && textView.Contains(_end) && textView.GetLineRange(_end) is { IsNull: false } endLine && _end.CompareTo(endLine.End!) != 0)
        {
            _end = endLine.End!.CreatePointer();
        }
    }

    /// <summary>Expands the start of the range to the start of its line, and the end to the end of that line when it lies on it.</summary>
    /// <param name="textView">The view that lays out the lines.</param>
    /// <returns>True when the end lies on the line of the start.</returns>
    private bool ExpandStartToLine(ITextView textView)
    {
        if (!textView.Contains(_start) || textView.GetLineRange(_start) is not { IsNull: false } startLine)
        {
            return false;
        }

        if (_start.CompareTo(startLine.Start!) != 0)
        {
            _start = startLine.Start!.CreatePointer();
        }

        if (!startLine.Contains(_end))
        {
            return false;
        }

        if (_end.CompareTo(startLine.End!) != 0)
        {
            _end = startLine.End!.CreatePointer();
        }

        return true;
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

    /// <summary>Expands the range to the pages that its ends are on; an end outside of the view stays.</summary>
    /// <param name="textView">The view that shows the pages; null when the layout is not valid.</param>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToPages(ITextView? textView, bool expandStart, bool expandEnd)
    {
        if (textView is null)
        {
            return;
        }

        if (expandStart && textView.Contains(_start) && GetPageSegment(textView, _start) is { IsNull: false } startPage && _start.CompareTo(startPage.Start!) != 0)
        {
            _start = startPage.Start!.CreatePointer();
        }

        if (expandEnd && textView.Contains(_end) && GetPageSegment(textView, _end) is { IsNull: false } endPage && _end.CompareTo(endPage.End!) != 0)
        {
            _end = endPage.End!.CreatePointer();
        }
    }

    /// <summary>Expands the range to the edges of the text.</summary>
    /// <param name="expandStart">Whether the start is expanded.</param>
    /// <param name="expandEnd">Whether the end is expanded.</param>
    private void ExpandToDocument(bool expandStart, bool expandEnd)
    {
        var container = _start.TextContainer;
        if (expandStart && _start.CompareTo(container.Start) != 0)
        {
            _start = container.Start.CreatePointer();
        }

        if (expandEnd && _end.CompareTo(container.End) != 0)
        {
            _end = container.End.CreatePointer();
        }
    }
}
