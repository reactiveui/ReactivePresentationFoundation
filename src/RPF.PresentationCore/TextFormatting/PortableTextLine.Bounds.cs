// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Text bounds and glyph runs of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <inheritdoc/>
    public override IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength)
    {
        ArgumentOutOfRangeException.ThrowIfZero(textLength);
        ThrowIfDisposed();
        ClampRange(ref firstTextSourceCharacterIndex, ref textLength);
        var end = firstTextSourceCharacterIndex + textLength;
        if (_layout.IsSymbolOnly)
        {
            return [new(new(0, 0, 0, Height), FlowDirection.LeftToRight, null!)];
        }

        var covered = CollectCovered(firstTextSourceCharacterIndex, end);
        if (covered.Count == 0)
        {
            var x = GetDistanceFromCharacterHit(new(firstTextSourceCharacterIndex, 0));
            return [new(new(x, 0, 0, Height), FlowDirection.LeftToRight, null!)];
        }

        covered.Sort(static (a, b) => a.Left.CompareTo(b.Left));
        List<TextBounds> bounds = [];
        var first = 0;
        for (var index = 1; index <= covered.Count; index++)
        {
            if (index == covered.Count || covered[index].Left != covered[index - 1].Right || covered[index].Level != covered[first].Level)
            {
                bounds.Add(CreateBounds(covered, first, index - first, firstTextSourceCharacterIndex, end));
                first = index;
            }
        }

        if (IsSymbolSelected(firstTextSourceCharacterIndex, textLength))
        {
            bounds.Add(CreateSymbolBounds());
        }

        return bounds;
    }

    /// <inheritdoc/>
    public override IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns()
    {
        ThrowIfDisposed();
        List<IndexedGlyphRun> runs = [with(_layout.FlowOrder.Length)];
        var simple = IsSimpleTextLine();
        foreach (var index in _layout.FlowOrder)
        {
            var segment = _layout.Segments[index];

            // WPF gives every glyph run of a simple text line the origin (0, 0).
            var origin = simple ? new Point(0, 0) : GetBaselineOrigin(segment, new(0, 0));
            if (segment.Kind == LineSegmentKind.Text && LineGlyphRuns.Create(segment, PixelsPerDip, origin) is { } glyphRun)
            {
                runs.Add(new(segment.Index, segment.Length, glyphRun));
            }
            else if (segment.Kind == LineSegmentKind.Tab && LineTabLeaders.Create(segment, _layout, false) is { } leader && LineGlyphRuns.Create(leader, PixelsPerDip, origin) is { } leaderRun)
            {
                runs.Add(new(segment.Index, 1, leaderRun));
            }
        }

        return runs;
    }

    /// <summary>Determines whether a range of text covers the collapsing symbol.</summary>
    /// <param name="first">The first position of the range.</param>
    /// <param name="length">The length of the range.</param>
    /// <returns>Whether the symbol is more than half covered, as the collapsed range is counted from its start.</returns>
    private bool IsSymbolSelected(int first, int length) =>
        _layout is { Symbol: not null, CollapsedRange: { } range }
        && first < range.TextSourceCharacterIndex
        && first + length - range.TextSourceCharacterIndex > range.Length / Half;

    /// <summary>Creates the bounds of the collapsing symbol.</summary>
    /// <returns>The bounds.</returns>
    private TextBounds CreateSymbolBounds()
    {
        var units = _layout.Units;
        var left = _layout.ContentStart + _layout.ContentWidth - _layout.SymbolWidth;
        var flow = _layout.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        return new(new(units.ToReal(left), 0, units.ToReal(_layout.SymbolWidth), Height), flow, null!);
    }

    /// <summary>Normalizes a requested range to the positions of the line.</summary>
    /// <param name="first">The first position, moved to the start of the range.</param>
    /// <param name="length">The length, made positive and cut to the line.</param>
    private void ClampRange(ref int first, ref int length)
    {
        if (length < 0)
        {
            first = unchecked(first + length);
            length = unchecked(-length);
        }

        var firstIndex = _layout.FirstIndex;
        if (first < firstIndex)
        {
            length = unchecked(length + first - firstIndex);
            first = firstIndex;
        }

        length = unchecked(first + length) > firstIndex + Length ? firstIndex + Length - first : length;
    }

    /// <summary>Collects the navigable clusters that overlap a range.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The position after the range.</param>
    /// <returns>The clusters in logical order.</returns>
    private List<CaretEntry> CollectCovered(int start, int end)
    {
        List<CaretEntry> covered = [];
        foreach (var entry in GetCaretMap().Entries)
        {
            if (entry.IsNavigable && entry.Segment != LineCaretMap.CollapsedSegment && entry.Index < end && entry.Index + entry.Length > start)
            {
                covered.Add(entry);
            }
        }

        return covered;
    }

    /// <summary>Creates the bounds of consecutive clusters.</summary>
    /// <param name="covered">The covered clusters ordered from left to right.</param>
    /// <param name="first">The index of the first cluster of the group.</param>
    /// <param name="count">The number of clusters of the group.</param>
    /// <param name="rangeStart">The first position of the requested range.</param>
    /// <param name="rangeEnd">The position after the requested range.</param>
    /// <returns>The bounds.</returns>
    private TextBounds CreateBounds(List<CaretEntry> covered, int first, int count, int rangeStart, int rangeEnd)
    {
        var units = _layout.Units;
        var left = covered[first].Left;
        var right = covered[first + count - 1].Right;
        List<TextRunBounds> runs = [];
        var runFirst = first;
        for (var index = first + 1; index <= first + count; index++)
        {
            if (index == first + count || covered[index].Segment != covered[runFirst].Segment)
            {
                runs.Add(CreateRunBounds(covered, runFirst, index - runFirst, rangeStart, rangeEnd));
                runFirst = index;
            }
        }

        var flow = Bidi.IsRightToLeft(covered[first].Level) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        return new(new(units.ToReal(left), 0, units.ToReal(right) - units.ToReal(left), Height), flow, runs);
    }

    /// <summary>Creates the bounds of consecutive clusters of one segment.</summary>
    /// <param name="covered">The covered clusters.</param>
    /// <param name="first">The index of the first cluster of the run.</param>
    /// <param name="count">The number of clusters.</param>
    /// <param name="rangeStart">The first position of the requested range.</param>
    /// <param name="rangeEnd">The position after the requested range.</param>
    /// <returns>The bounds of the run.</returns>
    private TextRunBounds CreateRunBounds(List<CaretEntry> covered, int first, int count, int rangeStart, int rangeEnd)
    {
        var units = _layout.Units;
        var segment = _layout.Segments[covered[first].Segment];
        var start = int.MaxValue;
        var end = int.MinValue;
        var left = int.MaxValue;
        var right = int.MinValue;
        for (var index = first; index < first + count; index++)
        {
            start = Math.Min(start, Math.Max(covered[index].Index, rangeStart));
            end = Math.Max(end, Math.Min(covered[index].Index + covered[index].Length, rangeEnd));
            left = Math.Min(left, covered[index].Left);
            right = Math.Max(right, covered[index].Right);
        }

        _ = LineBuilder.TryGetExtent(segment, units, out var height, out var baseline);
        var top = _layout.Baseline + segment.BaselineShift - baseline;
        return new(new(units.ToReal(left), units.ToReal(top), units.ToReal(right) - units.ToReal(left), units.ToReal(height)), start, end, segment.Run);
    }
}
