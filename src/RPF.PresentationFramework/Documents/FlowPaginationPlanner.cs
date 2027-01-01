// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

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

    /// <summary>Holds the unpublished columns for a single pass, including the cursor inside a split unit.</summary>
    /// <param name="model">The layout to divide.</param>
    /// <param name="height">The column height.</param>
    /// <param name="earlier">The plan of the preceding revision, when reusable.</param>
    /// <param name="sharedUnits">The number of identical leading units.</param>
    /// <param name="cuts">The cuts made in floaters.</param>
    /// <param name="hints">The figure positions for this pass.</param>
    internal sealed class ColumnPlan(FlowPaginationModel model, double height, Trace? earlier, int sharedUnits, List<FlowFloaterBreak>? cuts, FlowFigureHints? hints)
    {
        /// <summary>Checks the deadline at least once per group of lines when a column is very tall.</summary>
        private const int ScanBatch = 64;

        /// <summary>The text covered by each column.</summary>
        private readonly List<BandText> _ranges = [];

        /// <summary>The cursor before each column.</summary>
        private readonly List<BandStart> _starts = [];

        /// <summary>The last unit inspected when choosing each break.</summary>
        private readonly List<int> _limits = [];

        /// <summary>The next unit to examine within an unfinished column, or zero to begin a new one.</summary>
        private int _next;

        /// <summary>The first unit of the next column.</summary>
        private int _first;

        /// <summary>The number of columns copied from the earlier trace.</summary>
        private int _kept;

        /// <summary>Whether the starting position has been resolved.</summary>
        private bool _started;

        /// <summary>Gets the columns in reading order.</summary>
        internal List<FlowSlab> Slabs { get; } = [];

        /// <summary>Gets the main text trace, captured before trailing floater columns.</summary>
        internal Trace Result { get; private set; } = null!;

        /// <summary>Continues from the last complete column without repeating a split or recording a cut twice.</summary>
        /// <param name="deadline">The timestamp at which another column must wait.</param>
        /// <returns>Whether the finished columns may be published.</returns>
        internal bool Advance(long deadline)
        {
            if (!_started && !Start(deadline))
            {
                return false;
            }

            while (_first < model.Units.Count)
            {
                if (!AddColumn(deadline))
                {
                    return false;
                }

                if (deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                {
                    return false;
                }
            }

            Result ??= new(Slabs.ToArray(), _ranges.ToArray(), _starts.ToArray(), _limits.ToArray()) { ReusedBands = _kept };
            if (!AddTrailingBands(model, Slabs, _ranges, height, cuts, deadline))
            {
                return false;
            }

            AssignHoles(model, Slabs, _ranges);
            return true;
        }

        /// <summary>Copies complete leading columns, then restores the cursor at the first changed column.</summary>
        /// <param name="deadline">The timestamp at which copying yields.</param>
        /// <returns>Whether the cursor is ready for a new break decision.</returns>
        private bool Start(long deadline)
        {
            if (earlier is not null)
            {
                while (earlier.CanKeep(_kept, sharedUnits))
                {
                    earlier.CopyTo(_kept, Slabs, _ranges, _starts, _limits);
                    _kept++;
                    if (deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                    {
                        return false;
                    }
                }

                if (_kept > 0)
                {
                    var resume = earlier.GetStart(_kept);
                    _first = resume.First;
                    model.Units[_first].Top = resume.Top;
                    model.Units[_first].TextStart = resume.TextStart;
                }
            }

            ApplyColumnStarts(model, hints);
            _started = true;
            return true;
        }

        /// <summary>Finishes one break decision and advances the cursor, including within a tall unit.</summary>
        /// <param name="deadline">The deadline for scanning long columns.</param>
        /// <returns>Whether the break was found.</returns>
        private bool AddColumn(long deadline)
        {
            var units = model.Units;
            var unit = units[_first];
            var top = GetBandTop(unit.Top, Slabs, hints);
            var end = FindEnd(top, deadline, out var forced, out var readLimit);
            if (end < 0)
            {
                return false;
            }

            _next = 0;
            _starts.Add(new(_first, top, unit.TextStart));
            _limits.Add(readLimit);
            if (end == _first + 1 && TrySplitUnit(unit, top, height, out var split))
            {
                Slabs.Add(new(top, split.At, unit.TextStart, split.FirstEnd, FlowBreakKind.None));
                _ranges.Add(new(unit.TextStart, split.FirstEnd, GetLinesOutside(unit, top, split.At)));
                unit.Top = split.At;
                unit.TextStart = split.RestStart;
                return true;
            }

            Slabs.Add(CreateBand(model, _first, end, top, height, forced, cuts));
            _ranges.Add(new(unit.TextStart, units[end - 1].TextEnd, GetLinesOutside(unit, top, double.PositiveInfinity)));
            _first = end;
            return true;
        }

        /// <summary>Scans the next group of units without repeating work on a resumed column.</summary>
        /// <param name="top">The column origin.</param>
        /// <param name="deadline">The timestamp at which to pause.</param>
        /// <param name="forced">The kind of explicit break found.</param>
        /// <param name="readLimit">The last unit that influenced the break.</param>
        /// <returns>The first unit of the next column, or a negative value to yield.</returns>
        private int FindEnd(double top, long deadline, out FlowBreakKind forced, out int readLimit)
        {
            forced = FlowBreakKind.None;
            var units = model.Units;
            readLimit = units.Count;
            var limit = top + height + Tolerance;
            var index = _next == 0 ? _first + 1 : _next;
            while (index < units.Count)
            {
                var stop = index + Math.Min(ScanBatch, units.Count - index);
                for (; index < stop; index++)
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
                        return AdjustBoundary(model, _first, index, top + height);
                    }
                }

                if (index < units.Count && deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                {
                    _next = index;
                    return -1;
                }
            }

            return units.Count;
        }
    }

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

        /// <summary>Checks that a band read only unchanged units and has a successor to resume from.</summary>
        /// <param name="band">The band to inspect.</param>
        /// <param name="unit">The first unit that may have changed.</param>
        /// <returns>Whether the band can be copied.</returns>
        internal bool CanKeep(int band, int unit) => band < _limits.Length - 1 && _limits[band] < unit;

        /// <summary>Gets the state a band started from.</summary>
        /// <param name="band">The index of the band.</param>
        /// <returns>The state.</returns>
        internal BandStart GetStart(int band) => _starts[band];

        /// <summary>Copies one complete band and its break decision.</summary>
        /// <param name="index">The band to copy.</param>
        /// <param name="slabs">Receives the bands.</param>
        /// <param name="ranges">Receives the text of the units of each band.</param>
        /// <param name="starts">Receives the state each band started from.</param>
        /// <param name="limits">Receives how far each band read.</param>
        internal void CopyTo(int index, List<FlowSlab> slabs, List<BandText> ranges, List<BandStart> starts, List<int> limits)
        {
            slabs.Add(_bands[index]);
            ranges.Add(_ranges[index]);
            starts.Add(_starts[index]);
            limits.Add(_limits[index]);
        }
    }
}
