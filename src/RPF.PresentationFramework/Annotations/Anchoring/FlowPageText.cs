// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Reads which text of a flow document a page shows: a page is one text box, or a canvas with one clipped text box for each column.</summary>
internal static class FlowPageText
{
    /// <summary>Gets the text of a flow document that a viewer shows, as the segments that anchors are clamped to.</summary>
    /// <param name="node">The viewer, or the document of a printed page.</param>
    /// <param name="document">The document that the anchors are in.</param>
    /// <param name="targetRange">The range of document offsets of a printed page, or null to use the pages of the viewer.</param>
    /// <returns>The segments, or null when the node shows all of its text or no page has text yet.</returns>
    internal static List<TextSegment>? GetShownSegments(DependencyObject node, FlowDocument document, (int Start, int End)? targetRange)
    {
        List<(int Start, int End)> ranges = [];
        if (targetRange is { } target)
        {
            ranges.Add(target);
        }
        else if (node is DocumentViewerBase { Document: FlowDocument } viewer)
        {
            CollectPageRanges(viewer, ranges);
        }

        if (ranges.Count == 0)
        {
            return null;
        }

        ranges.Sort(static (first, second) => first.Start.CompareTo(second.Start));
        List<TextSegment> segments = [];
        var current = ranges[0];
        for (var i = 1; i < ranges.Count; i++)
        {
            if (ranges[i].Start <= current.End)
            {
                current.End = Math.Max(current.End, ranges[i].End);
                continue;
            }

            segments.Add(CreateSegment(document, current));
            current = ranges[i];
        }

        segments.Add(CreateSegment(document, current));
        return segments;
    }

    /// <summary>Gets the range of the text container that the text boxes of a page show.</summary>
    /// <param name="page">The visual of the page.</param>
    /// <param name="start">The offset of the first character of the page in the text container.</param>
    /// <param name="end">The offset after the last character of the page.</param>
    /// <returns>True when the page has a text box that shows a document.</returns>
    internal static bool TryGetRange(DependencyObject? page, out int start, out int end)
    {
        start = int.MaxValue;
        end = int.MinValue;
        if (page is null)
        {
            return false;
        }

        List<RichTextBox> hosts = [];
        HighlightSurfaces.Collect(page, hosts);
        foreach (var host in hosts)
        {
            var limited = host.HighlightRangeStart != 0 || host.HighlightRangeEnd != int.MaxValue;
            var first = (limited ? host.HighlightRangeStart : 0) - host.HighlightOffset;
            var last = (limited ? host.HighlightRangeEnd : host.Document.PlainText.Length) - host.HighlightOffset;
            start = Math.Min(start, first);
            end = Math.Max(end, last);
        }

        return hosts.Count > 0;
    }

    /// <summary>Adds the text range of each page that a viewer has generated.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="ranges">The list to add to.</param>
    private static void CollectPageRanges(DocumentViewerBase viewer, List<(int Start, int End)> ranges)
    {
        foreach (var view in viewer.PageViews)
        {
            if (view.DocumentPage != DocumentPage.Missing && TryGetRange(view.DocumentPage.Visual, out var start, out var end))
            {
                ranges.Add((start, end));
            }
        }
    }

    /// <summary>Creates the segment of a range of document offsets.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The range.</param>
    /// <returns>The segment.</returns>
    private static TextSegment CreateSegment(FlowDocument document, (int Start, int End) range) =>
        new(new TextPointer(document, range.Start), new TextPointer(document, range.End, LogicalDirection.Backward));
}
