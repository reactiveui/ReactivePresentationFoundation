// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Holds what the paginator found for the figures after one layout: where figures that move go, the column of each figure, and the parts of figures that reach into other columns.</summary>
internal sealed partial class FlowFigureHints
{
    /// <summary>The tolerance below which two positions are the same.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Stores what is known of each figure, by the UTF-16 offset of its anchor.</summary>
    private readonly Dictionary<int, FigureHint> _figures = [];

    /// <summary>Stores the parts of figures that reach into a column from another one, in the coordinates of the document laid out in one column.</summary>
    private readonly List<FlowExclusion> _ghosts = [];

    /// <summary>Stores the UTF-16 offsets of the anchors of figures whose anchor line starts a column, in document order, or null when there are none.</summary>
    private List<int>? _columnStarts;

    /// <summary>Gets the number of figures that have a hint.</summary>
    internal int Count => _figures.Count;

    /// <summary>Gets the number of places the hints hold: figures that have a hint, parts of figures in other columns and cuts of floaters.</summary>
    internal int Size => _figures.Count + _ghosts.Count + BreakCount + ColumnStartCount;

    /// <summary>Gets the number of figures whose anchor line starts a column.</summary>
    internal int ColumnStartCount => _columnStarts?.Count ?? 0;

    /// <summary>Gets the parts of figures that reach into a column from another one, or null when there are none.</summary>
    internal List<FlowExclusion>? Ghosts => _ghosts.Count == 0 ? null : _ghosts;

    /// <summary>Sets what is known of a figure.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <param name="top">The top of the margin box in the coordinates of the document, without the vertical offset of the figure, or NaN when the figure stays at its anchor line.</param>
    /// <param name="column">The zero based index of the column of its page that the figure sits in.</param>
    internal void Set(int anchorOffset, double top, int column) => _figures[anchorOffset] = new(top, column);

    /// <summary>Gets the top of the margin box of a figure.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <param name="top">Receives the top.</param>
    /// <returns>Whether the figure has a position.</returns>
    internal bool TryGetTop(int anchorOffset, out double top)
    {
        if (_figures.TryGetValue(anchorOffset, out var hint) && !double.IsNaN(hint.Top))
        {
            top = hint.Top;
            return true;
        }

        top = 0;
        return false;
    }

    /// <summary>Gets the column of a figure.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <returns>The zero based index of the column of its page that the figure sits in; the first column when nothing is known.</returns>
    internal int GetColumn(int anchorOffset) => _figures.TryGetValue(anchorOffset, out var hint) ? hint.Column : 0;

    /// <summary>Records that the line of the anchor of a figure starts a column: the figure leaves no room beside it, so its anchor line moves to the next column with it.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    internal void AddColumnStart(int anchorOffset) => (_columnStarts ??= []).Add(anchorOffset);

    /// <summary>Checks whether the anchor line of a figure starts a column.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <returns>Whether the offset was recorded.</returns>
    internal bool HasColumnStart(int anchorOffset) => _columnStarts?.Contains(anchorOffset) == true;

    /// <summary>Gets the offsets of the anchors of the figures whose anchor line starts a column.</summary>
    /// <param name="index">The index among the figures in document order.</param>
    /// <returns>The UTF-16 offset of the anchor.</returns>
    internal int GetColumnStart(int index) => _columnStarts![index];

    /// <summary>Adds the part of a figure that reaches into a column from another one.</summary>
    /// <param name="ghost">The area, in the coordinates of the document laid out in one column.</param>
    internal void AddGhost(in FlowExclusion ghost) => _ghosts.Add(ghost);

    /// <summary>Checks whether another set of hints holds the same positions.</summary>
    /// <param name="other">The other hints, or null for no hints.</param>
    /// <returns>Whether every figure has the same position and every floater the same cuts in both.</returns>
    internal bool IsSameAs(FlowFigureHints? other) => AreFiguresSameAs(other) && AreBreaksSame(other);

    /// <summary>Checks whether two tops are the same: both are missing, or both are present and differ by less than the tolerance.</summary>
    /// <param name="first">The first top.</param>
    /// <param name="second">The second top.</param>
    /// <returns>Whether the tops are the same.</returns>
    private static bool IsSameTop(double first, double second) => double.IsNaN(first) ? double.IsNaN(second) : Math.Abs(first - second) <= Tolerance;

    /// <summary>Checks whether two areas are the same.</summary>
    /// <param name="first">The first area.</param>
    /// <param name="second">The second area.</param>
    /// <returns>Whether the edges differ by less than the tolerance and the wrap direction is the same.</returns>
    private static bool IsSameArea(in FlowExclusion first, in FlowExclusion second) =>
        Math.Abs(first.Top - second.Top) <= Tolerance
        && Math.Abs(first.Bottom - second.Bottom) <= Tolerance
        && Math.Abs(first.Left - second.Left) <= Tolerance
        && Math.Abs(first.Right - second.Right) <= Tolerance
        && first.Wrap == second.Wrap;

    /// <summary>Checks whether another set of hints knows the same figures at the same places.</summary>
    /// <param name="other">The other hints.</param>
    /// <returns>Whether every figure of this set has the same top and column in the other.</returns>
    private bool AreFiguresSame(FlowFigureHints other)
    {
        foreach (var pair in _figures)
        {
            if (!other._figures.TryGetValue(pair.Key, out var hint) || hint.Column != pair.Value.Column || !IsSameTop(hint.Top, pair.Value.Top))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether another set of hints holds the same parts of figures in the same order.</summary>
    /// <param name="other">The other hints.</param>
    /// <returns>Whether the parts are the same.</returns>
    private bool AreGhostsSame(FlowFigureHints other)
    {
        for (var index = 0; index < _ghosts.Count; index++)
        {
            if (!IsSameArea(_ghosts[index], other._ghosts[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether another set of hints holds the same anchors that start a column.</summary>
    /// <param name="other">The other hints.</param>
    /// <returns>Whether the anchors are the same, in the same order.</returns>
    private bool AreColumnStartsSame(FlowFigureHints other)
    {
        for (var index = 0; index < ColumnStartCount; index++)
        {
            if (_columnStarts![index] != other._columnStarts![index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>What is known of one figure.</summary>
    /// <param name="Top">The top of the margin box, or NaN.</param>
    /// <param name="Column">The index of the column of its page.</param>
    private readonly record struct FigureHint(double Top, int Column);
}
