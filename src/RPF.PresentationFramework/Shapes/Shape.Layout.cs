// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Shapes;

/// <summary>Maps defining geometries into their allocated shape layout space.</summary>
public abstract partial class Shape
{
    /// <summary>The scale and translation produced by the latest arrangement.</summary>
    private Matrix _stretchMatrix = Matrix.Identity;

    /// <summary>Gets the natural ink size without scaling or translating the source geometry.</summary>
    /// <returns>The nonnegative right and bottom ink extents.</returns>
    internal Size GetNaturalSize()
    {
        if (this is Rectangle or Ellipse)
        {
            return GetLayoutGeometrySize();
        }

        var bounds = DefiningGeometry.GetRenderBounds(GetPen()!);
        return bounds.IsEmpty ? default : new(Math.Max(0, bounds.Right), Math.Max(0, bounds.Bottom));
    }

    /// <summary>Measures rectangle/ellipse geometry using stroke size or square covering constraints.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The requested geometry size before framework dimension constraints.</returns>
    internal Size MeasureLayoutGeometry(Size constraint)
    {
        if (Stretch != Stretch.UniformToFill)
        {
            return GetLayoutGeometrySize();
        }

        var width = double.IsPositiveInfinity(constraint.Width) ? constraint.Height : constraint.Width;
        var height = double.IsPositiveInfinity(constraint.Height) ? constraint.Width : constraint.Height;
        var side = Math.Max(width, height);
        return double.IsPositiveInfinity(side) ? GetLayoutGeometrySize() : new(side, side);
    }

    /// <summary>Builds render-size-defined bounds after reserving an unscaled outline.</summary>
    /// <param name="size">The allocated layout size.</param>
    /// <returns>The arranged rectangle or ellipse bounds.</returns>
    internal Rect ArrangeLayoutGeometry(Size size)
    {
        var stroke = Stroke is null || double.IsNaN(StrokeThickness) ? 0 : Math.Abs(StrokeThickness);
        var width = Math.Max(0, size.Width - stroke);
        var height = Math.Max(0, size.Height - stroke);
        var extent = Stretch switch
        {
            Stretch.None => default,
            Stretch.Uniform => new Size(Math.Min(width, height), Math.Min(width, height)),
            Stretch.UniformToFill => new Size(Math.Max(width, height), Math.Max(width, height)),
            _ => new Size(width, height),
        };
        const double RadiusFactor = 0.5;
        return new(new Point(stroke * RadiusFactor, stroke * RadiusFactor), extent);
    }

    /// <summary>Measures natural ink or the requested stretched geometry.</summary>
    /// <param name="constraint">The available content size.</param>
    /// <returns>The requested size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var size = Stretch == Stretch.None || this is Rectangle or Ellipse ? GetNaturalSize() : StretchGeometry(constraint).Size;
        return new(Math.Min(size.Width, constraint.Width), Math.Min(size.Height, constraint.Height));
    }

    /// <summary>Retains natural coordinates or maps the defining geometry into the allocated size.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The arranged size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Shape override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Shape override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        _stretchMatrix = Matrix.Identity;
        if (Stretch == Stretch.None || this is Rectangle or Ellipse)
        {
            return finalSize;
        }

        var result = StretchGeometry(finalSize);
        _stretchMatrix = result.Matrix;
        return result.Size;
    }

    /// <summary>Computes one finite-axis scale while retaining natural size on unconstrained axes.</summary>
    /// <param name="extent">The defining geometry extent.</param>
    /// <param name="available">The allocated extent.</param>
    /// <param name="stroke">The space reserved for the outline.</param>
    /// <returns>The requested scale, or one for an unbounded or degenerate axis.</returns>
    private static double AxisScale(double extent, double available, double stroke)
    {
        var space = Math.Max(0, available - stroke);
        return extent > space * double.Epsilon ? space / extent : 1;
    }

    /// <summary>Applies the ratio constraint only when both defining axes have an extent.</summary>
    /// <param name="stretch">The selected stretch mode.</param>
    /// <param name="scaleX">The horizontal scale.</param>
    /// <param name="scaleY">The vertical scale.</param>
    private static void ConstrainRatio(Stretch stretch, ref double scaleX, ref double scaleY)
    {
        if (stretch == Stretch.Uniform)
        {
            scaleX = Math.Min(scaleX, scaleY);
            scaleY = scaleX;
        }
        else if (stretch == Stretch.UniformToFill)
        {
            scaleX = Math.Max(scaleX, scaleY);
            scaleY = scaleX;
        }
    }

    /// <summary>Gets the natural stroke footprint of render-size-defined shapes.</summary>
    /// <returns>The natural outline diameter in both axes.</returns>
    private Size GetLayoutGeometrySize()
    {
        var stroke = Stroke is null || double.IsNaN(StrokeThickness) ? 0 : Math.Abs(StrokeThickness);
        return new(stroke, stroke);
    }

    /// <summary>Reserves stroke space and composes geometry scaling around its bounding origin.</summary>
    /// <param name="available">The allocated content size.</param>
    /// <returns>The stretched extent and forward layout matrix.</returns>
    private (Size Size, Matrix Matrix) StretchGeometry(Size available)
    {
        var bounds = DefiningGeometry.Bounds;
        if (bounds.IsEmpty)
        {
            return (default, Matrix.Identity);
        }

        var stroke = Stroke is null || double.IsNaN(StrokeThickness) ? 0 : Math.Abs(StrokeThickness);
        var scaleX = AxisScale(bounds.Width, available.Width, stroke);
        var scaleY = AxisScale(bounds.Height, available.Height, stroke);
        if (bounds.Width > 0 && bounds.Height > 0)
        {
            ConstrainRatio(Stretch, ref scaleX, ref scaleY);
        }

        const double RadiusFactor = 0.5;
        var margin = stroke * RadiusFactor;
        return (
            new((bounds.Width * scaleX) + stroke, (bounds.Height * scaleY) + stroke),
            new(scaleX, 0, 0, scaleY, margin - (bounds.Left * scaleX), margin - (bounds.Top * scaleY)));
    }
}
