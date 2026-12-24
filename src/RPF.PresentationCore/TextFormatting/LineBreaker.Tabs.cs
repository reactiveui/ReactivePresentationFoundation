// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Tab stop resolution of the line breaker.</summary>
internal sealed partial class LineBreaker
{
    /// <summary>The divisor that halves a width.</summary>
    private const int CenterDivisor = 2;

    /// <summary>The tab stops sorted by location, or null before they are read.</summary>
    private TextTabProperties[]? _stops;

    /// <summary>The locations of the tab stops in ideal units.</summary>
    private int[] _stopLocations = [];

    /// <summary>Computes the width of the tab at the current position.</summary>
    /// <param name="index">The index of the tab segment.</param>
    /// <param name="tab">The tab segment.</param>
    /// <param name="absolute">The position relative to the tab origin in ideal units.</param>
    /// <returns>The width in ideal units.</returns>
    internal int ComputeTabWidth(int index, LineSegment tab, int absolute)
    {
        var stop = FindStop(absolute, out var location);
        if (stop is null)
        {
            var increment = LineUnits.ToIdeal(_context.Paragraph.DefaultIncrementalTab);
            return increment <= 0 ? 0 : (((absolute / increment) + 1) * increment) - absolute;
        }

        tab.TabLeader = stop.TabLeader;
        var ahead = stop.Alignment == TextTabAlignment.Left ? 0 : MeasureAhead(index + 1, stop.Alignment == TextTabAlignment.Character ? stop.AligningCharacter : -1);
        var shift = stop.Alignment == TextTabAlignment.Center ? ahead / CenterDivisor : ahead;
        return Math.Max(0, location - absolute - shift);
    }

    /// <summary>Adds the clusters of a text segment until the aligning character.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="aligningCharacter">The aligning character, or -1.</param>
    /// <param name="total">The width so far, increased by the clusters before the aligning character.</param>
    /// <returns>Whether the aligning character was found.</returns>
    private static bool MeasureText(LineSegment segment, int aligningCharacter, ref int total)
    {
        for (var cluster = 0; cluster < segment.ClusterCount; cluster++)
        {
            if (aligningCharacter >= 0 && segment.Text[segment.GetClusterStart(cluster)] == aligningCharacter)
            {
                return true;
            }

            total += segment.GetClusterWidth(cluster);
        }

        return false;
    }

    /// <summary>Finds the first tab stop after a position.</summary>
    /// <param name="position">The position measured from the start edge of the paragraph.</param>
    /// <param name="location">Receives the location of the stop in ideal units.</param>
    /// <returns>The stop, or null when the default tab increment applies.</returns>
    private TextTabProperties? FindStop(int position, out int location)
    {
        if (_stops is null)
        {
            LoadStops();
        }

        for (var index = 0; index < _stopLocations.Length; index++)
        {
            if (_stopLocations[index] > position)
            {
                location = _stopLocations[index];
                return _stops![index];
            }
        }

        location = 0;
        return null;
    }

    /// <summary>Reads and sorts the tab stops of the paragraph.</summary>
    private void LoadStops()
    {
        var tabs = _context.Paragraph.Tabs;
        if (tabs is null || tabs.Count == 0)
        {
            _stops = [];
            return;
        }

        var stops = new TextTabProperties[tabs.Count];
        tabs.CopyTo(stops, 0);
        var locations = new int[stops.Length];
        for (var index = 0; index < stops.Length; index++)
        {
            locations[index] = LineUnits.ToIdeal(stops[index].Location);
        }

        Array.Sort(locations, stops);
        _stops = stops;
        _stopLocations = locations;
    }

    /// <summary>Measures the content that follows a tab up to the next tab or the end of the line.</summary>
    /// <param name="start">The index of the first segment after the tab.</param>
    /// <param name="aligningCharacter">The character that stops the measurement, or -1.</param>
    /// <returns>The width in ideal units.</returns>
    private int MeasureAhead(int start, int aligningCharacter)
    {
        var total = 0;
        for (var index = start; index < _segments.Count; index++)
        {
            var segment = _segments[index];
            if (segment.Kind is LineSegmentKind.Tab or LineSegmentKind.EndOfLine)
            {
                break;
            }

            if (segment.Kind == LineSegmentKind.Embedded)
            {
                _ = Measure(segment, int.MaxValue);
                total += segment.Width;
                continue;
            }

            if (segment.Kind != LineSegmentKind.Text)
            {
                continue;
            }

            if (MeasureText(segment, aligningCharacter, ref total))
            {
                break;
            }
        }

        return total;
    }
}
