// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Shapes;

/// <summary>Provides the base for elements that fill and stroke a defining geometry.</summary>
public abstract class Shape : FrameworkElement
{
    /// <summary>Identifies the Fill dependency property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill),
        typeof(Brush),
        typeof(Shape),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Stroke dependency property.</summary>
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke),
        typeof(Brush),
        typeof(Shape),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeThickness dependency property.</summary>
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness),
        typeof(double),
        typeof(Shape),
        new FrameworkPropertyMetadata(1D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Stretch dependency property.</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(Shape),
        new FrameworkPropertyMetadata(Stretch.None, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeDashArray dependency property.</summary>
    public static readonly DependencyProperty StrokeDashArrayProperty = DependencyProperty.Register(
        nameof(StrokeDashArray),
        typeof(DoubleCollection),
        typeof(Shape),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeDashCap dependency property.</summary>
    public static readonly DependencyProperty StrokeDashCapProperty = DependencyProperty.Register(
        nameof(StrokeDashCap),
        typeof(PenLineCap),
        typeof(Shape),
        new FrameworkPropertyMetadata(PenLineCap.Flat, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeDashOffset dependency property.</summary>
    public static readonly DependencyProperty StrokeDashOffsetProperty = DependencyProperty.Register(
        nameof(StrokeDashOffset),
        typeof(double),
        typeof(Shape),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeEndLineCap dependency property.</summary>
    public static readonly DependencyProperty StrokeEndLineCapProperty = DependencyProperty.Register(
        nameof(StrokeEndLineCap),
        typeof(PenLineCap),
        typeof(Shape),
        new FrameworkPropertyMetadata(PenLineCap.Flat, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeLineJoin dependency property.</summary>
    public static readonly DependencyProperty StrokeLineJoinProperty = DependencyProperty.Register(
        nameof(StrokeLineJoin),
        typeof(PenLineJoin),
        typeof(Shape),
        new FrameworkPropertyMetadata(PenLineJoin.Miter, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeMiterLimit dependency property.</summary>
    public static readonly DependencyProperty StrokeMiterLimitProperty = DependencyProperty.Register(
        nameof(StrokeMiterLimit),
        typeof(double),
        typeof(Shape),
        new FrameworkPropertyMetadata(10D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the StrokeStartLineCap dependency property.</summary>
    public static readonly DependencyProperty StrokeStartLineCapProperty = DependencyProperty.Register(
        nameof(StrokeStartLineCap),
        typeof(PenLineCap),
        typeof(Shape),
        new FrameworkPropertyMetadata(PenLineCap.Flat, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the brush that fills the interior of the shape.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>Gets or sets the brush that paints the outline of the shape.</summary>
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    /// <summary>Gets or sets the outline thickness in device-independent units.</summary>
    public double StrokeThickness { get => (double)GetValue(StrokeThicknessProperty)!; set => SetValue(StrokeThicknessProperty, value); }

    /// <summary>Gets or sets how the shape is scaled into its arranged size.</summary>
    public Stretch Stretch { get => (Stretch)GetValue(StretchProperty)!; set => SetValue(StretchProperty, value); }

    /// <summary>Gets or sets the dash pattern stored for the outline.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "Retains the pinned WPF Shape property type.")]
    public DoubleCollection? StrokeDashArray { get => (DoubleCollection?)GetValue(StrokeDashArrayProperty); set => SetValue(StrokeDashArrayProperty, value); }

    /// <summary>Gets or sets the cap applied to each dash.</summary>
    public PenLineCap StrokeDashCap { get => (PenLineCap)GetValue(StrokeDashCapProperty)!; set => SetValue(StrokeDashCapProperty, value); }

    /// <summary>Gets or sets the distance into the dash pattern at which the outline starts.</summary>
    public double StrokeDashOffset { get => (double)GetValue(StrokeDashOffsetProperty)!; set => SetValue(StrokeDashOffsetProperty, value); }

    /// <summary>Gets or sets the cap applied to the end of the outline.</summary>
    public PenLineCap StrokeEndLineCap { get => (PenLineCap)GetValue(StrokeEndLineCapProperty)!; set => SetValue(StrokeEndLineCapProperty, value); }

    /// <summary>Gets or sets the join applied between outline segments.</summary>
    public PenLineJoin StrokeLineJoin { get => (PenLineJoin)GetValue(StrokeLineJoinProperty)!; set => SetValue(StrokeLineJoinProperty, value); }

    /// <summary>Gets or sets the miter length limit for mitered joins.</summary>
    public double StrokeMiterLimit { get => (double)GetValue(StrokeMiterLimitProperty)!; set => SetValue(StrokeMiterLimitProperty, value); }

    /// <summary>Gets or sets the cap applied to the start of the outline.</summary>
    public PenLineCap StrokeStartLineCap { get => (PenLineCap)GetValue(StrokeStartLineCapProperty)!; set => SetValue(StrokeStartLineCapProperty, value); }

    /// <summary>Gets the geometry that is rendered for this shape.</summary>
    public virtual Geometry RenderedGeometry => DefiningGeometry;

    /// <summary>Gets the transformation applied to the defining geometry.</summary>
    public virtual Transform GeometryTransform => Transform.Identity;

    /// <summary>Gets a value that indicates whether the shape has geometry to draw.</summary>
    /// <returns>True when the shape has geometry.</returns>
    internal virtual bool HasGeometry => true;

    /// <summary>Gets the geometry that defines this shape before stroke and stretch.</summary>
    protected abstract Geometry DefiningGeometry { get; }

    /// <summary>Gets the natural size of the shape from its defining geometry.</summary>
    /// <returns>The natural size before constraints.</returns>
    internal virtual Size GetGeometrySize()
    {
        var bounds = DefiningGeometry.Bounds;
        return new(bounds.Right, bounds.Bottom);
    }

    /// <summary>Gets the natural size from the explicit dimensions and the geometry, including the stroke-only floor.</summary>
    /// <returns>The natural size before constraints.</returns>
    internal Size GetNaturalSize()
    {
        var geometry = GetGeometrySize();
        var width = double.IsNaN(Width) ? geometry.Width : Width;
        var height = double.IsNaN(Height) ? geometry.Height : Height;
        return HasGeometry && double.IsNaN(Width) && double.IsNaN(Height) && geometry.Width == 0 && geometry.Height == 0 && Stroke is not null
            ? new(StrokeThickness, StrokeThickness)
            : new(width, height);
    }

    /// <summary>Measures the natural size, reduced to the available space in each dimension.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The shape's desired size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var natural = GetNaturalSize();

        return new(Math.Min(natural.Width, constraint.Width), Math.Min(natural.Height, constraint.Height));
    }

    /// <summary>Uses explicit dimensions and otherwise takes the arranged space.</summary>
    /// <param name="finalSize">The arranged size.</param>
    /// <returns>The rendered size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize) => new(double.IsNaN(Width) ? finalSize.Width : Width, double.IsNaN(Height) ? finalSize.Height : Height);

    /// <summary>Fills and strokes the rendered geometry with the current brushes.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var pen = Stroke is null || StrokeThickness <= 0 ? null : new Pen(Stroke, StrokeThickness);
        if (Fill is null && pen is null)
        {
            return;
        }

        drawingContext.DrawGeometry(Fill, pen, RenderedGeometry);
    }
}
