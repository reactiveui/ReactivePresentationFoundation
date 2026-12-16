// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextPointerBase.cs.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <content>
/// The units of text over <see cref="ITextPointer"/> positions: word boundaries and word ranges, the line boundary and the line wrapping position, and the
/// rectangle of a character. They work on the positions of any container, so a fixed document, a document sequence and a flow document share them, and the
/// word range of a position at the end of a document of a sequence stays inside that document.
/// </content>
internal static partial class TextPointerBase
{
    /// <summary>The number of characters that the word breaker needs on each side of a position to give an exact answer.</summary>
    private const int MinContextLength = 2;

    /// <summary>The number of steps that a move to the next word boundary may take before the end of the run counts as the boundary.</summary>
    private const int MaxWordSteps = 64;

    /// <summary>Tells whether a position is at the start boundary of a non-mergeable inline ancestor, which is a hyperlink.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    internal static bool IsAtNonMergeableInlineStart(ITextPointer position) => IsAtNonMergeableInlineEdge(position, LogicalDirection.Backward);

    /// <summary>Tells whether a position is at the end boundary of a non-mergeable inline ancestor, which is a hyperlink.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    internal static bool IsAtNonMergeableInlineEnd(ITextPointer position) => IsAtNonMergeableInlineEdge(position, LogicalDirection.Forward);

    /// <summary>Tells whether a position is at the start of a word or at the end of a word.</summary>
    /// <param name="position">The position to examine.</param>
    /// <param name="insideWordDirection">Forward to ask for the start of a word, backward to ask for the end of a word.</param>
    /// <returns>True when the position is at the boundary; a position that is not next to text is always at one.</returns>
    internal static bool IsAtWordBoundary(ITextPointer position, LogicalDirection insideWordDirection)
    {
        var navigator = position.CreatePointer();
        if (navigator.GetPointerContext(insideWordDirection) != TextPointerContext.Text)
        {
            _ = navigator.MoveToInsertionPosition(insideWordDirection);
        }

        if (navigator.GetPointerContext(insideWordDirection) != TextPointerContext.Text)
        {
            return true;
        }

        var text = GetWordBreakerText(position, out var index);
        return TextEditorWordBreaker.IsAtWordBoundary(text, index, insideWordDirection == LogicalDirection.Forward);
    }

    /// <summary>Gets the range of the word that contains a position, with the white space that follows it; between two words it is the following word.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, which does not cross the edge of a block.</returns>
    internal static TextSegment GetWordRange(ITextPointer position) => GetWordRange(position, LogicalDirection.Forward);

    /// <summary>Gets the range of the word that contains a position, with the white space that follows it.</summary>
    /// <param name="position">The position.</param>
    /// <param name="direction">Which word to take between two words: the following one for forward, the preceding one for backward.</param>
    /// <returns>The range, which does not cross the edge of a block; an empty range when the content has no insertion position.</returns>
    internal static TextSegment GetWordRange(ITextPointer position, LogicalDirection direction)
    {
        if (!position.IsAtInsertionPosition)
        {
            position = position.GetInsertionPosition(direction);
        }

        if (!position.IsAtInsertionPosition)
        {
            return new(position, position, false);
        }

        var navigator = position.CreatePointer();
        var moved = MoveToNextWordBoundary(navigator, direction);
        var wordEnd = navigator;
        ITextPointer wordStart;
        if (moved && IsAtWordBoundary(position, LogicalDirection.Forward))
        {
            wordStart = position;
        }
        else
        {
            navigator = position.CreatePointer();
            _ = MoveToNextWordBoundary(navigator, direction == LogicalDirection.Backward ? LogicalDirection.Forward : LogicalDirection.Backward);
            wordStart = navigator;
        }

        if (direction == LogicalDirection.Backward)
        {
            (wordStart, wordEnd) = (wordEnd, wordStart);
        }

        wordStart = RestrictWithinBlock(position, wordStart, LogicalDirection.Backward);
        wordEnd = RestrictWithinBlock(position, wordEnd, LogicalDirection.Forward);
        if (wordStart.CompareTo(wordEnd) < 0)
        {
            wordStart = wordStart.GetFrozenPointer(LogicalDirection.Backward);
            wordEnd = wordEnd.GetFrozenPointer(LogicalDirection.Forward);
        }
        else
        {
            wordStart = wordEnd.GetFrozenPointer(LogicalDirection.Backward);
            wordEnd = wordStart;
        }

        return new(wordStart, wordEnd, false);
    }

