// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/TextAnchor.cs.
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Documents;
using MS.Internal.Annotations;
using TextSegment = MS.Internal.Annotations.TextSegment;

namespace System.Windows.Annotations;

/// <summary>Anchors an annotation to text: an ordered list of text segments of one container, with the positions of its first start and last end.</summary>
public sealed partial class TextAnchor
{
    /// <summary>The segments of the anchor, ordered and not overlapping.</summary>
    private readonly List<TextSegment> _segments = [with(1)];

    /// <summary>Initializes a new instance of the <see cref="TextAnchor"/> class with no segments.</summary>
    internal TextAnchor()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextAnchor"/> class as a copy of another anchor.</summary>
    /// <param name="anchor">The anchor to copy.</param>
    internal TextAnchor(TextAnchor anchor)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        foreach (var segment in anchor.TextSegments)
        {
            _segments.Add(new(segment.Start, segment.End));
        }
    }

    /// <summary>Gets the position where the range ends.</summary>
    public ContentPosition BoundingEnd => _fixed is { } fixedAnchor ? (ContentPosition)fixedAnchor.End! : End!;

    /// <summary>Gets the position where the range starts.</summary>
    public ContentPosition BoundingStart => _fixed is { } fixedAnchor ? (ContentPosition)fixedAnchor.Start! : Start!;

    /// <summary>Gets the start of the first segment, or null when there are no segments.</summary>
    internal TextPointer? Start => _segments.Count > 0 ? _segments[0].Start : null;

    /// <summary>Gets the end of the last segment, or null when there are no segments.</summary>
    internal TextPointer? End => _segments.Count > 0 ? _segments[^1].End : null;

    /// <summary>Gets a value indicating whether the anchor is one segment of no length.</summary>
    internal bool IsEmpty => _fixed?.IsEmpty ?? (_segments.Count == 1 && ReferenceEquals(_segments[0].Start, _segments[0].End));

    /// <summary>Gets the text of the anchor, the text of its segments joined.</summary>
    internal string Text
    {
        get
        {
            if (_fixed is { } fixedAnchor)
            {
                return fixedAnchor.Text;
            }

            StringBuilder text = new();
            foreach (var segment in _segments)
            {
                _ = text.Append(new TextRange(segment.Start, segment.End).Text);
            }

            return text.ToString();
        }
    }

    /// <summary>Gets the segments of the anchor.</summary>
    internal ReadOnlyCollection<TextSegment> TextSegments => _segments.AsReadOnly();

    /// <summary>Gets the hash code of the object, which WPF does not derive from the segments: two equal anchors can have different hash codes.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);

    /// <summary>Determines whether another object is an anchor with the same segments.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when the anchors have the same positions.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is not TextAnchor other)
        {
            return false;
        }

        if (_fixed is not null || other._fixed is not null)
        {
            return _fixed is not null && _fixed.Equals(other._fixed);
        }

        if (other._segments.Count != _segments.Count)
        {
            return false;
        }

        for (var i = 0; i < _segments.Count; i++)
        {
            if (!SameSegment(_segments[i], other._segments[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the segments of another anchor to an anchor.</summary>
    /// <param name="anchor">The anchor that receives the segments.</param>
    /// <param name="otherAnchor">The anchor whose segments are added.</param>
    /// <returns>The first anchor.</returns>
    internal static TextAnchor ExclusiveUnion(TextAnchor anchor, TextAnchor otherAnchor)
    {
        foreach (var segment in otherAnchor.TextSegments)
        {
            anchor.InsertSegment(segment);
        }

        return anchor;
    }

    /// <summary>Removes the text of segments from an anchor.</summary>
    /// <param name="anchor">The anchor, which is changed.</param>
    /// <param name="textSegments">The segments to remove.</param>
    /// <returns>The anchor, or null when nothing is left.</returns>
    internal static TextAnchor? TrimToRelativeComplement(TextAnchor anchor, ICollection<TextSegment> textSegments)
    {
        using var enumerator = SortTextSegments(textSegments, true).GetEnumerator();
        var hasMore = enumerator.MoveNext();
        var currentIndex = 0;
        while (currentIndex < anchor._segments.Count && hasMore)
        {
            var current = anchor._segments[currentIndex];
            var otherSegment = enumerator.Current;
            if (current.Start.CompareTo(otherSegment.End) >= 0)
            {
                hasMore = enumerator.MoveNext();
                continue;
            }

            if (current.Start.CompareTo(otherSegment.Start) >= 0)
            {
                if (current.End.CompareTo(otherSegment.End) <= 0)
                {
                    anchor._segments.RemoveAt(currentIndex);
                    continue;
                }

                anchor._segments[currentIndex] = CreateNormalizedSegment(otherSegment.End, current.End);
                hasMore = enumerator.MoveNext();
                continue;
            }

            if (current.End.CompareTo(otherSegment.Start) > 0)
            {
                anchor._segments[currentIndex] = CreateNormalizedSegment(current.Start, otherSegment.Start);
                if (current.End.CompareTo(otherSegment.End) > 0)
                {
                    anchor._segments.Insert(currentIndex + 1, CreateNormalizedSegment(otherSegment.End, current.End));
                    hasMore = enumerator.MoveNext();
                }
            }

            currentIndex++;
        }

        return anchor._segments.Count > 0 ? anchor : null;
    }

    /// <summary>Keeps only the text of an anchor that lies in segments.</summary>
    /// <param name="anchor">The anchor, which is changed.</param>
    /// <param name="textSegments">The segments to keep.</param>
    /// <returns>The anchor, or null when nothing is left.</returns>
    internal static TextAnchor? TrimToIntersectionWith(TextAnchor anchor, ICollection<TextSegment> textSegments)
    {
        using var enumerator = SortTextSegments(textSegments, true).GetEnumerator();
        var current = 0;
        var hasMore = enumerator.MoveNext();
        while (current < anchor._segments.Count && hasMore)
        {
            var currentSegment = anchor._segments[current];
            var otherSegment = enumerator.Current;
            if (currentSegment.Start.CompareTo(otherSegment.End) >= 0)
            {
                hasMore = enumerator.MoveNext();
                continue;
            }

            if (currentSegment.End.CompareTo(otherSegment.Start) <= 0)
            {
                anchor._segments.RemoveAt(current);
                continue;
            }

            if (currentSegment.Start.CompareTo(otherSegment.Start) < 0)
            {
                anchor._segments[current] = CreateNormalizedSegment(otherSegment.Start, currentSegment.End);
                continue;
            }

            var endOrder = currentSegment.End.CompareTo(otherSegment.End);
            if (endOrder > 0)
            {
                anchor._segments[current] = CreateNormalizedSegment(currentSegment.Start, otherSegment.End);
                anchor._segments.Insert(current + 1, CreateNormalizedSegment(otherSegment.End, currentSegment.End));
                hasMore = enumerator.MoveNext();
            }
            else if (endOrder == 0)
            {
                hasMore = enumerator.MoveNext();
            }

            current++;
        }

        return FinishIntersection(anchor, current, hasMore);
    }

    /// <summary>Determines whether a position is in one of the segments.</summary>
    /// <param name="textPointer">The position.</param>
    /// <returns>True when the position is in the anchor.</returns>
    internal bool Contains(TextPointer textPointer)
    {
        ArgumentNullException.ThrowIfNull(textPointer);
        if (!ReferenceEquals(textPointer.Container, Start!.Container))
        {
            throw new ArgumentException("The position is not in the tree of the anchor.", nameof(textPointer));
        }

        if (textPointer.CompareTo(Start) < 0)
        {
            textPointer = textPointer.GetInsertionPosition(LogicalDirection.Forward);
        }
        else if (textPointer.CompareTo(End!) > 0)
        {
            textPointer = textPointer.GetInsertionPosition(LogicalDirection.Backward);
        }

        foreach (var segment in _segments)
        {
            if (segment.Contains(textPointer))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether an offset of the text container is in one of the segments, including their edges.</summary>
    /// <param name="offset">The UTF-16 offset in the text container.</param>
    /// <returns>True when the offset is in the anchor.</returns>
    internal bool ContainsOffset(int offset)
    {
        foreach (var segment in _segments)
        {
            if (segment.Start.Utf16Offset <= offset && offset <= segment.End.Utf16Offset)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds a segment, which is normalized to insertion positions.</summary>
    /// <param name="start">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    internal void AddTextSegment(TextPointer start, TextPointer end) => InsertSegment(CreateNormalizedSegment(start, end));

    /// <summary>Determines whether the anchor overlaps any of the segments.</summary>
    /// <param name="textSegments">The segments.</param>
    /// <returns>True when the anchor and a segment share text, or an empty segment touches an edge of the anchor.</returns>
    internal bool IsOverlapping(ICollection<TextSegment> textSegments)
    {
        using var ourEnumerator = _segments.GetEnumerator();
        using var theirEnumerator = SortTextSegments(textSegments, false).GetEnumerator();
        var moreOurs = ourEnumerator.MoveNext();
        var moreTheirs = theirEnumerator.MoveNext();
        while (moreOurs && moreTheirs)
        {
            var ourSegment = ourEnumerator.Current;
            var theirSegment = theirEnumerator.Current;
            if (theirSegment.Start.CompareTo(theirSegment.End) == 0 && TouchesEmptySegment(ourSegment, theirSegment))
            {
                return true;
            }

            if (ourSegment.Start.CompareTo(theirSegment.End) >= 0)
            {
                moreTheirs = theirEnumerator.MoveNext();
                continue;
            }

            if (ourSegment.End.CompareTo(theirSegment.Start) <= 0)
            {
                moreOurs = ourEnumerator.MoveNext();
                continue;
            }

            return true;
        }

        return false;
    }

    /// <summary>Determines whether two segments start and end at the same positions.</summary>
    /// <param name="first">The first segment.</param>
    /// <param name="second">The second segment.</param>
    /// <returns>True when both ends are at the same offsets.</returns>
    private static bool SameSegment(TextSegment first, TextSegment second) =>
        first.Start.CompareTo(second.Start) == 0 && first.End.CompareTo(second.End) == 0;

    /// <summary>Drops the segments that no segment to keep reaches.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="current">The index of the first segment that was not examined.</param>
    /// <param name="hasMore">Whether segments to keep are left.</param>
    /// <returns>The anchor, or null when nothing is left.</returns>
    private static TextAnchor? FinishIntersection(TextAnchor anchor, int current, bool hasMore)
    {
        if (!hasMore && current < anchor._segments.Count)
        {
            anchor._segments.RemoveRange(current, anchor._segments.Count - current);
        }

        return anchor._segments.Count == 0 ? null : anchor;
    }

    /// <summary>Determines whether an empty segment, a caret, sits at the edge of a segment and points into it.</summary>
    /// <param name="ourSegment">The segment of the anchor.</param>
    /// <param name="caret">The empty segment.</param>
    /// <returns>True when the caret touches the segment.</returns>
    private static bool TouchesEmptySegment(TextSegment ourSegment, TextSegment caret) =>
        (ourSegment.Start.CompareTo(caret.Start) == 0 && caret.Start.LogicalDirection == LogicalDirection.Forward) ||
        (ourSegment.End.CompareTo(caret.End) == 0 && caret.End.LogicalDirection == LogicalDirection.Backward);

    /// <summary>Copies and orders segments.</summary>
    /// <param name="textSegments">The segments.</param>
    /// <param name="excludeZeroLength">Whether segments of no length are left out.</param>
    /// <returns>The ordered segments.</returns>
    private static List<TextSegment> SortTextSegments(ICollection<TextSegment> textSegments, bool excludeZeroLength)
    {
        List<TextSegment> orderedList = [with(textSegments.Count)];
        foreach (var segment in textSegments)
        {
            if (!excludeZeroLength || segment.Start.CompareTo(segment.End) < 0)
            {
                orderedList.Add(segment);
            }
        }

        if (orderedList.Count > 1)
        {
            orderedList.Sort(CompareSegments);
        }

        return orderedList;
    }

    /// <summary>Orders segments by start and then by end.</summary>
    /// <param name="x">The first segment.</param>
    /// <param name="y">The second segment.</param>
    /// <returns>The ordering.</returns>
    private static int CompareSegments(TextSegment x, TextSegment y)
    {
        var order = x.Start.CompareTo(y.Start);
        return order != 0 ? order : x.End.CompareTo(y.End);
    }

    /// <summary>Creates a segment whose ends are insertion positions.</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <returns>The segment.</returns>
    private static TextSegment CreateNormalizedSegment(TextPointer start, TextPointer end)
    {
        if (start.CompareTo(end) == 0)
        {
            if (!start.IsAtInsertionPosition)
            {
                start = start.GetInsertionPosition(start.LogicalDirection);
                end = start;
            }

            return new(start, end);
        }

        if (!start.IsAtInsertionPosition)
        {
            start = start.GetInsertionPosition(LogicalDirection.Forward);
        }

        if (!end.IsAtInsertionPosition)
        {
            end = end.GetInsertionPosition(LogicalDirection.Backward);
        }

        if (start.CompareTo(end) >= 0)
        {
            if (start.LogicalDirection == LogicalDirection.Backward)
            {
                start = TextSegment.Freeze(end, LogicalDirection.Backward);
            }

            end = start;
        }

        return new(start, end);
    }

    /// <summary>Inserts a segment in order.</summary>
    /// <param name="newSegment">The segment, which must not overlap the others.</param>
    private void InsertSegment(TextSegment newSegment)
    {
        var i = 0;
        while (i < _segments.Count && newSegment.Start.CompareTo(_segments[i].Start) >= 0)
        {
            i++;
        }

        if ((i > 0 && newSegment.Start.CompareTo(_segments[i - 1].End) < 0) || (i < _segments.Count && newSegment.End.CompareTo(_segments[i].Start) > 0))
        {
            throw new InvalidOperationException("Text segments of an anchor must not overlap.");
        }

        _segments.Insert(i, newSegment);
    }
}
