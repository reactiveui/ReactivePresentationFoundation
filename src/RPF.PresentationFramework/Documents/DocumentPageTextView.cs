// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentPageTextView.cs.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>
/// The text view of a page view: it asks the text view of the page that the page view shows, and gives points and rectangles in the coordinates of the page
/// view, which scales the page. A page view that shows no page has no text.
/// </summary>
internal sealed class DocumentPageTextView : ITextView
{
    /// <summary>The page view.</summary>
    private readonly DocumentPageView _owner;

    /// <summary>The text container of the document.</summary>
    private readonly ITextContainer _textContainer;

    /// <summary>The page that the page view shows, or null while it shows none.</summary>
    private DocumentPage? _page;

    /// <summary>The text view of the page, or null when the page has none.</summary>
    private ITextView? _pageTextView;

    /// <summary>Initializes a new instance of the <see cref="DocumentPageTextView"/> class.</summary>
    /// <param name="owner">The page view.</param>
    /// <param name="textContainer">The text container of the document.</param>
    internal DocumentPageTextView(DocumentPageView owner, ITextContainer textContainer)
    {
        _owner = owner;
        _textContainer = textContainer;
        AttachPage();
    }

    /// <inheritdoc/>
    public event EventHandler? Updated;

    /// <inheritdoc/>
    public UIElement RenderScope => _owner;

    /// <inheritdoc/>
    public ITextContainer TextContainer => _textContainer;

    /// <inheritdoc/>
    public bool IsValid => _owner.IsMeasureValid && _owner.IsArrangeValid && _page is not null && (IsPageMissing || _pageTextView is { IsValid: true });

    /// <inheritdoc/>
    public bool RendersOwnSelection => _pageTextView?.RendersOwnSelection ?? false;

    /// <inheritdoc/>
    public ReadOnlyCollection<TextSegment> TextSegments => !IsValid || IsPageMissing ? ReadOnlyCollection<TextSegment>.Empty : _pageTextView!.TextSegments;

    /// <summary>Gets the page view.</summary>
    internal DocumentPageView DocumentPageView => _owner;

    /// <summary>Gets a value indicating whether the page view shows the missing page.</summary>
    private bool IsPageMissing => _page == DocumentPage.Missing || _pageTextView is null;

