// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Holds the vertical positions that the paginator found for figures that move to the next column.</summary>
internal sealed class FlowFigureHints
{
    /// <summary>The tolerance below which two positions are the same.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Stores the top of the margin box of each figure, by the UTF-16 offset of its anchor.</summary>
    private readonly Dictionary<int, double> _tops = [];

    /// <summary>Gets the number of figures that have a position.</summary>
    internal int Count => _tops.Count;

    /// <summary>Sets the top of the margin box of a figure.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <param name="top">The top of the margin box in the coordinates of the document, without the vertical offset of the figure.</param>
    internal void Set(int anchorOffset, double top) => _tops[anchorOffset] = top;

    /// <summary>Gets the top of the margin box of a figure.</summary>
    /// <param name="anchorOffset">The UTF-16 offset of the anchor of the figure.</param>
    /// <param name="top">Receives the top.</param>
    /// <returns>Whether the figure has a position.</returns>
    internal bool TryGetTop(int anchorOffset, out double top) => _tops.TryGetValue(anchorOffset, out top);

    /// <summary>Checks whether another set of hints holds the same positions.</summary>
    /// <param name="other">The other hints, or null.</param>
    /// <returns>Whether every figure has the same position in both.</returns>
    internal bool IsSameAs(FlowFigureHints? other)
    {
        if (other is null || other._tops.Count != _tops.Count)
        {
            return false;
        }

        foreach (var pair in _tops)
        {
            if (!other._tops.TryGetValue(pair.Key, out var top) || Math.Abs(top - pair.Value) > Tolerance)
            {
                return false;
            }
        }

        return true;
    }
}
