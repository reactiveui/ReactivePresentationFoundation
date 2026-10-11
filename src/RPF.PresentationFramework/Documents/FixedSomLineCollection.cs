// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMLineCollection.cs.
namespace System.Windows.Documents;

/// <summary>The horizontal and vertical ruling lines of a page; they separate blocks of text and form the cells of tables.</summary>
internal sealed class FixedSomLineCollection
{
    /// <summary>The share of the length of a text box that a line may fall short of it at each end and still separate it.</summary>
    private const double FudgeFactor = 0.1;

    /// <summary>The distance from a stored line within which a line counts as the same line.</summary>
    private const double MaxSeparation = HalfSeparation * FixedSomLineRanges.MinLineSeparation;

    /// <summary>The factor of the line separation that a line may be away from a stored line to count as the same line.</summary>
    private const double HalfSeparation = 0.5;

    /// <summary>Gets the horizontal lines sorted by their y value.</summary>
    internal List<FixedSomLineRanges> HorizontalLines { get; } = [];

    /// <summary>Gets the vertical lines sorted by their x value.</summary>
    internal List<FixedSomLineRanges> VerticalLines { get; } = [];

    /// <summary>Gets whether a vertical line separates the left and the right edge of a box.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    /// <returns>True when a vertical line between the edges covers the height of the box.</returns>
    internal bool IsVerticallySeparated(double left, double top, double right, double bottom) => IsSeparated(VerticalLines, left, top, right, bottom);

    /// <summary>Gets whether a horizontal line separates the top and the bottom edge of a box.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    /// <returns>True when a horizontal line between the edges covers the width of the box.</returns>
    internal bool IsHorizontallySeparated(double left, double top, double right, double bottom) => IsSeparated(HorizontalLines, top, left, bottom, right);

    /// <summary>Adds a vertical line.</summary>
    /// <param name="point1">The first end of the line.</param>
    /// <param name="point2">The second end of the line.</param>
    internal void AddVertical(Point point1, Point point2) => AddLineToRanges(VerticalLines, point1.X, point1.Y, point2.Y);

    /// <summary>Adds a horizontal line.</summary>
    /// <param name="point1">The first end of the line.</param>
    /// <param name="point2">The second end of the line.</param>
    internal void AddHorizontal(Point point1, Point point2) => AddLineToRanges(HorizontalLines, point1.Y, point1.X, point2.X);

    /// <summary>Adds a line to the stored lines, merging it with a line at nearly the same coordinate.</summary>
    /// <param name="ranges">The stored lines.</param>
    /// <param name="line">The coordinate across the line.</param>
    /// <param name="start">The first end along the line.</param>
    /// <param name="end">The second end along the line.</param>
    private static void AddLineToRanges(List<FixedSomLineRanges> ranges, double line, double start, double end)
    {
        if (start > end)
        {
            (start, end) = (end, start);
        }

        for (var index = 0; index < ranges.Count; index++)
        {
            if (line < ranges[index].Line - MaxSeparation)
            {
                ranges.Insert(index, CreateRanges(line, start, end));
                return;
            }

            if (line < ranges[index].Line + MaxSeparation)
            {
                ranges[index].AddRange(start, end);
                return;
            }
        }

        ranges.Add(CreateRanges(line, start, end));
    }

    /// <summary>Creates the stored form of one line.</summary>
    /// <param name="line">The coordinate across the line.</param>
    /// <param name="start">The first end along the line.</param>
    /// <param name="end">The second end along the line.</param>
    /// <returns>The ranges with the line in them.</returns>
    private static FixedSomLineRanges CreateRanges(double line, double start, double end)
    {
        FixedSomLineRanges range = new() { Line = line };
        range.AddRange(start, end);
        return range;
    }

    /// <summary>Gets whether a stored line lies between two coordinates and covers a range across.</summary>
    /// <param name="lines">The stored lines, parallel to the first pair of coordinates.</param>
    /// <param name="parallelLowEnd">The low coordinate that the line must be at or above.</param>
    /// <param name="perpLowEnd">The low coordinate along the line.</param>
    /// <param name="parallelHighEnd">The high coordinate that the line must be at or below.</param>
    /// <param name="perpHighEnd">The high coordinate along the line.</param>
    /// <returns>True when a line separates the box.</returns>
    private static bool IsSeparated(List<FixedSomLineRanges> lines, double parallelLowEnd, double perpLowEnd, double parallelHighEnd, double perpHighEnd)
    {
        var index = FindLineIndex(lines, parallelLowEnd, parallelHighEnd);
        if (index < 0)
        {
            return false;
        }

        var allowedMargin = (perpHighEnd - perpLowEnd) * FudgeFactor;
        for (; index < lines.Count && lines[index].Line <= parallelHighEnd; index++)
        {
            var rangeIndex = lines[index].GetLineAt(perpLowEnd + allowedMargin);
            if (rangeIndex >= 0 && lines[index].End[rangeIndex] >= perpHighEnd - allowedMargin)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the first stored line that lies between two coordinates.</summary>
    /// <param name="lines">The stored lines.</param>
    /// <param name="low">The low coordinate.</param>
    /// <param name="high">The high coordinate.</param>
    /// <returns>The index of the first line in the interval, or -1 when there is none.</returns>
    private static int FindLineIndex(List<FixedSomLineRanges> lines, double low, double high)
    {
        var startIndex = 0;
        var endIndex = lines.Count;
        if (endIndex == 0)
        {
            return -1;
        }

        var index = 0;
        while (endIndex > startIndex)
        {
            index = (startIndex + endIndex) >> 1;
            if (lines[index].Line < low)
            {
                startIndex = index + 1;
            }
            else if (lines[index].Line <= high)
            {
                break;
            }
            else
            {
                endIndex = index;
            }
        }

        if (lines[index].Line < low || lines[index].Line > high)
        {
            return -1;
        }

        do
        {
            index--;
        }
        while (index >= 0 && lines[index].Line >= low);

        return index + 1;
    }
}