    /// <inheritdoc/>
    public ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText)
    {
        VerifyValid();
        return IsPageMissing ? null : _pageTextView!.GetTextPositionFromPoint(TransformToDescendant(point), snapToText);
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
        if (IsPageMissing)
        {
            return Rect.Empty;
        }

        var rect = _pageTextView!.GetRawRectangleFromTextPosition(position, out var pageTextViewTransform);
        transform = GetAggregateTransform(pageTextViewTransform, GetTransformToAncestor());
        return rect;
    }

    /// <inheritdoc/>
    public Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        VerifyValid();
        if (IsPageMissing)
        {
            return Geometry.Empty;
        }

        var geometry = _pageTextView!.GetTightBoundingGeometryFromTextPositions(startPosition, endPosition);
        return AddTransform(geometry, GetTransformToAncestor());
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        VerifyValid();
        if (IsPageMissing)
        {
            newSuggestedX = suggestedX;
            linesMoved = 0;
            return position;
        }

        suggestedX = TransformToDescendant(new(suggestedX, 0)).X;
        var positionOut = _pageTextView!.GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);
        newSuggestedX = TransformToAncestor(new(newSuggestedX, 0)).X;
        return positionOut;
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        // A page view is not a scrolling element, so a move by pages stays on the page, as in WPF.
        newSuggestedOffset = suggestedOffset;
        pagesMoved = 0;
        if (count != 0)
        {
            VerifyValid();
        }

        return position;
    }

    /// <inheritdoc/>
    public bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        VerifyValid();
        return !IsPageMissing && _pageTextView!.IsAtCaretUnitBoundary(position);
    }

    /// <inheritdoc/>
    public ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        VerifyValid();
        return IsPageMissing ? position : _pageTextView!.GetNextCaretUnitPosition(position, direction);
    }

    /// <inheritdoc/>
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        VerifyValid();
        return IsPageMissing ? position : _pageTextView!.GetBackspaceCaretUnitPosition(position);
    }

    /// <inheritdoc/>
    public TextSegment GetLineRange(ITextPointer position)
    {
        VerifyValid();
        return IsPageMissing ? TextSegment.Null : _pageTextView!.GetLineRange(position);
    }

    /// <inheritdoc/>
    public bool Contains(ITextPointer position)
    {
        VerifyValid();
        return !IsPageMissing && ReferenceEquals(position.TextContainer, _pageTextView!.TextContainer) && _pageTextView.Contains(position);
    }

    /// <inheritdoc/>
    public bool Validate()
    {
        if (!_owner.IsMeasureValid || !_owner.IsArrangeValid)
        {
            _owner.UpdateLayout();
        }

        return _pageTextView is not null && _pageTextView.Validate();
    }

    /// <inheritdoc/>
    public bool Validate(Point point) => Validate();

    /// <inheritdoc/>
    public bool Validate(ITextPointer position) => Validate() && IsValid && Contains(position);

    /// <summary>Takes the page that the page view shows now and raises <see cref="Updated"/>.</summary>
    internal void OnPageConnected()
    {
        AttachPage();
        if (IsValid)
        {
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Forgets the page that the page view no longer shows.</summary>
    internal void OnPageDisconnected()
    {
        if (_pageTextView is not null)
        {
            _pageTextView.Updated -= OnPageTextViewUpdated;
        }

        _pageTextView = null;
        _page = null;
    }

    /// <summary>Raises <see cref="Updated"/> because the page view scales the page in another way.</summary>
    internal void OnTransformChanged()
    {
        if (IsValid)
        {
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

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

    /// <summary>Gives a geometry a transform in addition to the one that it has.</summary>
    /// <param name="geometry">The geometry, which is changed when it is not frozen.</param>
    /// <param name="transform">The transform.</param>
    /// <returns>The geometry with the transform.</returns>
    private static Geometry AddTransform(Geometry geometry, Transform transform)
    {
        if (transform.Value.IsIdentity)
        {
            return geometry;
        }

        var target = geometry.IsFrozen ? geometry.Clone() : geometry;
        target.Transform = GetAggregateTransform(target.Transform ?? Transform.Identity, transform);
        return target;
    }

    /// <summary>Throws when the layout of the page view is not valid, as the text views of WPF do.</summary>
    /// <exception cref="InvalidOperationException">The layout is not valid.</exception>
    private void VerifyValid()
    {
        if (!IsValid)
        {
            throw new InvalidOperationException("TextView operation cannot be performed when layout is not valid.");
        }
    }

    /// <summary>Takes the page that the page view shows and listens to its text view.</summary>
    private void AttachPage()
    {
        OnPageDisconnected();
        _page = _owner.DocumentPageInternal;
        _pageTextView = (_page as IServiceProvider)?.GetService(typeof(ITextView)) as ITextView;
        if (_pageTextView is not null)
        {
            _pageTextView.Updated += OnPageTextViewUpdated;
        }
    }

    /// <summary>Raises <see cref="Updated"/> when the text view of the page changed.</summary>
    /// <param name="sender">The text view of the page.</param>
    /// <param name="e">The event data.</param>
    private void OnPageTextViewUpdated(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, _pageTextView))
        {
            Updated?.Invoke(this, e);
        }
    }

    /// <summary>Gets the transform from the visual of the page to the page view.</summary>
    /// <returns>The transform.</returns>
    private Transform GetTransformToAncestor() =>
        _page?.Visual is { } visual && visual.TransformToAncestor(_owner) is Transform transform ? transform : Transform.Identity;

    /// <summary>Transforms a point of the visual of the page to the page view.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The point in the coordinates of the page view.</returns>
    private Point TransformToAncestor(Point point) =>
        _page?.Visual is { } visual && visual.TransformToAncestor(_owner).TryTransform(point, out var result) ? result : point;

    /// <summary>Transforms a point of the page view to the visual of the page.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The point in the coordinates of the visual of the page.</returns>
    private Point TransformToDescendant(Point point) =>
        _page?.Visual is { } visual && visual.TransformToAncestor(_owner).Inverse is { } inverse && inverse.TryTransform(point, out var result) ? result : point;
}
