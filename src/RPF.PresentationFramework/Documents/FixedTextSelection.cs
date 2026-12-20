// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSelection.cs and TextRangeBase.cs.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// The selection of the text of a fixed document or fixed document sequence, as WPF's <c>TextSelection</c> keeps it for the read-only editor of a document
/// viewer: the anchor that stays where it is and the moving position that the commands and the mouse extend, the word and paragraph selections of a double
/// and triple click, and the caret at the moving position. The text container holds the selection, as WPF's <c>ITextContainer.TextSelection</c> does, and
/// draws the selected range as highlights, as the selection highlight layer of WPF does.
/// </summary>
/// <remarks>
/// The caret is the state that WPF's <c>CaretElement</c> draws: its position and rectangle, and whether it shows. The editor of a document viewer is read only
/// and its <c>IsReadOnlyCaretVisible</c> is false, so WPF never shows the caret of a viewer; RPF keeps the state and draws no caret adorner.
/// </remarks>
/// <param name="container">The text container whose text is selected.</param>
internal sealed class FixedTextSelection(FixedTextContainer container)
{
    /// <summary>Whether the editor of the selection is read only, which the editor of a document viewer always is.</summary>
    private readonly bool _isReadOnly = true;

    /// <summary>Whether a read-only editor shows its caret; the document viewer, unlike a text box, has no such setting.</summary>
    private readonly bool _isReadOnlyCaretVisible;

    /// <summary>Gets the position that stays where it is when the selection is extended, or null when nothing was selected.</summary>
    internal ITextPointer? AnchorPosition { get; private set; }

    /// <summary>Gets the position that moves when the selection is extended, or null when nothing was selected.</summary>
    internal ITextPointer? MovingPosition { get; private set; }

    /// <summary>Gets a value indicating whether no text is selected: the selection is a caret, or there is none.</summary>
    internal bool IsEmpty => container.Selection is null;

    /// <summary>
    /// Gets a value indicating whether the caret shows, as <c>UpdateCaretStateWorker</c> of WPF decides: the selection is empty and the editor can be typed
    /// into, or shows its caret when read only.
    /// </summary>
    internal bool IsCaretVisible => MovingPosition is not null && IsEmpty && (!_isReadOnly || _isReadOnlyCaretVisible);

    /// <summary>
    /// Gets the position where the caret is, as <c>IdentifyCaretPosition</c> of WPF finds it: the moving position, moved back inside the content when a
    /// selection was extended past the end of a line or of the last paragraph, and turned forward at the start of a paragraph.
    /// </summary>
    internal ITextPointer? CaretPosition => MovingPosition is { } moving ? IdentifyCaretPosition(moving, IsEmpty) : null;

    /// <summary>Gets the rectangle of the caret in the coordinates of the render scope of a text view, as <c>CalculateCaretRectangle</c> of WPF does.</summary>
    /// <param name="textView">The text view of the viewer.</param>
    /// <returns>The rectangle, with no width; empty when there is no caret or the view does not show its position.</returns>
    internal Rect GetCaretRectangle(ITextView textView)
    {
        ArgumentNullException.ThrowIfNull(textView);
        if (CaretPosition is not { } caretPosition || !textView.IsValid || !textView.Contains(caretPosition))
        {
            return Rect.Empty;
        }

        var caretRectangle = textView.GetRawRectangleFromTextPosition(caretPosition, out var caretTransform);
        if (caretRectangle.IsEmpty)
        {
            return Rect.Empty;
        }

        caretRectangle.Width = 0;
        return caretTransform.Value.IsIdentity ? caretRectangle : caretTransform.TransformBounds(caretRectangle);
    }

    /// <summary>Selects the text between an anchor and a moving position.</summary>
    /// <param name="anchor">The position that stays where it is when the selection is extended.</param>
    /// <param name="moving">The position that moves; it may lie before the anchor.</param>
    /// <param name="includesFlowEnd">Whether the selection reaches the end of the flow of the document, which then holds the leftover hyperlinks of the pages.</param>
    internal void Select(ITextPointer anchor, ITextPointer moving, bool includesFlowEnd)
    {
        container.VerifyOwned(anchor);
        container.VerifyOwned(moving);
        AnchorPosition = anchor.GetFrozenPointer(anchor.LogicalDirection);
        MovingPosition = moving.GetFrozenPointer(moving.LogicalDirection);
        container.SetSelection(new FixedTextRange(anchor, moving) { IncludesFlowEnd = includesFlowEnd });
    }

