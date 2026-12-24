// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The clusters of a formatted line in logical order with their physical edges, which drive hit testing and caret navigation.</summary>
internal sealed class LineCaretMap
{
    /// <summary>The segment index of the caret stop that stands for the collapsed range of a line.</summary>
    internal const int CollapsedSegment = -1;

    /// <summary>Initializes a new instance of the <see cref="LineCaretMap"/> class.</summary>
    /// <param name="layout">The layout of the line.</param>
    internal LineCaretMap(LineLayout layout)
    {
        var entries = new List<CaretEntry>(layout.Segments.Count);
        for (var index = 0; index < layout.Segments.Count; index++)
        {
            AddSegment(layout, index, entries);
        }

        AddCollapsedRange(layout, entries);
        Entries = entries;
        End = layout.ContentStart + layout.ContentWidth + (layout.HasCollapsed ? 0 : layout.TrailingWidth);
    }

    /// <summary>Gets the clusters in logical order.</summary>
    internal List<CaretEntry> Entries { get; }

    /// <summary>Gets the physical position of the end of the content including trailing white space.</summary>
    internal int End { get; }

    /// <summary>Finds the cluster that holds a text source position.</summary>
    /// <param name="index">The text source position.</param>
    /// <returns>The index of the cluster, or the count of clusters when the position is at or after the end.</returns>
    internal int Find(int index)
    {
        for (var entry = 0; entry < Entries.Count; entry++)
        {
            if (index < Entries[entry].Index + Entries[entry].Length)
            {
                return entry;
            }
        }

        return Entries.Count;
    }

    /// <summary>Finds the first navigable cluster at or after an entry.</summary>
    /// <param name="start">The first entry to examine.</param>
    /// <returns>The index of the cluster, or minus one.</returns>
    internal int NextNavigable(int start)
    {
        for (var entry = Math.Max(0, start); entry < Entries.Count; entry++)
        {
            if (Entries[entry].IsNavigable)
            {
                return entry;
            }
        }

        return -1;
    }

    /// <summary>Finds the last navigable cluster at or before an entry.</summary>
    /// <param name="start">The last entry to examine.</param>
    /// <returns>The index of the cluster, or minus one.</returns>
    internal int PreviousNavigable(int start)
    {
        for (var entry = Math.Min(start, Entries.Count - 1); entry >= 0; entry--)
        {
            if (Entries[entry].IsNavigable)
            {
                return entry;
            }
        }

        return -1;
    }

    /// <summary>Adds the range a collapsed line replaced with its symbol as one caret stop at the end of the line.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="entries">Receives the stop.</param>
    private static void AddCollapsedRange(LineLayout layout, List<CaretEntry> entries)
    {
        if (layout.CollapsedRange is not { } range)
        {
            return;
        }

        var level = layout.IsRightToLeft ? Bidi.RightToLeftLevel : Bidi.LeftToRightLevel;
        var end = layout.ContentStart + layout.ContentWidth;
        var width = layout.Symbol is null ? 0 : layout.SymbolWidth;
        entries.Add(new(range.TextSourceCharacterIndex, range.Length, end - width, end, level, CollapsedSegment, true, false));
    }

    /// <summary>Adds the clusters of one segment.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="entries">Receives the clusters.</param>
    private static void AddSegment(LineLayout layout, int index, List<CaretEntry> entries)
    {
        var segment = layout.Segments[index];
        var left = layout.ContentStart + segment.Offset;
        if (segment.Kind == LineSegmentKind.Text && segment.Shaped is { } shaped)
        {
            var reversed = segment.IsRightToLeft != layout.IsRightToLeft;
            var distance = 0;
            for (var cluster = 0; cluster < shaped.ClusterCount; cluster++)
            {
                var width = shaped.GetClusterWidth(cluster);
                var first = shaped.GetClusterStart(cluster);
                var length = shaped.GetClusterStart(cluster + 1) - first;
                var edge = reversed ? left + segment.Width - distance - width : left + distance;
                AddCluster(entries, segment, new(segment.Index + first, length, edge, edge + width, segment.Level, index, true, reversed));
                distance += width;
            }

            return;
        }

        var navigable = segment.Kind is LineSegmentKind.Tab or LineSegmentKind.Embedded;
        if (!navigable && entries.Count > 0)
        {
            left = entries[^1].TrailingEdge;
        }

        entries.Add(new(segment.Index, segment.Length, left, left + (navigable ? segment.Width : 0), segment.Level, index, navigable, segment.IsRightToLeft != layout.IsRightToLeft));
    }

    /// <summary>Distributes simple letter advances between attached joiners.</summary>
    /// <param name="entries">The caret map.</param>
    /// <param name="segment">The shaped segment.</param>
    /// <param name="entry">The cluster bounds.</param>
    private static void AddCluster(List<CaretEntry> entries, LineSegment segment, in CaretEntry entry)
    {
        const int HalfDivisor = 2;
        var first = entry.Index - segment.Index;
        var length = entry.Length;
        var edge = entry.Left;
        var width = entry.Right - edge;
        var reversed = entry.Reversed;
        var index = entry.Segment;
        if (length > 1 && char.IsAsciiLetterOrDigit(segment.Text[first]) && !segment.Text.AsSpan(first + 1, length - 1).ContainsAnyExcept('\u200D'))
        {
            // Simple letters share their advance with attached joiners. Keep complex clusters atomic.
            var previous = 0;
            for (var part = 0; part < length; part++)
            {
                var next = (int)((((long)width * (part + 1)) + (length / HalfDivisor)) / length);
                var leftEdge = reversed ? edge + width - next : edge + previous;
                entries.Add(new(segment.Index + first + part, 1, leftEdge, leftEdge + next - previous, segment.Level, index, true, reversed));
                previous = next;
            }
        }
        else
        {
            entries.Add(entry);
        }
    }
}
