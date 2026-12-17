// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>
/// Moves of positions by character, line and document, and the ranges of a line and a page; word and paragraph units are over positions (see Places). A move by
/// character steps to the next insertion position and a move to an edge of the document goes to the insertion position next to the start or the end of the
/// container, as WPF's text editor moves the selection, so neither reads more than the pages it passes; a move by line works on the places of the lines of the
/// page and of the page next to it.
/// </content>
internal sealed partial class FixedTextContainer
{
    /// <summary>The factor from a height to its half.</summary>
    private const double HalfFactor = 0.5;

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

    /// <summary>Gets the line around a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range, or null when the position is on no run.</returns>
    internal FixedTextSpan? GetLineSpan(FixedTextPosition position) =>
        GetRuns(position.Page).Count > position.Run ? new FixedTextSpan(GetLineStart(position), GetLineEnd(position)) : null;

    /// <summary>Gets the range of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The range from the start of the first run to the end of the last run, or null when the page has no text.</returns>
    internal FixedTextSpan? GetPageSpan(int page)
    {
        var runs = GetRuns(page);
        return runs.Count == 0 ? null : new FixedTextSpan(new(page, 0, 0), new(page, runs.Count - 1, runs[^1].Text.Length));
    }

    /// <summary>Gets whether a position lies on a run, with an offset inside its text.</summary>
    /// <param name="runs">The runs of the page.</param>
    /// <param name="position">The position.</param>
    /// <returns>True when the run exists and the offset is within its text.</returns>
    private static bool IsOnRun(IReadOnlyList<FixedTextRun> runs, FixedTextPosition position) =>
        (uint)position.Run < (uint)runs.Count && (uint)position.Offset <= (uint)runs[position.Run].Text.Length;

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

    /// <summary>Gets the position that a move by line leads to.</summary>
    /// <param name="from">The position to move from.</param>
    /// <param name="movement">The move.</param>
    /// <returns>The frozen position; the edge of the text when there is no line above or below; null when the document has no text.</returns>
    private ITextPointer? MoveByLayoutLine(ITextPointer from, FixedTextMovement movement)
    {
        var place = GetPlace(from);
        if (GetRuns(place.Page).Count == 0)
        {
            return null;
        }

        FixedTextPosition? moved = movement switch
        {
            FixedTextMovement.LineStart => GetLineStart(place),
            FixedTextMovement.LineEnd => GetLineEnd(place),
            FixedTextMovement.NextLine => MoveByLine(place, true),
            FixedTextMovement.PreviousLine => MoveByLine(place, false),
            _ => throw new ArgumentOutOfRangeException(nameof(movement), movement, "Words and paragraphs are moved over the positions of the text."),
        };
        return moved is { } target ? CreateFrozenPointer(target) : GetTextEdge(from, movement == FixedTextMovement.NextLine ? LogicalDirection.Forward : LogicalDirection.Backward);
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
    /// <returns>The new position; null when there is no line above or below.</returns>
    private FixedTextPosition? MoveByLine(FixedTextPosition from, bool down)
    {
        if (GetAdjacentLine(from, down) is not var (page, line))
        {
            return null;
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

        return best < 0 ? null : new(page, best, GetOffset(runs[best], element, bestPoint));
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
