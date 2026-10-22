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

    /// <summary>Retains the arranged geometry bounds without scaling its outline.</summary>
    private Rect _layoutBounds = Rect.Empty;

    /// <summary>Initializes the default stretch mode for rectangle layout.</summary>
    static Rectangle() => StretchProperty.OverrideMetadata(typeof(Rectangle), new FrameworkPropertyMetadata(Stretch.Fill));

    /// <summary>Gets or sets the horizontal radius of the rounded corners.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double RadiusX { get => (double)GetValue(RadiusXProperty)!; set => SetValue(RadiusXProperty, value); }

    /// <summary>Gets or sets the vertical radius of the rounded corners.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double RadiusY { get => (double)GetValue(RadiusYProperty)!; set => SetValue(RadiusYProperty, value); }

    /// <summary>Gets the geometry that is rendered for this shape.</summary>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF Shape public override surface.")]
    public override Geometry RenderedGeometry => base.RenderedGeometry;

    /// <summary>Gets the transformation applied to the defining geometry.</summary>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF Shape public override surface.")]
    public override Transform GeometryTransform => base.GeometryTransform;

    /// <summary>Gets the rounded rectangle that fills the rendered size.</summary>
    protected override Geometry DefiningGeometry => new RectangleGeometry(_layoutBounds, RadiusX, RadiusY);

    /// <summary>Uses explicit width and height, treating unset dimensions as zero.</summary>
    /// <returns>The explicit natural size.</returns>
    internal override Size GetGeometrySize() => new(double.IsNaN(Width) ? 0 : Width, double.IsNaN(Height) ? 0 : Height);

    /// <summary>Measures the shape using the base shape rules.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size MeasureOverride(Size constraint) => MeasureLayoutGeometry(constraint);

    /// <summary>Arranges the shape using the base shape rules.</summary>
    /// <param name="finalSize">The allocated size.</param>
    /// <returns>The arranged size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        _layoutBounds = ArrangeLayoutGeometry(size);
        return size;
    }

    /// <summary>Renders the shape using the base shape rules.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF Shape override surface.")]
    protected override void OnRender(DrawingContext drawingContext) => base.OnRender(drawingContext);
}
