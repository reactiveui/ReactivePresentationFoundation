// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextPointerBase.cs.
using System.Globalization;

namespace System.Windows.Documents;

/// <summary>
/// The insertion-position logic that the positions of a text container share, as <c>TextPointerBase</c> of WPF: which positions a caret may stop at, and how
/// a position moves to the nearest or the next one. It only uses the members of <see cref="ITextPointer"/> and the <see cref="TextSchema"/>.
/// </summary>
internal static partial class TextPointerBase
{
    /// <summary>The kinds of inline edge that a position can be at.</summary>
    private enum BorderingElementCategory
    {
        /// <summary>The position is at the edge of a formatting inline that can merge with its neighbours.</summary>
        MergeableScopingInline,

        /// <summary>The position is at the edge of an inline that cannot merge, such as a hyperlink.</summary>
        NonMergeableScopingInline,

        /// <summary>The position is not at the edge of an inline.</summary>
        NotScopingInline,
    }

    /// <summary>Gets whether a position is an insertion position, a position that is next to a caret unit.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a caret may stop at the position.</returns>
    internal static bool IsAtInsertionPosition(ITextPointer position) => IsAtNormalizedPosition(position, true);

    /// <summary>Gets whether a position is inside the scope of a hyperlink.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a hyperlink holds the position, directly or through other inlines.</returns>
    internal static bool IsInHyperlinkScope(ITextPointer position) => IsInAncestorScope(position, typeof(Inline), typeof(Hyperlink));

    /// <summary>
    /// Moves a position to the closest insertion position. The direction decides when two insertion positions are separated by formatting tags only, and when
    /// the position is between the end of a block and the start of the next one.
    /// </summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>True when the position moved.</returns>
    internal static bool MoveToInsertionPosition(ITextPointer navigator, LogicalDirection direction) => NormalizePosition(navigator, direction, true);

    /// <summary>Moves a position to the closest position that is next to any code point, which is cheaper than <see cref="MoveToInsertionPosition"/> when only formatting scopes matter.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>True when the position moved.</returns>
    internal static bool MoveToFormatNormalizedPosition(ITextPointer navigator, LogicalDirection direction) => NormalizePosition(navigator, direction, false);

    /// <summary>
    /// Moves a position over the next caret unit: one or more code points, an embedded object, or closing block tags followed by opening block tags.
    /// Formatting tags are no unit.
    /// </summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>True when the position moved; false when the content has no insertion position in the direction, in which case the position is unchanged.</returns>
    internal static bool MoveToNextInsertionPosition(ITextPointer navigator, LogicalDirection direction)
    {
        VerifyMovable(navigator);
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        var initialPosition = navigator.CreatePointer();

        // Not at an insertion position yet, so the closest one in the direction is the next one when it lies that way.
        if (!IsAtInsertionPosition(navigator) && SettleOnClosestPosition(navigator, initialPosition, direction) is { } settled)
        {
            return settled;
        }

        SkipFormattingTags(navigator, direction, increment);
        if (!StepToInsertionPosition(navigator, initialPosition, direction, increment))
        {
            return false;
        }

        if (direction == LogicalDirection.Backward)
        {
            LeaveBackwardPositionNormalized(navigator, direction, increment);
        }

        return true;
    }

    /// <summary>Gets whether a position is at the end of a table row, which is a caret stop at which typing is restricted.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is just before the closing tag of a row that is not empty.</returns>
    internal static bool IsAtRowEnd(ITextPointer position) =>
        typeof(TableRow).IsAssignableFrom(position.ParentType)
        && position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd
        && position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.ElementStart;

    /// <summary>Moves a position that is not at an insertion position to the closest one, as <see cref="MoveToInsertionPosition"/> does.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="initialPosition">A copy of the position before the move.</param>
    /// <param name="direction">The direction that is preferred.</param>
    /// <returns>False when the content has no insertion position; true when the position moved in the direction; null when it did not, so the next one is further on.</returns>
    private static bool? SettleOnClosestPosition(ITextPointer navigator, ITextPointer initialPosition, LogicalDirection direction)
    {
        if (!MoveToInsertionPosition(navigator, direction))
        {
            return false;
        }

        var movedInDirection = direction == LogicalDirection.Forward ? initialPosition.CompareTo(navigator) < 0 : navigator.CompareTo(initialPosition) < 0;
        return movedInDirection ? true : null;
    }

