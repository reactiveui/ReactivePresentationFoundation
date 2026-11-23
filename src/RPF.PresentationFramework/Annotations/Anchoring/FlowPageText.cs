// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Reads which text of a flow document a page shows: a page is one text box, or a canvas with one clipped text box for each column.</summary>
internal static class FlowPageText
{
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
}
