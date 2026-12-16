// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Compares what two sets of hints make a layout do, exactly.</content>
internal sealed partial class FlowFigureHints
{
    /// <summary>Checks whether two sets of hints, either of which can be missing, hold the same parts of figures in other columns.</summary>
    /// <param name="first">The first hints, or null for no hints.</param>
    /// <param name="second">The second hints, or null for no hints.</param>
    /// <returns>Whether both hold the same areas in the same order, exactly.</returns>
    internal static bool AreGhostsIdentical(FlowFigureHints? first, FlowFigureHints? second)
    {
        var count = first?._ghosts.Count ?? 0;
        if (count != (second?._ghosts.Count ?? 0))
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (first!._ghosts[index] != second!._ghosts[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the first anchor whose figure a layout places differently with one set of hints than with another one.</summary>
    /// <param name="first">The first hints, or null for no hints.</param>
    /// <param name="second">The second hints, or null for no hints.</param>
    /// <returns>The least UTF-16 offset of an anchor whose top or column differs exactly; <see cref="int.MaxValue"/> when no figure differs.</returns>
    internal static int FindFirstFigureDifference(FlowFigureHints? first, FlowFigureHints? second) =>
        Math.Min(FindFirstDifferenceFrom(first, second), FindFirstDifferenceFrom(second, first));

    /// <summary>Finds the first anchor of the figures of one set of hints that another set places differently.</summary>
    /// <param name="hints">The hints whose figures are looked at, or null.</param>
    /// <param name="other">The hints they are compared with, or null.</param>
    /// <returns>The least UTF-16 offset of an anchor whose top or column differs exactly; <see cref="int.MaxValue"/> when none does.</returns>
    private static int FindFirstDifferenceFrom(FlowFigureHints? hints, FlowFigureHints? other)
    {
        var least = int.MaxValue;
        if (hints is null)
        {
            return least;
        }

        foreach (var pair in hints._figures)
        {
            if (pair.Key < least && !IsSameHint(pair.Value, other, pair.Key))
            {
                least = pair.Key;
            }
        }

        return least;
    }

    /// <summary>Checks whether a layout places a figure the same way with two hints; a figure without a hint stays at its anchor line in the first column.</summary>
    /// <param name="hint">The hint.</param>
    /// <param name="other">The other set of hints, or null.</param>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <returns>Whether the tops and columns are the same, exactly.</returns>
    private static bool IsSameHint(in FigureHint hint, FlowFigureHints? other, int anchorOffset)
    {
        var compared = new FigureHint(double.NaN, 0);
        if (other is not null && other._figures.TryGetValue(anchorOffset, out var found))
        {
            compared = found;
        }

        return hint.Column == compared.Column && BitConverter.DoubleToInt64Bits(hint.Top) == BitConverter.DoubleToInt64Bits(compared.Top);
    }
}
