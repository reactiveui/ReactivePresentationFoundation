// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorSelection.cs.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>
/// The parts of WPF's text editor that a viewer of a read-only fixed document uses, composed into the viewer: the selection commands that move the moving end of
/// the selection (<c>TextEditorSelection</c>), the selection by the mouse (<c>TextEditorMouse</c>) and the copy (<c>TextEditorCopyPaste</c>). The anchor and the
/// moving position of the selection are kept by the text container of the document, which draws them as highlights, as the selection highlight layer of WPF does
/// for the selection of its editor. The editor keeps what WPF's editor keeps between commands: the horizontal position that consecutive line moves return to
/// (the suggested X) and the position that a line move past the first or the last line comes back to.
/// </summary>
/// <param name="viewer">The viewer that the editor serves.</param>
internal sealed partial class FixedTextEditor(DocumentViewer viewer)
{
    /// <summary>The share of the font size that the end of a paragraph is wide, as the caret of WPF draws it (<c>CaretElement.c_endOfParaMagicMultiplier</c>).</summary>
    private const double EndOfParagraphMultiplier = 0.5;

    /// <summary>The horizontal position that a line move goes to, or NaN when the next line move takes it from the moving position.</summary>
    private double _suggestedX = double.NaN;

    /// <summary>The moving position before a line move that found no line, which the next line move in the other direction returns to.</summary>
    private ITextPointer? _nextLineAdvanceMovingPosition;

    /// <summary>Whether <see cref="_nextLineAdvanceMovingPosition"/> was kept by a move up, which a move down returns from.</summary>
    private bool _isNextLineAdvanceMovingPositionAtDocumentHead;

    /// <summary>The moving position that the last line move left, which tells whether the selection changed since then by other means.</summary>
    private ITextPointer? _lastLineMovePosition;

    /// <summary>Moves the moving end of the selection, and keeps the anchor, as the selection commands of WPF's editor do.</summary>
    /// <param name="movement">The move.</param>
    internal void ExtendSelection(FixedTextMovement movement)
    {
        if (viewer.FixedText is not { } container || (container.TextSelection.AnchorPosition ?? container.GetStart()) is not { } anchor)
        {
            return;
        }

        var moving = container.TextSelection.MovingPosition ?? anchor;
        if (!ReferenceEquals(moving, _lastLineMovePosition))
        {
            ClearSuggestedX();
        }

        if (movement == FixedTextMovement.NextLine)
        {
            SelectDownByLine(container, anchor, moving);
            return;
        }

        if (movement == FixedTextMovement.PreviousLine)
        {
            SelectUpByLine(container, anchor, moving);
            return;
        }

        if (movement == FixedTextMovement.LineEnd)
        {
            ClearSuggestedX();
            SelectToLineEnd(container, anchor, moving);
            return;
        }

        // Every other move forgets the column, as the commands of WPF's editor other than the line moves do; the line start and end are the ends of the
        // normalized line range of the view.
        ClearSuggestedX();
        if (container.Move(moving, movement) is { } next)
        {
            ExtendSelectionAndBringIntoView(container, anchor, next, movement == FixedTextMovement.DocumentEnd);
        }
    }

    /// <summary>Forgets the horizontal position of the line moves and the position that a line move comes back to, as <c>_ClearSuggestedX</c> of WPF does.</summary>
    internal void ClearSuggestedX()
    {
        _suggestedX = double.NaN;
        _nextLineAdvanceMovingPosition = null;
        _lastLineMovePosition = null;
    }

    /// <summary>Gets the start of the line of a position, as <c>GetPositionAtLineStart</c> of WPF's editor does.</summary>
    /// <param name="textView">The view.</param>
    /// <param name="position">The position.</param>
    /// <returns>The start; the position itself when the view has no line there.</returns>
    private static ITextPointer GetPositionAtLineStart(ITextView textView, ITextPointer position)
    {
        var line = textView.GetLineRange(position);
        return line.Start ?? position;
    }

    /// <summary>Gets the end of the line of a position, as <c>GetPositionAtLineEnd</c> of WPF's editor does.</summary>
    /// <param name="textView">The view.</param>
    /// <param name="position">The position.</param>
    /// <returns>The end; the position itself when the view has no line there.</returns>
    private static ITextPointer GetPositionAtLineEnd(ITextView textView, ITextPointer position)
    {
        var line = textView.GetLineRange(position);
        return line.End ?? position;
    }

    /// <summary>Gets the flow direction of the paragraph of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The flow direction; left to right when the position has none.</returns>
    private static FlowDirection GetScopingParagraphFlowDirection(ITextPointer position) =>
        position.GetValue(FrameworkElement.FlowDirectionProperty) is FlowDirection direction ? direction : FlowDirection.LeftToRight;

