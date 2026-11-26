// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The line breaker, hyphenation part: look-ahead, hyphenation opportunities and the hyphen a hyphenated line ends with.</summary>
internal sealed partial class LineBreaker
{
    /// <summary>Gets the number of characters of the cluster that starts at a break, which the decision to break before it looked at.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="cluster">The index of the cluster.</param>
    /// <returns>The number of characters.</returns>
    private int LookAhead(int index, int cluster)
    {
        var segment = _segments[index];
        return segment.Kind == LineSegmentKind.Text ? segment.GetClusterStart(cluster + 1) - segment.GetClusterStart(cluster) : segment.Length;
    }

    /// <summary>Finds where the words of a segment may be hyphenated when the line hyphenates.</summary>
    /// <param name="segment">The segment.</param>
    private void PrepareHyphenation(LineSegment segment)
    {
        if (!_hyphenates || _context.Hyphenator is not { } service)
        {
            return;
        }

        LineHyphenation.Prepare(segment, service);
    }

    /// <summary>Ends the line before a cluster because the line must have a given length, with a hyphen when the position is a hyphenation opportunity.</summary>
    /// <param name="index">The index of the segment of the cluster.</param>
    /// <param name="cluster">The index of the cluster.</param>
    /// <param name="current">The information of the cluster.</param>
    /// <returns>The end of the line.</returns>
    private BreakResult TakeForced(int index, int cluster, in BreakInfo current)
    {
        var decision = _hasPrevious && _hasContent ? BreakInfo.Decide(_previous, current) : BreakDecision.No;
        var segment = _segments[index];
        if (decision == BreakDecision.No && segment.Kind == LineSegmentKind.Text && segment.HyphenDependent is { } marks && marks[cluster] > 0)
        {
            return Take(index, cluster, false, marks[cluster], GetHyphen(segment));
        }

        return Take(index, cluster, false, decision == BreakDecision.Yes ? LookAhead(index, cluster) : 0);
    }

    /// <summary>Remembers a hyphenation opportunity before a cluster as the last break when the hyphen still fits on the line.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="cluster">The index of the cluster.</param>
    private void NoteHyphenation(int index, int cluster)
    {
        var segment = _segments[index];
        if (!_hasContent || segment.Kind != LineSegmentKind.Text || segment.HyphenDependent is not { } marks || marks[cluster] <= 0)
        {
            return;
        }

        var hyphen = GetHyphen(segment);
        if ((long)_x + LineBuilder.SumWidths(hyphen) > _available)
        {
            return;
        }

        _lastBreak = (index, cluster);
        _lastHyphen = hyphen;
        _lastDependent = marks[cluster];
    }

    /// <summary>Gets the hyphen for the properties of a segment, shaped once for a run of segments that share them.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The segments of the hyphen.</returns>
    private List<LineSegment> GetHyphen(LineSegment segment)
    {
        if (_hyphenSegments is { } cached && ReferenceEquals(_hyphenProperties, segment.Properties))
        {
            return cached;
        }

        _hyphenProperties = segment.Properties;
        _hyphenSegments = LineHyphenation.Shape(segment, _context);
        return _hyphenSegments;
    }
}
