// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextFormatterImp.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Measures the smallest and the largest width of a paragraph: the widest unbreakable unit and the whole paragraph on one line.</summary>
internal sealed class LineMinMax
{
    /// <summary>The width of the unit being measured, up to its last character that is not white space.</summary>
    private int _content;

    /// <summary>The width of the white space after the content of the unit.</summary>
    private int _pending;

    /// <summary>The width of the widest finished unit.</summary>
    private int _widest;

    /// <summary>The cluster before the current one.</summary>
    private BreakInfo _previous;

    /// <summary>Whether a cluster precedes the current one.</summary>
    private bool _hasPrevious;

    /// <summary>Whether a character that is not white space was seen.</summary>
    private bool _hasContent;

    /// <summary>Measures a paragraph the way the formatter lays out a line of unlimited width.</summary>
    /// <param name="context">The line context, whose paragraph width is zero.</param>
    /// <returns>The smallest and the largest width in ideal units, both counted from the start edge of the line and so including its text start.</returns>
    internal static (int Min, int Max) Measure(LineContext context)
    {
        var fetcher = new LineFetcher(context, null);
        var pieces = fetcher.Fetch(int.MaxValue);
        var segments = LinePreparer.Prepare(context, pieces, fetcher.BidiText);
        var line = new LineBreaker(context, segments).Break().Segments;
        var trailing = LineBuilder.MeasureTrailing(line);
        var measurement = new LineMinMax();
        foreach (var segment in line)
        {
            measurement.Walk(segment);
        }

        return (context.TextIndent + Math.Max(measurement._widest, measurement._content), context.TextIndent + LineBuilder.SumWidths(line) - trailing.Width);
    }

    /// <summary>Takes the clusters of a segment into the measurement of unbreakable units.</summary>
    /// <param name="segment">The segment.</param>
    private void Walk(LineSegment segment)
    {
        if (segment.Kind == LineSegmentKind.Tab)
        {
            Add(new(LineBreakClass.Tab, null, null), segment.Width);
            return;
        }

        if (segment.Kind == LineSegmentKind.Embedded)
        {
            var embedded = (TextEmbeddedObject)segment.Run;
            Add(new(LineBreakClass.Ideograph, embedded.BreakBefore, embedded.BreakAfter), segment.Width);
            return;
        }

        if (segment.Kind != LineSegmentKind.Text)
        {
            return;
        }

        for (var cluster = 0; cluster < segment.ClusterCount; cluster++)
        {
            Add(BreakInfo.ForCluster(segment.Text, segment.GetClusterStart(cluster), segment.GetClusterStart(cluster + 1)), segment.GetClusterWidth(cluster));
        }
    }

    /// <summary>Adds a cluster, ending the current unit first when the line may break before the cluster.</summary>
    /// <param name="info">The class information of the cluster.</param>
    /// <param name="width">The advance of the cluster.</param>
    private void Add(in BreakInfo info, int width)
    {
        var current = info.Follow(_previous, _hasPrevious);
        if (_hasPrevious && _hasContent && BreakInfo.Decide(_previous, current) != BreakDecision.No)
        {
            _widest = Math.Max(_widest, _content);
            _content = 0;
            _pending = 0;
        }

        if (LineBreakClasses.IsWhitespace(current.Class))
        {
            _pending += width;
        }
        else
        {
            _content += _pending + width;
            _pending = 0;
            _hasContent = true;
        }

        _previous = current;
        _hasPrevious = true;
    }
}