    /// <summary>Moves a position over the formatting tags that are next to it in a direction.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="increment">The step in the direction.</param>
    private static void SkipFormattingTags(ITextPointer navigator, LogicalDirection direction, int increment)
    {
        while (TextSchema.IsFormattingType(navigator.GetElementType(direction)))
        {
            _ = navigator.MoveByOffset(increment);
        }
    }

    /// <summary>Moves a position by symbols to the next insertion position in a direction, or back to where it was when there is none.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="initialPosition">A copy of the position before the move.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="increment">The step in the direction.</param>
    /// <returns>True when the position is at an insertion position; false when the content ended first.</returns>
    private static bool StepToInsertionPosition(ITextPointer navigator, ITextPointer initialPosition, LogicalDirection direction, int increment)
    {
        do
        {
            if (navigator.GetPointerContext(direction) == TextPointerContext.None)
            {
                navigator.MoveToPosition(initialPosition);
                return false;
            }

            _ = navigator.MoveByOffset(increment);
        }
        while (!IsAtInsertionPosition(navigator));

        return true;
    }

    /// <summary>Leaves a position that moved backwards normalized in the backward direction, by skipping the formatting tags before it.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The backward direction.</param>
    /// <param name="increment">The step in the direction.</param>
    private static void LeaveBackwardPositionNormalized(ITextPointer navigator, LogicalDirection direction, int increment)
    {
        SkipFormattingTags(navigator, direction, increment);

        // At the start of a block the position backs off to the insertion position inside the formatting tags.
        if (navigator.GetPointerContext(direction) is not (TextPointerContext.ElementStart or TextPointerContext.None))
        {
            return;
        }

        while (TextSchema.IsFormattingType(navigator.GetElementType(LogicalDirection.Forward)) && !IsAtInsertionPosition(navigator))
        {
            _ = navigator.MoveByOffset(-increment);
        }
    }

    /// <summary>The worker of <see cref="MoveToInsertionPosition"/> and <see cref="MoveToFormatNormalizedPosition"/>.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction that is preferred.</param>
    /// <param name="respectCaretUnitBoundaries">True for insertion positions, false for positions next to any code point.</param>
    /// <returns>True when the position moved.</returns>
    private static bool NormalizePosition(ITextPointer navigator, LogicalDirection direction, bool respectCaretUnitBoundaries)
    {
        VerifyMovable(navigator);
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        var symbolCount = 0;

        // Between structural tags the position first slides into the deepest position without leaving any structural unit.
        if (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries))
        {
            symbolCount = (SlideIntoStructure(navigator, direction, respectCaretUnitBoundaries) - SlideIntoStructure(navigator, Opposite(direction), respectCaretUnitBoundaries)) * increment;
        }

        // Get out of the inner edge of a hyperlink, and out of a compound sequence.
        symbolCount = LeaveNonMergeableInlineBoundary(navigator, direction, symbolCount);
        if (respectCaretUnitBoundaries)
        {
            symbolCount += LeaveCompoundSequence(navigator, increment);
        }

