// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The line breaker, hyphenation part: look-ahead, hyphenation opportunities and the hyphen a hyphenated line ends with.</summary>
internal sealed partial class LineBreaker
{
    /// <summary>Finds the end inspected before trailing joiners of an overflowing cluster are read.</summary>
    /// <param name="segment">The overflowing text.</param>
    /// <param name="cluster">The first cluster beyond the inspection window.</param>
    /// <returns>The exclusive source offset within the segment.</returns>
    private static int InspectedEnd(LineSegment segment, int cluster)
    {
        var end = segment.GetClusterStart(cluster + 1);
        var first = segment.GetClusterStart(cluster);
        while (end > first + 1 && segment.Text[end - 1] == '\u200D')
        {
            end--;
        }

        return end;
    }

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

        return TakeOpportunity(index, cluster, decision == BreakDecision.Yes ? LookAhead(index, cluster) : 0, null);
    }

    /// <summary>Checks for an explicit discretionary break.</summary>
    /// <param name="index">The first excluded segment.</param>
    /// <param name="cluster">The first excluded cluster.</param>
    /// <returns>Whether the preceding character is a soft hyphen.</returns>
    private bool IsDiscretionary(int index, int cluster) => cluster == 0 && index > 0 && _segments[index - 1].Text == "\u00AD";

    /// <summary>Materializes a soft hyphen at its source index only when the break is taken.</summary>
    /// <param name="index">The break segment.</param>
    /// <param name="cluster">The break cluster.</param>
    /// <param name="dependent">The number of characters examined past the break.</param>
    /// <param name="hyphen">The optional lexical hyphen.</param>
    /// <returns>The broken line.</returns>
    private BreakResult TakeOpportunity(int index, int cluster, int dependent, List<LineSegment>? hyphen)
    {
        var result = Take(index, cluster, false, dependent, hyphen);
        if (hyphen is null && IsDiscretionary(index, cluster))
        {
            var source = result.Segments[^1];
            var visible = GetHyphen(source);
            result.Segments[^1] = ReferenceEquals(visible[0].Run, source.Run) && visible[0].Index == source.Index
                ? visible[0]
                : LineHyphenation.Shape(source, _context)[0];
        }

        return result;
    }

    /// <summary>Counts the text inspected beyond the break, including the first cluster beyond the WPF lookahead margin.</summary>
    /// <param name="position">The selected break.</param>
    /// <param name="index">The overflowing segment.</param>
    /// <param name="cluster">The overflowing cluster.</param>
    /// <returns>The dependent UTF-16 length.</returns>
    private int Dependency((int Segment, int Cluster) position, int index, int cluster)
    {
        const int MarginDivisor = 32;
        var first = _segments[position.Segment];
        var start = first.Index + first.GetClusterStart(position.Cluster);
        long margin = Math.Max(1, _available / MarginDivisor);
        long advance = _x;
        for (var prior = 0; prior < index; prior++)
        {
            advance += JoinerAdvance(_segments[prior]);
        }

        // A forced first glyph and nominal joiner widths can exceed the line.
        // Hanging spaces position the next glyph without expanding the window.
        ExpandMargin(advance - _hangingWidth, ref margin);

        for (; index < _segments.Count; index++, cluster = 0)
        {
            var segment = _segments[index];
            if (segment.Kind != LineSegmentKind.Text)
            {
                return segment.Index + segment.Length - start;
            }

            var joiner = JoinerAdvance(segment);
            if (joiner != 0)
            {
                advance += joiner;
                ExpandMargin(advance, ref margin);
                continue;
            }

            for (; cluster < segment.ClusterCount; cluster++)
            {
                advance += segment.GetClusterWidth(cluster);
                if (advance > _available + margin && !BreakInfo.ForCluster(_segments, index, cluster).Hanging)
                {
                    return segment.Index + InspectedEnd(segment, cluster) - start;
                }
            }
        }

        return _segments[^1].Index + _segments[^1].Length - start;
    }

    /// <summary>Gets the nominal width used only when looking past an word joiner or zero-width space.</summary>
    /// <param name="segment">The prepared segment.</param>
    /// <returns>The font's joiner advance, including the missing-glyph advance when unmapped.</returns>
    private int JoinerAdvance(LineSegment segment)
    {
        if (segment.Text is not ("\u2060" or "\uFEFF" or "\u200B") || segment.Shaped?.Face is not { } face)
        {
            return 0;
        }

        _ = face.CharacterToGlyphMap.TryGetValue(segment.Text[0], out var glyph);
        return _context.Units.ToIdealAdvance(face.ReadAdvanceWidth(glyph) * segment.Properties!.FontRenderingEmSize);
    }

    /// <summary>Expands the inspection window until it covers the nominal joiner widths.</summary>
    /// <param name="advance">The nominal distance in ideal units, independent of the visible width.</param>
    /// <param name="margin">The current lookahead margin.</param>
    private void ExpandMargin(long advance, ref long margin)
    {
        while (_available + margin < advance)
        {
            margin <<= 1;
        }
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
