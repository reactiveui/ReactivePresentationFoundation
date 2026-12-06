// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Cuts a document that is laid out in one column into the columns of its pages, honouring breaks, keeps, widows and orphans.</summary>
internal static partial class FlowPaginationPlanner
{
    /// <summary>The tolerance for coordinates that were computed from shares.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The number of values that describe a line inside a unit: top, bottom, first offset and end offset.</summary>
    private const int LineStride = 4;

    /// <summary>The position of the first offset of a line among its values.</summary>
    private const int LineStartOffset = 2;

    /// <summary>The position of the end offset of a line among its values.</summary>
    private const int LineEndOffset = 3;

    /// <summary>Cuts the document into bands of at most a height.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="height">The height of a column.</param>
    /// <returns>The bands in order.</returns>
    internal static List<FlowSlab> Plan(FlowPaginationModel model, double height)
    {
        var units = model.Units;
        var slabs = new List<FlowSlab>();
        var unitRanges = new List<BandText>();
        var first = 0;
        while (first < units.Count)
        {
            var top = units[first].Top;
            var end = FindEnd(model, first, top, height, out var forced);
            if (end == first + 1 && TrySplitUnit(units[first], top, height, out var split))
            {
                slabs.Add(new(top, split.At, units[first].TextStart, split.FirstEnd, FlowBreakKind.None));
                unitRanges.Add(new(units[first].TextStart, split.FirstEnd, GetLinesOutside(units[first], top, split.At)));
                units[first].Top = split.At;
                units[first].TextStart = split.RestStart;
                continue;
            }

            slabs.Add(CreateBand(model, first, end, top, height, forced));
            unitRanges.Add(new(units[first].TextStart, units[end - 1].TextEnd, GetLinesOutside(units[first], top, double.PositiveInfinity)));
            first = end;
        }

        AddTrailingBands(model, slabs, unitRanges, height);
        AssignHoles(model, slabs, unitRanges);
        return slabs;
    }

    /// <summary>Finds the unit that starts the next band.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="height">The height of the band.</param>
    /// <param name="forced">Receives what forced the band to end.</param>
    /// <returns>The index of the first unit after the band, which holds at least one unit.</returns>
    private static int FindEnd(FlowPaginationModel model, int first, double top, double height, out FlowBreakKind forced)
    {
        forced = FlowBreakKind.None;
        var units = model.Units;
        var limit = top + height + Tolerance;
        for (var index = first + 1; index < units.Count; index++)
        {
            var unit = units[index];
            if (unit.BreakBefore != FlowBreakKind.None)
            {
                forced = unit.BreakBefore;
                return index;
            }

            if (unit.Bottom > limit)
            {
                return AdjustBoundary(model, first, index, top + height);
            }
        }

        return units.Count;
    }

    /// <summary>Moves a boundary back until it breaks no keep, widow, orphan or obstacle rule.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="boundary">The index of the first unit that does not fit.</param>
    /// <param name="limit">The bottom of the column.</param>
    /// <returns>The index of the first unit of the next band.</returns>
    private static int AdjustBoundary(FlowPaginationModel model, int first, int boundary, double limit)
    {
        var candidate = boundary;
        while (candidate > first)
        {
            var moved = MoveBoundary(model, first, candidate, limit);
            if (moved == candidate)
            {
                return candidate;
            }

            candidate = moved;
        }

        return boundary;
    }

    /// <summary>Checks a boundary against the rules and returns a better one when it breaks one.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="boundary">The index of the first unit of the next band.</param>
    /// <param name="limit">The bottom of the column.</param>
    /// <returns>The boundary itself when it is allowed, otherwise an earlier boundary.</returns>
    private static int MoveBoundary(FlowPaginationModel model, int first, int boundary, double limit)
    {
        var units = model.Units;
        var previous = units[boundary - 1];
        var moved = boundary;
        if (previous.BlockFirst == units[boundary].BlockFirst)
        {
            moved = MoveInsideBlock(units, first, boundary);
        }
        else if (previous.KeepWithNext)
        {
            moved = previous.BlockFirst;
        }

        return moved != boundary ? moved : MoveOutOfObstacle(model, first, boundary, limit);
    }

    /// <summary>Moves a boundary that falls between two units of one block.</summary>
    /// <param name="units">The units.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="boundary">The index of the first unit of the next band.</param>
    /// <returns>The boundary itself when it is allowed, otherwise an earlier boundary.</returns>
    private static int MoveInsideBlock(List<FlowPaginationUnit> units, int first, int boundary)
    {
        var next = units[boundary];
        var blockFirst = next.BlockFirst;
        var startsHere = blockFirst >= first;
        if (next.KeepTogether && startsHere)
        {
            return blockFirst;
        }

        var before = boundary - Math.Max(blockFirst, first);
        if (startsHere && before < next.MinOrphanLines)
        {
            return blockFirst;
        }

        var after = blockFirst + next.BlockCount - boundary;
        if (after >= next.MinWidowLines)
        {
            return boundary;
        }

        var moved = boundary - (next.MinWidowLines - after);
        return startsHere && moved - blockFirst < next.MinOrphanLines ? blockFirst : moved;
    }