    /// <summary>Gets the horizontal position of a position in the coordinates of its page.</summary>
    /// <param name="textView">The view.</param>
    /// <param name="position">The position.</param>
    /// <returns>The left edge of the rectangle of the position.</returns>
    private static double GetAbsoluteXOffset(ITextView textView, ITextPointer position) => textView.GetRectangleFromTextPosition(position).X;

    /// <summary>Gets where Shift+End moves the selection: the end of the line, or past the break after it when the anchor is at the start of its line or paragraph.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="textView">The view of the text.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="lineEnd">The end of the line of the moving position.</param>
    /// <returns>The new moving position.</returns>
    private static ITextPointer GetLineEndDestination(FixedTextContainer container, ITextView textView, ITextPointer anchor, ITextPointer lineEnd)
    {
        if (TextPointerBase.IsNextToPlainLineBreak(lineEnd, LogicalDirection.Forward) || TextPointerBase.IsNextToRichLineBreak(lineEnd, LogicalDirection.Forward))
        {
            // The line break comes along when the anchor is at the start of its line.
            return FixedTextContainer.TryGetNormalizedLineRange(textView, anchor, out var anchorLineStart, out _) && anchorLineStart.CompareTo(anchor) == 0
                ? lineEnd.GetNextInsertionPosition(LogicalDirection.Forward) ?? lineEnd
                : lineEnd;
        }

        // The paragraph break comes along when the anchor is at the start of its paragraph; at the end of the container the selection takes the position after
        // the last paragraph.
        return TextPointerBase.IsNextToParagraphBreak(lineEnd, LogicalDirection.Forward) && TextPointerBase.IsNextToParagraphBreak(anchor, LogicalDirection.Backward)
            ? lineEnd.GetNextInsertionPosition(LogicalDirection.Forward) ?? ((ITextContainer)container).End
            : lineEnd;
    }

    /// <summary>
    /// Gets the horizontal position that a line move goes to, as <c>GetSuggestedX</c> of WPF's editor: the position kept by the line move before, or the position
    /// of the moving position, plus the width of the end of the paragraph when the moving position lies after it.
    /// </summary>
    /// <param name="textView">The view.</param>
    /// <param name="moving">The moving position.</param>
    /// <param name="inner">Receives the moving position inside its line.</param>
    /// <returns>The horizontal position.</returns>
    private double GetSuggestedX(ITextView textView, ITextPointer moving, out ITextPointer inner)
    {
        inner = FixedTextContainer.GetPositionInner(moving);
        if (!double.IsNaN(_suggestedX))
        {
            return _suggestedX;
        }

        _suggestedX = GetAbsoluteXOffset(textView, inner);
        if (moving.CompareTo(inner) > 0 && inner.GetValue(TextElement.FontSizeProperty) is double fontSize)
        {
            var breakWidth = fontSize * EndOfParagraphMultiplier;
            _suggestedX += GetScopingParagraphFlowDirection(inner) != viewer.FlowDirection ? -breakWidth : breakWidth;
        }

        return _suggestedX;
    }

    /// <summary>
    /// Extends the selection to the end of the line of the moving position, as <c>OnSelectToLineEnd</c> of WPF's editor does: a selection whose end lies past
    /// the line does not move, and the move takes the break after the line along when the anchor is at the start of its line (a line break) or of its
    /// paragraph (a paragraph break).
    /// </summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="moving">The moving position.</param>
    private void SelectToLineEnd(FixedTextContainer container, ITextPointer anchor, ITextPointer moving)
    {
        var textView = container.TextView;
        if (!FixedTextContainer.TryGetNormalizedLineRange(textView, FixedTextContainer.GetPositionInner(moving), out _, out var lineEnd))
        {
            return;
        }

        // The selection end is on the other side of a line break, so it does not move.
        var selectionEnd = anchor.CompareTo(moving) <= 0 ? moving : anchor;
        if (lineEnd.CompareTo(selectionEnd) < 0)
        {
            return;
        }

        var destination = GetLineEndDestination(container, textView, anchor, lineEnd).GetFrozenPointer(LogicalDirection.Backward);
        ExtendSelectionAndBringIntoView(container, anchor, destination, destination.CompareTo(((ITextContainer)container).End) == 0);
        ClearSuggestedX();
    }

    /// <summary>Extends the selection one line down, as <c>OnSelectDownByLine</c> of WPF's editor does over a view that crosses the pages.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="moving">The moving position.</param>
    private void SelectDownByLine(FixedTextContainer container, ITextPointer anchor, ITextPointer moving)
    {
        var textView = container.TextView;
        var suggestedX = GetSuggestedX(textView, moving, out var original);
        if (_nextLineAdvanceMovingPosition is { } back && _isNextLineAdvanceMovingPositionAtDocumentHead)
        {
            _nextLineAdvanceMovingPosition = null;
            ExtendSelectionAndBringIntoView(container, anchor, back, false);
            _lastLineMovePosition = container.TextSelection.MovingPosition;
            return;
        }

        var next = textView.GetPositionAtNextLine(original, suggestedX, 1, out var newSuggestedX, out var linesMoved);
        if (linesMoved != 0)
        {
            _suggestedX = newSuggestedX;
        }

        AdjustMovingPositionForSelectDownByLine(container, textView, anchor, next, original, newSuggestedX);
        _lastLineMovePosition = container.TextSelection.MovingPosition;
    }

