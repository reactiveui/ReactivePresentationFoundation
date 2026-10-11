// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// Finds where the floaters of a paginated document are cut.
/// The planner decides every cut on the layout it is given, in which the pieces of a floater are measured as if the floater continued below its piece in the column.
/// A cut that is no longer needed is not made again.
/// </summary>
internal static class FlowFloaterCuts
{
    /// <summary>Adds the cuts of the floaters that the planner made in a layout to a set of hints.</summary>
    /// <param name="hints">The hints that receive the cuts.</param>
    /// <param name="cuts">The cuts the planner made in the layout, or null when floaters are cut as one box.</param>
    internal static void AddBreaks(FlowFigureHints hints, List<FlowFloaterBreak>? cuts)
    {
        for (var index = 0; cuts is not null && index < cuts.Count; index++)
        {
            hints.AddBreak(cuts[index]);
        }

        hints.SortBreaks();
    }

    /// <summary>Finds the first top level block from which the layout has to be made again because floaters are cut differently.</summary>
    /// <param name="next">The cuts that the layout asks for.</param>
    /// <param name="current">The cuts the layout was made with, or null.</param>
    /// <param name="model">The laid out document, which tells in which block each floater is.</param>
    /// <returns>The index of the block, or <see cref="int.MaxValue"/> when no floater of the layout is cut differently.</returns>
    internal static int FindRestartBlock(FlowFigureHints next, FlowFigureHints? current, FlowPaginationModel model)
    {
        var floaters = new List<int>();
        next.FindDifferentFloaters(current, floaters);
        var restart = int.MaxValue;
        var obstacles = model.Obstacles;
        for (var index = 0; index < obstacles.Count; index++)
        {
            if (obstacles[index].Floater >= 0 && floaters.BinarySearch(obstacles[index].Floater) >= 0)
            {
                restart = Math.Min(restart, obstacles[index].Block);
            }
        }

        return restart;
    }
}