    /// <summary>
    /// Gets the range of the paragraph that holds a position: the content around it up to the edges of the nearest blocks, so the lines of a paragraph, the runs of a
    /// line and the inline elements of a paragraph are one range. The range is made of the insertion positions at its ends.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, with frozen ends; an empty range when the content has no insertion position.</returns>
    internal static TextSegment GetParagraphRange(ITextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var start = position.CreatePointer();
        var end = position.CreatePointer();
        SkipParagraphContent(start, LogicalDirection.Backward);
        SkipParagraphContent(end, LogicalDirection.Forward);
        var first = start.GetInsertionPosition(LogicalDirection.Forward);
        var last = end.GetInsertionPosition(LogicalDirection.Backward);
        return new(first, first.CompareTo(last) > 0 ? first : last, false);
    }

    /// <summary>Moves a position to the next word boundary in a direction.</summary>
    /// <param name="navigator">The position, which must not be frozen.</param>
    /// <param name="movingDirection">The direction to move in.</param>
    /// <returns>True when the position moved.</returns>
    internal static bool MoveToNextWordBoundary(ITextPointer navigator, LogicalDirection movingDirection)
    {
        VerifyMovable(navigator);
        var moveCounter = 0;
        var startPosition = navigator.CreatePointer();
        while (navigator.MoveToNextInsertionPosition(movingDirection))
        {
            moveCounter++;

            // A word that looks too long, such as a run without a word break, ends at the end of its text run.
            if (moveCounter > MaxWordSteps)
            {
                navigator.MoveToPosition(startPosition);
                _ = navigator.MoveToNextContextPosition(movingDirection);
                break;
            }

            if (IsAtWordBoundary(navigator, LogicalDirection.Forward))
            {
                break;
            }
        }

        return moveCounter > 0;
    }

    /// <summary>Tells whether a line wraps at a position: the position is the start of its line when it clings forward, or the end when it clings backward.</summary>
    /// <param name="position">The position.</param>
    /// <param name="textView">The view that lays out the text of the position.</param>
    /// <returns>True when the line wraps at the position; false when the layout is not valid.</returns>
    internal static bool IsAtLineWrappingPosition(ITextPointer position, ITextView textView)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (!position.HasValidLayout)
        {
            return false;
        }

        ArgumentNullException.ThrowIfNull(textView);
        var lineSegment = textView.GetLineRange(position);
        if (lineSegment.IsNull)
        {
            return false;
        }

