// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Annotations;

/// <summary>Anchors an annotation to text of a fixed document: an ordered list of ranges of one fixed text container, which do not overlap.</summary>
internal sealed class FixedTextAnchor : IAnchorRange, IEquatable<FixedTextAnchor>
{
    /// <summary>The ranges of the anchor, ordered and not overlapping.</summary>
    private readonly List<FixedTextRange> _segments = [with(1)];

    /// <summary>Initializes a new instance of the <see cref="FixedTextAnchor"/> class with no segments.</summary>
    /// <param name="container">The text container of the fixed document.</param>
    internal FixedTextAnchor(FixedTextContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        Container = container;
    }

    /// <summary>Initializes a new instance of the <see cref="FixedTextAnchor"/> class with one segment.</summary>
    /// <param name="container">The text container of the fixed document.</param>
    /// <param name="range">The range.</param>
    internal FixedTextAnchor(FixedTextContainer container, FixedTextRange range)
        : this(container) => _segments.Add(range);

    /// <summary>Initializes a new instance of the <see cref="FixedTextAnchor"/> class as a copy of another anchor.</summary>
    /// <param name="anchor">The anchor to copy.</param>
    internal FixedTextAnchor(FixedTextAnchor anchor)
        : this(anchor.Container)
    {
        _segments.AddRange(anchor._segments);
        View = anchor.View;
    }

    /// <inheritdoc/>
    public bool IsEmpty
    {
        get
        {
            foreach (var segment in _segments)
            {
                if (!segment.IsEmpty)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <inheritdoc/>
    public string Text
    {
        get
        {
            StringBuilder text = new();
            foreach (var segment in _segments)
            {
                _ = text.Append(Container.GetText(segment));
            }

            return text.ToString();
        }
    }

    /// <inheritdoc/>
    public AnnotationHighlightLayer? HighlightLayer => Container.HighlightLayer;

    /// <summary>Gets the text container of the fixed document that the anchor is in.</summary>
    internal FixedTextContainer Container { get; }

    /// <summary>Gets or sets the page view that the anchor resolved in, which the components of the annotation are placed over.</summary>
    internal DocumentPageView? View { get; set; }

    /// <summary>Gets the ranges of the anchor.</summary>
    internal IReadOnlyList<FixedTextRange> Segments => _segments;

    /// <summary>Gets the start of the first segment, or null when there are no segments.</summary>
    internal ITextPointer? Start => _segments.Count > 0 ? _segments[0].Start : null;

    /// <summary>Gets the end of the last segment, or null when there are no segments.</summary>
    internal ITextPointer? End => _segments.Count > 0 ? _segments[^1].End : null;

    /// <summary>Determines whether another anchor has the same segments in the same container.</summary>
    /// <param name="other">The other anchor.</param>
    /// <returns>True when the segments are equal.</returns>
    public bool Equals(FixedTextAnchor? other)
    {
        if (other is null || !ReferenceEquals(other.Container, Container) || other._segments.Count != _segments.Count)
        {
            return false;
        }

        for (var i = 0; i < _segments.Count; i++)
        {
            if (_segments[i] != other._segments[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as FixedTextAnchor);

    /// <inheritdoc/>
    public override int GetHashCode() => _segments.Count;

    /// <summary>Adds the segments of another anchor to an anchor.</summary>
    /// <param name="anchor">The anchor that receives the segments.</param>
    /// <param name="otherAnchor">The anchor whose segments are added.</param>
    /// <returns>The first anchor.</returns>
    internal static FixedTextAnchor ExclusiveUnion(FixedTextAnchor anchor, FixedTextAnchor otherAnchor)
    {
        foreach (var segment in otherAnchor._segments)
        {
            anchor.AddSegment(segment);
        }

        return anchor;
    }

    /// <summary>Removes the text of segments from an anchor.</summary>
    /// <param name="anchor">The anchor, which is changed.</param>
    /// <param name="removed">The ranges to remove.</param>
    /// <returns>The anchor, or null when nothing is left.</returns>
    internal static FixedTextAnchor? TrimToRelativeComplement(FixedTextAnchor anchor, IReadOnlyList<FixedTextRange> removed)
    {
        foreach (var other in removed)
        {
            if (!other.IsEmpty)
            {
                anchor.Remove(other);
            }
        }

        return anchor._segments.Count > 0 ? anchor : null;
    }

    /// <summary>Adds a segment in order.</summary>
    /// <param name="segment">The segment, which must not overlap the others.</param>
    internal void AddSegment(FixedTextRange segment)
    {
        var i = 0;
        while (i < _segments.Count && segment.Start.CompareTo(_segments[i].Start) >= 0)
        {
            i++;
        }

        if ((i > 0 && segment.Start.CompareTo(_segments[i - 1].End) < 0) || (i < _segments.Count && segment.End.CompareTo(_segments[i].Start) > 0))
        {
            throw new InvalidOperationException("Text segments of an anchor must not overlap.");
        }

        _segments.Insert(i, segment);
    }

    /// <summary>Determines whether the anchor shares text with any of the ranges.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <returns>True when the anchor and a range share text.</returns>
    internal bool IsOverlapping(IReadOnlyList<FixedTextRange> ranges)
    {
        foreach (var segment in _segments)
        {
            foreach (var other in ranges)
            {
                if (segment.Start.CompareTo(other.End) < 0 && other.Start.CompareTo(segment.End) < 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <inheritdoc/>
    AnnotationHighlightLayer IAnchorRange.GetOrCreateHighlightLayer() => Container.GetOrCreateHighlightLayer();

    /// <inheritdoc/>
    Rect IAnchorRange.GetStartRectangle(UIElement element) => Start is { } start ? Container.GetCaretRectangle(start, element, false) : Rect.Empty;

    /// <inheritdoc/>
    Rect IAnchorRange.GetEndRectangle(UIElement element) => End is { } end ? Container.GetCaretRectangle(end, element, true) : Rect.Empty;

    /// <inheritdoc/>
    bool IAnchorRange.ContainsPoint(UIElement element, Point point)
    {
        foreach (var rectangle in ((IAnchorRange)this).GetRectangles(element))
        {
            if (rectangle.Bounds.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    IReadOnlyList<AnchorRectangle> IAnchorRange.GetRectangles(UIElement element)
    {
        List<AnchorRectangle> rectangles = [];
        foreach (var segment in _segments)
        {
            Container.AddRectangles(segment, element, rectangles);
        }

        return rectangles;
    }

    /// <summary>Removes a range from the segments.</summary>
    /// <param name="removed">The range to remove, which is not empty.</param>
    private void Remove(FixedTextRange removed)
    {
        for (var i = _segments.Count - 1; i >= 0; i--)
        {
            var current = _segments[i];
            if (current.End.CompareTo(removed.Start) <= 0 || current.Start.CompareTo(removed.End) >= 0)
            {
                continue;
            }

            _segments.RemoveAt(i);
            if (current.End.CompareTo(removed.End) > 0)
            {
                _segments.Insert(i, new(removed.End, current.End));
            }

            if (current.Start.CompareTo(removed.Start) < 0)
            {
                _segments.Insert(i, new(current.Start, removed.Start));
            }
        }
    }
}
