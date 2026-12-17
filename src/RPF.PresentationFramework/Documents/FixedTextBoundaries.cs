// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// The offsets of a text where a unit of text starts or ends, for the ranges of the UI Automation text pattern of the text of a control (see
/// <c>FlowTextBoundaries</c>). The ranges of a fixed document move over the positions of its text and the lines and pages of its text view instead.
/// </summary>
/// <param name="stops">The stops in ascending order, from the start of the text to its end.</param>
internal sealed class FixedTextBoundaries(List<int> stops)
{
    /// <summary>Gets the first boundary that is not before a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary.</returns>
    internal int AtOrAfter(int stop)
    {
        var index = stops.BinarySearch(stop);
        return stops[index >= 0 ? index : Math.Min(~index, stops.Count - 1)];
    }

    /// <summary>Gets the last boundary that is not after a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary.</returns>
    internal int AtOrBefore(int stop)
    {
        var index = stops.BinarySearch(stop);
        return stops[index >= 0 ? index : Math.Max(~index - 1, 0)];
    }

    /// <summary>Gets the first boundary after a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary, or the stop when there is none.</returns>
    internal int After(int stop)
    {
        var index = stops.BinarySearch(stop);
        var next = index >= 0 ? index + 1 : ~index;
        return next < stops.Count ? stops[next] : stop;
    }

    /// <summary>Gets the last boundary before a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary, or the stop when there is none.</returns>
    internal int Before(int stop)
    {
        var index = stops.BinarySearch(stop);
        var previous = (index >= 0 ? index : ~index) - 1;
        return previous >= 0 ? stops[previous] : stop;
    }
}
