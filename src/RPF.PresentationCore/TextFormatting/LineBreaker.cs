// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Walks the clusters of the prepared segments, resolves tab widths and embedded objects, and decides where the line ends.</summary>
internal sealed partial class LineBreaker
{
    /// <summary>The largest width passed to an embedded object when the line has no limit.</summary>
    private const double UnlimitedWidth = 0x3FFFFFFE * (1.0 / LineUnits.IdealPerDip);

    /// <summary>The line context.</summary>
    private readonly LineContext _context;

    /// <summary>The prepared segments of the content in logical order.</summary>
    private readonly List<LineSegment> _segments;

    /// <summary>The width available to text in ideal units.</summary>
    private readonly int _available;

    /// <summary>Whether the line wraps.</summary>
    private readonly bool _wrap;

    /// <summary>The distance from the start edge of the paragraph to the start of the text in ideal units.</summary>
    private readonly int _textStart;

    /// <summary>The advance consumed so far.</summary>
    private int _x;

    /// <summary>Whether a cluster precedes the current one.</summary>
    private bool _hasPrevious;

    /// <summary>The cluster before the current one.</summary>
    private BreakInfo _previous;

    /// <summary>Whether the line holds any content that is not white space.</summary>
    private bool _hasContent;

    /// <summary>The last position at which the line may break, or null.</summary>
    private (int Segment, int Cluster)? _lastBreak;

    /// <summary>Whether a word overflowed a line that does not break inside words.</summary>
    private bool _overflowPending;

    /// <summary>Initializes a new instance of the <see cref="LineBreaker"/> class.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="segments">The prepared segments.</param>
    internal LineBreaker(LineContext context, List<LineSegment> segments)
    {
        _context = context;
        _segments = segments;
        _available = context.AvailableWidth;
        _wrap = _available != int.MaxValue && context.Wrapping != TextWrapping.NoWrap;
        _textStart = context.ParagraphIndent + context.TextIndent;
    }

    /// <summary>Measures an embedded object once.</summary>
    /// <param name="segment">The segment of the object.</param>
    /// <param name="remaining">The width left in the line in ideal units.</param>
    /// <returns>The metrics of the object.</returns>
    internal static TextEmbeddedObjectMetrics Measure(LineSegment segment, int remaining)
    {
        if (segment.Metrics is { } known)
        {
            return known;
        }

        var space = remaining == int.MaxValue ? UnlimitedWidth : Math.Max(0, remaining) / LineUnits.IdealPerDip;
        var metrics = ((TextEmbeddedObject)segment.Run).Format(space)
            ?? throw new InvalidOperationException("TextEmbeddedObject.Format returned null.");
        if (!double.IsFinite(metrics.Width) || !double.IsFinite(metrics.Height) || !double.IsFinite(metrics.Baseline) || metrics.Width < 0 || metrics.Height < 0)
        {
            throw new ArgumentException("TextEmbeddedObject.Format returned invalid metrics.");
        }

        segment.Metrics = metrics;
        segment.Width = LineUnits.ToIdeal(metrics.Width);
        return metrics;
    }

    /// <summary>Finds the end of the line.</summary>
    /// <returns>The segments of the line and how it ended.</returns>
    internal BreakResult Break()
    {
        for (var index = 0; index < _segments.Count; index++)
        {
            var segment = _segments[index];
            BreakResult? ended = segment.Kind switch
            {
                LineSegmentKind.EndOfLine => Take(index + 1, 0, true),
                LineSegmentKind.Text => ProcessText(index, segment),
                LineSegmentKind.Tab => ProcessTab(index, segment),
                LineSegmentKind.Embedded => ProcessEmbedded(index, segment),
                _ => null,
            };
            if (ended is { } result)
            {
                return result;
            }
        }

        return Take(_segments.Count, 0, false) with { ReachedEnd = true };
    }

    /// <summary>Gets the class information of a cluster of a text segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The information.</returns>
    private static BreakInfo GetInfo(LineSegment segment, int cluster) =>
        new(LineBreakClasses.GetClassAt(segment.Text, segment.GetClusterStart(cluster)), null, null);

