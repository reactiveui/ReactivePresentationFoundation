// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Documents;

/// <content>
/// Moves of positions by character, line and document, and the range of a page; word and paragraph units are over positions (see Places). A move by character
/// steps to the next insertion position and a move to an edge of the document goes to the insertion position next to the start or the end of the container, as
/// WPF's text editor moves the selection, so neither reads more than the pages it passes. A move by line asks the text view of the container, as WPF's editor
/// asks its view: the line start and end are the ends of <see cref="ITextView.GetLineRange"/>, and the line above or below is
/// <see cref="ITextView.GetPositionAtNextLine"/> at the horizontal position of the caret. These moves keep no state; the editor of a viewer
/// (<see cref="FixedTextEditor"/>) keeps the horizontal position over a series of line moves.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>Gets the line of a position at insertion positions, as <c>GetNormalizedLineRange</c> of WPF's text editor gives it.</summary>
    /// <param name="textView">The view that answers the line.</param>
    /// <param name="position">The position.</param>
    /// <param name="start">Receives the start of the line.</param>
    /// <param name="end">Receives the end of the line, which is not before its start.</param>
    /// <returns>True when the view has a line at the position.</returns>
    internal static bool TryGetNormalizedLineRange(ITextView textView, ITextPointer position, [NotNullWhen(true)] out ITextPointer? start, [NotNullWhen(true)] out ITextPointer? end)
    {
        var line = textView.GetLineRange(position);
        if (line.Start is not { } lineStart || line.End is not { } lineEnd)
        {
            start = null;
            end = null;
            return false;
        }

        start = lineStart.IsAtInsertionPosition ? lineStart : lineStart.GetInsertionPosition(LogicalDirection.Forward);
        var normalizedEnd = lineEnd.IsAtInsertionPosition ? lineEnd : lineEnd.GetInsertionPosition(LogicalDirection.Backward);
        end = start.CompareTo(normalizedEnd) <= 0 ? normalizedEnd : start;
        return true;
    }

    /// <summary>
    /// Gets the position as the editor of WPF takes it for a move by line: a position that is not at an insertion position, such as the end of the container,
    /// goes to the insertion position in its direction (<c>GetMovingPositionInner</c> for the positions of a fixed document).
    /// </summary>
    /// <param name="position">The position.</param>
    /// <returns>The position inside its line.</returns>
    internal static ITextPointer GetPositionInner(ITextPointer position) =>
        position.IsAtInsertionPosition ? position : position.GetInsertionPosition(position.LogicalDirection);

    /// <summary>Gets the position that a move by character, line or document leads to.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move, which is not a move by word or paragraph.</param>
    /// <returns>The frozen position; null for a move by line in a document without text.</returns>
    internal ITextPointer? MoveByLayout(ITextPointer from, FixedTextMovement movement) => movement switch
    {
        FixedTextMovement.NextCharacter => MoveByCharacter(from, LogicalDirection.Forward),
        FixedTextMovement.PreviousCharacter => MoveByCharacter(from, LogicalDirection.Backward),
        FixedTextMovement.DocumentStart => GetTextEdge(from, LogicalDirection.Backward),
        FixedTextMovement.DocumentEnd => GetTextEdge(from, LogicalDirection.Forward),
        _ => MoveByLayoutLine(from, movement),
    };

    /// <summary>Gets the range of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The range from the start of the first run to the end of the last run, or null when the page has no text.</returns>
    internal FixedTextSpan? GetPageSpan(int page)
    {
        var runs = GetRuns(page);
        return runs.Count == 0 ? null : new FixedTextSpan(new(page, 0, 0), new(page, runs.Count - 1, runs[^1].Text.Length));
    }

    /// <summary>Moves a position to the next insertion position in a direction, which is one caret unit away as the glyph runs of the page say.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="direction">The direction to move in.</param>
    /// <returns>The frozen position, which clings to the text after it, or to the text before it at the end of a run; the position itself at an edge of the text.</returns>
    private static ITextPointer MoveByCharacter(ITextPointer from, LogicalDirection direction)
    {
        var pointer = from.CreatePointer();
        if (!TextPointerBase.MoveToNextInsertionPosition(pointer, direction))
        {
            return from.GetFrozenPointer(from.LogicalDirection);
        }

        var gravity = pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text ? LogicalDirection.Forward : LogicalDirection.Backward;
        return pointer.GetFrozenPointer(gravity);
    }

    /// <summary>Gets the insertion position next to the start or the end of the container of a position.</summary>
    /// <param name="from">A position of the container.</param>
    /// <param name="direction">Backward for the start of the text, forward for its end.</param>
    /// <returns>The frozen position, which clings into the text.</returns>
    private static ITextPointer GetTextEdge(ITextPointer from, LogicalDirection direction)
    {
        var container = from.TextContainer;
        var inward = direction == LogicalDirection.Forward ? LogicalDirection.Backward : LogicalDirection.Forward;
        var edge = (direction == LogicalDirection.Forward ? container.End : container.Start).CreatePointer();
        _ = edge.MoveToInsertionPosition(inward);
        return edge.GetFrozenPointer(inward);
    }

    /// <summary>Gets the start or the end of the line of a position, as the ends of the normalized line range of the view.</summary>
    /// <param name="textView">The view.</param>
    /// <param name="position">The position inside its line.</param>
    /// <param name="atEnd">Whether the end of the line is wanted.</param>
    /// <returns>The frozen start, which clings forward, or the frozen end, which clings backward; null when the view has no line there.</returns>
    private static ITextPointer? GetLineEdge(ITextView textView, ITextPointer position, bool atEnd)
    {
        if (!TryGetNormalizedLineRange(textView, position, out var start, out var end))
        {
            return null;
        }

        return atEnd ? end.GetFrozenPointer(LogicalDirection.Backward) : start.GetFrozenPointer(LogicalDirection.Forward);
    }

    /// <summary>Gets the position that a move by line leads to, as the text view of the container gives it.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move.</param>
    /// <returns>The frozen position; the edge of the text when there is no line above or below; null when the document has no text.</returns>
    private ITextPointer? MoveByLayoutLine(ITextPointer from, FixedTextMovement movement)
    {
        var textView = TextView;
        var inner = GetPositionInner(from);
        if (movement is FixedTextMovement.LineStart or FixedTextMovement.LineEnd)
        {
            return GetLineEdge(textView, inner, movement == FixedTextMovement.LineEnd);
        }

        if (movement is not (FixedTextMovement.NextLine or FixedTextMovement.PreviousLine))
        {
            throw new ArgumentOutOfRangeException(nameof(movement), movement, "Words and paragraphs are moved over the positions of the text.");
        }

        var count = movement == FixedTextMovement.NextLine ? 1 : -1;
        var suggestedX = textView.GetRectangleFromTextPosition(inner).X;
        var moved = textView.GetPositionAtNextLine(inner, suggestedX, count, out _, out var linesMoved);
        if (linesMoved != 0)
        {
            return moved.GetFrozenPointer(moved.LogicalDirection);
        }

        // Only a move that found no line asks whether the document has text, which reads the pages from the first one on until it finds text.
        return HasText() ? GetTextEdge(from, count > 0 ? LogicalDirection.Forward : LogicalDirection.Backward) : null;
    }
}