    /// <summary>Moves a boundary out of the vertical range of a floater or figure.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="boundary">The index of the first unit of the next band.</param>
    /// <param name="limit">The bottom of the column.</param>
    /// <returns>The boundary itself when it is outside every obstacle, otherwise the first unit above the obstacle.</returns>
    private static int MoveOutOfObstacle(FlowPaginationModel model, int first, int boundary, double limit)
    {
        var units = model.Units;
        var y = units[boundary].Top;
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var obstacle = obstacles[index];
            if (obstacle.Top + Tolerance < y && y < obstacle.Bottom - Tolerance)
            {
                return obstacle.IsSplittable ? MoveOutOfFloater(model, boundary, limit) : FindUnitAtOrAbove(units, first, obstacle.Top);
            }
        }

        return boundary;
    }

    /// <summary>Finds the first unit that starts at or below a coordinate, starting the search at the first unit of the band.</summary>
    /// <param name="units">The units.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>The index of the unit.</returns>
    private static int FindUnitAtOrAbove(List<FlowPaginationUnit> units, int first, double y)
    {
        var index = first;
        while (index < units.Count && units[index].Top + Tolerance < y)
        {
            index++;
        }

        return index;
    }

    /// <summary>Splits a unit that is taller than a column at a line boundary inside it.</summary>
    /// <param name="unit">The unit, which is the first of its band.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="height">The height of the band.</param>
    /// <param name="split">Receives where the unit is cut and which text each part keeps.</param>
    /// <returns>Whether the unit does not fit the band and has to be cut.</returns>
    private static bool TrySplitUnit(FlowPaginationUnit unit, double top, double height, out UnitSplit split)
    {
        split = default;
        var limit = top + height;
        if (unit.InnerLines is not { } lines || unit.Bottom - top <= height + Tolerance)
        {
            return false;
        }

        var best = limit;
        var found = false;
        for (var index = 0; index < lines.Length; index += LineStride)
        {
            var candidate = lines[index];
            if (candidate <= top + Tolerance || candidate > limit + Tolerance || (found && candidate <= best) || IsCrossed(lines, candidate))
            {
                continue;
            }

            best = candidate;
            found = true;
        }

        split = GetSplitText(unit, lines, best);
        return true;
    }

    /// <summary>Finds the text that each part of a split unit keeps.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="lines">The top, bottom and text range of every line, as groups of four.</param>
    /// <param name="at">The coordinate where the unit is cut.</param>
    /// <returns>The split.</returns>
    private static UnitSplit GetSplitText(FlowPaginationUnit unit, double[] lines, double at)
    {
        var firstEnd = unit.TextStart;
        var restStart = unit.TextEnd;
        for (var index = 0; index < lines.Length; index += LineStride)
        {
            if (lines[index + 1] <= at + Tolerance)
            {
                firstEnd = Math.Max(firstEnd, (int)lines[index + LineEndOffset]);
            }

            if (lines[index] >= at - Tolerance)
            {
                restStart = Math.Min(restStart, (int)lines[index + LineStartOffset]);
            }
        }

        return new(at, firstEnd, restStart);
    }

    /// <summary>Collects the text of the lines of a unit that another band shows: the lines that end above a coordinate or start below another.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="top">The top of the part of the unit that the band shows.</param>
    /// <param name="bottom">The bottom of the part of the unit that the band shows.</param>
    /// <returns>Pairs of the first offset and the offset after the text, or null when the unit has no lines inside or the band shows all of them.</returns>
    private static int[]? GetLinesOutside(FlowPaginationUnit unit, double top, double bottom)
    {
        if (unit.InnerLines is not { } lines)
        {
            return null;
        }

        List<int>? ranges = null;
        for (var index = 0; index < lines.Length; index += LineStride)
        {
            if (lines[index + 1] > top + Tolerance && lines[index] < bottom - Tolerance)
            {
                continue;
            }

            ranges ??= [];
            var start = (int)lines[index + LineStartOffset];
            var end = (int)lines[index + LineEndOffset];
            if (ranges.Count > 0 && ranges[^1] == start)
            {
                ranges[^1] = end;
                continue;
            }

            ranges.Add(start);
            ranges.Add(end);
        }

        return ranges?.ToArray();
    }

    /// <summary>Checks whether a coordinate falls inside one of the lines.</summary>
    /// <param name="lines">The top, bottom and text range of every line, as groups of four.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>Whether a line starts above and ends below the coordinate.</returns>
    private static bool IsCrossed(double[] lines, double y)
    {
        for (var index = 0; index < lines.Length; index += LineStride)
        {
            if (lines[index] < y - Tolerance && lines[index + 1] > y + Tolerance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The text that a band shows of its units.</summary>
    /// <param name="Start">The first UTF-16 offset.</param>
    /// <param name="End">The UTF-16 offset after the text.</param>
    /// <param name="Outside">Pairs of the first offset and the offset after text inside the range that another band shows (the lines of a table row that the page break cuts away), or null.</param>
    private readonly record struct BandText(int Start, int End, int[]? Outside);

    /// <summary>Where a unit that is taller than a column is cut.</summary>
    /// <param name="At">The coordinate of the cut.</param>
    /// <param name="FirstEnd">The UTF-16 offset after the text of the part above the cut.</param>
    /// <param name="RestStart">The first UTF-16 offset of the text of the part below the cut.</param>
    private readonly record struct UnitSplit(double At, int FirstEnd, int RestStart);
}
