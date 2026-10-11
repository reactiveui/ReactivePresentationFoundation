// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents QuadraticBezierSegment path data.</summary>
public sealed class QuadraticBezierSegment : PathSegment
{
    /// <summary>Identifies the Point1 dependency property.</summary>
    public static readonly DependencyProperty Point1Property = DependencyProperty.Register(
        nameof(Point1),
        typeof(Point),
        typeof(QuadraticBezierSegment),
        new(default(Point)));

    /// <summary>Identifies the Point2 dependency property.</summary>
    public static readonly DependencyProperty Point2Property = DependencyProperty.Register(
        nameof(Point2),
        typeof(Point),
        typeof(QuadraticBezierSegment),
        new(default(Point)));

    /// <summary>Initializes a new instance of the <see cref="QuadraticBezierSegment"/> class.</summary>
    public QuadraticBezierSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="QuadraticBezierSegment"/> class.</summary>
    /// <param name="point1">The point1 value.</param>
    /// <param name="point2">The point2 value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public QuadraticBezierSegment(Point point1, Point point2, bool isStroked)
        : this()
    {
        Point1 = point1;
        Point2 = point2;
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="QuadraticBezierSegment"/> class.</summary>
    /// <param name="point1">The control point.</param>
    /// <param name="point2">The endpoint.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join to the next segment is smooth.</param>
    internal QuadraticBezierSegment(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
        : this(point1, point2, isStroked) => IsSmoothJoin = isSmoothJoin;

    /// <summary>Gets or sets the Point1 value.</summary>
    public Point Point1
    {
        get => (Point)GetValue(Point1Property)!;
        set => SetValue(Point1Property, value);
    }

    /// <summary>Gets or sets the Point2 value.</summary>
    public Point Point2
    {
        get => (Point)GetValue(Point2Property)!;
        set => SetValue(Point2Property, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new QuadraticBezierSegment Clone() => (QuadraticBezierSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new QuadraticBezierSegment CloneCurrentValue() => (QuadraticBezierSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new QuadraticBezierSegment();
}
