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
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved) =>
        ((ITextView)GetView(position)).GetPositionAtNextLine(position, suggestedX, count, out newSuggestedX, out linesMoved);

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
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position) => throw new NotSupportedException("The fixed text view has no backspace caret unit.");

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

    /// <summary>Gets the view of the page that a position is on.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The view; the view of the first or last page for a position outside the pages.</returns>
    private FixedTextView GetView(ITextPointer position)
    {
        var page = container.GetPageNumber(container.VerifyPosition(position));
        return container.GetTextView(Math.Clamp(page, 0, Math.Max(0, container.PageCount - 1)));
    }
}
