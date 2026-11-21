// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/FullTextState.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Formats the marker of the first line of a paragraph and decides where it and the main text start.</summary>
internal static class LineMarkers
{
    /// <summary>Formats the marker of a paragraph.</summary>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="units">The unit conversion of the line.</param>
    /// <returns>The placement of the marker, or null when the line has no marker.</returns>
    internal static MarkerPlacement? Create(TextParagraphProperties paragraph, in LineUnits units)
    {
        if (!paragraph.FirstLineInParagraph || paragraph.TextMarkerProperties?.TextSource is not { } source)
        {
            return null;
        }

        var segments = Shape(source, paragraph, units);
        var width = LineBuilder.SumWidths(segments);
        var offset = LineUnits.ToIdeal(paragraph.TextMarkerProperties.Offset);
        var indent = LineUnits.ToIdeal(paragraph.Indent);
        if (offset >= indent)
        {
            return new(segments, width, indent - width, indent);
        }

        var textStart = offset + width <= indent ? indent : NextStop(paragraph, offset + width);
        return new(segments, width, offset, textStart);
    }

    /// <summary>Fetches the runs of the marker and shapes their text.</summary>
    /// <param name="source">The marker text source.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="units">The unit conversion of the line.</param>
    /// <returns>The text segments of the marker with their offsets from the start of the marker.</returns>
    private static List<LineSegment> Shape(TextSource source, TextParagraphProperties paragraph, in LineUnits units)
    {
        var context = new LineContext(source, paragraph, new(), units, 0, 0);
        var fetcher = new LineFetcher(context, null);
        var pieces = fetcher.Fetch(int.MaxValue);
        List<LineSegment> segments = [];
        foreach (var segment in LinePreparer.Prepare(context, pieces, fetcher.BidiText))
        {
            if (segment.Kind == LineSegmentKind.Text)
            {
                segment.Offset = LineBuilder.SumWidths(segments);
                segments.Add(segment);
            }
        }

        return segments;
    }

    /// <summary>Finds where the main text starts when the marker reaches past the indent: the next tab stop after the marker.</summary>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="markerEnd">The distance from the start of the line to the end of the marker, in ideal units.</param>
    /// <returns>The distance from the start of the line to the next tab stop in ideal units.</returns>
    private static int NextStop(TextParagraphProperties paragraph, int markerEnd)
    {
        var indent = LineUnits.ToIdeal(paragraph.ParagraphIndent);
        var position = indent + markerEnd;
        var stop = int.MaxValue;
        if (paragraph.Tabs is { } tabs)
        {
            foreach (var tab in tabs)
            {
                var location = LineUnits.ToIdeal(tab.Location);
                stop = location > position && location < stop ? location : stop;
            }
        }

        var increment = LineUnits.ToIdeal(paragraph.DefaultIncrementalTab);
        if (stop == int.MaxValue)
        {
            stop = increment <= 0 ? position : (((position / increment) + 1) * increment);
        }

        return stop - indent;
    }
}
