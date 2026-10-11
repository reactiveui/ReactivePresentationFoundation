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
        var late = offset >= indent;
        return new(segments, width, (late ? indent : offset) - width, late ? indent : FindTextStart(paragraph, offset, indent));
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

    /// <summary>Finds where the text starts: the tab after the marker goes to the first tab stop after the marker end, and the indent is a stop.</summary>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="markerEnd">The distance from the start of the line to the end of the marker, which is the offset of the marker properties, in ideal units.</param>
    /// <param name="indent">The indent, in ideal units, which is the first tab stop the marker requires.</param>
    /// <returns>The distance from the start of the line to the start of the main text in ideal units.</returns>
    private static int FindTextStart(TextParagraphProperties paragraph, int markerEnd, int indent)
    {
        var paragraphIndent = LineUnits.ToIdeal(paragraph.ParagraphIndent);
        var stop = indent;
        if (paragraph.Tabs is { } tabs)
        {
            foreach (var tab in tabs)
            {
                var location = LineUnits.ToIdeal(tab.Location) - paragraphIndent;
                stop = location > markerEnd && location < stop ? location : stop;
            }
        }

        return stop;
    }
}
