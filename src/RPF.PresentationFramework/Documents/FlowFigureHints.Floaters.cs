// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>The cuts of floaters that continue in the next column.</content>
internal sealed partial class FlowFigureHints
{
    /// <summary>Stores the cuts of floaters ordered by floater and offset, or null when there are none.</summary>
    private List<FlowFloaterBreak>? _breaks;

    /// <summary>Gets the number of cuts of floaters.</summary>
    internal int BreakCount => _breaks?.Count ?? 0;

    /// <summary>Gets a value indicating whether the hints hold cuts of floaters only: no place of a figure and no part of a figure in another column.</summary>
    internal bool IsFloaterOnly => _figures.Count == 0 && _ghosts.Count == 0 && ColumnStartCount == 0;

    /// <summary>Checks whether two sets of hints, either of which can be missing, hold the same cuts for the floaters before a floater.</summary>
    /// <param name="first">The first hints, or null for no hints.</param>
    /// <param name="second">The second hints, or null for no hints.</param>
    /// <param name="floaterLimit">The ordinal of the first floater that is not compared.</param>
    /// <returns>Whether the cuts of the floaters before the limit are the same.</returns>
    internal static bool AreBreaksSameBefore(FlowFigureHints? first, FlowFigureHints? second, int floaterLimit) =>
        first is not null ? first.AreBreaksSameBefore(second, floaterLimit) : second is null || second.AreBreaksSameBefore(null, floaterLimit);

    /// <summary>Adds a cut of a floater; <see cref="SortBreaks"/> puts the cuts in order when all are added.</summary>
    /// <param name="value">The cut.</param>
    internal void AddBreak(in FlowFloaterBreak value) => (_breaks ??= []).Add(value);

    /// <summary>Puts the cuts in order and removes a cut that was added twice.</summary>
    internal void SortBreaks()
    {
        if (_breaks is null || _breaks.Count <= 1)
        {
            return;
        }

        var breaks = _breaks;
        breaks.Sort(CompareBreaks);
        var kept = 1;
        for (var index = 1; index < breaks.Count; index++)
        {
            var previous = breaks[kept - 1];
            if (previous.Floater == breaks[index].Floater && previous.Offset == breaks[index].Offset)
            {
                continue;
            }

            breaks[kept] = breaks[index];
            kept++;
        }

        breaks.RemoveRange(kept, breaks.Count - kept);
    }

    /// <summary>Gets a cut.</summary>
    /// <param name="index">The index of the cut among the cuts in order.</param>
    /// <returns>The cut.</returns>
    internal FlowFloaterBreak GetBreak(int index) => _breaks![index];

    /// <summary>Finds the first cut of a floater.</summary>
    /// <param name="floater">The ordinal of the floater.</param>
    /// <returns>The index of its first cut, or -1 when the floater is not cut.</returns>
    internal int FindBreaks(int floater)
    {
        if (_breaks is not { } breaks)
        {
            return -1;
        }

        var low = 0;
        var high = breaks.Count;
        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            if (breaks[middle].Floater < floater)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low < breaks.Count && breaks[low].Floater == floater ? low : -1;
    }

