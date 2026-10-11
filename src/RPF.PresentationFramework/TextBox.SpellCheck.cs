// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.Presentation.Spelling;

namespace System.Windows.Controls;

/// <summary>Spell-check surface of the plain text box.</summary>
public partial class TextBox
{
    /// <summary>The distance between the squiggle and the bottom of its line.</summary>
    private const double SquiggleInset = 1;

    /// <inheritdoc/>
    internal override string SpellText => EditingText;

    /// <inheritdoc/>
    internal override (int Start, int Length) SpellSelection => (SelectionStart, SelectionLength);

    /// <summary>Gets the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>The error when the character is part of a misspelled word, otherwise null; always null while spell checking is disabled or the language has no dictionary.</returns>
    public SpellingError? GetSpellingError(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return SpellSession is { } session && session.GetErrorAt(charIndex) is { } span ? new SpellingError(this, session, span) : null;
    }

    /// <summary>Gets the length of the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>The length of the misspelled word that contains the character, or zero.</returns>
    public int GetSpellingErrorLength(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return SpellSession?.GetErrorAt(charIndex)?.Length ?? 0;
    }

    /// <summary>Gets the start of the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>The index of the first character of the misspelled word that contains the character, or -1.</returns>
    public int GetSpellingErrorStart(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return SpellSession?.GetErrorAt(charIndex)?.Start ?? -1;
    }

    /// <summary>Gets the index of the next spelling error from a character index.</summary>
    /// <param name="charIndex">The zero-based character index to search from.</param>
    /// <param name="direction">The direction to search in. Forward includes the error that contains the character; backward does not include an error that starts at it.</param>
    /// <returns>The index of the first character of the next misspelled word, or -1 when there is none.</returns>
    public int GetNextSpellingErrorCharacterIndex(int charIndex, LogicalDirection direction)
    {
        ValidateSpellingIndex(charIndex);
        return EditingText.Length == 0 ? -1 : SpellSession?.GetNextErrorStart(charIndex, direction) ?? -1;
    }

    /// <inheritdoc/>
    internal override void ReplaceSpellText(int start, int length, string replacement)
    {
        Select(start, length);
        ReplaceSelection(replacement, false);
    }

    /// <inheritdoc/>
    internal override void RefreshSpellDecorations() => InvalidateContent();

    /// <summary>Draws the squiggles under the misspelled words of one visual line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="visualLine">The visual line.</param>
    /// <param name="line">The text of the line.</param>
    /// <param name="x">The left edge of the text.</param>
    /// <param name="y">The top edge of the line.</param>
    private void DrawSpellingErrors(DrawingContext drawingContext, TextBoxVisualLine visualLine, ReadOnlySpan<char> line, double x, double y)
    {
        if (SpellSession is not { } session)
        {
            return;
        }

        foreach (var error in session.CurrentErrors)
        {
            var start = Math.Clamp(error.Start - visualLine.Start, 0, line.Length);
            var end = Math.Clamp(error.End - visualLine.Start, 0, line.Length);
            if (end > start)
            {
                SpellingSquiggle.Draw(drawingContext, x + WidthOf(line[..start]), x + WidthOf(line[..end]), y + LineHeight - SquiggleInset);
            }
        }
    }

    /// <summary>Draws spelling marks over the visual segments of a bidirectional or justified line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="runs">The positioned runs in logical order.</param>
    /// <param name="originX">The horizontal text origin.</param>
    /// <param name="y">The top of the line.</param>
    private void DrawPlacedSpellingErrors(DrawingContext drawingContext, List<TextBoxRun> runs, double originX, double y)
    {
        if (SpellSession is not { } session)
        {
            return;
        }

        foreach (var error in session.CurrentErrors)
        {
            foreach (var run in runs)
            {
                var start = Math.Max(error.Start, run.Start);
                var end = Math.Min(error.End, run.End);
                if (end <= start)
                {
                    continue;
                }

                var first = GetRunCaretX(runs, start);
                var last = end == run.End ? GetRunTrailingX(run) : GetRunCaretX(runs, end);
                SpellingSquiggle.Draw(drawingContext, originX + Math.Min(first, last), originX + Math.Max(first, last), y + LineHeight - SquiggleInset);
            }
        }
    }

    /// <summary>Checks that a character index lies within the text.</summary>
    /// <param name="charIndex">The index to check.</param>
    private void ValidateSpellingIndex(int charIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, EditingText.Length);
    }
}