        // Skip all formatting tags in the direction to reach the farthest insertion position there; that makes repeated calls give the same result.
        symbolCount += SkipMergeableInlines(navigator, direction) * increment;
        if (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries))
        {
            symbolCount = FindNormalizedPosition(navigator, direction, respectCaretUnitBoundaries, symbolCount);
        }

        return symbolCount != 0;
    }

    /// <summary>Gets the opposite of a direction.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>Backward for forward and forward for backward.</returns>
    private static LogicalDirection Opposite(LogicalDirection direction) => direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;

    /// <summary>Moves a position into the structural elements (not inlines) that start in a direction, until it is normalized.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="respectCaretUnitBoundaries">True for insertion positions.</param>
    /// <returns>The number of symbols that the position moved.</returns>
    private static int SlideIntoStructure(ITextPointer navigator, LogicalDirection direction, bool respectCaretUnitBoundaries)
    {
        var enterScope = direction == LogicalDirection.Forward ? TextPointerContext.ElementStart : TextPointerContext.ElementEnd;
        var count = 0;
        while (navigator.GetPointerContext(direction) == enterScope
            && !typeof(Inline).IsAssignableFrom(navigator.GetElementType(direction))
            && !IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries))
        {
            _ = navigator.MoveToNextContextPosition(direction);
            count++;
        }

        return count;
    }

    /// <summary>Moves a position out of a compound sequence, by symbols in a direction, until it is at a caret unit boundary.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="increment">The step in the direction.</param>
    /// <returns>The signed number of symbols that the position moved.</returns>
    private static int LeaveCompoundSequence(ITextPointer navigator, int increment)
    {
        var symbolCount = 0;
        while (!IsAtCaretUnitBoundary(navigator))
        {
            symbolCount += increment;
            _ = navigator.MoveByOffset(increment);
        }

        return symbolCount;
    }

    /// <summary>Moves a position over the formatting inline tags that are next to it in a direction.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The number of symbols that the position moved.</returns>
    private static int SkipMergeableInlines(ITextPointer navigator, LogicalDirection direction)
    {
        var count = 0;
        while (TextSchema.IsMergeableInline(navigator.GetElementType(direction)))
        {
            _ = navigator.MoveToNextContextPosition(direction);
            count++;
        }

        return count;
    }

    /// <summary>
    /// Looks for a normalized position when a position is not at one after the first steps: it skips inline tags the other way, possibly to stop inside an empty
    /// element, then block tags in the preferred direction and then the other way. When the content has no insertion position at all the position goes back.
    /// </summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The preferred direction.</param>
    /// <param name="respectCaretUnitBoundaries">True for insertion positions.</param>
    /// <param name="symbolCount">The signed number of symbols that the position moved so far.</param>
    /// <returns>The signed number of symbols that the position moved at last, which is not reset when the position went back (as in WPF).</returns>
    private static int FindNormalizedPosition(ITextPointer navigator, LogicalDirection direction, bool respectCaretUnitBoundaries, int symbolCount)
    {
        var increment = direction == LogicalDirection.Forward ? 1 : -1;
        var opposite = Opposite(direction);
        while (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries) && TextSchema.IsMergeableInline(navigator.GetElementType(opposite)))
        {
            _ = navigator.MoveToNextContextPosition(opposite);
            symbolCount -= increment;
        }

        while (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries) && navigator.MoveToNextContextPosition(direction))
        {
            symbolCount += increment;
        }

        while (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries) && navigator.MoveToNextContextPosition(opposite))
        {
            symbolCount -= increment;
        }

        if (!IsAtNormalizedPosition(navigator, respectCaretUnitBoundaries))
        {
            _ = navigator.MoveByOffset(-symbolCount);
        }

        return symbolCount;
    }

    /// <summary>Moves a position that is at the inner edge of a non-mergeable inline, such as a hyperlink, out of the inline.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The preferred direction.</param>
    /// <param name="symbolCount">The symbols that the position moved so far.</param>
    /// <returns>The symbols that the position moved so far, including this move.</returns>
    private static int LeaveNonMergeableInlineBoundary(ITextPointer navigator, LogicalDirection direction, int symbolCount)
    {
        if (IsAtNonMergeableInlineEdge(navigator, LogicalDirection.Backward))
        {
            var leaveForward = direction == LogicalDirection.Forward && IsAtNonMergeableInlineEdge(navigator, LogicalDirection.Forward);
            return symbolCount + LeaveNonMergeableAncestor(navigator, leaveForward ? LogicalDirection.Forward : LogicalDirection.Backward);
        }

        return IsAtNonMergeableInlineEdge(navigator, LogicalDirection.Forward) ? symbolCount + LeaveNonMergeableAncestor(navigator, LogicalDirection.Forward) : symbolCount;
    }

    /// <summary>Moves a position out of the non-mergeable inline whose inner edge it is at, through the formatting inlines that it is inside.</summary>
    /// <param name="navigator">The movable position.</param>
    /// <param name="direction">The direction that leaves the inline.</param>
    /// <returns>The signed number of symbols that the position moved.</returns>
    private static int LeaveNonMergeableAncestor(ITextPointer navigator, LogicalDirection direction)
    {
        var symbolCount = 0;
        var increment = direction == LogicalDirection.Forward ? 1 : -1;

        while (TextSchema.IsMergeableInline(navigator.ParentType))
        {
            _ = navigator.MoveToNextContextPosition(direction);
            symbolCount += increment;
        }

        _ = navigator.MoveToNextContextPosition(direction);
        return symbolCount + increment;
    }

    /// <summary>Gets whether a position is an insertion position, or with <paramref name="respectCaretUnitBoundaries"/> false, next to any code point.</summary>
    /// <param name="position">The position.</param>
    /// <param name="respectCaretUnitBoundaries">True to refuse a position inside a caret unit.</param>
    /// <returns>True when the position is normalized.</returns>
    private static bool IsAtNormalizedPosition(ITextPointer position, bool respectCaretUnitBoundaries)
    {
        if (IsAtNonMergeableInlineEdge(position, LogicalDirection.Backward) || IsAtNonMergeableInlineEdge(position, LogicalDirection.Forward))
        {
            // The inner edge of a hyperlink is no insertion position.
            return false;
        }

        return TextSchema.IsValidChild(position, typeof(string)) ? !respectCaretUnitBoundaries || IsAtCaretUnitBoundary(position) : IsAtSpecialCaretStop(position);
    }

    /// <summary>Gets whether a position outside a run is one where a caret may still stop.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True at the end of a table row, where a run could be inserted, before the first table, and inside a block container.</returns>
    private static bool IsAtSpecialCaretStop(ITextPointer position) =>
        IsAtRowEnd(position) || IsAtPotentialRunPosition(position) || IsBeforeFirstTable(position) || typeof(BlockUIContainer).IsAssignableFrom(position.ParentType);

    /// <summary>Gets whether a position is between structural symbols where a run could be inserted but is not present.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True for the positions in an empty paragraph or span, next to embedded objects and next to a non-mergeable inline; or in an empty list item, table cell or document.</returns>
    private static bool IsAtPotentialRunPosition(ITextPointer position) => IsAtPotentialRunSymbols(position) || IsAtPotentialParagraphPosition(position);

    /// <summary>The check of <see cref="IsAtPotentialRunPosition"/> on the symbols around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a run could be inserted there.</returns>
    private static bool IsAtPotentialRunSymbols(ITextPointer position)
    {
        if (!TextSchema.IsValidChild(position, typeof(Run))
            || position.GetElementType(LogicalDirection.Forward) is not { } forwardType
            || position.GetElementType(LogicalDirection.Backward) is not { } backwardType)
        {
            return false;
        }

        var forwardContext = position.GetPointerContext(LogicalDirection.Forward);
        var backwardContext = position.GetPointerContext(LogicalDirection.Backward);
        return (backwardContext == TextPointerContext.ElementStart && forwardContext == TextPointerContext.ElementEnd)
            || IsNextToEmbeddedObject(position, forwardContext, backwardContext, forwardType, backwardType)
            || IsAfterNonMergeableInline(position, forwardContext, backwardContext, forwardType, backwardType)
            || IsBeforeNonMergeableInline(position, forwardContext, backwardContext, forwardType, backwardType);
    }

    /// <summary>Gets whether a position is between an opening tag and an embedded object, between an embedded object and a closing tag, or between two embedded objects.</summary>
    /// <param name="position">The position.</param>
    /// <param name="forwardContext">What is next to the position forward.</param>
    /// <param name="backwardContext">What is next to the position backward.</param>
    /// <param name="forwardType">The type of the element forward.</param>
    /// <param name="backwardType">The type of the element backward.</param>
    /// <returns>True when it is.</returns>
    private static bool IsNextToEmbeddedObject(ITextPointer position, TextPointerContext forwardContext, TextPointerContext backwardContext, Type forwardType, Type backwardType) =>
        (backwardContext == TextPointerContext.ElementStart && TextSchema.IsNonFormattingInline(forwardType) && !IsAtNonMergeableInlineEdge(position, LogicalDirection.Backward))
        || (forwardContext == TextPointerContext.ElementEnd && TextSchema.IsNonFormattingInline(backwardType) && !IsAtNonMergeableInlineEdge(position, LogicalDirection.Forward))
        || (backwardContext == TextPointerContext.ElementEnd && forwardContext == TextPointerContext.ElementStart
            && TextSchema.IsNonFormattingInline(backwardType) && TextSchema.IsNonFormattingInline(forwardType));

    /// <summary>Gets whether a position is just after a non-mergeable inline such as a hyperlink, with no run next to it.</summary>
    /// <param name="position">The position.</param>
    /// <param name="forwardContext">What is next to the position forward.</param>
    /// <param name="backwardContext">What is next to the position backward.</param>
    /// <param name="forwardType">The type of the element forward.</param>
    /// <param name="backwardType">The type of the element backward.</param>
    /// <returns>True when it is.</returns>
    private static bool IsAfterNonMergeableInline(ITextPointer position, TextPointerContext forwardContext, TextPointerContext backwardContext, Type forwardType, Type backwardType) =>
        backwardContext == TextPointerContext.ElementEnd
        && typeof(Inline).IsAssignableFrom(backwardType)
        && !TextSchema.IsMergeableInline(backwardType)
        && !typeof(Run).IsAssignableFrom(forwardType)
        && (forwardContext != TextPointerContext.ElementEnd || !IsAtNonMergeableInlineEdge(position, LogicalDirection.Forward));

    /// <summary>Gets whether a position is just before a non-mergeable inline such as a hyperlink, with no run next to it.</summary>
    /// <param name="position">The position.</param>
    /// <param name="forwardContext">What is next to the position forward.</param>
    /// <param name="backwardContext">What is next to the position backward.</param>
    /// <param name="forwardType">The type of the element forward.</param>
    /// <param name="backwardType">The type of the element backward.</param>
    /// <returns>True when it is.</returns>
    private static bool IsBeforeNonMergeableInline(ITextPointer position, TextPointerContext forwardContext, TextPointerContext backwardContext, Type forwardType, Type backwardType) =>
        forwardContext == TextPointerContext.ElementStart
        && typeof(Inline).IsAssignableFrom(forwardType)
        && !TextSchema.IsMergeableInline(forwardType)
        && !typeof(Run).IsAssignableFrom(backwardType)
        && (backwardContext != TextPointerContext.ElementStart || !IsAtNonMergeableInlineEdge(position, LogicalDirection.Backward));

    /// <summary>Gets whether a position is where a paragraph could be inserted but is not present: inside an empty list item, table cell or document.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    private static bool IsAtPotentialParagraphPosition(ITextPointer position)
    {
        var backwardContext = position.GetPointerContext(LogicalDirection.Backward);
        var forwardContext = position.GetPointerContext(LogicalDirection.Forward);
        var parentType = position.ParentType;
        return backwardContext == TextPointerContext.ElementStart && forwardContext == TextPointerContext.ElementEnd
            ? typeof(ListItem).IsAssignableFrom(parentType) || typeof(TableCell).IsAssignableFrom(parentType)
            : backwardContext == TextPointerContext.None && forwardContext == TextPointerContext.None && typeof(FlowDocument).IsAssignableFrom(parentType);
    }

    /// <summary>Gets whether a position is before the first table of the blocks at its level, where a caret may stop to edit before the table.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    private static bool IsBeforeFirstTable(ITextPointer position)
    {
        var forwardContext = position.GetPointerContext(LogicalDirection.Forward);
        var backwardContext = position.GetPointerContext(LogicalDirection.Backward);
        return forwardContext == TextPointerContext.ElementStart
            && backwardContext is TextPointerContext.ElementStart or TextPointerContext.None
            && typeof(Table).IsAssignableFrom(position.GetElementType(LogicalDirection.Forward));
    }

    /// <summary>Walks up from a position while the parents are of an allowed type, looking for a limiting type.</summary>
    /// <param name="position">The position.</param>
    /// <param name="allowedParentType">The type that every parent on the way must have.</param>
    /// <param name="limitingType">The type to find.</param>
    /// <returns>True when an ancestor is of the limiting type.</returns>
    private static bool IsInAncestorScope(ITextPointer position, Type allowedParentType, Type limitingType)
    {
        var navigator = position.CreatePointer();
        var parentType = navigator.ParentType;

        while (allowedParentType.IsAssignableFrom(parentType))
        {
            if (limitingType.IsAssignableFrom(parentType))
            {
                return true;
            }

            navigator.MoveToElementEdge(ElementEdge.BeforeStart);
            parentType = navigator.ParentType;
        }

        return false;
    }

    /// <summary>Gets whether a position is at the inner edge of a non-mergeable inline such as a hyperlink, ignoring formatting inlines in between.</summary>
    /// <param name="position">The position.</param>
    /// <param name="direction">Backward for the start edge, forward for the end edge.</param>
    /// <returns>True when it is.</returns>
    private static bool IsAtNonMergeableInlineEdge(ITextPointer position, LogicalDirection direction)
    {
        var category = GetBorderingElementCategory(position, direction);
        if (category == BorderingElementCategory.MergeableScopingInline)
        {
            var navigator = position.CreatePointer();
            do
            {
                _ = navigator.MoveToNextContextPosition(direction);
                category = GetBorderingElementCategory(navigator, direction);
            }
            while (category == BorderingElementCategory.MergeableScopingInline);
        }

        return category == BorderingElementCategory.NonMergeableScopingInline;
    }

    /// <summary>Tells what kind of inline edge is next to a position in a direction, when the position is inside the inline.</summary>
    /// <param name="position">The position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The kind of the inline whose edge it is.</returns>
    private static BorderingElementCategory GetBorderingElementCategory(ITextPointer position, LogicalDirection direction)
    {
        var context = direction == LogicalDirection.Forward ? TextPointerContext.ElementEnd : TextPointerContext.ElementStart;
        if (position.GetPointerContext(direction) != context || !typeof(Inline).IsAssignableFrom(position.ParentType))
        {
            return BorderingElementCategory.NotScopingInline;
        }

        return TextSchema.IsMergeableInline(position.ParentType) ? BorderingElementCategory.MergeableScopingInline : BorderingElementCategory.NonMergeableScopingInline;
    }

    /// <summary>
    /// Gets whether a position is on a caret unit boundary: the view says so when its layout is valid and the position is strictly inside text,
    /// otherwise only compound sequences are refused. Every position at a markup boundary is a boundary.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a caret may stop at the position.</returns>
    private static bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        if (position.GetPointerContext(LogicalDirection.Backward) != TextPointerContext.Text || position.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
        {
            return true;
        }

        return position.HasValidLayout ? position.IsAtCaretUnitBoundary : !IsInsideCompoundSequence(position);
    }

    /// <summary>Gets whether a position is inside a surrogate pair, a "\r\n" or a character with a combining mark, which is no valid caret stop.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    private static bool IsInsideCompoundSequence(ITextPointer position)
    {
        var neighborhood = new char[2];
        if (position.GetTextInRun(LogicalDirection.Backward, neighborhood, 0, 1) != 1 || position.GetTextInRun(LogicalDirection.Forward, neighborhood, 1, 1) != 1)
        {
            return false;
        }

        return char.IsSurrogatePair(neighborhood[0], neighborhood[1]) || (neighborhood[0] == '\r' && neighborhood[1] == '\n') || IsCombiningMarkAfterBase(neighborhood[0], neighborhood[1]);
    }

    /// <summary>Gets whether a character is a combining mark that follows a base character (Unicode 3.1, section 3.5, D13 and D14).</summary>
    /// <param name="before">The character before.</param>
    /// <param name="after">The character after.</param>
    /// <returns>True when <paramref name="after"/> combines with <paramref name="before"/>.</returns>
    private static bool IsCombiningMarkAfterBase(char before, char after) =>
        char.GetUnicodeCategory(after) is UnicodeCategory.SpacingCombiningMark or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
        && char.GetUnicodeCategory(before) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned);

    /// <summary>Checks that a position can be moved.</summary>
    /// <param name="navigator">The position.</param>
    private static void VerifyMovable(ITextPointer navigator)
    {
        if (navigator.IsFrozen)
        {
            throw new InvalidOperationException("A frozen position cannot be moved.");
        }
    }
}
