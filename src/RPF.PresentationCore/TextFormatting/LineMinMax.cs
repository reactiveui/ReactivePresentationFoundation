// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextFormatterImp.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Measures the smallest and the largest width of a paragraph: the widest unbreakable unit and the first hard line without wrapping.</summary>
internal record struct LineMinMax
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

    /// <summary>The width of all clusters, including any trailing spaces.</summary>
    private int _total;

    /// <summary>The segment containing a discretionary hyphen at the end of the current unit.</summary>
    private LineSegment? _discretionary;

    /// <summary>Measures the first hard line, matching the native formatter paragraph boundary.</summary>
    /// <param name="context">The line context, whose paragraph width is zero.</param>
    /// <returns>The minimum and maximum widths in ideal units.</returns>
    internal static (int Min, int Max) Measure(LineContext context)
    {
        var fetcher = new LineFetcher(context, null);
        var pieces = fetcher.Fetch(int.MaxValue);
        var segments = LinePreparer.Prepare(context, pieces, fetcher.BidiText);
        LineMinMax measurement = default;
        measurement.Walk(context, segments);
        var indent = context.TextIndent;
        return (indent + Math.Max(measurement._widest, measurement._content), indent + measurement._total - measurement._pending);
    }

    /// <summary>Measures the unwrapped line once, resolving tab stops relative to the text origin.</summary>
    /// <param name="context">The paragraph context.</param>
    /// <param name="line">The prepared segments.</param>
    private void Walk(LineContext context, List<LineSegment> line)
    {
        LineBreaker? tabs = null;
        for (var index = 0; index < line.Count; index++)
        {
            var segment = line[index];
            if (segment.Kind == LineSegmentKind.EndOfLine || _previous.After == LineBreakCondition.BreakAlways)
            {
                return;
            }

            if (segment.Kind == LineSegmentKind.Tab)
            {
                tabs ??= new(context, line);
                FinishUnit();
                Add(new(LineBreakClass.Tab, null, null), tabs.ComputeTabWidth(index, segment, _total), context);
            }
            else if (segment.Kind == LineSegmentKind.Embedded)
            {
                var embedded = (TextEmbeddedObject)segment.Run;
                if (_hasPrevious && embedded.BreakBefore == LineBreakCondition.BreakAlways)
                {
                    return;
                }

                _ = LineBreaker.Measure(segment, int.MaxValue);
                Add(new(LineBreakClass.Ideograph, embedded.BreakBefore, embedded.BreakAfter), segment.Width, context);
            }
            else if (segment.Kind == LineSegmentKind.Text)
            {
                WalkText(context, line, index);
            }
        }
    }

    /// <summary>Accounts for discretionary characters without giving invisible controls a missing-glyph advance.</summary>
    /// <param name="context">The paragraph context.</param>
    /// <param name="line">The prepared segments.</param>
    /// <param name="index">The text segment index.</param>
    private void WalkText(LineContext context, List<LineSegment> line, int index)
    {
        var segment = line[index];
        for (var cluster = 0; cluster < segment.ClusterCount; cluster++)
        {
            var character = segment.Text[segment.GetClusterStart(cluster)];
            if (character == '\u00AD')
            {
                _discretionary = segment;
                continue;
            }

            var width = character is '\u200B' or '\u2060' or '\uFEFF' ? 0 : segment.GetClusterWidth(cluster);
            Add(BreakInfo.ForCluster(line, index, cluster), width, context);
        }
    }

    /// <summary>Adds one cluster, separating natural break opportunities from discretionary hyphens.</summary>
    /// <param name="info">The cluster's break properties.</param>
    /// <param name="width">The cluster advance.</param>
    /// <param name="context">The paragraph context.</param>
    private void Add(in BreakInfo info, int width, LineContext context)
    {
        var current = info.Follow(_previous, _hasPrevious);
        if (_discretionary is { } hyphen)
        {
            _content += LineBuilder.SumWidths(LineHyphenation.Shape(hyphen, context));
            FinishUnit();
        }
        else if (_hasPrevious && _previous.Class != LineBreakClass.Tab &&
            (_previous.Hanging || context.Wrapping != TextWrapping.NoWrap) && BreakInfo.Decide(_previous, current) != BreakDecision.No)
        {
            FinishUnit();
        }

        _total += width;
        if (current.Hanging)
        {
            _pending += width;
        }
        else
        {
            _content += _pending + width;
            _pending = 0;
        }

        _previous = current;
        _hasPrevious = true;
    }

    /// <summary>Ends the current unit without including trailing spaces or an unused soft hyphen.</summary>
    private void FinishUnit()
    {
        _widest = Math.Max(_widest, _content);
        _content = 0;
        _pending = 0;
        _discretionary = null;
    }
}
