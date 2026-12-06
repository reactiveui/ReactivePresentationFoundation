// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FloaterParagraph.cs.
namespace System.Windows.Documents;

/// <summary>The part of the planner that places floaters and figures in bands; a floater that does not fit continues in the next band.</summary>
internal static partial class FlowPaginationPlanner
{
    /// <summary>The divisor that finds the middle of a line.</summary>
    private const double Midpoint = 2;

    /// <summary>Creates a band from the units of a band and the floaters and figures that start in it.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="first">The first unit of the band.</param>
    /// <param name="end">The index of the first unit after the band.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="height">The height of a column.</param>
    /// <param name="forced">What forced the band to end.</param>
    /// <returns>The band.</returns>
    private static FlowSlab CreateBand(FlowPaginationModel model, int first, int end, double top, double height, FlowBreakKind forced)
    {
        var units = model.Units;
        var last = units[end - 1];
        var limit = top + height;
        var nextTop = end < units.Count ? units[end].Top : double.PositiveInfinity;
        var window = Math.Max(Math.Min(nextTop, limit), last.Bottom);
        var bottom = ExtendOverObstacles(model, top, last.Bottom, window, limit, out var crossing);
        if (crossing > bottom)
        {
            bottom = TryFindCut(model, bottom, window, out var cut) ? Math.Max(cut, bottom) : crossing;
            if (end < units.Count)
            {
                units[end].Top = Math.Min(units[end].Top, bottom);
            }
        }

        var start = units[first].TextStart;
        var stop = last.TextEnd;
        IncludeFloaterText(model, top, bottom, ref start, ref stop);
        return new(top, bottom, start, stop, forced);
    }

    /// <summary>Extends the bottom of a band so that it holds the floaters and figures that start in it and fit the column.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="bottom">The bottom of the last unit of the band.</param>
    /// <param name="window">The coordinate below which a floater or figure starts in the band: the top of the next unit or the bottom of the column.</param>
    /// <param name="limit">The bottom of the column.</param>
    /// <param name="crossing">Receives the bottom of the lowest floater that starts in the band and reaches below the column, or negative infinity.</param>
    /// <returns>The bottom of the band.</returns>
    private static double ExtendOverObstacles(FlowPaginationModel model, double top, double bottom, double window, double limit, out double crossing)
    {
        crossing = double.NegativeInfinity;
        var result = bottom;
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var obstacle = obstacles[index];
            if (obstacle.Bottom <= top + Tolerance || obstacle.Top >= window - Tolerance || (obstacle.Top < top - Tolerance && !obstacle.IsSplittable))
            {
                continue;
            }

            if (obstacle.IsSplittable && obstacle.Bottom > limit + Tolerance)
            {
                crossing = Math.Max(crossing, obstacle.Bottom);
                continue;
            }

            result = Math.Max(result, obstacle.Bottom);
        }

