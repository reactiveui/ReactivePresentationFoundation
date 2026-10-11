// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Paints an area by interpolating colors along a linear axis.</summary>
public sealed class LinearGradientBrush : GradientBrush
{
    /// <summary>Identifies the start point dependency property.</summary>
    public static readonly DependencyProperty StartPointProperty = DependencyProperty.Register(
        nameof(StartPoint),
        typeof(Point),
        typeof(LinearGradientBrush),
        new(new Point(0, 0)));

    /// <summary>Identifies the end point dependency property.</summary>
    public static readonly DependencyProperty EndPointProperty = DependencyProperty.Register(
        nameof(EndPoint),
        typeof(Point),
        typeof(LinearGradientBrush),
        new(new Point(1, 1)));

    /// <summary>The number of degrees in a half rotation.</summary>
    private const double HalfRotationDegrees = 180.0;

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class as an empty diagonal gradient.</summary>
    public LinearGradientBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class as a two-stop gradient at an angle.</summary>
    /// <param name="startColor">The color at offset zero.</param>
    /// <param name="endColor">The color at offset one.</param>
    /// <param name="angle">The clockwise angle from the positive horizontal axis.</param>
    public LinearGradientBrush(Color startColor, Color endColor, double angle)
    {
        EndPoint = EndPointFromAngle(angle);
        GradientStops.Add(new(startColor, 0));
        GradientStops.Add(new(endColor, 1));
    }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class as a two-stop gradient using explicit endpoints.</summary>
    /// <param name="startColor">The color at offset zero.</param>
    /// <param name="endColor">The color at offset one.</param>
    /// <param name="startPoint">The gradient start.</param>
    /// <param name="endPoint">The gradient end.</param>
    public LinearGradientBrush(Color startColor, Color endColor, Point startPoint, Point endPoint)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;
        GradientStops.Add(new(startColor, 0));
        GradientStops.Add(new(endColor, 1));
    }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class as a diagonal gradient from existing stops.</summary>
    /// <param name="gradientStopCollection">The stop collection.</param>
    public LinearGradientBrush(GradientStopCollection gradientStopCollection)
        : base(gradientStopCollection)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class from existing stops and an angle.</summary>
    /// <param name="gradientStopCollection">The stop collection.</param>
    /// <param name="angle">The clockwise angle from the positive horizontal axis.</param>
    public LinearGradientBrush(GradientStopCollection gradientStopCollection, double angle)
        : base(gradientStopCollection) => EndPoint = EndPointFromAngle(angle);

    /// <summary>Initializes a new instance of the <see cref="LinearGradientBrush"/> class from existing stops and explicit endpoints.</summary>
    /// <param name="gradientStopCollection">The stop collection.</param>
    /// <param name="startPoint">The gradient start.</param>
    /// <param name="endPoint">The gradient end.</param>
    public LinearGradientBrush(GradientStopCollection gradientStopCollection, Point startPoint, Point endPoint)
        : base(gradientStopCollection)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;
    }

    /// <summary>Gets or sets the beginning of the gradient axis.</summary>
    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty)!;
        set => SetValue(StartPointProperty, value);
    }

    /// <summary>Gets or sets the end of the gradient axis.</summary>
    public Point EndPoint
    {
        get => (Point)GetValue(EndPointProperty)!;
        set => SetValue(EndPointProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new LinearGradientBrush Clone() => (LinearGradientBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new LinearGradientBrush CloneCurrentValue() => (LinearGradientBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearGradientBrush();

    /// <summary>Projects an angle onto the unit circle, matching WPF constructor behavior.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The computed end point.</returns>
    private static Point EndPointFromAngle(double angle)
    {
        var radians = angle * (Math.PI / HalfRotationDegrees);
        return new(Math.Cos(radians), Math.Sin(radians));
    }
}
