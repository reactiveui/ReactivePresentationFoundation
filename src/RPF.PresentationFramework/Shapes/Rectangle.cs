// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Draws a rectangle, optionally with rounded corners.</summary>
public sealed class Rectangle : Shape
{
    /// <summary>Identifies the RadiusX dependency property.</summary>
    public static readonly DependencyProperty RadiusXProperty = DependencyProperty.Register(
        nameof(RadiusX),
        typeof(double),
        typeof(Rectangle),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the RadiusY dependency property.</summary>
    public static readonly DependencyProperty RadiusYProperty = DependencyProperty.Register(
        nameof(RadiusY),
        typeof(double),
        typeof(Rectangle),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the horizontal radius of the rounded corners.</summary>
    public double RadiusX { get => (double)GetValue(RadiusXProperty)!; set => SetValue(RadiusXProperty, value); }

    /// <summary>Gets or sets the vertical radius of the rounded corners.</summary>
    public double RadiusY { get => (double)GetValue(RadiusYProperty)!; set => SetValue(RadiusYProperty, value); }

    /// <summary>Gets the rounded rectangle that fills the rendered size.</summary>
    protected override Geometry DefiningGeometry => new RectangleGeometry(new(0, 0, RenderSize.Width, RenderSize.Height), RadiusX, RadiusY);

    /// <summary>Uses explicit width and height, treating unset dimensions as zero.</summary>
    /// <returns>The explicit natural size.</returns>
    internal override Size GetGeometrySize() => new(double.IsNaN(Width) ? 0 : Width, double.IsNaN(Height) ? 0 : Height);
}
