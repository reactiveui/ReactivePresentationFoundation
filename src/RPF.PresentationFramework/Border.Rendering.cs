// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Border.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <content>The three ways a border is drawn: as one rounded rectangle, as the four sides, or as geometry.</content>
public partial class Border
{
    /// <summary>The alpha value of an opaque color.</summary>
    private const byte OpaqueAlpha = 0xff;

    /// <summary>The factor that places a stroke half its thickness inside the edge.</summary>
    private const double Half = 0.5;

    /// <summary>The reusable uniform pen when its brush can be frozen.</summary>
    private Pen? _uniformPen;

    /// <summary>The frozen uniform pen that a brush or thickness change replaced, kept so that a border switching back, as on hover, reuses it.</summary>
    private Pen? _previousUniformPen;

    /// <summary>Whether the last recording drew the border as geometry.</summary>
    private bool _drawnAsGeometry;

    /// <summary>Validates finite nonnegative corner radii.</summary>
    /// <param name="radius">The requested corner radius.</param>
    /// <returns>Whether every corner matches WPF's Border validation contract.</returns>
    private static bool IsValidCornerRadius(CornerRadius radius) =>
        double.IsFinite(radius.TopLeft) && radius.TopLeft >= 0
        && double.IsFinite(radius.TopRight) && radius.TopRight >= 0
        && double.IsFinite(radius.BottomRight) && radius.BottomRight >= 0
        && double.IsFinite(radius.BottomLeft) && radius.BottomLeft >= 0;

    /// <summary>Creates a pen for one side of the border, frozen when its brush is.</summary>
    /// <param name="brush">The border brush.</param>
    /// <param name="thickness">The thickness of the side.</param>
    /// <returns>The pen.</returns>
    private static Pen CreateSidePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        if (brush.IsFrozen)
        {
            pen.Freeze();
        }

