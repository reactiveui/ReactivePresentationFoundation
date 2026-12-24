// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Trailing white space and justification of a line.</summary>
internal static partial class LineBuilder
{
    /// <summary>Finds the white space at the end of a line.</summary>
    /// <param name="segments">The segments of the line.</param>
    /// <returns>Where the trailing white space starts, its length and its width.</returns>
    internal static TrailingInfo MeasureTrailing(List<LineSegment> segments)
    {
        var info = new TrailingInfo(segments.Count, 0, 0, 0);
        var pending = 0;
        for (var index = segments.Count - 1; index >= 0; index--)
        {
            var segment = segments[index];
            if (segment.Kind is LineSegmentKind.Hidden or LineSegmentKind.Modifier or LineSegmentKind.EndOfSegment)
            {
                pending += segment.Length;
                continue;
            }

            var before = info;
            info = segment.Kind switch
            {
                LineSegmentKind.EndOfLine => new(index, 0, info.Length + pending + segment.Length, info.Width),
                LineSegmentKind.Tab => new(index, 0, info.Length + pending + segment.Length, info.Width + segment.Width),
                LineSegmentKind.Text => MeasureTrailingText(segment, index, info, ref pending),
                _ => info,
            };
            if (segment.Kind != LineSegmentKind.Text)
            {
                pending = 0;
            }

            if (info.Segment != index || info.Cluster != 0 || info.Length <= before.Length)
            {
                return info;
            }
        }

        return info;
    }

    /// <summary>Adds the trailing spaces of a text segment, from its end.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="info">The trailing white space after the segment.</param>
    /// <param name="pending">The length of zero width segments after the trailing space.</param>
    /// <returns>The trailing white space including the segment.</returns>
    private static TrailingInfo MeasureTrailingText(LineSegment segment, int index, TrailingInfo info, ref int pending)
    {
        var cluster = segment.ClusterCount;
        while (cluster > 0 && LineBreakClasses.IsSpaceAt(segment.Text, segment.GetClusterStart(cluster - 1)))
        {
            cluster--;
            var characters = segment.GetClusterStart(cluster + 1) - segment.GetClusterStart(cluster);
            info = new(index, cluster, info.Length + pending + characters, info.Width + segment.GetClusterWidth(cluster));
            pending = 0;
        }

        return info;
    }

    /// <summary>Gives the trailing white space the paragraph level, splitting a segment that holds both text and trailing spaces.</summary>
    /// <param name="segments">The segments of the line.</param>
    /// <param name="trailing">Where the trailing white space starts; updated for the split.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    private static void SplitTrailing(List<LineSegment> segments, ref TrailingInfo trailing, byte paragraphLevel)
    {
        if (trailing.Segment >= segments.Count)
        {
            return;
        }

        var boundary = segments[trailing.Segment];
        if (trailing.Cluster > 0 && boundary.Level != paragraphLevel)
        {
            var count = boundary.ClusterCount;
            segments[trailing.Segment] = boundary.Slice(0, trailing.Cluster);
            segments.Insert(trailing.Segment + 1, boundary.Slice(trailing.Cluster, count - trailing.Cluster));
            trailing = trailing with { Segment = trailing.Segment + 1, Cluster = 0 };
        }

        for (var index = trailing.Segment; index < segments.Count; index++)
        {
            segments[index].Level = paragraphLevel;
        }
    }

    /// <summary>Stretches interword spaces or emergency letter boundaries to fill the available width.</summary>
    /// <param name="segments">The segments of the line.</param>
    /// <param name="trailing">Where the trailing white space starts.</param>
    /// <param name="extra">The width to distribute in ideal units.</param>
    /// <param name="expandLetters">Whether total-fit reconstruction permits emergency letter expansion.</param>
    /// <returns>The width that was added.</returns>
    private static int Justify(List<LineSegment> segments, TrailingInfo trailing, int extra, bool expandLetters)
    {
        if (extra <= 0)
        {
            return 0;
        }

        var last = Math.Min(trailing.Segment, segments.Count - 1);
        var (spaces, letters) = CountBoundaries(segments, trailing, last);
        var emergency = spaces == 0 && expandLetters;
        var count = emergency ? letters : spaces;
        if (count == 0)
        {
            return 0;
        }

        var distribution = new LineJustification(count, extra, emergency);
        ApplyJustification(segments, trailing, last, ref distribution);
        return extra;
    }

    /// <summary>Applies the line's shared expansion to the eligible runs in logical order.</summary>
    /// <param name="segments">The line segments.</param>
    /// <param name="trailing">The trailing whitespace boundary.</param>
    /// <param name="last">The last candidate segment.</param>
    /// <param name="distribution">The unconsumed expansion.</param>
    private static void ApplyJustification(List<LineSegment> segments, TrailingInfo trailing, int last, ref LineJustification distribution)
    {
        for (var index = 0; index <= last && distribution.Remaining > 0; index++)
        {
            var segment = segments[index];
            if (segment.Kind != LineSegmentKind.Text || segment.Shaped is null || (distribution.Emergency && segment.IsRightToLeft))
            {
                continue;
            }

            var limit = index == trailing.Segment ? trailing.Cluster : segment.ClusterCount;
            segment.Shaped = segment.Shaped.Widen(segment.Text, limit, ref distribution, out var added);
            segment.Width += added;
        }
    }

    /// <summary>Counts spaces before the trailing whitespace boundary.</summary>
    /// <param name="segment">The text segment.</param>
    /// <param name="limit">The exclusive cluster limit.</param>
    /// <returns>The number of expandable spaces.</returns>
    private static int CountSpaces(LineSegment segment, int limit)
    {
        var count = 0;
        for (var cluster = 0; cluster < limit; cluster++)
        {
            if (LineBreakClasses.IsSpaceAt(segment.Text, segment.GetClusterStart(cluster)))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts spaces and left-to-right cluster starts before the last source position.</summary>
    /// <param name="segments">The logical segments.</param>
    /// <param name="trailing">The trailing whitespace boundary.</param>
    /// <param name="last">The last candidate segment.</param>
    /// <returns>The counts of expandable boundaries.</returns>
    private static (int Spaces, int Letters) CountBoundaries(List<LineSegment> segments, TrailingInfo trailing, int last)
    {
        var spaces = 0;
        var letters = 0;
        var excludeLast = false;
        for (var index = 0; index <= last; index++)
        {
            var segment = segments[index];
            var limit = index == trailing.Segment ? trailing.Cluster : segment.ClusterCount;
            if (segment.Kind != LineSegmentKind.Text || segment.Shaped is null || limit == 0)
            {
                continue;
            }

            spaces += CountSpaces(segment, limit);
            excludeLast = !segment.IsRightToLeft && segment.GetClusterStart(limit) - segment.GetClusterStart(limit - 1) == 1;
            if (!segment.IsRightToLeft)
            {
                letters += limit;
            }
        }

        return (spaces, excludeLast ? letters - 1 : letters);
    }
}
