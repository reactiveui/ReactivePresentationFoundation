// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/MultiPageTextView.cs.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>
/// The text view of the pages that a document grid shows: it asks the text view of the page view that holds a position or a point, and gives points and
/// rectangles in the coordinates of the grid. A move by lines goes on into the next or the previous page in view. Positions on pages that are not in view
/// are not in the view.
/// </summary>
/// <remarks>
/// WPF's document viewer owns this view and gives it to its text editor; RPF's document viewer has no text editor, so the grid owns the view. The requests
/// to bring a position, a point, a line or a page into view of WPF's text editor (<c>BringPositionIntoViewAsync</c> and the others) are not ported: the grid
/// brings the selection and the caret into view itself.
/// </remarks>
internal sealed class MultiPageTextView : ITextView
{
    /// <summary>The number of page views that a grid usually shows.</summary>
    private const int UsualPageViews = 8;

    /// <summary>The element whose coordinates the points and rectangles are in: the document grid.</summary>
    private readonly UIElement _renderScope;

    /// <summary>The source of the page views.</summary>
    private readonly IDocumentScrollInfo _scrollInfo;

    /// <summary>The text container of the document.</summary>
    private readonly ITextContainer _textContainer;

    /// <summary>The text views of the page views in view, in the order of the page views.</summary>
    private readonly List<DocumentPageTextView> _pageTextViews = [with(capacity: UsualPageViews)];

    /// <summary>Initializes a new instance of the <see cref="MultiPageTextView"/> class.</summary>
    /// <param name="scrollInfo">The document grid, whose page views the view covers.</param>
    /// <param name="renderScope">The element whose coordinates the points and rectangles are in.</param>
    /// <param name="textContainer">The text container of the document.</param>
    internal MultiPageTextView(IDocumentScrollInfo scrollInfo, UIElement renderScope, ITextContainer textContainer)
    {
        _scrollInfo = scrollInfo;
        _renderScope = renderScope;
        _textContainer = textContainer;
        OnPagesUpdatedCore();
    }

    /// <inheritdoc/>
    public event EventHandler? Updated;

    /// <inheritdoc/>
    public UIElement RenderScope => _renderScope;

    /// <inheritdoc/>
    public ITextContainer TextContainer => _textContainer;

    /// <inheritdoc/>
    public bool IsValid
    {
        get
        {
            for (var i = 0; i < _pageTextViews.Count; i++)
            {
                if (!_pageTextViews[i].IsValid)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <inheritdoc/>
    public bool RendersOwnSelection => _pageTextViews.Count > 0 && _pageTextViews[0].RendersOwnSelection;

    /// <inheritdoc/>
    public ReadOnlyCollection<TextSegment> TextSegments
    {
        get
        {
            if (!IsValid)
            {
                return ReadOnlyCollection<TextSegment>.Empty;
            }

            List<TextSegment> textSegments = [with(capacity: _pageTextViews.Count)];
            for (var i = 0; i < _pageTextViews.Count; i++)
            {
                textSegments.AddRange(_pageTextViews[i].TextSegments);
            }

            return new(textSegments);
        }
    }

    /// <summary>Gets the number of page text views, for the tests of the view.</summary>
    internal int PageTextViewCount => _pageTextViews.Count;

    /// <inheritdoc/>
    public ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText)
    {
        VerifyValid();
        return GetTextViewFromPoint(point, false) is { } pageTextView
            ? pageTextView.GetTextPositionFromPoint(TransformToDescendant(pageTextView.RenderScope, point), snapToText)
            : null;
    }

    /// <inheritdoc/>
    public Rect GetRectangleFromTextPosition(ITextPointer position)
    {
        var rect = GetRawRectangleFromTextPosition(position, out var transform);
        return rect == Rect.Empty || transform.Value.IsIdentity ? rect : transform.TransformBounds(rect);
    }

    /// <inheritdoc/>
    public Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        transform = Transform.Identity;
        VerifyValid();
        if (GetTextViewFromPosition(position) is not { } pageTextView)
        {
            return Rect.Empty;
        }

        var rect = pageTextView.GetRawRectangleFromTextPosition(position, out var pageTextViewTransform);
        transform = GetAggregateTransform(pageTextViewTransform, GetTransformToAncestor(pageTextView.RenderScope));
        return rect;
    }

    /// <inheritdoc/>
    public Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        VerifyValid();
        GeometryGroup? group = null;
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            AddPageGeometries(ref group, _pageTextViews[i], startPosition, endPosition);
        }

