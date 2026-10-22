// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents BezierSegment path data.</summary>
public sealed class BezierSegment : PathSegment
{
    /// <summary>Identifies the Point1 dependency property.</summary>
    public static readonly DependencyProperty Point1Property = DependencyProperty.Register(
        nameof(Point1),
        typeof(Point),
        typeof(BezierSegment),
        new(default(Point)));

    /// <summary>Identifies the Point2 dependency property.</summary>
    public static readonly DependencyProperty Point2Property = DependencyProperty.Register(
        nameof(Point2),
        typeof(Point),
        typeof(BezierSegment),
        new(default(Point)));

    /// <summary>Identifies the Point3 dependency property.</summary>
    public static readonly DependencyProperty Point3Property = DependencyProperty.Register(
        nameof(Point3),
        typeof(Point),
        typeof(BezierSegment),
        new(default(Point)));

    /// <summary>Initializes a new instance of the <see cref="BezierSegment"/> class.</summary>
    public BezierSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BezierSegment"/> class.</summary>
    /// <param name="point1">The point1 value.</param>
    /// <param name="point2">The point2 value.</param>
    /// <param name="point3">The point3 value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public BezierSegment(Point point1, Point point2, Point point3, bool isStroked)
        : this()
    {
        Point1 = point1;
        Point2 = point2;
        Point3 = point3;
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="BezierSegment"/> class.</summary>
    /// <param name="point1">The first control point.</param>
    /// <param name="point2">The second control point.</param>
    /// <param name="point3">The endpoint.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join to the next segment is smooth.</param>
    internal BezierSegment(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
        : this(point1, point2, point3, isStroked) => IsSmoothJoin = isSmoothJoin;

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

    /// <summary>Gets or sets the Point3 value.</summary>
    public Point Point3
    {
        get => (Point)GetValue(Point3Property)!;
        set => SetValue(Point3Property, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new BezierSegment Clone() => (BezierSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new BezierSegment CloneCurrentValue() => (BezierSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BezierSegment();
}
