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
        new(0.0));

    /// <summary>Identifies the vertical radius dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(EllipseGeometry),
        new(0.0));

    /// <summary>The number of radii spanning a diameter.</summary>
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
            throw new ArgumentException("Rectangle cannot be empty.", nameof(rect));
        }

        RadiusX = (rect.Right - rect.X) / DiameterScale;
        RadiusY = (rect.Bottom - rect.Y) / DiameterScale;
        Center = new(rect.X + RadiusX, rect.Y + RadiusY);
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

    /// <summary>Initializes a new instance of the <see cref="EllipseGeometry"/> class with a transform.</summary>
    /// <param name="center">The ellipse center.</param>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    /// <param name="transform">The transform applied to the geometry.</param>
    public EllipseGeometry(Point center, double radiusX, double radiusY, Transform transform)
        : this(center, radiusX, radiusY) => Transform = transform;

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
            var center = Center;
            var radiusX = Math.Abs(RadiusX);
            var radiusY = Math.Abs(RadiusY);
            var transform = Transform;
            if (transform is null)
            {
                return new(center.X - radiusX, center.Y - radiusY, radiusX * DiameterScale, radiusY * DiameterScale);
            }

            var matrix = transform.Value;
            if (matrix.IsIdentity)
            {
                return new(center.X - radiusX, center.Y - radiusY, radiusX * DiameterScale, radiusY * DiameterScale);
            }

            center = matrix.Transform(center);
            var horizontalX = radiusX * matrix.M11;
            var horizontalY = radiusY * matrix.M21;
            var verticalX = radiusX * matrix.M12;
            var verticalY = radiusY * matrix.M22;
            var extentX = Math.Sqrt((horizontalX * horizontalX) + (horizontalY * horizontalY));
            var extentY = Math.Sqrt((verticalX * verticalX) + (verticalY * verticalY));
            return new(center.X - extentX, center.Y - extentY, extentX * DiameterScale, extentY * DiameterScale);
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new EllipseGeometry Clone() => (EllipseGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new EllipseGeometry CloneCurrentValue() => (EllipseGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override bool IsEmpty() => false;

    /// <inheritdoc/>
    public override bool MayHaveCurves() => true;

    /// <inheritdoc/>
    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        return Math.Abs(Math.PI * RadiusX * RadiusY * (Transform?.Value.Determinant ?? 1));
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EllipseGeometry();
}