    /// <summary>Puts the caret at a position, which empties the selection, as <c>SetCaretToPosition</c> of WPF does.</summary>
    /// <param name="caretPosition">The position.</param>
    internal void SetCaretToPosition(ITextPointer caretPosition) => Select(caretPosition, caretPosition, false);

    /// <summary>Moves the moving position and keeps the anchor, as <c>ExtendToPosition</c> of WPF does; an empty selection takes the position as its anchor too.</summary>
    /// <param name="position">The new moving position.</param>
    /// <param name="includesFlowEnd">Whether the selection reaches the end of the flow of the document.</param>
    internal void ExtendToPosition(ITextPointer position, bool includesFlowEnd) => Select(AnchorPosition ?? position, position, includesFlowEnd);

    /// <summary>Selects the word around a position, with the white space that follows it, as <c>TextRangeBase.SelectWord</c> of WPF does.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The selected word, or null when the position has no word and the caret was put at it.</returns>
    internal FixedTextRange? SelectWord(ITextPointer position)
    {
        if (FixedTextContainer.GetWordRange(position) is { } word)
        {
            Select(word.Start, word.End, false);
            return word;
        }

        SetCaretToPosition(position);
        return null;
    }

    /// <summary>Selects the paragraph around a position, as <c>TextRangeBase.SelectParagraph</c> of WPF does.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The selected paragraph, or null when the position has none and the caret was put at it.</returns>
    internal FixedTextRange? SelectParagraph(ITextPointer position)
    {
        if (FixedTextContainer.GetParagraphRange(position) is { } paragraph)
        {
            Select(paragraph.Start, paragraph.End, false);
            return paragraph;
        }

        SetCaretToPosition(position);
        return null;
    }

    /// <summary>Clears the selection and forgets its anchor and moving position.</summary>
    internal void Clear()
    {
        AnchorPosition = null;
        MovingPosition = null;
        container.SetSelection(null);
    }

    /// <summary>Moves the moving position to where the caret is drawn.</summary>
    /// <param name="caretPosition">The moving position.</param>
    /// <param name="isEmpty">Whether the selection is empty.</param>
    /// <returns>The position of the caret.</returns>
    private static ITextPointer IdentifyCaretPosition(ITextPointer caretPosition, bool isEmpty)
    {
        if (!isEmpty && (IsBackwardAfterElementStart(caretPosition) || IsAfterLastParagraph(caretPosition)))
        {
            // The selection was extended past the end of a line or past the last paragraph, so the caret goes back inside the content.
            caretPosition = caretPosition.CreatePointer();
            _ = caretPosition.MoveToNextInsertionPosition(LogicalDirection.Backward);
            caretPosition.SetLogicalDirection(LogicalDirection.Forward);
        }

        if (IsBackwardAfterElementStart(caretPosition)
            && (caretPosition.GetNextInsertionPosition(LogicalDirection.Backward) is null || TextPointerBase.IsNextToAnyBreak(caretPosition, LogicalDirection.Backward)))
        {
            // At the start of a paragraph the caret looks forward, at the first character of the paragraph.
            caretPosition = caretPosition.CreatePointer();
            caretPosition.SetLogicalDirection(LogicalDirection.Forward);
        }

        return caretPosition;
    }

    /// <summary>Gets whether a position looks back and an element starts just before it.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when the position has backward gravity and follows the start of an element.</returns>
    private static bool IsBackwardAfterElementStart(ITextPointer position) =>
        position.LogicalDirection == LogicalDirection.Backward && position.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementStart;

    /// <summary>Gets whether a position follows the last paragraph of the container, as <c>TextPointerBase.IsAfterLastParagraph</c> of WPF checks it.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when nothing follows the position and a block ends before it.</returns>
    private static bool IsAfterLastParagraph(ITextPointer position) =>
        position.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.None
        && position.GetPointerContext(LogicalDirection.Backward) == TextPointerContext.ElementEnd
        && !typeof(Inline).IsAssignableFrom(position.GetElementType(LogicalDirection.Backward));
}