        return pen;
    }

    /// <summary>Draws the sides of the border that have a thickness.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="brush">The border brush.</param>
    /// <param name="borders">The border thickness.</param>
    /// <param name="size">The render size.</param>
    private static void DrawSides(DrawingContext drawingContext, Brush brush, Thickness borders, Size size)
    {
        if (borders.Left > 0)
        {
            var half = borders.Left * Half;
            drawingContext.DrawLine(CreateSidePen(brush, borders.Left), new(half, 0), new(half, size.Height));
        }

        if (borders.Right > 0)
        {
            var half = borders.Right * Half;
            drawingContext.DrawLine(CreateSidePen(brush, borders.Right), new(size.Width - half, 0), new(size.Width - half, size.Height));
        }

        if (borders.Top > 0)
        {
            var half = borders.Top * Half;
            drawingContext.DrawLine(CreateSidePen(brush, borders.Top), new(0, half), new(size.Width, half));
        }

        if (borders.Bottom > 0)
        {
            var half = borders.Bottom * Half;
            drawingContext.DrawLine(CreateSidePen(brush, borders.Bottom), new(0, size.Height - half), new(size.Width, size.Height - half));
        }
    }

    /// <summary>Gets whether a pen strokes with a brush at a thickness.</summary>
    /// <param name="pen">The pen, or null.</param>
    /// <param name="brush">The border brush.</param>
    /// <param name="thickness">The stroke thickness.</param>
    /// <returns>Whether the pen is the one for the brush and thickness.</returns>
    private static bool IsPenFor([NotNullWhen(true)] Pen? pen, Brush brush, double thickness) =>
        pen is not null && ReferenceEquals(pen.Brush, brush) && BitConverter.DoubleToInt64Bits(pen.Thickness) == BitConverter.DoubleToInt64Bits(thickness);

    /// <summary>Reuses a frozen uniform pen until its brush or thickness changes.</summary>
    /// <param name="brush">The border brush.</param>
    /// <param name="thickness">The stroke thickness.</param>
    /// <returns>The pen.</returns>
    private Pen GetUniformPen(Brush brush, double thickness)
    {
        if (!brush.IsFrozen)
        {
            _uniformPen = null;
            return CreateSidePen(brush, thickness);
        }

        if (IsPenFor(_uniformPen, brush, thickness))
        {
            return _uniformPen;
        }

        if (IsPenFor(_previousUniformPen, brush, thickness))
        {
            var previous = _previousUniformPen;
            _previousUniformPen = _uniformPen;
            return _uniformPen = previous;
        }

        if (_uniformPen is { } replaced)
        {
            _previousUniformPen = replaced;
        }

        return _uniformPen = CreateSidePen(brush, thickness);
    }

    /// <summary>Swaps the uniform pen with the previous one when the brush or thickness changes, so that a border switching back finds its pen first.</summary>
    private void RetireUniformPen() => (_uniformPen, _previousUniformPen) = (_previousUniformPen, _uniformPen);

    /// <summary>Gets whether a border with the same corner radius everywhere and different thicknesses needs the geometry path.</summary>
    /// <param name="radii">The corner radius.</param>
    /// <param name="uniformBorders">Whether the thickness is the same on every side.</param>
    /// <returns>Whether the border cannot be drawn as lines and a rectangle.</returns>
    private bool UsesGeometryForUniformCorners(CornerRadius radii, bool uniformBorders)
    {
        if (BorderBrush is not { } brush)
        {
            return false;
        }

        // Only an opaque solid color draws correctly as four lines, and not at all with rounded corners.
        return brush is not SolidColorBrush solid
            || (solid.Color.A < OpaqueAlpha && !uniformBorders)
            || (!LayoutTransformMath.IsZero(radii.TopLeft) && !uniformBorders);
    }

    /// <summary>Draws a border whose corners and sides are all the same as one rounded rectangle.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="radius">The corner radius.</param>
    private void DrawUniformBorder(DrawingContext drawingContext, double radius)
    {
        var borders = GetLayoutBorderThickness();
        if (BorderBrush is { } brush && !IsZeroThickness(borders))
        {
            var thickness = borders.Left;
            var half = thickness * Half;
            var rect = new Rect(new Point(half, half), new Point(RenderSize.Width - half, RenderSize.Height - half));
            var pen = GetUniformPen(brush, thickness);
            if (LayoutTransformMath.IsZero(radius))
            {
                drawingContext.DrawRectangle(null, pen, rect);
            }
            else
            {
                drawingContext.DrawRoundedRectangle(null, pen, rect, radius, radius);
            }
        }

        DrawBackground(drawingContext, borders);
    }

    /// <summary>Draws the border ring and the background as two geometries.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="borders">The border thickness the arrangement used.</param>
    private void DrawGeometryBorder(DrawingContext drawingContext, Thickness borders)
    {
        EnsureGeometryCache(borders);
        if (_borderGeometry is not null && BorderBrush is { } borderBrush)
        {
            drawingContext.DrawGeometry(borderBrush, null, _borderGeometry);
        }

        if (_backgroundGeometry is null || Background is not { } background)
        {
            return;
        }

        drawingContext.DrawGeometry(background, null, _backgroundGeometry);
    }

    /// <summary>Draws a border with square or uniformly rounded corners and different thicknesses as four lines and the background.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="borders">The border thickness the arrangement used.</param>
    private void DrawSidedBorder(DrawingContext drawingContext, Thickness borders)
    {
        var size = RenderSize;
        if (BorderBrush is { } brush && !IsZeroThickness(borders))
        {
            DrawSides(drawingContext, brush, borders, size);
        }

        DrawBackground(drawingContext, borders);
    }

    /// <summary>Draws the background inside the border, when the inner rectangle is nonempty.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    /// <param name="borders">The border thickness the arrangement used.</param>
    private void DrawBackground(DrawingContext drawingContext, Thickness borders)
    {
        if (Background is not { } background)
        {
            return;
        }

        var size = RenderSize;
        var topLeft = new Point(borders.Left, borders.Top);
        var bottomRight = new Point(size.Width - borders.Right, size.Height - borders.Bottom);
        if (bottomRight.X <= topLeft.X || bottomRight.Y <= topLeft.Y)
        {
            return;
        }

        var rect = new Rect(topLeft, bottomRight);
        var radii = CornerRadius;
        if (LayoutTransformMath.IsZero(radii.TopLeft))
        {
            drawingContext.DrawRectangle(background, null, rect);
            return;
        }

        var inner = new Radii(radii, BorderThickness, false).TopLeft;
        drawingContext.DrawRoundedRectangle(background, null, rect, inner, inner);
    }
}
