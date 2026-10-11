// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents LineSegment path data.</summary>
public sealed class LineSegment : PathSegment
{
    /// <summary>Identifies the Point dependency property.</summary>
    public static readonly DependencyProperty PointProperty = DependencyProperty.Register(
        nameof(Point),
        typeof(Point),
        typeof(LineSegment),
        new(default(Point)));

    /// <summary>Initializes a new instance of the <see cref="LineSegment"/> class.</summary>
    public LineSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LineSegment"/> class.</summary>
    /// <param name="point">The point value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public LineSegment(Point point, bool isStroked)
        : this()
    {
        Point = point;
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="LineSegment"/> class.</summary>
    /// <param name="point">The endpoint.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join to the next segment is smooth.</param>
    internal LineSegment(Point point, bool isStroked, bool isSmoothJoin)
        : this(point, isStroked) => IsSmoothJoin = isSmoothJoin;

    /// <summary>Gets or sets the Point value.</summary>
    public Point Point
    {
        get => (Point)GetValue(PointProperty)!;
        set => SetValue(PointProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new LineSegment Clone() => (LineSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new LineSegment CloneCurrentValue() => (LineSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LineSegment();
}
