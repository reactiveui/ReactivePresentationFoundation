// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Hit testing and caret navigation of a portable line.</summary>
internal sealed partial class PortableTextLine
{
    /// <summary>The divisor that halves a distance.</summary>
    private const int Half = 2;

    /// <summary>The source index parameter name used by native WPF.</summary>
    private const string SourceIndexParameter = "cpFirst";

    /// <inheritdoc/>
    public override CharacterHit GetCharacterHitFromDistance(double distance)
    {
        var map = GetCaretMap();
        var x = (int)Math.Round(distance * LineUnits.IdealPerDip);
        if (TryHitCollapsedSymbol(x) is { } symbolHit)
        {
            return symbolHit;
        }

        var first = map.NextNavigable(0);
        return first < 0 ? new(_layout.FirstIndex, 0) : FindNearestEdge(map, first, x);
    }

    /// <inheritdoc/>
    public override double GetDistanceFromCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        if (_layout.IsSymbolOnly)
        {
            return 0;
        }

        var map = GetCaretMap();
        var index = map.Find(characterHit.FirstCharacterIndex);
        if (index >= map.Entries.Count)
        {
            return _layout.Units.ToReal(map.End);
        }

        var entry = map.Entries[index];
        if (!entry.IsNavigable && _layout.Segments[entry.Segment].Kind == LineSegmentKind.EndOfLine)
        {
            return _layout.Units.ToReal(map.End);
        }

        var trailing = characterHit.TrailingLength != 0 || (characterHit.FirstCharacterIndex > entry.Index && IsContinuation(entry, characterHit.FirstCharacterIndex));

        // Native WPF reports reverse-run caret distances one ideal unit before the visual edge.
        var edge = trailing ? entry.TrailingEdge : entry.LeadingEdge;
        return _layout.Units.ToReal(IsReversedText(entry) ? edge - 1 : edge);
    }

    /// <inheritdoc/>
    public override CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        if (_layout.IsSymbolOnly)
        {
            return characterHit;
        }

        var map = GetCaretMap();
        var index = map.Find(characterHit.FirstCharacterIndex);
        var target = characterHit.TrailingLength == 0 ? map.NextNavigable(index) : -1;
        target = target >= 0 ? target : map.NextNavigable(index + 1);
        return target >= 0 ? new(map.Entries[target].Index, map.Entries[target].Length) : characterHit;
    }

    /// <inheritdoc/>
    public override CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)
    {
        VerifyHit(characterHit);
        if (_layout.IsSymbolOnly)
        {
            return characterHit;
        }

        var map = GetCaretMap();
        var index = map.Find(characterHit.FirstCharacterIndex);
        var trailing = characterHit.TrailingLength != 0;
        if (index >= map.Entries.Count)
        {
            index = map.Entries.Count - 1;
            trailing = true;
        }

        var target = trailing ? map.PreviousNavigable(index) : -1;
        target = target >= 0 ? target : map.PreviousNavigable(index - 1);
        return target >= 0 ? new(map.Entries[target].Index, 0) : characterHit;
    }

    /// <inheritdoc/>
    public override CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit) => GetPreviousCaretCharacterHit(characterHit);

    /// <inheritdoc/>
    public override IList<TextSpan<TextRun>> GetTextRunSpans()
    {
        ThrowIfDisposed();
        List<TextSpan<TextRun>> spans = [with(_layout.Segments.Count)];
        var pending = 0;
        TextRun? current = null;
        foreach (var segment in _layout.Segments)
        {
            if (current is not null && !ReferenceEquals(current, segment.Run))
            {
                spans.Add(new(pending, current));
                pending = 0;
            }

            current = segment.Run;
            pending += segment.Length;
        }

        if (current is not null)
        {
            spans.Add(new(pending, current));
        }

        return spans;
    }

    /// <summary>Finds the edge of a cluster that is nearest to a distance.</summary>
    /// <param name="map">The caret map.</param>
    /// <param name="first">The index of the first navigable cluster.</param>
    /// <param name="x">The distance from the start edge of the paragraph in ideal units.</param>
    /// <returns>The hit at the nearest edge.</returns>
    private static CharacterHit FindNearestEdge(LineCaretMap map, int first, int x)
    {
        var left = first;
        var right = first;
        for (var index = first; index < map.Entries.Count; index++)
        {
            var entry = map.Entries[index];
            if (!entry.IsNavigable)
            {
                continue;
            }

            if (x >= entry.Left && x < entry.Right)
            {
                return x - entry.Left < entry.Right - x ? EdgeHit(entry, true) : EdgeHit(entry, false);
            }

            left = entry.Left < map.Entries[left].Left ? index : left;
            right = entry.Right > map.Entries[right].Right ? index : right;
        }

        return x < map.Entries[left].Left ? EdgeHit(map.Entries[left], true) : EdgeHit(map.Entries[right], false);
    }

    /// <summary>Gets the hit that stands for one edge of a cluster.</summary>
    /// <param name="entry">The cluster.</param>
    /// <param name="nearEdge">Whether the edge nearer the start of the paragraph is meant.</param>
    /// <returns>The hit.</returns>
    private static CharacterHit EdgeHit(CaretEntry entry, bool nearEdge) =>
        nearEdge != entry.Reversed ? new(entry.Index, 0) : new(entry.Index, entry.Length);

    /// <summary>Identifies text flowing against the paragraph direction.</summary>
    /// <param name="entry">The caret stop.</param>
    /// <returns>Whether the text runs in reverse.</returns>
    private bool IsReversedText(in CaretEntry entry) => entry.Reversed && entry.Segment >= 0 && _layout.Segments[entry.Segment].Kind == LineSegmentKind.Text;

    /// <summary>Identifies positions inside a shaped cluster that follow the base character's advance.</summary>
    /// <param name="entry">The cluster containing the hit.</param>
    /// <param name="index">The source position inside the cluster.</param>
    /// <returns>Whether the position uses the cluster's trailing edge.</returns>
    private bool IsContinuation(in CaretEntry entry, int index)
    {
        if (entry.Segment < 0 || _layout.Segments[entry.Segment] is not { Kind: LineSegmentKind.Text } segment)
        {
            return false;
        }

        var offset = index - segment.Index;
        var character = segment.Text[offset];
        return char.IsLowSurrogate(character) || character is '\u200C' or '\u200D' ||
            char.GetUnicodeCategory(segment.Text, offset) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.EnclosingMark;
    }

    /// <summary>Checks that a caret hit belongs to the line, preserving WPF's parameter names.</summary>
    /// <param name="characterHit">The caret position.</param>
    private void VerifyHit(CharacterHit characterHit)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_layout.FirstIndex, characterHit.FirstCharacterIndex, SourceIndexParameter);
        ArgumentOutOfRangeException.ThrowIfLessThan(_layout.FirstIndex, characterHit.FirstCharacterIndex - Length, SourceIndexParameter);
        ArgumentOutOfRangeException.ThrowIfNegative(characterHit.TrailingLength, "cchLength");
    }
}
