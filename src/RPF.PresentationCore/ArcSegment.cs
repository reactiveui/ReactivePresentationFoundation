// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents ArcSegment path data.</summary>
public sealed class ArcSegment : PathSegment
{
    /// <summary>Identifies the Point dependency property.</summary>
    public static readonly DependencyProperty PointProperty = DependencyProperty.Register(
        nameof(Point),
        typeof(Point),
        typeof(ArcSegment),
        new(default(Point)));

    /// <summary>Identifies the Size dependency property.</summary>
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(Size),
        typeof(ArcSegment),
        new(default(Size), null, static (_, value) => ((Size)value!).IsEmpty ? new Size(0, 0) : value));

    /// <summary>Identifies the RotationAngle dependency property.</summary>
    public static readonly DependencyProperty RotationAngleProperty = DependencyProperty.Register(
        nameof(RotationAngle),
        typeof(double),
        typeof(ArcSegment),
        new(0.0));

    /// <summary>Identifies the IsLargeArc dependency property.</summary>
    public static readonly DependencyProperty IsLargeArcProperty = DependencyProperty.Register(
        nameof(IsLargeArc),
        typeof(bool),
        typeof(ArcSegment),
        new(false));

    /// <summary>Identifies the SweepDirection dependency property.</summary>
    public static readonly DependencyProperty SweepDirectionProperty = DependencyProperty.Register(
        nameof(SweepDirection),
        typeof(SweepDirection),
        typeof(ArcSegment),
        new(SweepDirection.Counterclockwise),
        static value => value is SweepDirection.Counterclockwise or SweepDirection.Clockwise);

    /// <summary>Initializes a new instance of the <see cref="ArcSegment"/> class.</summary>
    public ArcSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ArcSegment"/> class.</summary>
    /// <param name="point">The point value.</param>
    /// <param name="size">The size value.</param>
    /// <param name="rotationAngle">The rotationAngle value.</param>
    /// <param name="isLargeArc">The isLargeArc value.</param>
    /// <param name="sweepDirection">The sweepDirection value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public ArcSegment(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked)
        : this()
    {
        Point = point;
        Size = size;
        RotationAngle = rotationAngle;
        IsLargeArc = isLargeArc;
        SweepDirection = sweepDirection;
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="ArcSegment"/> class.</summary>
    /// <param name="point">The endpoint.</param>
    /// <param name="size">The ellipse radii.</param>
    /// <param name="rotationAngle">The ellipse rotation in degrees.</param>
    /// <param name="isLargeArc">Whether to use the larger arc.</param>
    /// <param name="sweepDirection">The arc sweep direction.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join to the next segment is smooth.</param>
    internal ArcSegment(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
        : this(point, size, rotationAngle, isLargeArc, sweepDirection, isStroked) => IsSmoothJoin = isSmoothJoin;

    /// <summary>Gets or sets the Point value.</summary>
    public Point Point
    {
        get => (Point)GetValue(PointProperty)!;
        set => SetValue(PointProperty, value);
    }

    /// <summary>Gets or sets the Size value.</summary>
    public Size Size
    {
        get => (Size)GetValue(SizeProperty)!;
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the RotationAngle value.</summary>
    public double RotationAngle
    {
        get => (double)GetValue(RotationAngleProperty)!;
        set => SetValue(RotationAngleProperty, value);
    }

    /// <summary>Gets or sets the IsLargeArc value.</summary>
    public bool IsLargeArc
    {
        get => (bool)GetValue(IsLargeArcProperty)!;
        set => SetValue(IsLargeArcProperty, value);
    }

    /// <summary>Gets or sets the SweepDirection value.</summary>
    public SweepDirection SweepDirection
    {
        get => (SweepDirection)GetValue(SweepDirectionProperty)!;
        set => SetValue(SweepDirectionProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new ArcSegment Clone() => (ArcSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new ArcSegment CloneCurrentValue() => (ArcSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ArcSegment();
}
