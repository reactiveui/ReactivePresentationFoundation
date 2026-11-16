// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Border.cs.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <content>The geometry of borders with corner radii and border thicknesses that differ per side.</content>
public partial class Border
{
    /// <summary>The cached geometry of the background inside the border, or null when there is none.</summary>
    private StreamGeometry? _backgroundGeometry;

    /// <summary>The cached geometry of the border ring, or null when there is none.</summary>
    private StreamGeometry? _borderGeometry;

    /// <summary>Whether the cached geometries match the render size, the border thickness and the corner radius.</summary>
    private bool _isGeometryCacheValid;

    /// <summary>Gets whether the four edges of a thickness are close to each other.</summary>
    /// <param name="thickness">The thickness.</param>
    /// <returns>Whether the thickness is uniform.</returns>
    internal static bool IsUniformThickness(Thickness thickness) =>
        LayoutTransformMath.AreClose(thickness.Left, thickness.Top) &&
        LayoutTransformMath.AreClose(thickness.Left, thickness.Right) &&
        LayoutTransformMath.AreClose(thickness.Left, thickness.Bottom);

    /// <summary>Gets whether the four corners of a corner radius are close to each other.</summary>
    /// <param name="radii">The corner radius.</param>
    /// <returns>Whether the corners are uniform.</returns>
    internal static bool AreUniformCorners(CornerRadius radii) =>
        LayoutTransformMath.AreClose(radii.TopLeft, radii.TopRight) &&
        LayoutTransformMath.AreClose(radii.TopLeft, radii.BottomLeft) &&
        LayoutTransformMath.AreClose(radii.TopLeft, radii.BottomRight);

    /// <summary>Gets whether the thickness is zero on every side.</summary>
    /// <param name="thickness">The thickness.</param>
    /// <returns>Whether every edge is zero.</returns>
    private static bool IsZeroThickness(Thickness thickness) =>
        LayoutTransformMath.IsZero(thickness.Left) && LayoutTransformMath.IsZero(thickness.Top) &&
        LayoutTransformMath.IsZero(thickness.Right) && LayoutTransformMath.IsZero(thickness.Bottom);

    /// <summary>Shrinks a rectangle by a thickness, not below zero size.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="thickness">The thickness.</param>
    /// <returns>The deflated rectangle.</returns>
    private static Rect Deflate(Rect rect, Thickness thickness) => new(
        rect.Left + thickness.Left,
        rect.Top + thickness.Top,
        Math.Max(0, rect.Width - thickness.Left - thickness.Right),
        Math.Max(0, rect.Height - thickness.Top - thickness.Bottom));

    /// <summary>Creates the frozen geometry of a rectangle with the given radii.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="radii">The corner radii.</param>
    /// <returns>The geometry.</returns>
    private static StreamGeometry CreateOutline(Rect rect, Radii radii)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            GenerateGeometry(context, rect, radii);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Generates the figure of a rounded rectangle, scaling radii that would overlap.</summary>
    /// <param name="context">The context that receives the figure.</param>
    /// <param name="rect">The rectangle.</param>
    /// <param name="radii">The radii of the corners.</param>
    private static void GenerateGeometry(StreamGeometryContext context, Rect rect, Radii radii)
    {
        // The eight points where the straight edges meet the corner arcs, relative to the rectangle.
        var topLeft = new Point(radii.LeftTop, 0);
        var topRight = new Point(rect.Width - radii.RightTop, 0);
        var rightTop = new Point(rect.Width, radii.TopRight);
        var rightBottom = new Point(rect.Width, rect.Height - radii.BottomRight);
        var bottomRight = new Point(rect.Width - radii.RightBottom, rect.Height);
        var bottomLeft = new Point(radii.LeftBottom, rect.Height);
        var leftBottom = new Point(0, rect.Height - radii.BottomLeft);
        var leftTop = new Point(0, radii.TopLeft);

        // Radii that would overlap on an edge are scaled to meet in a point.
        if (topLeft.X > topRight.X)
        {
            var value = radii.LeftTop / (radii.LeftTop + radii.RightTop) * rect.Width;
            topLeft.X = value;
            topRight.X = value;
        }

        if (rightTop.Y > rightBottom.Y)
        {
            var value = radii.TopRight / (radii.TopRight + radii.BottomRight) * rect.Height;
            rightTop.Y = value;
            rightBottom.Y = value;
        }

        if (bottomRight.X < bottomLeft.X)
        {
            var value = radii.LeftBottom / (radii.LeftBottom + radii.RightBottom) * rect.Width;
            bottomRight.X = value;
            bottomLeft.X = value;
        }

        if (leftBottom.Y < leftTop.Y)
        {
            var value = radii.TopLeft / (radii.TopLeft + radii.BottomLeft) * rect.Height;
            leftBottom.Y = value;
            leftTop.Y = value;
        }

        var offset = new Vector(rect.TopLeft.X, rect.TopLeft.Y);
        topLeft += offset;
        topRight += offset;
        rightTop += offset;
        rightBottom += offset;
        bottomRight += offset;
        bottomLeft += offset;
        leftBottom += offset;
        leftTop += offset;

        context.BeginFigure(topLeft, true, true);
        context.LineTo(topRight, true, false);
        ArcIfRounded(context, rightTop, rect.TopRight.X - topRight.X, rightTop.Y - rect.TopRight.Y);
        context.LineTo(rightBottom, true, false);
        ArcIfRounded(context, bottomRight, rect.BottomRight.X - bottomRight.X, rect.BottomRight.Y - rightBottom.Y);
        context.LineTo(bottomLeft, true, false);
        ArcIfRounded(context, leftBottom, bottomLeft.X - rect.BottomLeft.X, rect.BottomLeft.Y - leftBottom.Y);
        context.LineTo(leftTop, true, false);
        ArcIfRounded(context, topLeft, topLeft.X - rect.TopLeft.X, leftTop.Y - rect.TopLeft.Y);
    }