    /// <summary>Builds the result for a line that ends at a position.</summary>
    /// <param name="segment">The index of the segment where the line ends.</param>
    /// <param name="cluster">The number of clusters of that segment the line keeps.</param>
    /// <param name="terminated">Whether the line ends with a terminator.</param>
    /// <returns>The result.</returns>
    private BreakResult Take(int segment, int cluster, bool terminated)
    {
        List<LineSegment> included = [with(segment + 1)];
        for (var index = 0; index < segment && index < _segments.Count; index++)
        {
            included.Add(_segments[index]);
        }

        if (cluster > 0 && segment < _segments.Count)
        {
            included.Add(_segments[segment].Slice(0, cluster));
        }

        return new(included, terminated);
    }

    /// <summary>Processes the clusters of a text segment.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="segment">The segment.</param>
    /// <returns>The result when the line ends inside or before the segment.</returns>
    private BreakResult? ProcessText(int index, LineSegment segment)
    {
        for (var cluster = 0; cluster < segment.ClusterCount; cluster++)
        {
            if (ProcessCluster(index, cluster, GetInfo(segment, cluster), segment.GetClusterWidth(cluster)) is { } ended)
            {
                return ended;
            }
        }

        return null;
    }

    /// <summary>Processes a tab.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="segment">The segment.</param>
    /// <returns>The result when the line ends before the tab.</returns>
    private BreakResult? ProcessTab(int index, LineSegment segment)
    {
        segment.Width = ComputeTabWidth(index, segment);
        return ProcessCluster(index, 0, new(LineBreakClass.Tab, null, null), segment.Width);
    }

    /// <summary>Processes an embedded object.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="segment">The segment.</param>
    /// <returns>The result when the line ends before the object.</returns>
    private BreakResult? ProcessEmbedded(int index, LineSegment segment)
    {
        var embedded = (TextEmbeddedObject)segment.Run;
        _ = Measure(segment, _wrap ? _available - _x : int.MaxValue);
        return ProcessCluster(index, 0, new(LineBreakClass.Ideograph, embedded.BreakBefore, embedded.BreakAfter), segment.Width);
    }

    /// <summary>Takes one cluster into the line or ends the line before it.</summary>
    /// <param name="segment">The index of the segment of the cluster.</param>
    /// <param name="cluster">The index of the cluster.</param>
    /// <param name="clusterInfo">The class information of the cluster.</param>
    /// <param name="width">The advance of the cluster.</param>
    /// <returns>The result when the line ends before the cluster.</returns>
    private BreakResult? ProcessCluster(int segment, int cluster, BreakInfo clusterInfo, int width)
    {
        var current = clusterInfo.Follow(_previous, _hasPrevious);
        if (NoteBreakOpportunity(segment, cluster, current) is { } forced)
        {
            return forced;
        }

        var whitespace = LineBreakClasses.IsWhitespace(current.Class);
        if (!whitespace && _wrap && _hasContent && (long)_x + width > _available && ResolveOverflow(segment, cluster) is { } ended)
        {
            return ended;
        }

        _x += width;
        _hasContent |= !whitespace;
        _previous = current;
        _hasPrevious = true;
        return null;
    }

    /// <summary>Records a break opportunity before a cluster, or ends the line there when the break is forced or a word overflowed.</summary>
    /// <param name="segment">The index of the segment of the cluster.</param>
    /// <param name="cluster">The index of the cluster.</param>
    /// <param name="current">The class information of the cluster.</param>
    /// <returns>The result when the line ends before the cluster, or null.</returns>
    private BreakResult? NoteBreakOpportunity(int segment, int cluster, BreakInfo current)
    {
        var decision = _hasPrevious && _hasContent ? BreakInfo.Decide(_previous, current) : BreakDecision.No;
        if (decision == BreakDecision.No)
        {
            return null;
        }

        if (decision == BreakDecision.Forced || _overflowPending)
        {
            return Take(segment, cluster, false);
        }

        _lastBreak = _context.BreakAlways ? _lastBreak : (segment, cluster);
        return null;
    }

    /// <summary>Decides what to do when a cluster does not fit.</summary>
    /// <param name="segment">The index of the segment of the cluster.</param>
    /// <param name="cluster">The index of the cluster.</param>
    /// <returns>The result when the line ends before the cluster, or null when the line continues.</returns>
    private BreakResult? ResolveOverflow(int segment, int cluster)
    {
        if (_lastBreak is { } lastBreak)
        {
            return Take(lastBreak.Segment, lastBreak.Cluster, false);
        }

        if (_context.Wrapping == TextWrapping.Wrap)
        {
            return Take(segment, cluster, false);
        }

        _overflowPending = true;
        return null;
    }
}
