// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>The part of the planner that follows the figures that leave no room beside them.</content>
internal static partial class FlowPaginationPlanner
{
    /// <summary>Starts a column at the anchor line of each figure that has no room beside it, so the line moves to the next column.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="hints">The hints the document was laid out with, or null.</param>
    private static void ApplyColumnStarts(FlowPaginationModel model, FlowFigureHints? hints)
    {
        var count = hints?.ColumnStartCount ?? 0;
        var units = model.Units;
        var unit = 0;
        for (var index = 0; index < count; index++)
        {
            var anchor = hints!.GetColumnStart(index);
            while (unit < units.Count && units[unit].TextEnd <= anchor)
            {
                unit++;
            }

            if (unit < units.Count && units[unit].BreakBefore == FlowBreakKind.None)
            {
                units[unit].BreakBefore = FlowBreakKind.Column;
            }
        }
    }

    /// <summary>Gets the top of the band that starts at a unit, which lies above the unit below a part of a figure that keeps text away.</summary>
    /// <param name="unitTop">The top of the first unit of the band.</param>
    /// <param name="slabs">The bands so far.</param>
    /// <param name="hints">The hints the document was laid out with, or null.</param>
    /// <returns>The top of the band.</returns>
    private static double GetBandTop(double unitTop, List<FlowSlab> slabs, FlowFigureHints? hints)
    {
        if (hints?.Ghosts is not { } ghosts)
        {
            return unitTop;
        }

        var floor = slabs.Count == 0 ? double.NegativeInfinity : slabs[^1].Bottom;
        var result = unitTop;
        for (var index = 0; index < ghosts.Count; index++)
        {
            var ghost = ghosts[index];
            if (ghost.Wrap == WrapDirection.None && Math.Abs(ghost.Bottom - unitTop) <= Tolerance && ghost.Origin >= floor - Tolerance && ghost.Origin < result)
            {
                result = ghost.Origin;
            }
        }

        return result;
    }
}