        return result;
    }

    /// <summary>Finds the lowest coordinate in a range at which the document can be cut without cutting a line of a floater or the inside of a figure.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="low">The lowest coordinate.</param>
    /// <param name="high">The highest coordinate.</param>
    /// <param name="cut">Receives the coordinate.</param>
    /// <returns>Whether a coordinate was found.</returns>
    private static bool TryFindCut(FlowPaginationModel model, double low, double high, out double cut)
    {
        cut = double.NegativeInfinity;
        TryCandidate(model, low, high, high, ref cut);
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var lines = obstacles[index].Lines;
            for (var line = 0; lines is not null && line < lines.Length; line += FlowObstacle.LineStride)
            {
                TryCandidate(model, low, high, lines[line], ref cut);
                TryCandidate(model, low, high, lines[line + 1], ref cut);
            }
        }

        return cut >= low - Tolerance;
    }

    /// <summary>Takes a coordinate as the cut when it lies in the range, is higher than the best so far and cuts nothing.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="low">The lowest coordinate.</param>
    /// <param name="high">The highest coordinate.</param>
    /// <param name="candidate">The coordinate.</param>
    /// <param name="best">The best coordinate so far.</param>
    private static void TryCandidate(FlowPaginationModel model, double low, double high, double candidate, ref double best)
    {
        if (candidate < low - Tolerance || candidate > high + Tolerance || candidate <= best || !IsValidCut(model, candidate))
        {
            return;
        }

        best = candidate;
    }

    /// <summary>Checks that no line of a floater and no figure is cut by a coordinate.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>Whether the document can be cut there.</returns>
    private static bool IsValidCut(FlowPaginationModel model, double y)
    {
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var obstacle = obstacles[index];
            if (obstacle.Lines is { } lines)
            {
                if (IsCrossed(lines, y))
                {
                    return false;
                }
            }
            else if (obstacle.Top + Tolerance < y && y < obstacle.Bottom - Tolerance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Decides where a boundary inside a floater goes: it stays when the band can end inside the floater, otherwise it moves above the unit before it.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="boundary">The index of the first unit of the next band.</param>
    /// <param name="limit">The bottom of the column.</param>
    /// <returns>The boundary itself or the one before it.</returns>
    private static int MoveOutOfFloater(FlowPaginationModel model, int boundary, double limit)
    {
        var units = model.Units;
        var high = Math.Min(units[boundary].Top, limit);
        return TryFindCut(model, units[boundary - 1].Bottom, Math.Max(high, units[boundary - 1].Bottom), out _) ? boundary : boundary - 1;
    }

    /// <summary>Widens the text range of a band to the lines of the floaters that lie in it.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="top">The top of the band.</param>
    /// <param name="bottom">The bottom of the band.</param>
    /// <param name="start">The first offset, which the lines of floaters can lower.</param>
    /// <param name="stop">The offset after the band, which the lines of floaters can raise.</param>
    private static void IncludeFloaterText(FlowPaginationModel model, double top, double bottom, ref int start, ref int stop)
    {
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var lines = obstacles[index].Lines;
            for (var line = 0; lines is not null && line < lines.Length; line += FlowObstacle.LineStride)
            {
                if (lines[line] < top - Tolerance || lines[line + 1] > bottom + Tolerance)
                {
                    continue;
                }

                start = Math.Min(start, (int)lines[line + FlowObstacle.LineStartOffset]);
                stop = Math.Max(stop, (int)lines[line + FlowObstacle.LineEndOffset]);
            }
        }
    }

    /// <summary>Adds bands for the floaters and figures that reach below the last band.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="slabs">The bands, to which the bands are added.</param>
    /// <param name="unitRanges">The text of the units of each band, to which an empty range is added for every new band.</param>
    /// <param name="height">The height of a column.</param>
    private static void AddTrailingBands(FlowPaginationModel model, List<FlowSlab> slabs, List<BandText> unitRanges, double height)
    {
        while (slabs.Count != 0)
        {
            var last = slabs[^1];
            var reach = GetTrailingReach(model, last.Bottom);
            if (reach <= last.Bottom + Tolerance)
            {
                return;
            }

            var bottom = reach;
            if (reach > last.Bottom + height + Tolerance && TryFindCut(model, last.Bottom, last.Bottom + height, out var cut) && cut > last.Bottom + Tolerance)
            {
                bottom = cut;
            }

            var start = int.MaxValue;
            var stop = int.MinValue;
            IncludeFloaterText(model, last.Bottom, bottom, ref start, ref stop);
            if (start > stop)
            {
                start = last.TextEnd;
                stop = last.TextEnd;
            }

            slabs.Add(new(last.Bottom, bottom, start, stop, FlowBreakKind.None));
            unitRanges.Add(default);
        }
    }

    /// <summary>Gets the lowest bottom of the floaters and figures that start below a coordinate or, for a floater, continue below it.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="bottom">The coordinate.</param>
    /// <returns>The lowest bottom, or the coordinate when nothing reaches below it.</returns>
    private static double GetTrailingReach(FlowPaginationModel model, double bottom)
    {
        var reach = bottom;
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            var obstacle = obstacles[index];
            if (obstacle.Bottom > reach && (obstacle.Top >= bottom - Tolerance || obstacle.IsSplittable))
            {
                reach = obstacle.Bottom;
            }
        }

        return reach;
    }

    /// <summary>Finds the text of each band that another band shows, for floaters cut between two bands.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="slabs">The bands, which receive their holes.</param>
    /// <param name="unitRanges">The text of the units of each band.</param>
    private static void AssignHoles(FlowPaginationModel model, List<FlowSlab> slabs, List<BandText> unitRanges)
    {
        if (!HasOverlappingRanges(slabs))
        {
            return;
        }

        var shown = new List<int>[slabs.Count];
        for (var band = 0; band < shown.Length; band++)
        {
            shown[band] = [];
            if (unitRanges[band].Start < unitRanges[band].End)
            {
                shown[band].Add(unitRanges[band].Start);
                shown[band].Add(unitRanges[band].End);
                RemoveLines(shown[band], unitRanges[band].Outside);
            }
        }

        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            if (obstacles[index].Lines is not null)
            {
                MoveFloaterText(obstacles[index], slabs, shown);
            }
        }

        for (var band = 0; band < slabs.Count; band++)
        {
            var holes = new List<int>();
            for (var other = 0; other < shown.Length; other++)
            {
                AddClippedRanges(holes, slabs[band], other == band ? null : shown[other]);
            }

            slabs[band] = slabs[band] with { Holes = holes.Count == 0 ? null : holes.ToArray() };
        }
    }

    /// <summary>Checks whether the text ranges of two bands overlap.</summary>
    /// <param name="slabs">The bands.</param>
    /// <returns>Whether a band starts before the end of an earlier band.</returns>
    private static bool HasOverlappingRanges(List<FlowSlab> slabs)
    {
        var reach = int.MinValue;
        for (var index = 0; index < slabs.Count; index++)
        {
            if (slabs[index].TextStart < reach)
            {
                return true;
            }

            reach = Math.Max(reach, slabs[index].TextEnd);
        }

        return false;
    }

    /// <summary>Takes the text of a floater out of the text that the bands show as part of their units, and gives each band the part of it that the lines of the floater in the band show.</summary>
    /// <param name="obstacle">The floater.</param>
    /// <param name="slabs">The bands.</param>
    /// <param name="shown">The text that each band shows, as pairs of the first offset and the offset after it.</param>
    private static void MoveFloaterText(in FlowObstacle obstacle, List<FlowSlab> slabs, List<int>[] shown)
    {
        for (var band = 0; band < shown.Length; band++)
        {
            RemoveRange(shown[band], obstacle.TextStart, obstacle.TextEnd);
        }

        var firstStarts = new int[slabs.Count];
        Array.Fill(firstStarts, int.MaxValue);
        var lines = obstacle.Lines!;
        for (var line = 0; line < lines.Length; line += FlowObstacle.LineStride)
        {
            var band = FindBandOf(slabs, (lines[line] + lines[line + 1]) / Midpoint);
            if (band >= 0)
            {
                firstStarts[band] = Math.Min(firstStarts[band], (int)lines[line + FlowObstacle.LineStartOffset]);
            }
        }

        var previous = -1;
        var previousStart = obstacle.TextStart;
        for (var band = 0; band < firstStarts.Length; band++)
        {
            if (firstStarts[band] == int.MaxValue)
            {
                continue;
            }

            if (previous >= 0)
            {
                shown[previous].Add(previousStart);
                shown[previous].Add(firstStarts[band]);
            }

            previous = band;
            previousStart = firstStarts[band];
        }

        if (previous >= 0)
        {
            shown[previous].Add(previousStart);
            shown[previous].Add(obstacle.TextEnd);
        }
    }

    /// <summary>Removes a range from a list of ranges.</summary>
    /// <param name="ranges">The pairs of the first offset and the offset after it.</param>
    /// <param name="start">The first offset of the range to remove.</param>
    /// <param name="end">The offset after the range to remove.</param>
    private static void RemoveRange(List<int> ranges, int start, int end)
    {
        var count = ranges.Count;
        for (var index = 0; index + 1 < count; index += FlowObstacle.RangeStride)
        {
            var from = ranges[index];
            var to = ranges[index + 1];
            if (to <= start || from >= end)
            {
                continue;
            }

            ranges[index] = to;
            ranges[index + 1] = to;
            if (from < start)
            {
                ranges.Add(from);
                ranges.Add(start);
            }

            if (to > end)
            {
                ranges.Add(end);
                ranges.Add(to);
            }
        }
    }

    /// <summary>Takes the text of the lines that another band shows out of the ranges that a band shows.</summary>
    /// <param name="ranges">The pairs of the first offset and the offset after it.</param>
    /// <param name="outside">Pairs of the first offset and the offset after the text to remove, or null.</param>
    private static void RemoveLines(List<int> ranges, int[]? outside)
    {
        for (var index = 0; outside is not null && index + 1 < outside.Length; index += FlowObstacle.RangeStride)
        {
            RemoveRange(ranges, outside[index], outside[index + 1]);
        }
    }

    /// <summary>Adds the ranges that lie in the range of a band as holes of it.</summary>
    /// <param name="holes">The holes of the band.</param>
    /// <param name="slab">The band.</param>
    /// <param name="ranges">The pairs of the first offset and the offset after it, or null.</param>
    private static void AddClippedRanges(List<int> holes, in FlowSlab slab, List<int>? ranges)
    {
        for (var index = 0; ranges is not null && index + 1 < ranges.Count; index += FlowObstacle.RangeStride)
        {
            var from = Math.Max(ranges[index], slab.TextStart);
            var to = Math.Min(ranges[index + 1], slab.TextEnd);
            if (from >= to)
            {
                continue;
            }

            holes.Add(from);
            holes.Add(to);
        }
    }

    /// <summary>Finds the band that holds a coordinate.</summary>
    /// <param name="slabs">The bands.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>The index of the band, or -1.</returns>
    private static int FindBandOf(List<FlowSlab> slabs, double y)
    {
        for (var index = 0; index < slabs.Count; index++)
        {
            if (y >= slabs[index].Top - Tolerance && y < slabs[index].Bottom)
            {
                return index;
            }
        }

        return -1;
    }
}
