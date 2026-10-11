// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Paints an area with a radial gradient defined by an ellipse and a gradient origin.</summary>
public sealed class RadialGradientBrush : GradientBrush
{
    /// <summary>Identifies the center dependency property.</summary>
    public static readonly DependencyProperty CenterProperty = DependencyProperty.Register(
        nameof(Center),
        typeof(Point),
        typeof(RadialGradientBrush),
        new(new Point(0.5, 0.5)));

    /// <summary>Identifies the gradient origin dependency property.</summary>
    public static readonly DependencyProperty GradientOriginProperty = DependencyProperty.Register(
        nameof(GradientOrigin),
        typeof(Point),
        typeof(RadialGradientBrush),
        new(new Point(0.5, 0.5)));

    /// <summary>Identifies the horizontal radius dependency property.</summary>
    public static readonly DependencyProperty RadiusXProperty = DependencyProperty.Register(
        nameof(RadiusX),
        typeof(double),
        typeof(RadialGradientBrush),
        new(0.5));

    /// <summary>Identifies the vertical radius dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(RadialGradientBrush),
        new(0.5));

    /// <summary>Initializes a new instance of the <see cref="RadialGradientBrush"/> class with an empty stop collection.</summary>
    public RadialGradientBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RadialGradientBrush"/> class with two color stops.</summary>
    /// <param name="startColor">The color at the gradient origin.</param>
    /// <param name="endColor">The color at the ellipse boundary.</param>
    public RadialGradientBrush(Color startColor, Color endColor)
    {
        GradientStops.Add(new(startColor, 0));
        GradientStops.Add(new(endColor, 1));
    }

    /// <summary>Initializes a new instance of the <see cref="RadialGradientBrush"/> class with existing stops.</summary>
    /// <param name="gradientStopCollection">The stop collection.</param>
    public RadialGradientBrush(GradientStopCollection gradientStopCollection)
        : base(gradientStopCollection)
    {
    }

    /// <summary>Gets or sets the center of the gradient ellipse.</summary>
    public Point Center
    {
        get => (Point)GetValue(CenterProperty)!;
        set => SetValue(CenterProperty, value);
    }

    /// <summary>Gets or sets the origin of the radial gradient.</summary>
    public Point GradientOrigin
    {
        get => (Point)GetValue(GradientOriginProperty)!;
        set => SetValue(GradientOriginProperty, value);
    }

    /// <summary>Gets or sets the horizontal radius of the gradient ellipse.</summary>
    public double RadiusX
    {
        get => (double)GetValue(RadiusXProperty)!;
        set => SetValue(RadiusXProperty, value);
    }

    /// <summary>Gets or sets the vertical radius of the gradient ellipse.</summary>
    public double RadiusY
    {
        get => (double)GetValue(RadiusYProperty)!;
        set => SetValue(RadiusYProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RadialGradientBrush Clone() => (RadialGradientBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RadialGradientBrush CloneCurrentValue() => (RadialGradientBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RadialGradientBrush();
}