    /// <summary>Checks whether another set of hints holds the same cuts of floaters.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <returns>Whether every cut has the same floater, offset and place in both.</returns>
    internal bool AreBreaksSame(FlowFigureHints? other)
    {
        var count = BreakCount;
        if (count != (other?.BreakCount ?? 0))
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (!IsSameBreak(_breaks![index], other!._breaks![index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether another set of hints holds the same cuts for the floaters before a floater.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <param name="floaterLimit">The ordinal of the first floater that is not compared.</param>
    /// <returns>Whether the cuts of the floaters before the limit are the same.</returns>
    internal bool AreBreaksSameBefore(FlowFigureHints? other, int floaterLimit)
    {
        var count = BreakCount;
        var otherCount = other?.BreakCount ?? 0;
        var index = 0;
        while (true)
        {
            var mine = index < count && _breaks![index].Floater < floaterLimit;
            var theirs = index < otherCount && other!._breaks![index].Floater < floaterLimit;
            if (mine != theirs)
            {
                return false;
            }

            if (!mine)
            {
                return true;
            }

            if (!IsSameBreak(_breaks![index], other!._breaks![index]))
            {
                return false;
            }

            index++;
        }
    }

    /// <summary>Lists the floaters that another set of hints cuts differently.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <param name="floaters">Receives the ordinals of the floaters that have other cuts, in order.</param>
    internal void FindDifferentFloaters(FlowFigureHints? other, List<int> floaters)
    {
        var count = BreakCount;
        var otherCount = other?.BreakCount ?? 0;
        var mine = 0;
        var theirs = 0;
        while (mine < count || theirs < otherCount)
        {
            var floater = Math.Min(mine < count ? _breaks![mine].Floater : int.MaxValue, theirs < otherCount ? other!._breaks![theirs].Floater : int.MaxValue);
            if (!SkipSameCuts(other, floater, ref mine, ref theirs))
            {
                floaters.Add(floater);
            }
        }
    }

    /// <summary>Copies the places of figures and the parts of figures in other columns into another set of hints.</summary>
    /// <param name="target">The hints that receive them.</param>
    internal void CopyFiguresTo(FlowFigureHints target)
    {
        foreach (var pair in _figures)
        {
            target._figures[pair.Key] = pair.Value;
        }

        target._ghosts.AddRange(_ghosts);
        if (_columnStarts is not null)
        {
            (target._columnStarts ??= []).AddRange(_columnStarts);
        }
    }

    /// <summary>Checks whether another set of hints knows the same places of figures and the same parts of figures in other columns.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <returns>Whether the figures are the same; the cuts of floaters are not compared.</returns>
    internal bool AreFiguresSameAs(FlowFigureHints? other) => other is null
        ? _figures.Count == 0 && _ghosts.Count == 0 && ColumnStartCount == 0
        : other._figures.Count == _figures.Count
            && other._ghosts.Count == _ghosts.Count
            && other.ColumnStartCount == ColumnStartCount
            && AreFiguresSame(other)
            && AreGhostsSame(other)
            && AreColumnStartsSame(other);

    /// <summary>Checks whether the cut at an index belongs to a floater.</summary>
    /// <param name="hints">The hints, or null for no hints.</param>
    /// <param name="index">The index of the cut.</param>
    /// <param name="floater">The ordinal of the floater.</param>
    /// <returns>Whether the hints hold a cut at the index and it belongs to the floater.</returns>
    private static bool HasBreakOf(FlowFigureHints? hints, int index, int floater) =>
        hints is { _breaks: { } breaks } && index < breaks.Count && breaks[index].Floater == floater;

    /// <summary>Orders two cuts by floater and offset.</summary>
    /// <param name="first">The first cut.</param>
    /// <param name="second">The second cut.</param>
    /// <returns>A negative number when the first comes first.</returns>
    private static int CompareBreaks(FlowFloaterBreak first, FlowFloaterBreak second) =>
        first.Floater != second.Floater ? first.Floater.CompareTo(second.Floater) : first.Offset.CompareTo(second.Offset);

    /// <summary>Checks whether two cuts are the same.</summary>
    /// <param name="first">The first cut.</param>
    /// <param name="second">The second cut.</param>
    /// <returns>Whether floater and offset are equal and the places differ by less than the tolerance.</returns>
    private static bool IsSameBreak(in FlowFloaterBreak first, in FlowFloaterBreak second) =>
        first.Floater == second.Floater && first.Offset == second.Offset && Math.Abs(first.Boundary - second.Boundary) <= Tolerance;

    /// <summary>Moves past the cuts of one floater in both sets of hints and tells whether they are the same.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <param name="floater">The ordinal of the floater.</param>
    /// <param name="mine">The index of the first cut of the floater in these hints, which moves past its cuts.</param>
    /// <param name="theirs">The index of the first cut of the floater in the other hints, which moves past its cuts.</param>
    /// <returns>Whether both sets hold the same cuts for the floater.</returns>
    private bool SkipSameCuts(FlowFigureHints? other, int floater, ref int mine, ref int theirs)
    {
        var same = true;
        while (true)
        {
            var hasMine = HasBreakOf(this, mine, floater);
            var hasTheirs = HasBreakOf(other, theirs, floater);
            if (!hasMine && !hasTheirs)
            {
                return same;
            }

            same &= hasMine && hasTheirs && IsSameBreak(_breaks![mine], other!._breaks![theirs]);
            mine += hasMine ? 1 : 0;
            theirs += hasTheirs ? 1 : 0;
        }
    }
}
