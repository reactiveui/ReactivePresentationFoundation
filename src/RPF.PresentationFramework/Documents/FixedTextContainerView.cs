// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextView.cs.
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// The view that a fixed text container has when no host set another: it asks the view of the page that a position is on, as the multi page text view of
/// WPF asks the view of the page of the document viewer. The members that take a point have no page to look at and are not supported.
/// </summary>
/// <param name="container">The container.</param>
internal sealed class FixedTextContainerView(FixedTextContainer container) : ITextView
{
    /// <inheritdoc/>
    public event EventHandler? Updated
    {
        add
        {
        }

        remove
        {
        }
    }

    /// <inheritdoc/>
    public UIElement? RenderScope => null;

    /// <inheritdoc/>
    public ITextContainer TextContainer => container;

    /// <inheritdoc/>
    public bool IsValid => true;

    /// <inheritdoc/>
    public bool RendersOwnSelection => true;

    /// <inheritdoc/>
    public ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            List<TextSegment> segments = [];
            for (var index = 0; index < container.PageCount; index++)
            {
                segments.AddRange(((ITextView)container.GetTextView(index)).TextSegments);
            }

            return new(segments);
        }
    }

    /// <inheritdoc/>
    public ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText) =>
        throw new NotSupportedException("A point has no page in the view of the whole container; ask the view of a page.");

    /// <inheritdoc/>
    public Rect GetRectangleFromTextPosition(ITextPointer position) => ((ITextView)GetView(position)).GetRectangleFromTextPosition(position);

    /// <inheritdoc/>
    public Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform) => ((ITextView)GetView(position)).GetRawRectangleFromTextPosition(position, out transform);

    /// <inheritdoc/>
    public Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        var view = (ITextView)GetView(startPosition);
        var page = container.GetPageNumber(startPosition);
        ITextPointer end = container.GetPageNumber(endPosition) > page ? container.GetTextView(page).End : endPosition;
        return view.GetTightBoundingGeometryFromTextPositions(startPosition, end);
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        var view = GetView(position);
        var result = ((ITextView)view).GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
        return ContinueOnNextPages(view.Page, result, suggestedX, count, ref newSuggestedX, ref linesMoved) ?? result;
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        newSuggestedOffset = suggestedOffset;
        pagesMoved = 0;
        return position;
    }

    /// <inheritdoc/>
    public bool IsAtCaretUnitBoundary(ITextPointer position) => ((ITextView)GetView(position)).IsAtCaretUnitBoundary(position);

    /// <inheritdoc/>
    public ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction) => ((ITextView)GetView(position)).GetNextCaretUnitPosition(position, direction);

    /// <inheritdoc/>
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position) => ((ITextView)GetView(position)).GetBackspaceCaretUnitPosition(position);

    /// <inheritdoc/>
    public TextSegment GetLineRange(ITextPointer position) => ((ITextView)GetView(position)).GetLineRange(position);

    /// <inheritdoc/>
    public bool Contains(ITextPointer position) => ((ITextView)GetView(position)).Contains(position);

    /// <inheritdoc/>
    public bool Validate() => true;

    /// <inheritdoc/>
    public bool Validate(Point point) => true;

    /// <inheritdoc/>
    public bool Validate(ITextPointer position) => true;

    /// <summary>Gets the whole text of the page that a position is on.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range from the start to the end of the page; null when the container has no pages.</returns>
    internal TextSegment GetPageSegment(ITextPointer position)
    {
        if (container.PageCount == 0)
        {
            return TextSegment.Null;
        }

        var view = GetView(position);
        return new(view.Start, view.End, true);
    }

    /// <summary>Moves by lines from the first or the last page of the container on, for a move that comes from the document before or after it.</summary>
    /// <param name="forward">True to come in at the first page and move down; false to come in at the last page and move up.</param>
    /// <param name="suggestedX">The horizontal offset to keep.</param>
    /// <param name="count">The number of lines still to move, negative to move up; coming in counts as one.</param>
    /// <param name="newSuggestedX">Receives the horizontal offset of the new position.</param>
    /// <param name="linesMoved">Receives the number of lines moved, negative when moving up.</param>
    /// <returns>The new position; null when no page of the container has text.</returns>
    internal ITextPointer? EnterAtLine(bool forward, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        newSuggestedX = suggestedX;
        linesMoved = 0;
        return ContinueOnNextPages(forward ? -1 : container.PageCount, null, suggestedX, count, ref newSuggestedX, ref linesMoved);
    }

    /// <summary>Gets the first or the last insertion position of a page.</summary>
    /// <param name="view">The view of the page.</param>
    /// <param name="forward">True for the first position, false for the last.</param>
    /// <returns>The position; null when the page has no insertion position.</returns>
    private static FixedTextPointer? GetPageEdge(FixedTextView view, bool forward)
    {
        var direction = forward ? LogicalDirection.Forward : LogicalDirection.Backward;
        var edge = new FixedTextPointer(true, direction, (forward ? view.Start : view.End).FlowPosition.Clone());
        _ = ((ITextPointer)edge).MoveToInsertionPosition(direction);
        return ((ITextView)view).Contains(edge) ? edge : null;
    }

    /// <summary>Gets the position nearest to a horizontal offset on the first or the last line of a page.</summary>
    /// <param name="view">The view of the page.</param>
    /// <param name="pageTop">True for the first line, false for the last.</param>
    /// <param name="position">The first or the last insertion position of the page.</param>
    /// <param name="suggestedX">The horizontal offset.</param>
    /// <returns>The position; the edge position itself when the page has one line.</returns>
    private static ITextPointer GetPositionAtPageBoundary(ITextView view, bool pageTop, ITextPointer position, double suggestedX)
    {
        var step = pageTop ? 1 : -1;
        var moved = view.GetPositionAtNextLine(position, suggestedX, step, out var newSuggestedX, out var linesMoved);
        return linesMoved == step ? view.GetPositionAtNextLine(moved, newSuggestedX, -step, out _, out _) : position;
    }

    /// <summary>
    /// Moves on to the next or the previous pages when a move by lines reached the edge of a page before it moved over all the lines, as the multi page text
    /// view of WPF does: coming into a page counts as a line, and a move that ends on the first or the last line of that page keeps the horizontal offset.
    /// </summary>
    /// <param name="page">The page the move reached the edge of.</param>
    /// <param name="result">The position the move reached.</param>
    /// <param name="suggestedX">The horizontal offset to keep.</param>
    /// <param name="count">The number of lines to move, negative to move up.</param>
    /// <param name="newSuggestedX">The horizontal offset of the position the move reached; receives that of the new position.</param>
    /// <param name="linesMoved">The number of lines moved so far; receives the number moved in all.</param>
    /// <returns>The new position; the position the move reached when no further page has text.</returns>
    private ITextPointer? ContinueOnNextPages(int page, ITextPointer? result, double suggestedX, int count, ref double newSuggestedX, ref int linesMoved)
    {
        while (linesMoved != count)
        {
            var forward = count > linesMoved;
            page += forward ? 1 : -1;
            if (page < 0 || page >= container.PageCount)
            {
                break;
            }

            var view = container.GetTextView(page);
            if (GetPageEdge(view, forward) is not { } edge)
            {
                continue;
            }

            linesMoved += forward ? 1 : -1;
            if (linesMoved == count)
            {
                result = GetPositionAtPageBoundary((ITextView)view, forward, edge, suggestedX);
                newSuggestedX = suggestedX;
            }
            else
            {
                result = ((ITextView)view).GetPositionAtNextLine(edge, suggestedX, count - linesMoved, out newSuggestedX, out var moved);
                linesMoved += moved;
            }
        }

        return result;
    }

    /// <summary>Gets the view of the page that a position is on.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The view; the view of the first or last page for a position outside the pages.</returns>
    private FixedTextView GetView(ITextPointer position)
    {
        var page = container.GetPageNumber(container.VerifyPosition(position));
        return container.GetTextView(Math.Clamp(page, 0, Math.Max(0, container.PageCount - 1)));
    }
}
