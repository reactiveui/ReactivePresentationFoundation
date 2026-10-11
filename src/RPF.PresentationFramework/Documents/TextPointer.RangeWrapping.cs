// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Normalizes and lifts inline range boundaries without flattening their content.</summary>
public partial class TextPointer
{
    /// <summary>Wraps an ordered range after normalizing both endpoints to text content.</summary>
    /// <param name="wrapper">The new formatting element.</param>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last position.</param>
    internal static void WrapRange(Span wrapper, TextPointer start, TextPointer end)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        if (!ReferenceEquals(start.Document, end.Document))
        {
            throw new ArgumentException("'start' and 'end' TextPointers are not in the same document.");
        }

        if (start.CompareTo(end) > 0)
        {
            throw new ArgumentException("'start' not expected after 'end'.");
        }

        var document = start.Document;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document.BeginChange();
        try
        {
            start = start.EnsureRangeInsertionPosition();
            end = end.EnsureRangeInsertionPosition();
            if (!ReferenceEquals(start.Paragraph, end.Paragraph))
            {
                throw new ArgumentException("'start' and 'end' TextPointers are not in the same Paragraph.");
            }

            WrapNormalizedRange(wrapper, start, end);
            if (wrapper is Hyperlink)
            {
                ExtractRangeHyperlinks(wrapper);
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            throw;
        }
        finally
        {
            try
            {
                document.EndChange();
            }
            catch (Exception) when (failure is not null)
            {
                failure.Throw();
            }
        }
    }

    /// <summary>Lifts normalized endpoints into a shared sibling range and commits its wrapper.</summary>
    /// <param name="wrapper">The new formatting element.</param>
    /// <param name="start">The normalized first position.</param>
    /// <param name="end">The normalized last position.</param>
    private static void WrapNormalizedRange(Span wrapper, TextPointer start, TextPointer end)
    {
        start.VerifyRangeAncestors();
        end.VerifyRangeAncestors();
        var common = GetRangeCommonAncestor((TextElement)start.Parent, (TextElement)end.Parent);
        while (!ReferenceEquals(start.Parent, common))
        {
            start = start.LiftRangeBoundary();
        }

        while (!ReferenceEquals(end.Parent, common))
        {
            end = end.LiftRangeBoundary();
        }

        if (start.Parent is Run)
        {
            start = start.LiftRangeBoundary();
        }

        if (end.Parent is Run)
        {
            end = end.LiftRangeBoundary();
        }

        var collection = GetEditingInlines((TextElement)start.Parent);
        var index = start.FindEditingIndex(collection);
        var count = end.FindEditingIndex(collection) - index;
        if (count < 0)
        {
            throw new ArgumentException("'start' not expected after 'end'.");
        }

        collection.WrapEditingRange(index, count, wrapper);
    }

    /// <summary>Finds a shared formatting owner before either endpoint is split.</summary>
    /// <param name="first">The first owner.</param>
    /// <param name="second">The second owner.</param>
    /// <returns>The nearest common owner.</returns>
    private static TextElement GetRangeCommonAncestor(TextElement first, TextElement second)
    {
        for (TextElement? ancestor = first; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            for (TextElement? candidate = second; candidate is not null; candidate = candidate.Parent as TextElement)
            {
                if (ReferenceEquals(ancestor, candidate))
                {
                    return ancestor;
                }
            }
        }

        throw new InvalidOperationException("The range has no common inline owner.");
    }

    /// <summary>Extracts contained hyperlink shells after the outer hyperlink has been published.</summary>
    /// <param name="owner">The inline subtree to inspect.</param>
    private static void ExtractRangeHyperlinks(Span owner)
    {
        for (var index = 0; index < owner.Inlines.Count; index++)
        {
            if (owner.Inlines[index] is Hyperlink)
            {
                owner.Inlines.ExtractEditingSpan(index);
                index--;
            }
            else if (owner.Inlines[index] is Span child)
            {
                ExtractRangeHyperlinks(child);
            }
        }
    }