        return group ?? Geometry.Empty;
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        VerifyValid();
        return GetPositionAtNextLineCore(position, suggestedX, count, out newSuggestedX, out linesMoved);
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        VerifyValid();
        return GetPositionAtNextPageCore(position, suggestedOffset, count, out newSuggestedOffset, out pagesMoved);
    }

    /// <inheritdoc/>
    public bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        VerifyValid();
        return GetTextViewFromPosition(position)?.IsAtCaretUnitBoundary(position) ?? false;
    }

    /// <inheritdoc/>
    public ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        VerifyValid();
        return GetTextViewFromPosition(position)?.GetNextCaretUnitPosition(position, direction) ?? position;
    }

    /// <inheritdoc/>
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        VerifyValid();
        return GetTextViewFromPosition(position)?.GetBackspaceCaretUnitPosition(position) ?? position;
    }

    /// <inheritdoc/>
    public TextSegment GetLineRange(ITextPointer position)
    {
        VerifyValid();
        return GetTextViewFromPosition(position)?.GetLineRange(position) ?? TextSegment.Null;
    }

    /// <inheritdoc/>
    public bool Contains(ITextPointer position)
    {
        VerifyValid();
        return GetTextViewFromPosition(position) is not null;
    }

    /// <inheritdoc/>
    public bool Validate()
    {
        if (!_renderScope.IsMeasureValid || !_renderScope.IsArrangeValid)
        {
            _renderScope.UpdateLayout();
        }

        return IsValid;
    }

    /// <inheritdoc/>
    public bool Validate(Point point) => Validate();

    /// <inheritdoc/>
    public bool Validate(ITextPointer position) => Validate() && Contains(position);

    /// <summary>
    /// Gets the position at a point that lies outside every page in view from the page nearest to it, as <c>BringPointIntoViewAsync</c> of WPF answers once the
    /// viewer brought the point into view; RPF answers at once from the pages in view.
    /// </summary>
    /// <param name="point">The point, in the coordinates of the render scope.</param>
    /// <returns>The position snapped to the text of the nearest page, or null when no page is in view.</returns>
    internal ITextPointer? GetTextPositionFromNearestPage(Point point)
    {
        VerifyValid();
        return GetTextViewFromPoint(point, true) is { } pageTextView
            ? pageTextView.GetTextPositionFromPoint(TransformToDescendant(pageTextView.RenderScope, point), true)
            : null;
    }

    /// <summary>Takes the page views that the grid shows now and raises <see cref="Updated"/>.</summary>
    internal void OnPagesUpdated()
    {
        OnPagesUpdatedCore();
        if (IsValid)
        {
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Raises <see cref="Updated"/> because the pages moved or were scaled.</summary>
    internal void OnPageLayoutChanged()
    {
        if (IsValid)
        {
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Gets the text view of the page view that holds a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text view, or null when no page in view holds the position.</returns>
    internal ITextView? GetPageTextViewFromPosition(ITextPointer position)
    {
        VerifyValid();
        return GetTextViewFromPosition(position);
    }

    /// <summary>Gets the page view that holds a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The page view, or null when no page in view holds the position.</returns>
    internal DocumentPageView? GetPageViewFromPosition(ITextPointer position) => IsValid ? GetTextViewFromPosition(position)?.DocumentPageView : null;

    /// <summary>Multiplies two transforms, and keeps one of them when the other is the identity.</summary>
    /// <param name="first">The transform that is applied first.</param>
    /// <param name="second">The transform that is applied second.</param>
    /// <returns>The product.</returns>
    private static Transform GetAggregateTransform(Transform first, Transform second)
    {
        if (first.Value.IsIdentity)
        {
            return second;
        }

        return second.Value.IsIdentity ? first : new MatrixTransform(first.Value * second.Value);
    }

    /// <summary>Gets the position on the first or the last line of a page that is nearest to a horizontal offset.</summary>
    /// <param name="pageTop">True for the first line, false for the last.</param>
    /// <param name="pageTextView">The text view of the page.</param>
    /// <param name="position">A position on the first or the last line.</param>
    /// <param name="suggestedX">The horizontal offset.</param>
    /// <returns>The position; the given position when the page has one line.</returns>
    private static ITextPointer GetPositionAtPageBoundary(bool pageTop, DocumentPageTextView pageTextView, ITextPointer position, double suggestedX)
    {
        var step = pageTop ? 1 : -1;
        var positionOut = pageTextView.GetPositionAtNextLine(position, suggestedX, step, out var newSuggestedX, out var newLinesMoved);
        return newLinesMoved == step ? pageTextView.GetPositionAtNextLine(positionOut, newSuggestedX, -step, out _, out _) : position;
    }

    /// <summary>Gets the distance from a point to a rectangle.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>The distance, zero when the point is inside.</returns>
    private static double GetProximity(Rect bounds, Point point)
    {
        var horizontal = point.X >= bounds.Left && point.X <= bounds.Right ? 0.0 : Math.Min(Math.Abs(point.X - bounds.Left), Math.Abs(point.X - bounds.Right));
        var vertical = point.Y >= bounds.Top && point.Y <= bounds.Bottom ? 0.0 : Math.Min(Math.Abs(point.Y - bounds.Top), Math.Abs(point.Y - bounds.Bottom));
        return Math.Sqrt((horizontal * horizontal) + (vertical * vertical));
    }

    /// <summary>Throws when the layout of a page in view is not valid, as the text views of WPF do.</summary>
    /// <exception cref="InvalidOperationException">The layout is not valid.</exception>
    private void VerifyValid()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("TextView operation cannot be performed when layout is not valid.");
        }
    }

    /// <summary>Adds the geometry of the part of a range on a page to a group, in the coordinates of the grid.</summary>
    /// <param name="group">The group, which is made for the first geometry.</param>
    /// <param name="pageTextView">The text view of the page.</param>
    /// <param name="startPosition">The start of the range.</param>
    /// <param name="endPosition">The end of the range.</param>
    private void AddPageGeometries(ref GeometryGroup? group, DocumentPageTextView pageTextView, ITextPointer startPosition, ITextPointer endPosition)
    {
        var textSegments = pageTextView.TextSegments;
        for (var segmentIndex = 0; segmentIndex < textSegments.Count; segmentIndex++)
        {
            var textSegment = textSegments[segmentIndex];
            var start = startPosition.CompareTo(textSegment.Start!) > 0 ? startPosition : textSegment.Start!;
            var end = endPosition.CompareTo(textSegment.End!) < 0 ? endPosition : textSegment.End!;
            if (start.CompareTo(end) >= 0)
            {
                continue;
            }

            var pageGeometry = pageTextView.GetTightBoundingGeometryFromTextPositions(start, end);
            if (pageGeometry.IsEmpty())
            {
                continue;
            }

            var target = pageGeometry.IsFrozen ? pageGeometry.Clone() : pageGeometry;
            target.Transform = GetAggregateTransform(target.Transform ?? Transform.Identity, GetTransformToAncestor(pageTextView.RenderScope));
            group ??= new();
            group.Children.Add(target);
        }
    }

    /// <summary>Takes the text views of the page views that the grid shows now.</summary>
    private void OnPagesUpdatedCore()
    {
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            _pageTextViews[i].Updated -= OnPageTextViewUpdated;
        }

        _pageTextViews.Clear();
        if (_scrollInfo.PageViews is not { } pageViews)
        {
            return;
        }

        for (var i = 0; i < pageViews.Count; i++)
        {
            if (((IServiceProvider)pageViews[i]).GetService(typeof(ITextView)) is DocumentPageTextView pageTextView)
            {
                _pageTextViews.Add(pageTextView);
                pageTextView.Updated += OnPageTextViewUpdated;
            }
        }
    }

    /// <summary>Raises <see cref="Updated"/> when the text view of a page changed.</summary>
    /// <param name="sender">The text view of the page.</param>
    /// <param name="e">The event data.</param>
    private void OnPageTextViewUpdated(object? sender, EventArgs e)
    {
        if (IsValid)
        {
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Moves by lines over the pages in view: when the page of the position has no more lines, the move goes on at the top or the bottom of the next or the
    /// previous page in view; coming into a page counts as a line, and a move that ends there keeps the horizontal offset.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <param name="suggestedX">The horizontal offset to keep, in the coordinates of the grid.</param>
    /// <param name="count">The number of lines, negative to move up.</param>
    /// <param name="newSuggestedX">Receives the horizontal offset of the new position.</param>
    /// <param name="linesMoved">Receives the number of lines moved.</param>
    /// <returns>The new position.</returns>
    private ITextPointer GetPositionAtNextLineCore(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        if (GetTextViewFromPosition(position) is not { } pageTextView)
        {
            newSuggestedX = suggestedX;
            linesMoved = 0;
            return position;
        }

        suggestedX = TransformToDescendant(pageTextView.RenderScope, new(suggestedX, 0)).X;
        var positionOut = pageTextView.GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
        var pageNumber = pageTextView.DocumentPageView.PageNumber;
        newSuggestedX = TransformToAncestor(pageTextView.RenderScope, new(newSuggestedX, 0)).X;
        while (count != linesMoved)
        {
            pageNumber += count > linesMoved ? 1 : -1;
            if (GetTextViewFromPageNumber(pageNumber) is not { } nextTextView)
            {
                break;
            }

            positionOut = ContinueOnPage(nextTextView, positionOut, suggestedX, count - linesMoved, ref newSuggestedX, ref linesMoved);
        }

        return positionOut;
    }

    /// <summary>Goes on with a move by lines on the next or the previous page in view: coming into the page counts as a line.</summary>
    /// <param name="nextTextView">The text view of the page.</param>
    /// <param name="positionOut">The position that the move reached so far.</param>
    /// <param name="suggestedX">The horizontal offset to keep, in the coordinates of the page view.</param>
    /// <param name="count">The number of lines left, negative to move up.</param>
    /// <param name="newSuggestedX">The horizontal offset of the new position, in the coordinates of the grid.</param>
    /// <param name="linesMoved">The number of lines moved so far.</param>
    /// <returns>The new position; the given position when the page has no text at its edge.</returns>
    private ITextPointer ContinueOnPage(DocumentPageTextView nextTextView, ITextPointer positionOut, double suggestedX, int count, ref double newSuggestedX, ref int linesMoved)
    {
        var nextPosition = count > 0
            ? nextTextView.GetTextPositionFromPoint(new(suggestedX, 0), true)
            : nextTextView.GetTextPositionFromPoint(new(suggestedX, nextTextView.RenderScope.RenderSize.Height), true);
        if (nextPosition is null)
        {
            return positionOut;
        }

        var remaining = count > 0 ? count - 1 : count + 1;
        linesMoved += count > 0 ? 1 : -1;
        if (remaining == 0)
        {
            positionOut = GetPositionAtPageBoundary(count > 0, nextTextView, nextPosition, suggestedX);
            newSuggestedX = suggestedX;
        }
        else
        {
            positionOut = nextTextView.GetPositionAtNextLine(nextPosition, suggestedX, remaining, out newSuggestedX, out var newLinesMoved);
            linesMoved += newLinesMoved;
        }

        newSuggestedX = TransformToAncestor(nextTextView.RenderScope, new(newSuggestedX, 0)).X;
        return positionOut;
    }

    /// <summary>Moves to the nearest page in view a number of pages away and to the point there that has the offset of the given point on its page.</summary>
    /// <param name="position">The position.</param>
    /// <param name="suggestedOffset">The offset to keep, in the coordinates of the grid.</param>
    /// <param name="count">The number of pages, negative to move up.</param>
    /// <param name="newSuggestedOffset">Receives the offset of the new position.</param>
    /// <param name="pagesMoved">Receives the number of pages moved.</param>
    /// <returns>The new position, or the given position when no page in view is in that direction.</returns>
    private ITextPointer GetPositionAtNextPageCore(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        pagesMoved = 0;
        newSuggestedOffset = suggestedOffset;
        if (count == 0 || GetTextViewFromPosition(position) is not { } pageTextView)
        {
            return position;
        }

        var currentPageNumber = pageTextView.DocumentPageView.PageNumber;
        var newPageTextView = GetTextViewForNextPage(currentPageNumber, count, out var pageNumber);
        if (pageNumber == currentPageNumber || newPageTextView is null)
        {
            return position;
        }

        var point = TransformToDescendant(pageTextView.RenderScope, suggestedOffset);
        if (newPageTextView.GetTextPositionFromPoint(point, true) is not { } positionOut)
        {
            return position;
        }

        var rect = newPageTextView.GetRectangleFromTextPosition(positionOut);
        newSuggestedOffset = TransformToAncestor(pageTextView.RenderScope, new(rect.X, rect.Y));
        pagesMoved = pageNumber - currentPageNumber;
        return positionOut;
    }

    /// <summary>Gets the text view of the page view at a point, or, when asked to snap, of the page view nearest to it.</summary>
    /// <param name="point">The point in the coordinates of the grid.</param>
    /// <param name="snap">Whether a point outside every page view gets the nearest one.</param>
    /// <returns>The text view, or null.</returns>
    private DocumentPageTextView? GetTextViewFromPoint(Point point, bool snap)
    {
        DocumentPageTextView? nearest = null;
        var proximity = double.MaxValue;
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            var scope = _pageTextViews[i].RenderScope;
            var bounds = TransformRectToAncestor(scope, new(scope.RenderSize));
            if (bounds.Contains(point))
            {
                return _pageTextViews[i];
            }

            var distance = snap ? GetProximity(bounds, point) : double.MaxValue;
            if (distance < proximity)
            {
                proximity = distance;
                nearest = _pageTextViews[i];
            }
        }

        return nearest;
    }

    /// <summary>Gets the text view of the page view that holds a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text view, or null when no page in view holds the position.</returns>
    private DocumentPageTextView? GetTextViewFromPosition(ITextPointer position)
    {
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            if (_pageTextViews[i].Contains(position))
            {
                return _pageTextViews[i];
            }
        }

        return null;
    }

    /// <summary>Gets the text view of the page view of a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The text view, or null when the page is not in view.</returns>
    private DocumentPageTextView? GetTextViewFromPageNumber(int pageNumber)
    {
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            if (_pageTextViews[i].DocumentPageView.PageNumber == pageNumber)
            {
                return _pageTextViews[i];
            }
        }

        return null;
    }

    /// <summary>Gets the text view of the page a number of pages away, or of the page in view nearest to it in that direction.</summary>
    /// <param name="pageNumber">The page that the move starts from.</param>
    /// <param name="count">The number of pages, negative to move up.</param>
    /// <param name="newPageNumber">Receives the page that the move reaches; the start page when no page in view is in that direction.</param>
    /// <returns>The text view of the page that the move reaches.</returns>
    private DocumentPageTextView? GetTextViewForNextPage(int pageNumber, int count, out int newPageNumber)
    {
        newPageNumber = pageNumber + count;
        var closestPageNumber = newPageNumber;
        var closestDistance = Math.Abs(count);
        DocumentPageTextView? textView = null;
        for (var i = 0; i < _pageTextViews.Count; i++)
        {
            var currentPageNumber = _pageTextViews[i].DocumentPageView.PageNumber;
            if (currentPageNumber == newPageNumber)
            {
                textView = _pageTextViews[i];
                closestPageNumber = newPageNumber;
                break;
            }

            var inDirection = count > 0 ? currentPageNumber > pageNumber : currentPageNumber < pageNumber;
            var distance = Math.Abs(currentPageNumber - pageNumber);
            if (inDirection && distance < closestDistance)
            {
                closestDistance = distance;
                textView = _pageTextViews[i];
                closestPageNumber = currentPageNumber;
            }
        }

        if (textView is not null)
        {
            newPageNumber = closestPageNumber;
            return textView;
        }

        newPageNumber = pageNumber;
        return GetTextViewFromPageNumber(pageNumber);
    }

    /// <summary>Gets the transform from a page view to the grid.</summary>
    /// <param name="innerScope">The page view.</param>
    /// <returns>The transform.</returns>
    private Transform GetTransformToAncestor(Visual innerScope) => innerScope.TransformToAncestor(_renderScope) as Transform ?? Transform.Identity;

    /// <summary>Transforms a rectangle of a page view to the grid.</summary>
    /// <param name="innerScope">The page view.</param>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The rectangle in the coordinates of the grid.</returns>
    private Rect TransformRectToAncestor(Visual innerScope, Rect rect) => rect == Rect.Empty ? rect : innerScope.TransformToAncestor(_renderScope).TransformBounds(rect);

    /// <summary>Transforms a point of a page view to the grid.</summary>
    /// <param name="innerScope">The page view.</param>
    /// <param name="point">The point.</param>
    /// <returns>The point in the coordinates of the grid.</returns>
    private Point TransformToAncestor(Visual innerScope, Point point) => innerScope.TransformToAncestor(_renderScope).TryTransform(point, out var result) ? result : point;

    /// <summary>Transforms a point of the grid to a page view.</summary>
    /// <param name="innerScope">The page view.</param>
    /// <param name="point">The point.</param>
    /// <returns>The point in the coordinates of the page view.</returns>
    private Point TransformToDescendant(Visual innerScope, Point point) =>
        innerScope.TransformToAncestor(_renderScope).Inverse is { } inverse && inverse.TryTransform(point, out var result) ? result : point;
}
