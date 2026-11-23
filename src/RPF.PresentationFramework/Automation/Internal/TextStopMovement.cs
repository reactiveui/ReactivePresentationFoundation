// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>Moves and expands ranges over the boundaries of a text unit; shared by the text ranges of fixed and flow text.</summary>
internal static class TextStopMovement
{
    /// <summary>Expands a range to the boundaries of a unit.</summary>
    /// <param name="boundaries">The boundaries of the unit.</param>
    /// <param name="start">The start stop of the range.</param>
    /// <param name="end">The end stop of the range.</param>
    /// <returns>The start of the unit that holds the start and the end of the unit that holds the end; the unit at the start of an empty range.</returns>
    internal static (int Start, int End) Expand(FixedTextBoundaries boundaries, int start, int end)
    {
        var first = boundaries.AtOrBefore(start);
        if (start != end)
        {
            return (first, boundaries.AtOrAfter(end));
        }

        var last = boundaries.After(first);
        return last != first ? (first, last) : (boundaries.Before(first), first);
    }

    /// <summary>Moves a range by whole units.</summary>
    /// <param name="boundaries">The boundaries of the unit.</param>
    /// <param name="start">The start stop of the range.</param>
    /// <param name="end">The end stop of the range.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The new start and end, and the number of units that the range moved by.</returns>
    internal static (int Start, int End, int Moved) Move(FixedTextBoundaries boundaries, int start, int end, int count)
    {
        (start, end) = Expand(boundaries, start, end);
        var moved = 0;
        while (moved < count && boundaries.After(end) != end)
        {
            start = end;
            end = boundaries.After(end);
            moved++;
        }

        while (moved > count && boundaries.Before(start) != start)
        {
            end = start;
            start = boundaries.Before(start);
            moved--;
        }

        return (start, end, moved);
    }

    /// <summary>Moves one end of a range by whole units.</summary>
    /// <param name="boundaries">The boundaries of the unit.</param>
    /// <param name="stop">The stop of the end.</param>
    /// <param name="count">The number of units; negative to move back.</param>
    /// <returns>The new stop and the number of units that the end moved by.</returns>
    internal static (int Stop, int Moved) MoveStop(FixedTextBoundaries boundaries, int stop, int count)
    {
        var moved = 0;
        for (; moved < count && boundaries.After(stop) != stop; moved++)
        {
            stop = boundaries.After(stop);
        }

        for (; moved > count && boundaries.Before(stop) != stop; moved--)
        {
            stop = boundaries.Before(stop);
        }

        return (stop, moved);
    }

    /// <summary>Finds the first or the last stretch of consecutive flags that are set.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="backward">True to find the last stretch.</param>
    /// <returns>The first and the last index of the stretch, or -1 for both when no flag is set.</returns>
    internal static (int From, int To) FindSequence(bool[] flags, bool backward)
    {
        var step = backward ? -1 : 1;
        var index = backward ? flags.Length - 1 : 0;
        while ((uint)index < (uint)flags.Length && !flags[index])
        {
            index += step;
        }

        if ((uint)index >= (uint)flags.Length)
        {
            return (-1, -1);
        }

        var edge = index;
        while ((uint)(edge + step) < (uint)flags.Length && flags[edge + step])
        {
            edge += step;
        }

        return backward ? (edge, index) : (index, edge);
    }
}