    /// <summary>Moves the moving position to the line below, or to the end of its line when there is none, as WPF's editor does.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="textView">The view.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="next">The position on the line below.</param>
    /// <param name="original">The moving position before the move.</param>
    /// <param name="suggestedX">The horizontal position of the move.</param>
    private void AdjustMovingPositionForSelectDownByLine(FixedTextContainer container, ITextView textView, ITextPointer anchor, ITextPointer next, ITextPointer original, double suggestedX)
    {
        var compared = next.CompareTo(original);
        if (compared > 0 || (compared == 0 && next.LogicalDirection != original.LogicalDirection))
        {
            ExtendSelectionAndBringIntoView(container, anchor, GetPositionOverBreak(container, textView, next, suggestedX), false);
            return;
        }

        if (_nextLineAdvanceMovingPosition is null)
        {
            _nextLineAdvanceMovingPosition = original;
            _isNextLineAdvanceMovingPositionAtDocumentHead = false;
        }

        var lineEnd = GetPositionAtLineEnd(textView, original);
        ExtendSelectionAndBringIntoView(container, anchor, lineEnd.GetNextInsertionPosition(LogicalDirection.Forward) is null ? ((ITextContainer)container).End : lineEnd, false);
    }

    /// <summary>Gets the position past the break after a position on the line below when the column of the move lies further on, so the selection holds the break.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="textView">The view.</param>
    /// <param name="next">The position on the line below.</param>
    /// <param name="suggestedX">The horizontal position of the move.</param>
    /// <returns>The position past the break; the position itself when no break follows it or the column is not further on.</returns>
    private ITextPointer GetPositionOverBreak(FixedTextContainer container, ITextView textView, ITextPointer next, double suggestedX)
    {
        if (!TextPointerBase.IsNextToAnyBreak(next, LogicalDirection.Forward) && next.GetNextInsertionPosition(LogicalDirection.Forward) is not null)
        {
            return next;
        }

        var x = GetAbsoluteXOffset(textView, next);
        var sameDirection = GetScopingParagraphFlowDirection(next) == viewer.FlowDirection;
        if ((sameDirection && x >= suggestedX) || (!sameDirection && x <= suggestedX))
        {
            return next;
        }

        var beyond = next.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward) ?? ((ITextContainer)container).End;
        return beyond.GetFrozenPointer(LogicalDirection.Backward);
    }

    /// <summary>Extends the selection one line up, as <c>OnSelectUpByLine</c> of WPF's editor does over a view that crosses the pages.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="moving">The moving position.</param>
    private void SelectUpByLine(FixedTextContainer container, ITextPointer anchor, ITextPointer moving)
    {
        var textView = container.TextView;
        var suggestedX = GetSuggestedX(textView, moving, out var original);
        if (_nextLineAdvanceMovingPosition is { } back && !_isNextLineAdvanceMovingPositionAtDocumentHead)
        {
            _nextLineAdvanceMovingPosition = null;
            ExtendSelectionAndBringIntoView(container, anchor, back, false);
            _lastLineMovePosition = container.TextSelection.MovingPosition;
            return;
        }

        var next = textView.GetPositionAtNextLine(original, suggestedX, -1, out var newSuggestedX, out var linesMoved);
        if (linesMoved != 0)
        {
            _suggestedX = newSuggestedX;
        }

        var compared = next.CompareTo(original);
        if (compared < 0 || (compared == 0 && next.LogicalDirection != original.LogicalDirection))
        {
            ExtendSelectionAndBringIntoView(container, anchor, next, false);
        }
        else
        {
            if (_nextLineAdvanceMovingPosition is null)
            {
                _nextLineAdvanceMovingPosition = original;
                _isNextLineAdvanceMovingPositionAtDocumentHead = true;
            }

            ExtendSelectionAndBringIntoView(container, anchor, GetPositionAtLineStart(textView, original), false);
        }

        _lastLineMovePosition = container.TextSelection.MovingPosition;
    }

    /// <summary>Moves the moving end of the selection to a position and brings it into view, as <c>ExtendSelectionAndBringIntoView</c> of WPF's editor does.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="anchor">The anchor of the selection.</param>
    /// <param name="position">The new moving position.</param>
    /// <param name="includesFlowEnd">Whether the selection reaches the end of the flow of the document.</param>
    private void ExtendSelectionAndBringIntoView(FixedTextContainer container, ITextPointer anchor, ITextPointer position, bool includesFlowEnd)
    {
        container.Select(anchor, position, includesFlowEnd);
        viewer.BringFixedPositionIntoView(container, position);
    }
}