    /// <summary>Tests an equivalent boundary path containing only opening or closing tags.</summary>
    /// <param name="snapshot">The retained topology.</param>
    /// <param name="start">The first symbol.</param>
    /// <param name="end">The exclusive last symbol.</param>
    /// <param name="context">The permitted edge context.</param>
    /// <returns>Whether every intervening symbol has the permitted context.</returns>
    private static bool HasOnlyRangeEdges(TextSymbolSnapshot snapshot, int start, int end, TextPointerContext context)
    {
        for (var offset = start; offset < end; offset++)
        {
            if (snapshot.GetPointerContext(offset, LogicalDirection.Forward) != context)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates only the minimal paragraph and run needed for a normalized text position.</summary>
    /// <returns>A position within a run with the original gravity.</returns>
    private TextPointer EnsureRangeInsertionPosition()
    {
        var (boundaryPosition, direction) = GetNonmergeableRangeBoundary();
        var position = boundaryPosition.GetInsertionPosition(direction);
        if (position.Parent is Run)
        {
            return position;
        }

        var boundary = position.GetEditingBoundary(false);
        if (boundary.Index < boundary.Inlines.Count && boundary.Inlines[boundary.Index] is Run next)
        {
            return next.ContentStart.GetPositionAtOffset(0, LogicalDirection)!;
        }

        if (boundary.Index > 0 && boundary.Inlines[boundary.Index - 1] is Run previous)
        {
            return previous.ContentEnd.GetPositionAtOffset(0, LogicalDirection)!;
        }

        Run run = new();
        boundary.Inlines.Insert(boundary.Index, run);
        return run.ContentStart.GetPositionAtOffset(0, LogicalDirection)!;
    }

    /// <summary>Rejects a nonmergeable ancestor after normalization and paragraph validation.</summary>
    private void VerifyRangeAncestors()
    {
        for (var ancestor = Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            if (TextSymbolSnapshot.IsNonmergeableTextElement(ancestor))
            {
                throw new InvalidOperationException($"Cannot split '{ancestor.GetType().Name}' element at this position.");
            }
        }
    }

    /// <summary>Moves content-edge positions outside semantic inline shells regardless of gravity.</summary>
    /// <returns>The outermost equivalent boundary and its normalization direction.</returns>
    private (TextPointer Position, LogicalDirection Direction) GetNonmergeableRangeBoundary()
    {
        var position = this;
        var direction = LogicalDirection;
        if (GetAdjacentElement(LogicalDirection.Forward) is TextElement next && TextSymbolSnapshot.IsNonmergeableTextElement(next))
        {
            direction = LogicalDirection.Backward;
        }
        else if (GetAdjacentElement(LogicalDirection.Backward) is TextElement previous && TextSymbolSnapshot.IsNonmergeableTextElement(previous))
        {
            direction = LogicalDirection.Forward;
        }

        var snapshot = CurrentSnapshot;
        var offset = SymbolOffset;
        for (var ancestor = Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
        {
            if (!TextSymbolSnapshot.IsNonmergeableTextElement(ancestor))
            {
                continue;
            }

            var edges = snapshot.GetElementOffsets(ancestor);
            if (HasOnlyRangeEdges(snapshot, edges.ContentStart, offset, TextPointerContext.ElementStart))
            {
                position = ancestor.ElementStart.GetPositionAtOffset(0, LogicalDirection)!;
                direction = LogicalDirection.Backward;
            }
            else if (HasOnlyRangeEdges(snapshot, offset, edges.ContentEnd, TextPointerContext.ElementEnd))
            {
                position = ancestor.ElementEnd.GetPositionAtOffset(0, LogicalDirection)!;
                direction = LogicalDirection.Forward;
            }
        }

        return (position, direction);
    }

    /// <summary>Moves an endpoint outside its owner, splitting only an interior boundary.</summary>
    /// <returns>The corresponding boundary in the parent inline scope.</returns>
    private TextPointer LiftRangeBoundary()
    {
        var element = (TextElement)Parent;
        if (GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementStart)
        {
            return element.ElementStart.GetPositionAtOffset(0, LogicalDirection)!;
        }

        if (GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd)
        {
            return element.ElementEnd.GetPositionAtOffset(0, LogicalDirection)!;
        }

        var boundary = element is Run run
            ? SplitEditingRun(run, false)
            : SplitEditingSpan((Span)element, FindEditingIndex(((Span)element).Inlines));
        var pointer = boundary.Index < boundary.Inlines.Count
            ? boundary.Inlines[boundary.Index].ElementStart
            : boundary.Owner.ContentEnd;
        return pointer.GetPositionAtOffset(0, LogicalDirection)!;
    }
}
