// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Draws an ellipse inscribed in the shape's rendered bounds.</summary>
public sealed class Ellipse : Shape
{
    /// <summary>Retains the arranged geometry bounds without scaling its outline.</summary>
    private Rect _layoutBounds = Rect.Empty;

    /// <summary>Initializes the default stretch mode for ellipse layout.</summary>
    static Ellipse() => StretchProperty.OverrideMetadata(typeof(Ellipse), new FrameworkPropertyMetadata(Stretch.Fill));

    /// <summary>Gets the geometry that is rendered for this shape.</summary>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF Shape public override surface.")]
    public override Geometry RenderedGeometry => base.RenderedGeometry;

    /// <summary>Gets the transformation applied to the defining geometry.</summary>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF Shape public override surface.")]
    public override Transform GeometryTransform => base.GeometryTransform;

    /// <summary>Gets the ellipse inscribed in the rendered size.</summary>
    protected override Geometry DefiningGeometry => new EllipseGeometry(_layoutBounds);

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
