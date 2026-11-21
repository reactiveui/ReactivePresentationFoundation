// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Moves of positions by character, word, line and paragraph, and the ranges of a word, a line and a paragraph.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The factor from a height to its half.</summary>
    private const double HalfFactor = 0.5;

    /// <summary>The class of a character that is part of a word.</summary>
    private const int WordClass = 1;

    /// <summary>The class of a character that is neither part of a word nor white space.</summary>
    private const int SymbolClass = 2;

    /// <summary>Gets whether a character starts a word: it is not white space and the character before it is white space or of another class.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>True when a word starts at the index.</returns>
    internal static bool IsWordStart(string text, int index) =>
        !char.IsWhiteSpace(text[index]) && (index == 0 || char.IsWhiteSpace(text[index - 1]) || GetClass(text[index - 1]) != GetClass(text[index]));

    /// <summary>Gets the position that a move leads to.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move.</param>
    /// <returns>The new position, or null when the document has no text.</returns>
    internal FixedTextPosition? Move(FixedTextPosition from, FixedTextMovement movement)
    {
        var flat = new FixedTextFlat(this);
        if (flat.Count == 0)
        {
            return null;
        }

        var last = flat.Count - 1;
        var stop = flat.GetStop(from);
        return movement switch
        {
            FixedTextMovement.NextCharacter => flat.GetPosition(Math.Min(stop + 1, last)),
            FixedTextMovement.PreviousCharacter => flat.GetPosition(Math.Max(stop - 1, 0)),
            FixedTextMovement.NextWord => flat.GetPosition(flat.GetStop(NextWordIndex(flat, stop))),
            FixedTextMovement.PreviousWord => flat.GetPosition(flat.GetStop(PreviousWordIndex(flat, stop))),
            FixedTextMovement.LineStart => GetLineStart(from),
            FixedTextMovement.LineEnd => GetLineEnd(from),
            FixedTextMovement.NextLine => MoveByLine(from, true, flat),
            FixedTextMovement.PreviousLine => MoveByLine(from, false, flat),
            FixedTextMovement.NextParagraph => flat.GetPosition(NextParagraphStop(flat, stop)),
            FixedTextMovement.PreviousParagraph => flat.GetPosition(PreviousParagraphStop(flat, stop)),
            FixedTextMovement.DocumentStart => flat.GetPosition(0),
            _ => flat.GetPosition(last),
        };
    }

    /// <summary>Gets the word around a position, with the white space that follows it, limited to its paragraph.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the position is at the end of its paragraph or the document has no text.</returns>
    internal FixedTextRange? GetWordRange(FixedTextPosition position)
    {
        var flat = new FixedTextFlat(this);
        if (flat.Count == 0)
        {
            return null;
        }

        var stop = flat.GetStop(position);
        var text = flat.Text;
        var paragraphEnd = flat.GetParagraphEnd(stop);
        var low = flat.GetTextIndex(flat.GetParagraphStart(stop));
        var high = paragraphEnd == flat.Count - 1 ? text.Length : flat.GetTextIndex(paragraphEnd) - 1;
        var start = Math.Clamp(flat.GetTextIndex(stop), low, high);
        if (start == high && start > low)
        {
            start--;
        }

        while (start > low && !IsWordStart(text, start))
        {
            start--;
        }

        var end = start + 1;
        while (end < high && !IsWordStart(text, end))
        {
            end++;
        }

        return start >= high ? null : new FixedTextRange(flat.GetPosition(flat.GetStop(start)), flat.GetPosition(flat.GetStop(end)));
    }

    /// <summary>Gets the paragraph around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the document has no text.</returns>
    internal FixedTextRange? GetParagraphRange(FixedTextPosition position)
    {
        var flat = new FixedTextFlat(this);
        if (flat.Count == 0)
        {
            return null;
        }

        var stop = flat.GetStop(position);
        return new FixedTextRange(flat.GetPosition(flat.GetParagraphStart(stop)), flat.GetPosition(flat.GetParagraphEnd(stop)));
    }

    /// <summary>Gets the line around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the position is on no run.</returns>
    internal FixedTextRange? GetLineRange(FixedTextPosition position) =>
        GetRuns(position.Page).Count > position.Run ? new FixedTextRange(GetLineStart(position), GetLineEnd(position)) : null;

    /// <summary>Gets the range of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The range from the start of the first run to the end of the last run, or null when the page has no text.</returns>
    internal FixedTextRange? GetPageRange(int page)
    {
        var runs = GetRuns(page);
        return runs.Count == 0 ? null : new FixedTextRange(new(page, 0, 0), new(page, runs.Count - 1, runs[^1].Text.Length));
    }

    /// <summary>Gets the class of a character for word moves.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The word class for letters, digits and the underscore, else the symbol class.</returns>
    private static int GetClass(char character) => char.IsLetterOrDigit(character) || character == '_' ? WordClass : SymbolClass;

    /// <summary>Gets the index in the text of the next word start.</summary>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop to start from.</param>
    /// <returns>The index of the next word start, or the length of the text.</returns>
    private static int NextWordIndex(FixedTextFlat flat, int stop)
    {
        var text = flat.Text;
        var index = flat.GetTextIndex(stop) + 1;
        while (index < text.Length && !IsWordStart(text, index))
        {
            index++;
        }

        return Math.Min(index, text.Length);
    }

    /// <summary>Gets the index in the text of the word start before a stop.</summary>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop to start from.</param>
    /// <returns>The index of the word start before the stop, or zero.</returns>
    private static int PreviousWordIndex(FixedTextFlat flat, int stop)
    {
        var text = flat.Text;
        var index = flat.GetTextIndex(stop) - 1;
        while (index > 0 && !IsWordStart(text, index))
        {
            index--;
        }

        return Math.Max(index, 0);
    }

    /// <summary>Gets the stop of the next paragraph start.</summary>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop to start from.</param>
    /// <returns>The stop of the next paragraph start, or the last stop.</returns>
    private static int NextParagraphStop(FixedTextFlat flat, int stop) => flat.GetParagraphEnd(stop);

    /// <summary>Gets the stop of the paragraph start before a stop.</summary>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop to start from.</param>
    /// <returns>The start of the paragraph of the stop, or of the paragraph before it when the stop is at the start.</returns>
    private static int PreviousParagraphStop(FixedTextFlat flat, int stop)
    {
        var start = flat.GetParagraphStart(stop);
        return start < stop || start == 0 ? start : flat.GetParagraphStart(start - 1);
    }

    /// <summary>Gets the start of the line of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The start of the first run of the line.</returns>
    private FixedTextPosition GetLineStart(FixedTextPosition position)
    {
        var runs = GetRuns(position.Page);
        var first = Math.Min(position.Run, runs.Count - 1);
        while (first > 0 && runs[first - 1].Line == runs[first].Line)
        {
            first--;
        }

        return new(position.Page, first, 0);
    }

    /// <summary>Gets the end of the line of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The end of the last run of the line.</returns>
    private FixedTextPosition GetLineEnd(FixedTextPosition position)
    {
        var runs = GetRuns(position.Page);
        var last = Math.Min(position.Run, runs.Count - 1);
        while (last < runs.Count - 1 && runs[last + 1].Line == runs[last].Line)
        {
            last++;
        }

        return new(position.Page, last, runs[last].Text.Length);
    }

    /// <summary>Moves a position one line up or down, to the nearest place of its column.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="down">Whether to move down.</param>
    /// <param name="flat">The flat text.</param>
    /// <returns>The new position; the start or the end of the document when there is no line above or below.</returns>
    private FixedTextPosition MoveByLine(FixedTextPosition from, bool down, FixedTextFlat flat)
    {
        if (GetAdjacentLine(from, down) is not var (page, line))
        {
            return flat.GetPosition(down ? flat.Count - 1 : 0);
        }

        var x = GetCaretPoint(from).X;
        var runs = GetRuns(page);
        var element = GetPage(page)!;
        var best = -1;
        var bestDistance = double.PositiveInfinity;
        var bestPoint = default(Point);
        for (var index = 0; index < runs.Count; index++)
        {
            if (runs[index].Line != line || GetBounds(runs[index], element) is not { IsEmpty: false } bounds)
            {
                continue;
            }

            var point = new Point(x, bounds.Top + (bounds.Height * HalfFactor));
            var distance = Distance(bounds, point);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
                bestPoint = point;
            }
        }

        return best < 0 ? flat.GetPosition(down ? flat.Count - 1 : 0) : new(page, best, GetOffset(runs[best], element, bestPoint));
    }

    /// <summary>Finds the line above or below the line of a position.</summary>
    /// <param name="from">The position.</param>
    /// <param name="down">Whether to look below.</param>
    /// <returns>The page and the line index, or null when there is no such line.</returns>
    private (int Page, int Line)? GetAdjacentLine(FixedTextPosition from, bool down)
    {
        var runs = GetRuns(from.Page);
        if (from.Run >= runs.Count)
        {
            return null;
        }

        var line = runs[from.Run].Line;
        var target = down ? line + 1 : line - 1;
        if (target >= 0 && target <= runs[^1].Line)
        {
            return (from.Page, target);
        }

        var step = down ? 1 : -1;
        for (var page = from.Page + step; page >= 0 && page < PageCount; page += step)
        {
            var other = GetRuns(page);
            if (other.Count > 0)
            {
                return (page, down ? other[0].Line : other[^1].Line);
            }
        }

        return null;
    }

    /// <summary>Gets the point of the caret at a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The point on the baseline, in the coordinates of the page.</returns>
    private Point GetCaretPoint(FixedTextPosition position)
    {
        var runs = GetRuns(position.Page);
        var run = runs[Math.Min(position.Run, runs.Count - 1)];
        if (GetPage(position.Page) is not { } page)
        {
            return default;
        }

        if (run.Glyphs is not { } glyphs)
        {
            var area = GetBounds(run, page);
            return new(position.Offset > 0 ? area.Right : area.Left, area.Bottom);
        }

        if (glyphs.ToGlyphRun() is not { } glyphRun)
        {
            return default;
        }

        var local = new Point(glyphRun.BaselineOrigin.X + GetDistance(glyphRun, run.StartIndex + Math.Min(position.Offset, run.GlyphLength)), glyphRun.BaselineOrigin.Y);
        return glyphs.TransformToAncestor(page).Transform(local);
    }
}
