// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextFormatterImp.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Measures the smallest and the largest width of a paragraph: the widest unbreakable unit and the whole paragraph on one line.</summary>
internal sealed class LineMinMax
{
    /// <summary>The number of source positions after which the measurement stops.</summary>
    private const int MaximumPositions = 1 << 22;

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

    /// <summary>Measures a paragraph as the formatter lays out its lines without a width limit: every hard line (the text up to a line break) on its own.</summary>
    /// <param name="context">The line context, whose paragraph width is zero.</param>
    /// <returns>The smallest and the largest width in ideal units, both counted from the start edge of the line and so including its text start.</returns>
    internal static (int Min, int Max) Measure(LineContext context)
    {
        var min = 0;
        var max = 0;
        var current = context;
        long total = 0;
        while (true)
        {
            if (!TryMeasureLine(current, total > 0, out var line))
            {
                return (min, max);
            }

            min = Math.Max(min, line.Min);
            max = Math.Max(max, line.Max);
            total += line.Length;
            if (!line.Continues || total >= MaximumPositions || context.FirstIndex + total >= int.MaxValue)
            {
                return (min, max);
            }

            current = new(context.Source, context.Paragraph, context.Cache, context.Units, context.FirstIndex + (int)total, 0);
        }
    }

    /// <summary>Measures a hard line, treating a text source that has no run after the end of the text as the end of the paragraph when the line is not the first.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="later">Whether the line follows another one.</param>
    /// <param name="line">Receives the measurement.</param>
    /// <returns>False when the text source has nothing after the previous line.</returns>
    private static bool TryMeasureLine(LineContext context, bool later, out (int Min, int Max, int Length, bool Continues) line)
    {
        try
        {
            line = MeasureLine(context);
            return true;
        }
        catch (ArgumentException) when (later)
        {
            line = default;
            return false;
        }
    }

    /// <summary>Measures the hard line that starts at the first index of a context.</summary>
    /// <param name="context">The line context.</param>
    /// <returns>The widths of the line, the number of source positions it covers and whether the paragraph goes on after it.</returns>
    private static (int Min, int Max, int Length, bool Continues) MeasureLine(LineContext context)
    {
        var fetcher = new LineFetcher(context, null);
        var pieces = fetcher.Fetch(int.MaxValue);
        var segments = LinePreparer.Prepare(context, pieces, fetcher.BidiText);
        var line = new LineBreaker(context, segments).Break().Segments;
        var trailing = LineBuilder.MeasureTrailing(line);
        var measurement = new LineMinMax();
        var length = 0;
        var content = false;
        for (var index = 0; index < line.Count; index++)
        {
            measurement.Walk(line, index);
            length += line[index].Length;
            content |= line[index].Kind is LineSegmentKind.Text or LineSegmentKind.Tab or LineSegmentKind.Embedded;
        }

        var min = context.TextIndent + Math.Max(measurement._widest, measurement._content);
        var max = context.TextIndent + LineBuilder.SumWidths(line) - trailing.Width;
        return (min, max, length, EndsWithLineBreak(line, content));
    }

    /// <summary>Gets whether a line ended at a line break that leaves more of the paragraph after it: a newline in a character run, or a line end run after content.</summary>
    /// <param name="line">The segments of the line.</param>
    /// <param name="content">Whether the line holds text, a tab or an embedded object.</param>
    /// <returns>True when the paragraph continues after the line.</returns>
    private static bool EndsWithLineBreak(List<LineSegment> line, bool content) =>
        line.Count > 0
        && line[^1] is { Kind: LineSegmentKind.EndOfLine, Run: var run }
        && run is not TextEndOfParagraph
        && (run is TextCharacters || content);

    /// <summary>Takes the clusters of a segment into the measurement of unbreakable units.</summary>
    /// <param name="line">The segments of the line.</param>
    /// <param name="index">The index of the segment.</param>
    private void Walk(List<LineSegment> line, int index)
    {
        var segment = line[index];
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
            Add(BreakInfo.ForCluster(line, index, cluster), segment.GetClusterWidth(cluster));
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