    /// <summary>Adds the arc of a corner unless its radii are both zero.</summary>
    /// <param name="context">The context that receives the arc.</param>
    /// <param name="end">The end point of the arc.</param>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    private static void ArcIfRounded(StreamGeometryContext context, Point end, double radiusX, double radiusY)
    {
        if (LayoutTransformMath.IsZero(radiusX) && LayoutTransformMath.IsZero(radiusY))
        {
            return;
        }

        context.ArcTo(end, new(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true, false);
    }

    /// <summary>Rebuilds the cached geometries of the background and of the border ring when they are stale.</summary>
    /// <param name="borders">The border thickness the arrangement used.</param>
    private void EnsureGeometryCache(Thickness borders)
    {
        if (_isGeometryCacheValid)
        {
            return;
        }

        _isGeometryCacheValid = true;
        var radii = CornerRadius;
        var bounds = new Rect(RenderSize);
        var inner = Deflate(bounds, borders);
        var innerRadii = new Radii(radii, borders, false);
        _backgroundGeometry = null;
        _borderGeometry = null;
        if (!LayoutTransformMath.IsZero(inner.Width) && !LayoutTransformMath.IsZero(inner.Height))
        {
            _backgroundGeometry = CreateOutline(inner, innerRadii);
        }

        if (LayoutTransformMath.IsZero(bounds.Width) || LayoutTransformMath.IsZero(bounds.Height))
        {
            return;
        }

        // The ring is the outer outline and, as a second figure, the inner outline; the filling rule leaves the inside empty.
        var ring = new StreamGeometry();
        using (var context = ring.Open())
        {
            GenerateGeometry(context, bounds, new(radii, borders, true));
            if (_backgroundGeometry is not null)
            {
                GenerateGeometry(context, inner, innerRadii);
            }
        }

        ring.Freeze();
        _borderGeometry = ring;
    }

    /// <summary>The radii of the eight points where the arcs of the four corners meet the edges.</summary>
    private struct Radii
    {
        /// <summary>Initializes a new instance of the <see cref="Radii"/> struct for the outer or the inner edge of a border.</summary>
        /// <param name="radii">The corner radius of the border.</param>
        /// <param name="borders">The border thickness.</param>
        /// <param name="outer">Whether the outer edge is meant, which adds half the thickness, or the inner edge, which subtracts it.</param>
        internal Radii(CornerRadius radii, Thickness borders, bool outer)
        {
            var left = Half * borders.Left;
            var top = Half * borders.Top;
            var right = Half * borders.Right;
            var bottom = Half * borders.Bottom;
            if (outer)
            {
                (LeftTop, TopLeft) = Outer(radii.TopLeft, left, top);
                (TopRight, RightTop) = Outer(radii.TopRight, top, right);
                (RightBottom, BottomRight) = Outer(radii.BottomRight, right, bottom);
                (BottomLeft, LeftBottom) = Outer(radii.BottomLeft, bottom, left);
                return;
            }

            LeftTop = Math.Max(0, radii.TopLeft - left);
            TopLeft = Math.Max(0, radii.TopLeft - top);
            TopRight = Math.Max(0, radii.TopRight - top);
            RightTop = Math.Max(0, radii.TopRight - right);
            RightBottom = Math.Max(0, radii.BottomRight - right);
            BottomRight = Math.Max(0, radii.BottomRight - bottom);
            BottomLeft = Math.Max(0, radii.BottomLeft - bottom);
            LeftBottom = Math.Max(0, radii.BottomLeft - left);
        }

        /// <summary>Gets or sets the horizontal radius of the top left corner.</summary>
        internal double LeftTop { get; set; }

        /// <summary>Gets or sets the vertical radius of the top left corner.</summary>
        internal double TopLeft { get; set; }

        /// <summary>Gets or sets the vertical radius of the top right corner.</summary>
        internal double TopRight { get; set; }

        /// <summary>Gets or sets the horizontal radius of the top right corner.</summary>
        internal double RightTop { get; set; }

        /// <summary>Gets or sets the horizontal radius of the bottom right corner.</summary>
        internal double RightBottom { get; set; }

        /// <summary>Gets or sets the vertical radius of the bottom right corner.</summary>
        internal double BottomRight { get; set; }

        /// <summary>Gets or sets the vertical radius of the bottom left corner.</summary>
        internal double BottomLeft { get; set; }

        /// <summary>Gets or sets the horizontal radius of the bottom left corner.</summary>
        internal double LeftBottom { get; set; }

        /// <summary>Computes the radii of the outer edge of one corner, which stays square when the corner is square.</summary>
        /// <param name="radius">The corner radius.</param>
        /// <param name="first">Half of the thickness of the first adjacent edge.</param>
        /// <param name="second">Half of the thickness of the second adjacent edge.</param>
        /// <returns>The radii along the first and along the second edge.</returns>
        private static (double First, double Second) Outer(double radius, double first, double second) =>
            LayoutTransformMath.IsZero(radius) ? (0, 0) : (radius + first, radius + second);
    }
}
