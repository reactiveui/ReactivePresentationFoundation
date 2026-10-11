// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/Shared/Microsoft/Windows/Themes/SystemDropShadowChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws a soft drop shadow, offset down and to the right, behind its child.</summary>
public sealed class SystemDropShadowChrome : Decorator
{
    /// <summary>Identifies the color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(SystemDropShadowChrome),
        new FrameworkPropertyMetadata(Color.FromArgb(DefaultAlpha, 0, 0, 0), FrameworkPropertyMetadataOptions.AffectsRender, ClearBrushes));

    /// <summary>Identifies the corner radius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(SystemDropShadowChrome),
        new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.AffectsRender, ClearBrushes),
        IsCornerRadiusValid);

    /// <summary>The alpha of the default shadow color.</summary>
    private const byte DefaultAlpha = 0x71;

    /// <summary>The distance the shadow extends beyond the element and the width of its blurred edge.</summary>
    private const double ShadowDepth = 5;

    /// <summary>The number of opposite sides the shadow depth is removed from, and the divisor that halves a side.</summary>
    private const double Sides = 2;

    /// <summary>The tolerance used when comparing radii.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The number of brushes used to draw the shadow.</summary>
    private const int BrushCount = 9;

    /// <summary>The index of the top left corner brush.</summary>
    private const int TopLeft = 0;

    /// <summary>The index of the top edge brush.</summary>
    private const int Top = 1;

    /// <summary>The index of the top right corner brush.</summary>
    private const int TopRight = 2;

    /// <summary>The index of the left edge brush.</summary>
    private const int Left = 3;

    /// <summary>The index of the center brush.</summary>
    private const int Center = 4;

    /// <summary>The index of the right edge brush.</summary>
    private const int Right = 5;

    /// <summary>The index of the bottom left corner brush.</summary>
    private const int BottomLeft = 6;

    /// <summary>The index of the bottom edge brush.</summary>
    private const int Bottom = 7;

    /// <summary>The index of the bottom right corner brush.</summary>
    private const int BottomRight = 8;

    /// <summary>The offsets, in pixels from the solid edge, of the gradient stops that reproduce the Win32 shadow falloff.</summary>
    private static readonly double[] StopOffsets = [0.5, 1.5, 2.5, 3.5, 4.5, 5];

    /// <summary>The share of the shadow alpha that remains at each gradient stop.</summary>
    private static readonly double[] StopAlphas = [1, 0.74336, 0.38053, 0.12389, 0.02654, 0];

    /// <summary>Guards creation of the brushes shared by every shadow with the default appearance.</summary>
    private static readonly Lock ResourceAccess = new();

    /// <summary>Stores the brushes shared by shadows that use the first rendered color and corner radius.</summary>
    private static Brush[] _commonBrushes;

    /// <summary>Stores the corner radius the shared brushes were created for.</summary>
    private static CornerRadius _commonCornerRadius;

    /// <summary>Stores the brushes of a shadow whose appearance differs from the shared one.</summary>
    private Brush[] _brushes;

    /// <summary>Gets or sets the color of the shadow.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the element the shadow belongs to.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var color = Color;
        var bounds = new Rect(new(ShadowDepth, ShadowDepth), new Size(RenderSize.Width, RenderSize.Height));
        if (bounds.Width <= 0 || bounds.Height <= 0 || color.A == 0)
        {
            return;
        }

        // The dark center is the shadow bounds deflated by the shadow depth; radii cannot exceed half of it.
        var centerWidth = bounds.Width - (Sides * ShadowDepth);
        var centerHeight = bounds.Height - (Sides * ShadowDepth);
        var maxRadius = Math.Min(centerWidth / Sides, centerHeight / Sides);
        var source = CornerRadius;
        var radius = new CornerRadius(
            Math.Min(source.TopLeft, maxRadius),
            Math.Min(source.TopRight, maxRadius),
            Math.Min(source.BottomRight, maxRadius),
            Math.Min(source.BottomLeft, maxRadius));
        var brushes = GetBrushes(color, radius);
        var centerLeft = bounds.Left + ShadowDepth;
        var centerTop = bounds.Top + ShadowDepth;
        var centerRight = bounds.Right - ShadowDepth;
        var centerBottom = bounds.Bottom - ShadowDepth;
        double[] x = [centerLeft, centerLeft + radius.TopLeft, centerRight - radius.TopRight, centerLeft + radius.BottomLeft, centerRight - radius.BottomRight, centerRight];
        double[] y = [centerTop, centerTop + radius.TopLeft, centerTop + radius.TopRight, centerBottom - radius.BottomLeft, centerBottom - radius.BottomRight, centerBottom];
        drawingContext.PushGuidelineSet(new(x, y));

        // The corner squares are drawn a shadow depth larger to hold the blur.
        var corner = new CornerRadius(radius.TopLeft + ShadowDepth, radius.TopRight + ShadowDepth, radius.BottomRight + ShadowDepth, radius.BottomLeft + ShadowDepth);
        drawingContext.DrawRectangle(brushes[TopLeft], null, new(bounds.Left, bounds.Top, corner.TopLeft, corner.TopLeft));
        DrawEdge(drawingContext, brushes[Top], x[1], bounds.Top, x[2] - x[1], ShadowDepth);
        drawingContext.DrawRectangle(brushes[TopRight], null, new(x[2], bounds.Top, corner.TopRight, corner.TopRight));
        DrawEdge(drawingContext, brushes[Left], bounds.Left, y[1], ShadowDepth, y[3] - y[1]);
        DrawEdge(drawingContext, brushes[Right], x[5], y[2], ShadowDepth, y[4] - y[2]);
        drawingContext.DrawRectangle(brushes[BottomLeft], null, new(bounds.Left, y[3], corner.BottomLeft, corner.BottomLeft));
        DrawEdge(drawingContext, brushes[Bottom], x[3], y[5], x[4] - x[3], ShadowDepth);
        drawingContext.DrawRectangle(brushes[BottomRight], null, new(x[4], y[4], corner.BottomRight, corner.BottomRight));
        if (IsZero(radius.TopLeft) && IsZero(radius.TopRight) && IsZero(radius.BottomLeft) && IsZero(radius.BottomRight))
        {
            drawingContext.DrawRectangle(brushes[Center], null, new(x[0], y[0], centerWidth, centerHeight));
        }
        else
        {
            drawingContext.DrawGeometry(brushes[Center], null, CreateCenter(radius, x, y));
        }

        drawingContext.Pop();
    }

    /// <summary>Determines whether a corner radius has only finite, non-negative components.</summary>
    /// <param name="value">The candidate corner radius.</param>
    /// <returns><see langword="true"/> when the value is valid; otherwise, <see langword="false"/>.</returns>
    private static bool IsCornerRadiusValid(object value)
    {
        var radius = (CornerRadius)value;
        return IsValid(radius.TopLeft) && IsValid(radius.TopRight) && IsValid(radius.BottomLeft) && IsValid(radius.BottomRight);
    }

    /// <summary>Determines whether a radius component is finite and not negative.</summary>
    /// <param name="value">The component.</param>
    /// <returns><see langword="true"/> when the component is valid; otherwise, <see langword="false"/>.</returns>
    private static bool IsValid(double value) => value >= 0 && double.IsFinite(value);

    /// <summary>Determines whether a radius is zero within the comparison tolerance.</summary>
    /// <param name="value">The radius.</param>
    /// <returns><see langword="true"/> when the radius is zero; otherwise, <see langword="false"/>.</returns>
    private static bool IsZero(double value) => Math.Abs(value) < Tolerance;

    /// <summary>Discards the brushes of a shadow whose color or corner radius changed.</summary>
    /// <param name="d">The shadow.</param>
    /// <param name="e">The change.</param>
    private static void ClearBrushes(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((SystemDropShadowChrome)d)._brushes = null;

    /// <summary>Draws an edge strip when it has a positive size.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The edge gradient.</param>
    /// <param name="left">The left of the strip.</param>
    /// <param name="top">The top of the strip.</param>
    /// <param name="width">The width of the strip.</param>
    /// <param name="height">The height of the strip.</param>
    private static void DrawEdge(DrawingContext drawingContext, Brush brush, double left, double top, double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        drawingContext.DrawRectangle(brush, null, new(left, top, width, height));
    }

    /// <summary>Creates the center shape that remains between the corner gradients when corners are rounded.</summary>
    /// <param name="radius">The clamped corner radii.</param>
    /// <param name="x">The vertical guidelines.</param>
    /// <param name="y">The horizontal guidelines.</param>
    /// <returns>The frozen center geometry, defined counter clockwise.</returns>
    private static PathGeometry CreateCenter(CornerRadius radius, double[] x, double[] y)
    {
        List<Point> points = [];
        if (radius.TopLeft > 0)
        {
            points.AddRange([new(x[1], y[0]), new(x[1], y[1]), new(x[0], y[1])]);
        }
        else
        {
            points.Add(new(x[0], y[0]));
        }

        if (radius.BottomLeft > 0)
        {
            points.AddRange([new(x[0], y[3]), new(x[3], y[3]), new(x[3], y[5])]);
        }
        else
        {
            points.Add(new(x[0], y[5]));
        }

        if (radius.BottomRight > 0)
        {
            points.AddRange([new(x[4], y[5]), new(x[4], y[4]), new(x[5], y[4])]);
        }
        else
        {
            points.Add(new(x[5], y[5]));
        }

        if (radius.TopRight > 0)
        {
            points.AddRange([new(x[5], y[2]), new(x[2], y[2]), new(x[2], y[0])]);
        }
        else
        {
            points.Add(new(x[5], y[0]));
        }

        var figure = new PathFigure { StartPoint = points[0], IsClosed = true };
        for (var index = 1; index < points.Count; index++)
        {
            figure.Segments.Add(new LineSegment(points[index], true));
        }

        figure.Freeze();
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the gradient stops of an edge or corner whose solid part ends at the given radius.</summary>
    /// <param name="color">The shadow color.</param>
    /// <param name="cornerRadius">The radius of the solid part.</param>
    /// <returns>The frozen stops, scaled to the unit interval.</returns>
    private static GradientStopCollection CreateStops(Color color, double cornerRadius)
    {
        var scale = 1 / (cornerRadius + ShadowDepth);
        var stops = new GradientStopCollection();
        for (var index = 0; index < StopOffsets.Length; index++)
        {
            var stopColor = Color.FromArgb((byte)(StopAlphas[index] * color.A), color.R, color.G, color.B);
            stops.Add(new(stopColor, (StopOffsets[index] + cornerRadius) * scale));
        }

        stops.Freeze();
        return stops;
    }

    /// <summary>Creates a frozen corner gradient centered on the corner of its square that touches the element.</summary>
    /// <param name="stops">The gradient stops.</param>
    /// <param name="center">The relative center of the gradient.</param>
    /// <returns>The frozen brush.</returns>
    private static RadialGradientBrush CreateCorner(GradientStopCollection stops, Point center)
    {
        var brush = new RadialGradientBrush(stops) { RadiusX = 1, RadiusY = 1, Center = center, GradientOrigin = center };
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen edge gradient.</summary>
    /// <param name="stops">The gradient stops.</param>
    /// <param name="start">The relative start of the gradient.</param>
    /// <param name="end">The relative end of the gradient.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateEdge(GradientStopCollection stops, Point start, Point end)
    {
        var brush = new LinearGradientBrush(stops, start, end);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the nine brushes of a shadow.</summary>
    /// <param name="color">The shadow color.</param>
    /// <param name="cornerRadius">The clamped corner radii.</param>
    /// <returns>The brushes, indexed by region.</returns>
    private static Brush[] CreateBrushes(Color color, CornerRadius cornerRadius)
    {
        var brushes = new Brush[BrushCount];
        var center = new SolidColorBrush(color);
        center.Freeze();
        brushes[Center] = center;
        var sideStops = CreateStops(color, 0);
        brushes[Top] = CreateEdge(sideStops, new(0, 1), new(0, 0));
        brushes[Left] = CreateEdge(sideStops, new(1, 0), new(0, 0));
        brushes[Right] = CreateEdge(sideStops, new(0, 0), new(1, 0));
        brushes[Bottom] = CreateEdge(sideStops, new(0, 0), new(0, 1));
        List<(double Radius, GradientStopCollection Stops)> created = [(0, sideStops)];
        brushes[TopLeft] = CreateCorner(StopsFor(created, color, cornerRadius.TopLeft), new(1, 1));
        brushes[TopRight] = CreateCorner(StopsFor(created, color, cornerRadius.TopRight), new(0, 1));
        brushes[BottomLeft] = CreateCorner(StopsFor(created, color, cornerRadius.BottomLeft), new(1, 0));
        brushes[BottomRight] = CreateCorner(StopsFor(created, color, cornerRadius.BottomRight), new(0, 0));
        return brushes;
    }

    /// <summary>Gets the stops for a radius, reusing stops already created for an equal radius.</summary>
    /// <param name="created">The stops created so far.</param>
    /// <param name="color">The shadow color.</param>
    /// <param name="radius">The radius of the solid part.</param>
    /// <returns>The stops for the radius.</returns>
    private static GradientStopCollection StopsFor(List<(double Radius, GradientStopCollection Stops)> created, Color color, double radius)
    {
        foreach (var (existing, stops) in created)
        {
            if (Math.Abs(existing - radius) < Tolerance)
            {
                return stops;
            }
        }

        var result = CreateStops(color, radius);
        created.Add((radius, result));
        return result;
    }

    /// <summary>Gets the shared brushes, creating them for the first appearance that is rendered.</summary>
    /// <param name="color">The shadow color of the caller.</param>
    /// <param name="cornerRadius">The clamped corner radii of the caller.</param>
    /// <returns>The shared brushes and the corner radius they were created for.</returns>
    private static (Brush[] Brushes, CornerRadius CornerRadius) GetCommonBrushes(Color color, CornerRadius cornerRadius)
    {
        lock (ResourceAccess)
        {
            if (_commonBrushes is null)
            {
                _commonBrushes = CreateBrushes(color, cornerRadius);
                _commonCornerRadius = cornerRadius;
            }

            return (_commonBrushes, _commonCornerRadius);
        }
    }

    /// <summary>Gets the brushes for the current appearance, sharing them between shadows that look the same as the first one rendered.</summary>
    /// <param name="color">The shadow color.</param>
    /// <param name="cornerRadius">The clamped corner radii.</param>
    /// <returns>The brushes, indexed by region.</returns>
    private Brush[] GetBrushes(Color color, CornerRadius cornerRadius)
    {
        var (common, commonRadius) = GetCommonBrushes(color, cornerRadius);
        if (color == ((SolidColorBrush)common[Center]).Color && cornerRadius == commonRadius)
        {
            _brushes = null;
            return common;
        }

        return _brushes ??= CreateBrushes(color, cornerRadius);
    }
}
