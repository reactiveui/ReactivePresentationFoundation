// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes an axis-aligned rectangle with optional rounded corners.</summary>
public sealed class RectangleGeometry : Geometry
{
    /// <summary>Identifies the rectangle dependency property.</summary>
    public static readonly DependencyProperty RectProperty = DependencyProperty.Register(
        nameof(Rect),
        typeof(Rect),
        typeof(RectangleGeometry),
        new(Rect.Empty));

    /// <summary>Identifies the horizontal radius dependency property.</summary>
    public static readonly DependencyProperty RadiusXProperty = DependencyProperty.Register(
        nameof(RadiusX),
        typeof(double),
        typeof(RectangleGeometry),
        new(0.0));

    /// <summary>Identifies the vertical radius dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(RectangleGeometry),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="RectangleGeometry"/> class.</summary>
    public RectangleGeometry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RectangleGeometry"/> class.</summary>
    /// <param name="rect">The rectangle.</param>
    public RectangleGeometry(Rect rect) => Rect = rect;

    /// <summary>Initializes a new instance of the <see cref="RectangleGeometry"/> class.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="radiusX">The horizontal corner radius.</param>
    /// <param name="radiusY">The vertical corner radius.</param>
    public RectangleGeometry(Rect rect, double radiusX, double radiusY)
    {
        Rect = rect;
        RadiusX = radiusX;
        RadiusY = radiusY;
    }

    /// <summary>Initializes a new instance of the <see cref="RectangleGeometry"/> class with a transform.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="radiusX">The horizontal corner radius.</param>
    /// <param name="radiusY">The vertical corner radius.</param>
    /// <param name="transform">The transform applied to the geometry.</param>
    public RectangleGeometry(Rect rect, double radiusX, double radiusY, Transform transform)
        : this(rect, radiusX, radiusY) => Transform = transform;

    /// <summary>Gets or sets the rectangle.</summary>
    public Rect Rect
    {
        get => (Rect)GetValue(RectProperty)!;
        set => SetValue(RectProperty, value);
    }

    /// <summary>Gets or sets the horizontal corner radius.</summary>
    public double RadiusX
    {
        get => (double)GetValue(RadiusXProperty)!;
        set => SetValue(RadiusXProperty, value);
    }

    /// <summary>Gets or sets the vertical corner radius.</summary>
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
            var rect = Rect;
            var transform = Transform;
            return rect.IsEmpty || transform?.Value.IsIdentity != false ? rect : transform.TransformBounds(rect);
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RectangleGeometry Clone() => (RectangleGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RectangleGeometry CloneCurrentValue() => (RectangleGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override bool IsEmpty() => Rect.IsEmpty;

    /// <inheritdoc/>
    public override bool MayHaveCurves() => RadiusX != 0 && RadiusY != 0;

    /// <inheritdoc/>
    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        var rect = Rect;
        if (rect.IsEmpty)
        {
            return 0;
        }

        const double CornerCount = 4;
        const double DiameterScale = 2;
        var radiusX = Math.Min(Math.Abs(RadiusX), rect.Width / DiameterScale);
        var radiusY = Math.Min(Math.Abs(RadiusY), rect.Height / DiameterScale);
        var area = (rect.Width * rect.Height) - ((CornerCount - Math.PI) * radiusX * radiusY);
        return area * Math.Abs(Transform?.Value.Determinant ?? 1);
    }

    /// <inheritdoc/>
    internal override bool TryFillContainsWithoutFlattening(Point hitPoint, out bool contains) =>
        GeometryAlgorithms.TryContainsSharpRectangle(this, hitPoint, out contains);

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RectangleGeometry();
}
