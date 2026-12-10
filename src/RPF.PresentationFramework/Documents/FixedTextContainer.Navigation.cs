// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Moves of positions by character, word, line and paragraph, and the ranges of a word, a line and a paragraph.</content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The factor from a height to its half.</summary>
    private const double HalfFactor = 0.5;

    /// <summary>Gets whether a word starts at an index, by the word breaker of the text editor, the port of the one WPF uses; white space and line breaks never start a word.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>True when a word starts at the index.</returns>
    internal static bool IsWordStart(string text, int index) => !char.IsWhiteSpace(text[index]) && TextEditorWordBreaker.IsAtWordBoundary(text, index);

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
            FixedTextMovement.NextCharacter => flat.GetPosition(StepCaretUnit(flat, stop, 1)),
            FixedTextMovement.PreviousCharacter => flat.GetPosition(StepCaretUnit(flat, stop, -1)),
            FixedTextMovement.DocumentStart => flat.GetPosition(0),
            FixedTextMovement.DocumentEnd => flat.GetPosition(last),
            _ => MoveByUnit(from, movement, flat, stop),
        };
    }

    /// <summary>Gets whether a position is at the edge of a caret unit: a group of characters that map to one rendered glyph, as the caret stops of the glyph run say.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a caret may stand at the position; false for a position that is not on a run or lies inside a caret unit.</returns>
    internal bool IsAtCaretUnitBoundary(FixedTextPosition position)
    {
        var runs = GetRuns(position.Page);
        if (!IsOnRun(runs, position))
        {
            return false;
        }

        var run = runs[position.Run];
        if (run.Glyphs is not { UnicodeString: { } characters } glyphs || position.Offset >= run.GlyphLength)
        {
            return true;
        }

        var index = run.StartIndex + position.Offset;
        var stops = index < characters.Length ? glyphs.ToGlyphRun()?.CaretStops : null;
        return stops is null || index >= stops.Count || stops[index];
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

    /// <summary>Gets whether a position lies on a run, with an offset inside its text.</summary>
    /// <param name="runs">The runs of the page.</param>
    /// <param name="position">The position.</param>
    /// <returns>True when the run exists and the offset is within its text.</returns>
    private static bool IsOnRun(IReadOnlyList<FixedTextRun> runs, FixedTextPosition position) =>
        (uint)position.Run < (uint)runs.Count && (uint)position.Offset <= (uint)runs[position.Run].Text.Length;

    /// <summary>Gets the position that a move by word, line or paragraph leads to.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move.</param>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop of the position.</param>
    /// <returns>The new position.</returns>
    private FixedTextPosition MoveByUnit(FixedTextPosition from, FixedTextMovement movement, FixedTextFlat flat, int stop) => movement switch
    {
        FixedTextMovement.NextWord => flat.GetPosition(flat.GetStop(NextWordIndex(flat, stop))),
        FixedTextMovement.PreviousWord => flat.GetPosition(flat.GetStop(PreviousWordIndex(flat, stop))),
        FixedTextMovement.LineStart => GetLineStart(from),
        FixedTextMovement.LineEnd => GetLineEnd(from),
        FixedTextMovement.NextLine => MoveByLine(from, true, flat),
        FixedTextMovement.PreviousLine => MoveByLine(from, false, flat),
        FixedTextMovement.NextParagraph => flat.GetPosition(NextParagraphStop(flat, stop)),
        _ => flat.GetPosition(PreviousParagraphStop(flat, stop)),
    };

    /// <summary>Gets the stop one caret unit away from a stop: the next stop in the direction that is at the edge of a caret unit.</summary>
    /// <param name="flat">The flat text.</param>
    /// <param name="stop">The stop to start from.</param>
    /// <param name="direction">One to move forward, minus one to move back.</param>
    /// <returns>The stop; the first or last stop when there is none further.</returns>
    private int StepCaretUnit(FixedTextFlat flat, int stop, int direction)
    {
        var last = flat.Count - 1;
        var next = Math.Clamp(stop + direction, 0, last);
        while (next > 0 && next < last && !IsAtCaretUnitBoundary(flat.GetPosition(next)))
        {
            next += direction;
        }

        return next;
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
        if (from.Run >= runs.Count || GetStructure(from.Page) is not { } structure)
        {
            return null;
        }

        var line = runs[from.Run].Line;
        var count = 1;
        if (structure.GetNextLine(line, down, ref count) is not null)
        {
            return (from.Page, down ? line + 1 : line - 1);
        }

        var step = down ? 1 : -1;
        for (var page = from.Page + step; page >= 0 && page < PageCount; page += step)
        {
            if (GetStructure(page) is { LineCount: > 0 } other)
            {
                return (page, down ? 0 : other.LineCount - 1);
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
