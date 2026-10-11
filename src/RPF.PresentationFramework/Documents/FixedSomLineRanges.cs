// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMLineRanges.cs.
namespace System.Windows.Documents;

/// <summary>The ruling lines of a page that lie at one coordinate, stored as sorted, separate ranges along the line.</summary>
internal sealed class FixedSomLineRanges
{
    /// <summary>Lines that are closer than this are taken to be one line.</summary>
    internal const double MinLineSeparation = 3;

    /// <summary>Gets or sets the coordinate across the lines: the x value of vertical lines, the y value of horizontal lines.</summary>
    internal double Line { get; set; }

    /// <summary>Gets where the ranges start; each start is smaller than its end.</summary>
    internal List<double> Start { get; } = [];

    /// <summary>Gets where the ranges end; each end is smaller than the next start.</summary>
    internal List<double> End { get; } = [];

    /// <summary>Gets the number of ranges.</summary>
    internal int Count => Start.Count;

    /// <summary>Adds a range along the line and merges it with the ranges that it touches.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    internal void AddRange(double start, double end)
    {
        for (var index = 0; index < Start.Count;)
        {
            if (start > End[index] + MinLineSeparation)
            {
                index++;
            }
            else if (end + MinLineSeparation < Start[index])
            {
                Start.Insert(index, start);
                End.Insert(index, end);
                return;
            }
            else
            {
                start = Math.Min(start, Start[index]);
                end = Math.Max(end, End[index]);
                Start.RemoveAt(index);
                End.RemoveAt(index);
            }
        }

        Start.Add(start);
        End.Add(end);
    }

    /// <summary>Finds the range that holds a position along the line.</summary>
    /// <param name="line">The position along the line.</param>
    /// <returns>The index of the range, or -1 when no range holds the position.</returns>
    internal int GetLineAt(double line)
    {
        var startIndex = 0;
        var endIndex = Start.Count - 1;
        while (endIndex > startIndex)
        {
            var index = (startIndex + endIndex) >> 1;
            if (line > End[index])
            {
                startIndex = index + 1;
            }
            else
            {
                endIndex = index;
            }
        }

        return startIndex == endIndex && startIndex < Start.Count && line <= End[startIndex] && line >= Start[startIndex] ? startIndex : -1;
    }
}
