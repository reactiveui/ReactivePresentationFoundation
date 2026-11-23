// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorSelection.cs.
using System.Windows.Input;

namespace System.Windows.Documents;

/// <summary>Moves the caret and extends the selection by the units of the movement commands.</summary>
internal static partial class TextEditorCommands
{
    /// <summary>Names the unit that a movement command moves by.</summary>
    private enum Unit
    {
        /// <summary>One text element.</summary>
        Character,

        /// <summary>One word.</summary>
        Word,

        /// <summary>One line.</summary>
        Line,

        /// <summary>One paragraph.</summary>
        Paragraph,

        /// <summary>One viewport.</summary>
        Page,

        /// <summary>The start or end of the line.</summary>
        LineEdge,

        /// <summary>The start or end of the text.</summary>
        Document,
    }

    /// <summary>Moves the caret.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="move">The movement.</param>
    private static void Run(ITextEditSurface surface, Move move)
    {
        surface.BreakUndoUnit();
        var forward = IsForward(surface, move);
        if (move.Unit == Unit.Character)
        {
            surface.MoveByCharacter(forward, move.Extend);
        }
        else if (move.Unit == Unit.Word)
        {
            MoveByWord(surface, forward, move.Extend);
        }
        else if (move.Unit == Unit.Paragraph)
        {
            MoveByParagraph(surface, forward, move.Extend);
        }
        else
        {
            RunPositional(surface, move, forward);
        }
    }

    /// <summary>Moves by lines or pages, or to the edge of the line or the text.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="move">The movement.</param>
    /// <param name="forward">Whether the movement goes towards the end of the text.</param>
    private static void RunPositional(ITextEditSurface surface, Move move, bool forward)
    {
        if (move.Unit == Unit.Line)
        {
            MoveByLines(surface, Step(forward), move.Extend);
        }
        else if (move.Unit == Unit.Page)
        {
            MoveByPage(surface, forward, move.Extend);
        }
        else if (move.Unit == Unit.LineEdge)
        {
            surface.MoveToLineEdge(forward, move.Extend);
        }
        else
        {
            surface.MoveCaret(forward ? surface.Text.Length : 0, move.Extend);
        }
    }

    /// <summary>Gets whether a movement goes towards the end of the text, which a horizontal movement in right-to-left text does the other way round.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="move">The movement.</param>
    /// <returns>Whether the movement goes forward.</returns>
    private static bool IsForward(ITextEditSurface surface, Move move) => move.Mirrors && surface.IsRightToLeft ? !move.Forward : move.Forward;

    /// <summary>Gets the signed distance of one step.</summary>
    /// <param name="forward">Whether the step goes forward.</param>
    /// <returns>One for a step forward, otherwise minus one.</returns>
    private static int Step(bool forward) => forward ? 1 : -1;

    /// <summary>Collapses a selection that a movement without extension leaves, to the end it moves away from.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="forward">Whether the movement goes towards the end of the text.</param>
    /// <param name="extend">Whether the movement extends the selection.</param>
    private static void CollapseBeforeMove(ITextEditSurface surface, bool forward, bool extend)
    {
        if (extend || surface.Anchor == surface.Caret)
        {
            return;
        }

        var edge = forward ? Math.Max(surface.Anchor, surface.Caret) : Math.Min(surface.Anchor, surface.Caret);
        surface.MoveCaret(edge, false);
    }

    /// <summary>Moves by lines, after a selection collapsed to the end that the movement leaves.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="lines">The number of lines, negative upwards.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    private static void MoveByLines(ITextEditSurface surface, int lines, bool extend)
    {
        CollapseBeforeMove(surface, lines > 0, extend);
        surface.MoveByLines(lines, extend);
    }

    /// <summary>Scrolls the viewport by a page and moves the caret by the lines of a page, or to the edge of the text when it cannot move that far.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="forward">Whether to move down, otherwise up.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    private static void MoveByPage(ITextEditSurface surface, bool forward, bool extend)
    {
        CollapseBeforeMove(surface, forward, extend);
        if (surface.TryMoveByPage(forward, extend))
        {
            return;
        }

        surface.ScrollByPage(forward);
        var before = surface.Caret;
        surface.MoveByLines(Step(forward) * surface.PageLineCount, extend);
        if (surface.Caret != before)
        {
            return;
        }

        surface.MoveCaret(forward ? surface.Text.Length : 0, extend);
    }

    /// <summary>Moves to the next word boundary, or ends at a boundary that the selection already has.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="forward">Whether to move towards the end of the text.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    private static void MoveByWord(ITextEditSurface surface, bool forward, bool extend)
    {
        var text = surface.Text;
        var start = Math.Min(surface.Anchor, surface.Caret);
        var end = Math.Max(surface.Anchor, surface.Caret);
        if (extend)
        {
            surface.MoveCaret(TextEditorWordBreaker.NextCommandBoundary(text, surface.Caret, forward), true);
            return;
        }

        var edge = forward ? end : start;
        var collapses = start != end && TextEditorWordBreaker.IsAtWordBoundary(text, edge);
        surface.MoveCaret(collapses ? edge : TextEditorWordBreaker.NextCommandBoundary(text, edge, forward), false);
    }

    /// <summary>Moves to the start of the next paragraph, or to the start of the paragraph of the caret or the one before.</summary>
    /// <param name="surface">The editing surface.</param>
    /// <param name="forward">Whether to move towards the end of the text.</param>
    /// <param name="extend">Whether the selection is extended.</param>
    private static void MoveByParagraph(ITextEditSurface surface, bool forward, bool extend)
    {
        CollapseBeforeMove(surface, forward, extend);
        var text = surface.Text;
        var caret = surface.Caret;
        int target;
        if (forward)
        {
            var next = TextEditorWordBreaker.NextParagraphStart(text, caret);
            target = next >= 0 ? next : TextEditorWordBreaker.ParagraphEnd(text, caret);
        }
        else
        {
            var start = TextEditorWordBreaker.ParagraphStart(text, caret);
            target = caret > start || start == 0 ? start : TextEditorWordBreaker.PreviousParagraphStart(text, start);
        }

        surface.MoveCaret(target, extend);
    }

    /// <summary>Describes one movement of the caret.</summary>
    /// <param name="Unit">The unit moved by.</param>
    /// <param name="Forward">Whether the movement goes towards the end of the text.</param>
    /// <param name="Extend">Whether the movement extends the selection.</param>
    /// <param name="Mirrors">Whether the direction is a horizontal one, which a right-to-left text mirrors.</param>
    private readonly record struct Move(Unit Unit, bool Forward, bool Extend, bool Mirrors);

    /// <summary>Runs one movement for a command.</summary>
    private sealed class MoveHandler
    {
        /// <summary>Stores the movement.</summary>
        private readonly Move _move;

        /// <summary>Initializes a new instance of the <see cref="MoveHandler"/> class.</summary>
        /// <param name="move">The movement.</param>
        internal MoveHandler(Move move) => _move = move;

        /// <summary>Moves the caret of a text control.</summary>
        /// <param name="sender">The text control.</param>
        /// <param name="e">The command data.</param>
        internal void OnExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            if (SurfaceOf(sender) is not { IsEnabled: true } surface)
            {
                return;
            }

            Run(surface, _move);
        }
    }
}
