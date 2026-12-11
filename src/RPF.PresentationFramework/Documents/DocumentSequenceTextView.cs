// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentSequenceTextView.cs.
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// The text view of one page of a document sequence: it asks the text view of the page of the child document and gives the answers as positions of the
/// text container of the sequence.
/// </summary>
/// <param name="docPage">The page of the sequence.</param>
internal sealed class DocumentSequenceTextView(FixedDocumentSequenceDocumentPage docPage) : ITextView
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
    public UIElement? RenderScope
    {
        get
        {
            DependencyObject? visual = docPage.Visual;
            while (visual is not null and not UIElement)
            {
                visual = VisualTreeHelper.GetParent(visual);
            }

            return visual as UIElement;
        }
    }

    /// <inheritdoc/>
    public ITextContainer TextContainer => Container;

    /// <inheritdoc/>
    public bool IsValid => ChildTextView?.IsValid ?? true;

    /// <inheritdoc/>
    public bool RendersOwnSelection => true;

    /// <inheritdoc/>
    public ReadOnlyCollection<TextSegment> TextSegments => field ??= new(MapTextSegments());

    /// <summary>Gets the text container of the sequence.</summary>
    private DocumentSequenceTextContainer Container => docPage.FixedDocumentSequence.TextContainer;

    /// <summary>Gets the text view of the page of the child document; null when the child page has none.</summary>
    private ITextView? ChildTextView => field ??= (docPage.ChildDocumentPage as IServiceProvider)?.GetService(typeof(ITextView)) as ITextView;

    /// <summary>Gets the block of the child document in the list of the container.</summary>
    private ChildDocumentBlock? ChildBlock => field ??= ChildTextView is { } view ? Container.FindChildBlock(view.TextContainer) : null;

    /// <inheritdoc/>
    public ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText)
    {
        return ChildTextView?.GetTextPositionFromPoint(point, snapToText) is { } child && ChildBlock is { } block
            ? DocumentSequenceTextPointer.FromChild(block, child)
            : null;
    }

    /// <inheritdoc/>
    public Rect GetRectangleFromTextPosition(ITextPointer position)
    {
        var tp = Container.VerifyPosition(position);
        return ChildTextView is { } view && ReferenceEquals(view.TextContainer, tp.ChildBlock.ChildContainer)
            ? view.GetRectangleFromTextPosition(tp.ChildPointer.CreatePointer(position.LogicalDirection))
            : Rect.Empty;
    }

    /// <inheritdoc/>
    public Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        transform = Transform.Identity;
        var tp = Container.VerifyPosition(position);
        return ChildTextView is { } view && ReferenceEquals(view.TextContainer, tp.ChildBlock.ChildContainer)
            ? view.GetRawRectangleFromTextPosition(tp.ChildPointer.CreatePointer(position.LogicalDirection), out transform)
            : Rect.Empty;
    }

    /// <inheritdoc/>
    public Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        var start = Container.VerifyPosition(startPosition);
        var end = Container.VerifyPosition(endPosition);
        return ChildTextView is { } view ? view.GetTightBoundingGeometryFromTextPositions(start.ChildPointer, end.ChildPointer) : new PathGeometry();
    }

    /// <inheritdoc/>
    public ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        newSuggestedX = suggestedX;
        linesMoved = count;
        var tp = Container.VerifyPosition(position);
        if (ChildTextView is not { } view || !ReferenceEquals(view.TextContainer, tp.ChildBlock.ChildContainer) || ChildBlock is not { } block)
        {
            return position;
        }

        var child = view.GetPositionAtNextLine(tp.ChildPointer.CreatePointer(position.LogicalDirection), suggestedX, count, out newSuggestedX, out linesMoved);
        return DocumentSequenceTextPointer.FromChild(block, child);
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
        var tp = Container.VerifyPosition(position);
        return ChildTextView!.IsAtCaretUnitBoundary(tp.ChildPointer);
    }

    /// <inheritdoc/>
    public ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        var tp = Container.VerifyPosition(position);
        var child = ChildTextView!.GetNextCaretUnitPosition(tp.ChildPointer, direction);
        return DocumentSequenceTextPointer.FromChild(tp.ChildBlock, child);
    }

    /// <inheritdoc/>
    public ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position)
    {
        var tp = Container.VerifyPosition(position);
        return ChildTextView!.GetBackspaceCaretUnitPosition(tp.ChildPointer);
    }

    /// <inheritdoc/>
    public TextSegment GetLineRange(ITextPointer position)
    {
        var tp = Container.VerifyPosition(position);
        if (ChildTextView is not { } view || !ReferenceEquals(view.TextContainer, tp.ChildBlock.ChildContainer) || ChildBlock is not { } block)
        {
            return TextSegment.Null;
        }

        var line = view.GetLineRange(tp.ChildPointer.CreatePointer(position.LogicalDirection));
        return line.IsNull ? TextSegment.Null : new(new DocumentSequenceTextPointer(block, line.Start!), new DocumentSequenceTextPointer(block, line.End!), true);
    }

    /// <inheritdoc/>
    public bool Contains(ITextPointer position)
    {
        var tp = Container.VerifyPosition(position);
        return ChildTextView is { } view && ReferenceEquals(view.TextContainer, tp.ChildBlock.ChildContainer) && view.Contains(tp.ChildPointer.CreatePointer(position.LogicalDirection));
    }

    /// <inheritdoc/>
    public bool Validate()
    {
        _ = ChildTextView?.Validate();
        return IsValid;
    }

    /// <inheritdoc/>
    public bool Validate(Point point)
    {
        _ = ChildTextView?.Validate(point);
        return IsValid;
    }

    /// <inheritdoc/>
    public bool Validate(ITextPointer position) => Validate();

    /// <summary>Maps the ranges of the view of the child page to positions of the sequence.</summary>
    /// <returns>The ranges.</returns>
    private TextSegment[] MapTextSegments()
    {
        if (ChildTextView?.TextSegments is not { } childSegments)
        {
            return [];
        }

        var segments = new TextSegment[childSegments.Count];
        for (var index = 0; index < segments.Length; index++)
        {
            var start = Container.MapChildPositionToParent(childSegments[index].Start!);
            var end = Container.MapChildPositionToParent(childSegments[index].End!);
            segments[index] = new(start!, end!, true);
        }

        return segments;
    }
}
