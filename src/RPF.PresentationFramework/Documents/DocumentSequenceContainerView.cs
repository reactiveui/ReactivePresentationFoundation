// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// The view that the text container of a document sequence has when no host set another: it asks the view of the container of the document that a
/// position is in, as the multi page text view of WPF asks the view of the page. The members that take a point have no page to look at and are not supported.
/// </summary>
/// <param name="container">The container of the sequence.</param>
internal sealed class DocumentSequenceContainerView(DocumentSequenceTextContainer container) : ITextView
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
            var references = container.Sequence.References;
            for (var index = 0; index < references.Count; index++)
            {
                AddSegmentsOf(segments, references[index]);
            }

            return new(segments);
        }
    }

    /// <inheritdoc/>
    public ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText) =>
        throw new NotSupportedException("A point has no page in the view of the whole container; ask the view of a page.");

    /// <inheritdoc/>
    public Rect GetRectangleFromTextPosition(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        return GetView(tp) is { } view ? view.GetRectangleFromTextPosition(tp.ChildPointer) : Rect.Empty;
    }

    /// <inheritdoc/>
    public Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        var tp = container.VerifyPosition(position);
        if (GetView(tp) is { } view)
        {
            return view.GetRawRectangleFromTextPosition(tp.ChildPointer, out transform);
        }

        transform = Transform.Identity;
        return Rect.Empty;
    }

    /// <inheritdoc/>
    public Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        var start = container.VerifyPosition(startPosition);
        var end = container.VerifyPosition(endPosition);
        if (GetView(start) is not { } view)
        {
            return new PathGeometry();
        }

        var childEnd = ReferenceEquals(start.ChildBlock, end.ChildBlock) ? end.ChildPointer : start.ChildBlock.End;
        return view.GetTightBoundingGeometryFromTextPositions(start.ChildPointer, childEnd);
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        var tp = container.VerifyPosition(position);
        if (GetView(tp) is not { } view)
        {
            newSuggestedX = suggestedX;
            linesMoved = 0;
            return position;
        }

        ITextPointer result = DocumentSequenceTextPointer.FromChild(tp.ChildBlock, view.GetPositionAtNextLine(tp.ChildPointer, suggestedX, count, out newSuggestedX, out linesMoved));

        // A move that reached the edge of a document goes on in the documents next to it, as a move over the pages of the document viewer does.
        var block = tp.ChildBlock;
        while (linesMoved != count)
        {
            var forward = count > linesMoved;
            block = forward ? block.NextBlock : block.PreviousBlock;
            if (block is null)
            {
                break;
            }

            if (block.ChildContainer.TextView is FixedTextContainerView childView
                && childView.EnterAtLine(forward, suggestedX, count - linesMoved, out var x, out var moved) is { } entered)
            {
                result = DocumentSequenceTextPointer.FromChild(block, entered);
                newSuggestedX = x;
                linesMoved += moved;
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        newSuggestedOffset = suggestedOffset;
        pagesMoved = 0;
        return position;
    }

    /// <inheritdoc/>
    public bool IsAtCaretUnitBoundary(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        return GetView(tp) is { } view && view.IsAtCaretUnitBoundary(tp.ChildPointer);
    }

    /// <inheritdoc/>
    public ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        var tp = container.VerifyPosition(position);
        return DocumentSequenceTextContainer.GetCaretUnitPosition(tp, GetView(tp), direction, false);
    }

    /// <inheritdoc/>
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        return DocumentSequenceTextContainer.GetCaretUnitPosition(tp, GetView(tp), LogicalDirection.Backward, true);
    }

    /// <inheritdoc/>
    public TextSegment GetLineRange(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        if (GetView(tp) is not { } view)
        {
            return TextSegment.Null;
        }

        var line = view.GetLineRange(tp.ChildPointer);
        return line.IsNull ? TextSegment.Null : new(new DocumentSequenceTextPointer(tp.ChildBlock, line.Start!), new DocumentSequenceTextPointer(tp.ChildBlock, line.End!), true);
    }

    /// <inheritdoc/>
    public bool Contains(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        return GetView(tp) is { } view && view.Contains(tp.ChildPointer);
    }

    /// <inheritdoc/>
    public bool Validate() => true;

    /// <inheritdoc/>
    public bool Validate(Point point) => true;

    /// <inheritdoc/>
    public bool Validate(ITextPointer position) => true;

    /// <summary>Gets the whole text of the page that a position is on.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range from the start to the end of the page; null when the document of the position has no pages.</returns>
    internal TextSegment GetPageSegment(ITextPointer position)
    {
        var tp = container.VerifyPosition(position);
        return GetView(tp) is FixedTextContainerView view && view.GetPageSegment(tp.ChildPointer) is { IsNull: false } page
            ? new(new DocumentSequenceTextPointer(tp.ChildBlock, page.Start!), new DocumentSequenceTextPointer(tp.ChildBlock, page.End!), true)
            : TextSegment.Null;
    }

    /// <summary>Gets the view of the container of the document that a position is in.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The view; null when the document has no text container.</returns>
    private static ITextView? GetView(DocumentSequenceTextPointer position) => position.ChildBlock.ChildContainer.TextView;

    /// <summary>Adds the ranges that the view of a document shows, as positions of the sequence.</summary>
    /// <param name="segments">The ranges that were found so far.</param>
    /// <param name="reference">The reference to the document.</param>
    private void AddSegmentsOf(List<TextSegment> segments, DocumentReference reference)
    {
        if (container.FindChildBlock(reference) is not { } block || block.ChildContainer.TextView?.TextSegments is not { } childSegments)
        {
            return;
        }

        for (var index = 0; index < childSegments.Count; index++)
        {
            segments.Add(new(new DocumentSequenceTextPointer(block, childSegments[index].Start!), new DocumentSequenceTextPointer(block, childSegments[index].End!), true));
        }
    }
}
