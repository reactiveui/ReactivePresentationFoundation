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
    internal static List<FlowSlab> Plan(FlowPaginationModel model, double height) => Plan(model, height, null, 0, out _);

    /// <summary>
    /// Cuts the document into bands of at most a height, continuing from the bands of an earlier plan that cannot have changed: a band
    /// depends only on the units up to the first unit that did not fit it, so the bands that read no unit of the changed part of the document are those of the earlier plan.
    /// </summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="height">The height of a column.</param>
    /// <param name="earlier">The plan of an earlier layout of the same document, or null to plan every band.</param>
    /// <param name="sharedUnits">The number of units at the start of the model that are the same as the first units of the earlier plan.</param>
    /// <param name="trace">Receives what a later plan needs to continue from this one.</param>
    /// <param name="cuts">Receives where the plan cuts a floater that does not fit its column, or null when floaters are cut as one box.</param>
    /// <param name="hints">The hints the document was laid out with: bands start at the anchor lines of figures without room and above parts that keep text away.</param>
    /// <returns>The bands in order.</returns>
    internal static List<FlowSlab> Plan(FlowPaginationModel model, double height, Trace? earlier, int sharedUnits, out Trace trace, List<FlowFloaterBreak>? cuts = null, FlowFigureHints? hints = null)
    {
        var units = model.Units;
        ApplyColumnStarts(model, hints);
        var slabs = new List<FlowSlab>();
        var unitRanges = new List<BandText>();
        var starts = new List<BandStart>();
        var limits = new List<int>();
        var first = 0;
        var kept = earlier?.CountReading(sharedUnits) ?? 0;
        if (earlier is not null && kept > 0)
        {
            earlier.CopyTo(kept, slabs, unitRanges, starts, limits);
            var resume = earlier.GetStart(kept);
            first = resume.First;
            units[first].Top = resume.Top;
            units[first].TextStart = resume.TextStart;
        }

        while (first < units.Count)
        {
            var top = GetBandTop(units[first].Top, slabs, hints);
            starts.Add(new(first, top, units[first].TextStart));
            var end = FindEnd(model, first, top, height, out var forced, out var readLimit);
            limits.Add(readLimit);
            if (end == first + 1 && TrySplitUnit(units[first], top, height, out var split))
            {
                slabs.Add(new(top, split.At, units[first].TextStart, split.FirstEnd, FlowBreakKind.None));
                unitRanges.Add(new(units[first].TextStart, split.FirstEnd, GetLinesOutside(units[first], top, split.At)));
                units[first].Top = split.At;
                units[first].TextStart = split.RestStart;
                continue;
            }

            slabs.Add(CreateBand(model, first, end, top, height, forced, cuts));
            unitRanges.Add(new(units[first].TextStart, units[end - 1].TextEnd, GetLinesOutside(units[first], top, double.PositiveInfinity)));
            first = end;
        }

        trace = new(slabs.ToArray(), unitRanges.ToArray(), starts.ToArray(), limits.ToArray()) { ReusedBands = kept };
        AddTrailingBands(model, slabs, unitRanges, height, cuts);
        AssignHoles(model, slabs, unitRanges);
        return slabs;
    }

    /// <summary>Finds the unit that starts the next band.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="height">The height of the band.</param>
    /// <param name="forced">Receives what forced the band to end.</param>
    /// <param name="readLimit">Receives the first unit that the decision did not look beyond: the unit that did not fit, or the unit count.</param>
    /// <returns>The index of the first unit after the band, which holds at least one unit.</returns>
    private static int FindEnd(FlowPaginationModel model, int first, double top, double height, out FlowBreakKind forced, out int readLimit)
    {
        forced = FlowBreakKind.None;
        readLimit = model.Units.Count;
        var units = model.Units;
        var limit = top + height + Tolerance;
        for (var index = first + 1; index < units.Count; index++)
        {
            var unit = units[index];
            if (unit.BreakBefore != FlowBreakKind.None)
            {
                forced = unit.BreakBefore;
                readLimit = index;
                return index;
            }

            if (unit.Bottom > limit)
            {
                readLimit = index;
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
        // If an earlier KeepWithNext cannot fit, retain the split already required
        // by the following paragraph instead of cutting through that paragraph.
        var fallback = boundary;
        var candidate = boundary;
        while (candidate > first)
        {
            var moved = MoveBoundary(model, first, candidate, limit);
            if (moved == candidate)
            {
                return candidate;
            }

            if (moved > first && model.Units[candidate - 1].BlockFirst == model.Units[candidate].BlockFirst)
            {
                fallback = moved;
            }

            candidate = moved;
        }

        return fallback;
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
        if (next.KeepTogether && blockFirst > first)
        {
            return blockFirst;
        }

        var before = boundary - Math.Max(blockFirst, first);
        if (startsHere && before < next.MinWidowLines)
        {
            return blockFirst;
        }

        var after = blockFirst + next.BlockCount - boundary;
        if (after >= next.MinOrphanLines)
        {
            return boundary;
        }

        var moved = boundary - (next.MinOrphanLines - after);
        return startsHere && moved - blockFirst < next.MinWidowLines ? blockFirst : moved;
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
    private static bool IsCrossed(double[] lines, double y) => IsCrossed(lines, 0, 0, y);

    /// <summary>Checks whether a coordinate falls inside one of the lines from an index on, which lie a distance below where they are stored.</summary>
    /// <param name="lines">The top, bottom and text range of every line, as groups of four.</param>
    /// <param name="start">The index of the first value of the first line to check.</param>
    /// <param name="shift">The distance that the stored lines lie below their place.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>Whether a line starts above and ends below the coordinate.</returns>
    private static bool IsCrossed(double[] lines, int start, double shift, double y)
    {
        for (var index = start; index < lines.Length; index += LineStride)
        {
            if (lines[index] + shift < y - Tolerance && lines[index + 1] + shift > y + Tolerance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The state a band started from: its first unit, and the top and first text offset that the unit had then, which an earlier band can lower.</summary>
    /// <param name="First">The index of the first unit of the band.</param>
    /// <param name="Top">The top of the band.</param>
    /// <param name="TextStart">The first UTF-16 offset of the first unit.</param>
    internal readonly record struct BandStart(int First, double Top, int TextStart);

    /// <summary>The text that a band shows of its units.</summary>
    /// <param name="Start">The first UTF-16 offset.</param>
    /// <param name="End">The UTF-16 offset after the text.</param>
    /// <param name="Outside">Pairs of the first offset and the offset after text inside the range that another band shows (the lines of a table row that the page break cuts away), or null.</param>
    internal readonly record struct BandText(int Start, int End, int[]? Outside);

    /// <summary>Where a unit that is taller than a column is cut.</summary>
    /// <param name="At">The coordinate of the cut.</param>
    /// <param name="FirstEnd">The UTF-16 offset after the text of the part above the cut.</param>
    /// <param name="RestStart">The first UTF-16 offset of the text of the part below the cut.</param>
    private readonly record struct UnitSplit(double At, int FirstEnd, int RestStart);

    /// <summary>What a plan needs of its bands to continue from them: the bands, the text of their units, the state each band started from and how far each one read.</summary>
    internal sealed class Trace
    {
        /// <summary>Stores the bands before the trailing bands and the holes were added.</summary>
        private readonly FlowSlab[] _bands;

        /// <summary>Stores the text of the units of each band.</summary>
        private readonly BandText[] _ranges;

        /// <summary>Stores the state each band started from.</summary>
        private readonly BandStart[] _starts;

        /// <summary>Stores for each band the index of the first unit that its decision did not look at beyond.</summary>
        private readonly int[] _limits;

        /// <summary>Initializes a new instance of the <see cref="Trace"/> class.</summary>
        /// <param name="bands">The bands.</param>
        /// <param name="ranges">The text of the units of each band.</param>
        /// <param name="starts">The state each band started from.</param>
        /// <param name="limits">For each band the index of the first unit that its decision did not look at beyond.</param>
        internal Trace(FlowSlab[] bands, BandText[] ranges, BandStart[] starts, int[] limits)
        {
            _bands = bands;
            _ranges = ranges;
            _starts = starts;
            _limits = limits;
        }

        /// <summary>Gets the number of bands at the start of the plan that were taken from the earlier plan the plan continued from.</summary>
        internal int ReusedBands { get; init; }

        /// <summary>Counts the bands at the start of the plan that read no unit from an index on.</summary>
        /// <param name="unit">The index of the first unit that may have changed.</param>
        /// <returns>The number of bands, which is less than the number of bands of the plan when the plan holds a band that reads the last units.</returns>
        internal int CountReading(int unit)
        {
            var count = 0;
            while (count < _limits.Length - 1 && _limits[count] < unit)
            {
                count++;
            }

            return count;
        }

        /// <summary>Gets the state a band started from.</summary>
        /// <param name="band">The index of the band.</param>
        /// <returns>The state.</returns>
        internal BandStart GetStart(int band) => _starts[band];

        /// <summary>Copies the first bands of the plan.</summary>
        /// <param name="count">The number of bands.</param>
        /// <param name="slabs">Receives the bands.</param>
        /// <param name="ranges">Receives the text of the units of each band.</param>
        /// <param name="starts">Receives the state each band started from.</param>
        /// <param name="limits">Receives how far each band read.</param>
        internal void CopyTo(int count, List<FlowSlab> slabs, List<BandText> ranges, List<BandStart> starts, List<int> limits)
        {
            for (var index = 0; index < count; index++)
            {
                slabs.Add(_bands[index]);
                ranges.Add(_ranges[index]);
                starts.Add(_starts[index]);
                limits.Add(_limits[index]);
            }
        }
    }
}
