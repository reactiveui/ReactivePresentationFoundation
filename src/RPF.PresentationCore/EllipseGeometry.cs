// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes an axis-aligned ellipse by its center and radii.</summary>
public sealed class EllipseGeometry : Geometry
{
    /// <summary>Identifies the center dependency property.</summary>
    public static readonly DependencyProperty CenterProperty = DependencyProperty.Register(
        nameof(Center),
        typeof(Point),
        typeof(EllipseGeometry),
        new(default(Point)));

    /// <summary>Identifies the horizontal radius dependency property.</summary>
    public static readonly DependencyProperty RadiusXProperty = DependencyProperty.Register(
        nameof(RadiusX),
        typeof(double),
        typeof(EllipseGeometry),
        new(0.0),
        IsValidRadius);

    /// <summary>Identifies the vertical radius dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(EllipseGeometry),
        new(0.0),
        IsValidRadius);

    /// <summary>The number of radii spanning one diameter.</summary>
    private const double DiameterScale = 2;

    /// <summary>Initializes a new instance of the <see cref="EllipseGeometry"/> class.</summary>
    public EllipseGeometry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EllipseGeometry"/> class from its bounds.</summary>
    /// <param name="rect">The ellipse bounds.</param>
    public EllipseGeometry(Rect rect)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        Center = new(rect.X + (rect.Width / DiameterScale), rect.Y + (rect.Height / DiameterScale));
        RadiusX = rect.Width / DiameterScale;
        RadiusY = rect.Height / DiameterScale;
    }

    /// <summary>Initializes a new instance of the <see cref="EllipseGeometry"/> class.</summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    public EllipseGeometry(Point center, double radiusX, double radiusY)
    {
        Center = center;
        RadiusX = radiusX;
        RadiusY = radiusY;
    }

    /// <summary>Gets or sets the ellipse center.</summary>
    public Point Center
    {
        get => (Point)GetValue(CenterProperty)!;
        set => SetValue(CenterProperty, value);
    }

    /// <summary>Gets or sets the horizontal radius.</summary>
    public double RadiusX
    {
        get => (double)GetValue(RadiusXProperty)!;
        set => SetValue(RadiusXProperty, value);
    }

    /// <summary>Gets or sets the vertical radius.</summary>
    public double RadiusY
    {
        get => (double)GetValue(RadiusYProperty)!;
        set => SetValue(RadiusYProperty, value);
    }

    /// <inheritdoc/>
    public override Rect Bounds
    {
        get
        {
            ReadPreamble();
            return new(Center.X - RadiusX, Center.Y - RadiusY, RadiusX * DiameterScale, RadiusY * DiameterScale);
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new EllipseGeometry Clone() => (EllipseGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new EllipseGeometry CloneCurrentValue() => (EllipseGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EllipseGeometry();

    /// <summary>Checks a finite nonnegative radius.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsValidRadius(object? value) => value is double radius && radius >= 0 && double.IsFinite(radius);
}
