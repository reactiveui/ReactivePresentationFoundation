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
        new(0.0),
        IsValidRadius);

    /// <summary>Identifies the vertical radius dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(RectangleGeometry),
        new(0.0),
        IsValidRadius);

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
            return Rect;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RectangleGeometry Clone() => (RectangleGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RectangleGeometry CloneCurrentValue() => (RectangleGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RectangleGeometry();

    /// <summary>Checks a finite nonnegative corner radius.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsValidRadius(object? value) => value is double radius && radius >= 0 && double.IsFinite(radius);
}
