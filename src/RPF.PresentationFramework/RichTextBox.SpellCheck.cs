// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.Presentation.Spelling;

namespace System.Windows.Controls;

/// <summary>Spell-check surface of the rich text box.</summary>
public partial class RichTextBox
{
    /// <summary>The distance between the squiggle and the bottom of its line.</summary>
    private const double SquiggleInset = 1;

    /// <inheritdoc/>
    internal override string SpellText => Text;

    /// <inheritdoc/>
    internal override (int Start, int Length) SpellSelection => (SelectedStart, SelectedLength);

    /// <summary>Gets the spelling error at a position.</summary>
    /// <param name="position">The position to inspect; its <see cref="TextPointer.LogicalDirection"/> says whether the character behind it or the character before it is looked at.</param>
    /// <returns>The error when the character is part of a misspelled word, otherwise null; always null while spell checking is disabled or the language has no dictionary.</returns>
    public SpellingError? GetSpellingError(TextPointer position)
    {
        VerifySpellingPosition(position);
        return SpellSession is { } session && session.GetErrorAt(position.Utf16Offset, position.LogicalDirection) is { } span ? new SpellingError(this, session, span) : null;
    }

    /// <summary>Gets the range of the spelling error at a position.</summary>
    /// <param name="position">The position to inspect.</param>
    /// <returns>The range of the misspelled word, or null when the character at the position is not part of one.</returns>
    public TextRange? GetSpellingErrorRange(TextPointer position)
    {
        VerifySpellingPosition(position);
        return SpellSession?.GetErrorAt(position.Utf16Offset, position.LogicalDirection) is { } span ? new TextRange(Pointer(span.Start), Pointer(span.End)) : null;
    }

    /// <summary>Gets the position of the next spelling error from a position.</summary>
    /// <param name="position">The position to search from.</param>
    /// <param name="direction">The direction to search in. The search includes the error that contains the character the position and the direction point at.</param>
    /// <returns>The start of the next misspelled word, or null when there is none.</returns>
    public TextPointer? GetNextSpellingErrorPosition(TextPointer position, LogicalDirection direction)
    {
        VerifySpellingPosition(position);
        var start = SpellSession?.GetNextErrorStart(position.Utf16Offset, direction) ?? -1;
        return start < 0 ? null : Pointer(start);
    }

    /// <inheritdoc/>
    internal override void FillSpellLanguageRuns(List<SpellLanguageRun> runs, int textLength)
    {
        foreach (var segment in Document.GetSegments())
        {
            if (segment.IsParagraphBreak || segment.Text.Length == 0)
            {
                continue;
            }

            var language = segment.Element.Language.IetfLanguageTag;
            var start = segment.Start;
            var end = Math.Min(start + segment.Text.Length, textLength);
            if (runs.Count > 0 && runs[^1].End == start && string.Equals(runs[^1].Language, language, StringComparison.Ordinal))
            {
                runs[^1] = runs[^1] with { End = end };
                continue;
            }

            runs.Add(new(start, end, language));
        }
    }

    /// <inheritdoc/>
    internal override void ReplaceSpellText(int start, int length, string replacement)
    {
        SelectOffsets(start, length);
        ReplaceSelection(replacement);
    }

    /// <inheritdoc/>
    internal override void RefreshSpellDecorations() => InvalidateContent();

    /// <summary>Draws the squiggle under the part of a misspelled word that is on one line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="isError">Whether the part belongs to an error; nothing is drawn otherwise.</param>
    /// <param name="left">The left end of the part.</param>
    /// <param name="right">The right end of the part.</param>
    /// <param name="bottom">The bottom of the line.</param>
    private static void DrawSquiggle(DrawingContext drawingContext, bool isError, double left, double right, double bottom)
    {
        if (!isError)
        {
            return;
        }

        SpellingSquiggle.Draw(drawingContext, left, right, bottom - SquiggleInset);
    }

    /// <summary>Checks that a position belongs to the document of the rich text box.</summary>
    /// <param name="position">The position.</param>
    private void VerifySpellingPosition(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (ReferenceEquals(position.Document, Document))
        {
            return;
        }

        throw new ArgumentException("The position belongs to a different document.", nameof(position));
    }

    /// <summary>Draws the squiggles under the misspelled words, line by line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="layout">The shaped document layout.</param>
    private void DrawSpellingErrors(DrawingContext drawingContext, RichLayout layout)
    {
        if (SpellSession is not { } session || session.CurrentErrors.Count == 0)
        {
            return;
        }

        var current = -1;
        var line = -1;
        var left = 0.0;
        var right = 0.0;
        var bottom = 0.0;
        foreach (var glyph in layout.Glyphs)
        {
            var index = glyph.Text.Length == 0 ? -1 : session.IndexOfErrorAt(glyph.Start);
            var bounds = GlyphRect(glyph);
            if (index == current && glyph.LineOrdinal == line && index >= 0)
            {
                left = Math.Min(left, bounds.Left);
                right = Math.Max(right, bounds.Right);
                continue;
            }

            DrawSquiggle(drawingContext, current >= 0, left, right, bottom);
            current = index;
            line = glyph.LineOrdinal;
            (left, right, bottom) = (bounds.Left, bounds.Right, bounds.Bottom);
        }

        DrawSquiggle(drawingContext, current >= 0, left, right, bottom);
    }
}