        return position.LogicalDirection == LogicalDirection.Forward ? position.CompareTo(lineSegment.Start!) == 0 : position.CompareTo(lineSegment.End!) == 0;
    }

    /// <summary>Moves a position to the start of a line.</summary>
    /// <param name="pointer">The position, which must not be frozen.</param>
    /// <param name="textView">The view that lays out the text of the position.</param>
    /// <param name="count">The number of lines to move by; zero to move to the start of the line that holds the position, negative to move up.</param>
    /// <param name="respectNonMergeableInlineStart">Whether a position at the edge of a hyperlink stays where it is instead of moving to an insertion position.</param>
    /// <returns>The number of lines that the position moved by.</returns>
    internal static int MoveToLineBoundary(ITextPointer pointer, ITextView textView, int count, bool respectNonMergeableInlineStart)
    {
        VerifyMovable(pointer);
        ArgumentNullException.ThrowIfNull(textView);
        var position = textView.GetPositionAtNextLine(pointer, double.NaN, count, out _, out count);
        if (!position.IsAtInsertionPosition && (!respectNonMergeableInlineStart || (!IsAtNonMergeableInlineStart(position) && !IsAtNonMergeableInlineEnd(position))))
        {
            _ = position.MoveToInsertionPosition(position.LogicalDirection);
        }

        if (IsAtRowEnd(position))
        {
            pointer.MoveToPosition(position);
            pointer.SetLogicalDirection(position.LogicalDirection);
            return count;
        }

        var lineRange = textView.GetLineRange(position);
        if (!lineRange.IsNull)
        {
            pointer.MoveToPosition(lineRange.Start!);
            pointer.SetLogicalDirection(lineRange.Start!.LogicalDirection);
        }
        else if (count > 0)
        {
            pointer.MoveToPosition(position);
            pointer.SetLogicalDirection(position.LogicalDirection);
        }

        return count;
    }

    /// <summary>Gets the rectangle of the character next to a position, in the coordinates of the element that holds the text.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="direction">The side of the position to ask for.</param>
    /// <returns>The rectangle.</returns>
    internal static Rect GetCharacterRect(ITextPointer pointer, LogicalDirection direction)
    {
        var textView = pointer.TextContainer.TextView ?? throw new InvalidOperationException("The text container has no text view.");
        if (!pointer.IsAtInsertionPosition)
        {
            pointer = pointer.GetInsertionPosition(direction);
        }

        var rect = textView.GetRectangleFromTextPosition(pointer.CreatePointer(direction));
        if (pointer.TextContainer.Parent is Visual parent && textView.RenderScope is { } scope && parent.IsAncestorOf(scope))
        {
            rect = scope.TransformToAncestor(parent).TransformBounds(rect);
        }

        return rect;
    }

    /// <summary>Moves a position over all characters, embedded objects and inline element edges in a direction, up to the edge of the block that holds it.</summary>
    /// <param name="navigator">The position to move, which must not be frozen.</param>
    /// <param name="direction">The direction to move in.</param>
    private static void SkipParagraphContent(ITextPointer navigator, LogicalDirection direction)
    {
        var nextContext = navigator.GetPointerContext(direction);
        while (nextContext != TextPointerContext.None && !IsAtBlockEdge(navigator, direction, nextContext))
        {
            if (!navigator.MoveToNextContextPosition(direction))
            {
                return;
            }

            nextContext = navigator.GetPointerContext(direction);
        }
    }

    /// <summary>Tells whether the symbol next to a position in a direction enters or leaves a block, which ends the content of a paragraph.</summary>
    /// <param name="navigator">The position.</param>
    /// <param name="direction">The direction that is looked at.</param>
    /// <param name="context">What is next to the position in that direction.</param>
    /// <returns>True when the symbol is the edge of an element that is not an inline element.</returns>
    private static bool IsAtBlockEdge(ITextPointer navigator, LogicalDirection direction, TextPointerContext context)
    {
        var forward = direction == LogicalDirection.Forward;
        if ((context == TextPointerContext.ElementStart && forward) || (context == TextPointerContext.ElementEnd && !forward))
        {
            return !typeof(Inline).IsAssignableFrom(navigator.GetElementType(direction));
        }

        if ((context == TextPointerContext.ElementEnd && forward) || (context == TextPointerContext.ElementStart && !forward))
        {
            return !typeof(Inline).IsAssignableFrom(navigator.ParentType);
        }

        return false;
    }

    /// <summary>Limits one end of a word to the block that holds the position: the end stops at the first edge of a block or embedded object.</summary>
    /// <param name="position">The position inside the word.</param>
    /// <param name="limit">The end that was found.</param>
    /// <param name="direction">The side of the position that the limit is on.</param>
    /// <returns>The position, normalized towards the position.</returns>
    private static ITextPointer RestrictWithinBlock(ITextPointer position, ITextPointer limit, LogicalDirection direction)
    {
        while (direction == LogicalDirection.Backward ? position.CompareTo(limit) > 0 : position.CompareTo(limit) < 0)
        {
            var context = position.GetPointerContext(direction);
            if (context is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
            {
                if (!typeof(Inline).IsAssignableFrom(position.GetElementType(direction)))
                {
                    limit = position;
                    break;
                }
            }
            else if (context == TextPointerContext.EmbeddedElement)
            {
                limit = position;
                break;
            }

            position = position.GetNextContextPosition(direction)!;
        }

        return limit.GetInsertionPosition(direction == LogicalDirection.Backward ? LogicalDirection.Forward : LogicalDirection.Backward);
    }

    /// <summary>Gets the characters around a position, without the formatting between them, for the word breaker.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="position">Receives the index in the text of the character that follows the position.</param>
    /// <returns>Up to two characters before the position and up to two after it.</returns>
    private static string GetWordBreakerText(ITextPointer pointer, out int position)
    {
        var preceding = new char[MinContextLength];
        var following = new char[MinContextLength];
        var precedingCount = 0;
        var followingCount = 0;
        var navigator = pointer.CreatePointer();
        do
        {
            var runLength = Math.Min(navigator.GetTextRunLength(LogicalDirection.Backward), MinContextLength - precedingCount);
            precedingCount += runLength;
            _ = navigator.MoveByOffset(-runLength);
            _ = navigator.GetTextInRun(LogicalDirection.Forward, preceding, MinContextLength - precedingCount, runLength);
            if (precedingCount == MinContextLength)
            {
                break;
            }

            _ = navigator.MoveToInsertionPosition(LogicalDirection.Backward);
        }
        while (navigator.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.Text);

        navigator.MoveToPosition(pointer);
        do
        {
            var runLength = Math.Min(navigator.GetTextRunLength(LogicalDirection.Forward), MinContextLength - followingCount);
            _ = navigator.GetTextInRun(LogicalDirection.Forward, following, followingCount, runLength);
            followingCount += runLength;
            if (followingCount == MinContextLength)
            {
                break;
            }

            _ = navigator.MoveByOffset(runLength);
            _ = navigator.MoveToInsertionPosition(LogicalDirection.Forward);
        }
        while (navigator.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text);

        position = precedingCount;
        return string.Create(precedingCount + followingCount, (preceding, precedingCount, following, followingCount), static (span, state) =>
        {
            state.preceding.AsSpan(MinContextLength - state.precedingCount, state.precedingCount).CopyTo(span);
            state.following.AsSpan(0, state.followingCount).CopyTo(span[state.precedingCount..]);
        });
    }
}
