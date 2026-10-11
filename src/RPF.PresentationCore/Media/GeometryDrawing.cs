// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Draws a geometry using a fill brush and a stroke pen.</summary>
public sealed class GeometryDrawing : Drawing
{
    /// <summary>Identifies the Brush dependency property.</summary>
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(GeometryDrawing), new((object?)null));

    /// <summary>Identifies the Pen dependency property.</summary>
    public static readonly DependencyProperty PenProperty = DependencyProperty.Register(nameof(Pen), typeof(Pen), typeof(GeometryDrawing), new((object?)null));

    /// <summary>Identifies the Geometry dependency property.</summary>
    public static readonly DependencyProperty GeometryProperty = DependencyProperty.Register(nameof(Geometry), typeof(Geometry), typeof(GeometryDrawing), new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="GeometryDrawing"/> class.</summary>
    public GeometryDrawing()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeometryDrawing"/> class with drawing content.</summary>
    /// <param name="brush">The optional fill brush.</param>
    /// <param name="pen">The optional stroke pen.</param>
    /// <param name="geometry">The optional geometry.</param>
    public GeometryDrawing(Brush? brush, Pen? pen, Geometry? geometry)
    {
        Brush = brush;
        Pen = pen;
        Geometry = geometry;
    }

    /// <summary>Gets or sets the drawing's brush.</summary>
    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    /// <summary>Gets or sets the drawing's pen.</summary>
    public Pen? Pen
    {
        get => (Pen?)GetValue(PenProperty);
        set => SetValue(PenProperty, value);
    }

    /// <summary>Gets or sets the drawing's geometry.</summary>
    public Geometry? Geometry
    {
        get => (Geometry?)GetValue(GeometryProperty);
        set => SetValue(GeometryProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryDrawing Clone() => (GeometryDrawing)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryDrawing CloneCurrentValue() => (GeometryDrawing)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect GetBoundsCore()
    {
        var geometry = Geometry;
        var pen = Pen;
        return geometry is not null && (Brush is not null || pen?.Brush is not null)
            ? geometry.GetRenderBounds(pen!)
            : Rect.Empty;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeometryDrawing();
}
