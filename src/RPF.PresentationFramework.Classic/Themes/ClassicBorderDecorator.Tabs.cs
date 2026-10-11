// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Microsoft/Windows/Themes/ClassicBorderDecorator.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <content>Draws the tab styles: a border with rounded corners on three sides, turned towards the side the tab sits on.</content>
public sealed partial class ClassicBorderDecorator
{
    /// <summary>The smallest size in which a tab is drawn.</summary>
    private const double MinimumTabSize = 6;

    /// <summary>The radius of the corners of the outer line of a tab.</summary>
    private const double OuterTabRadius = 3;

    /// <summary>The share of a radius between the end of an arc at an eighth of a turn and the corner: one minus the cosine of 45 degrees.</summary>
    private const double CornerInset = 0.293;

    /// <summary>The shades of the parts of a tab that keeps its lit sides lit: outer highlight, outer shadow, inner highlight, inner shadow.</summary>
    private static readonly TabShades UprightShades = new(Shade.LightLight, Shade.DarkDark, Shade.Light, Shade.Dark);

    /// <summary>The shades of the parts of a tab whose turning puts its lit sides in shadow.</summary>
    private static readonly TabShades TurnedShades = new(Shade.DarkDark, Shade.LightLight, Shade.Dark, Shade.Light);

    /// <summary>The tab at the top, which needs no turning.</summary>
    private static readonly TabShape TabTop = new(null, false, false, UprightShades, new(TwoLines, TwoLines, TwoLines, 0));

    /// <summary>The tab at the left: the tab at the top mirrored across the diagonal.</summary>
    private static readonly TabShape TabLeft = new(new(0, 1, 1, 0, 0, 0), true, false, UprightShades, new(TwoLines, TwoLines, 0, TwoLines));

    /// <summary>The tab at the right: mirrored across the other diagonal, which also swaps light and shadow.</summary>
    private static readonly TabShape TabRight = new(new(0, -1, -1, 0, 0, 0), true, true, TurnedShades, new(0, TwoLines, TwoLines, TwoLines));

    /// <summary>The tab at the bottom: the tab at the top turned half a turn, which also swaps light and shadow.</summary>
    private static readonly TabShape TabBottom = new(new(-1, 0, 0, -1, 0, 0), false, true, TurnedShades, new(TwoLines, 0, TwoLines, TwoLines));

    /// <summary>Stores the geometries and the transform of the tab that was last drawn; null after the background or the style changed.</summary>
    private TabGeometryCache _tabCache;

    /// <summary>Creates the lit part of one line of a tab at the top: the left side, the top and the start of the top right corner.</summary>
    /// <param name="bounds">The bounds of the line.</param>
    /// <param name="outerRadius">The radius of the corners.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateTabHighlight(Rect bounds, double outerRadius)
    {
        var innerRadius = outerRadius - 1;
        var outerCorner = new Size(outerRadius, outerRadius);
        var innerCorner = new Size(innerRadius, innerRadius);
        var (left, right, top, bottom) = (bounds.Left, bounds.Right, bounds.Top, bounds.Bottom - 1);
        var figure = new PathFigure { StartPoint = new(left, bottom), IsClosed = true };
        var segments = figure.Segments;
        segments.Add(new LineSegment(new(left, top + outerRadius), true));
        segments.Add(new ArcSegment(new(left + outerRadius, top), outerCorner, 0, false, SweepDirection.Clockwise, true));
        segments.Add(new LineSegment(new(right - outerRadius, top), true));
        segments.Add(new ArcSegment(new(right - (outerRadius * CornerInset), top + (outerRadius * CornerInset)), outerCorner, 0, false, SweepDirection.Clockwise, true));
        segments.Add(new LineSegment(new(right - 1 - (innerRadius * CornerInset), top + 1 + (innerRadius * CornerInset)), true));
        segments.Add(new ArcSegment(new(right - outerRadius, top + 1), innerCorner, 0, false, SweepDirection.Counterclockwise, true));
        segments.Add(new LineSegment(new(left + outerRadius, top + 1), true));
        segments.Add(new ArcSegment(new(left + 1, top + outerRadius), innerCorner, 0, false, SweepDirection.Counterclockwise, true));
        segments.Add(new LineSegment(new(left + 1, bottom), true));
        return Freeze(figure);
    }

    /// <summary>Creates the shadowed part of one line of a tab at the top: the rest of the top right corner and the right side.</summary>
    /// <param name="bounds">The bounds of the line.</param>
    /// <param name="outerRadius">The radius of the corners.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateTabShadow(Rect bounds, double outerRadius)
    {
        var innerRadius = outerRadius - 1;
        var outerCorner = new Size(outerRadius, outerRadius);
        var innerCorner = new Size(innerRadius, innerRadius);
        var (right, top, bottom) = (bounds.Right, bounds.Top, bounds.Bottom - 1);
        var figure = new PathFigure { StartPoint = new(right - 1, bottom), IsClosed = true };
        var segments = figure.Segments;
        segments.Add(new LineSegment(new(right - 1, top + outerRadius), true));
        segments.Add(new ArcSegment(new(right - 1 - (innerRadius * CornerInset), top + 1 + (innerRadius * CornerInset)), innerCorner, 0, false, SweepDirection.Counterclockwise, true));
        segments.Add(new LineSegment(new(right - (outerRadius * CornerInset), top + (outerRadius * CornerInset)), true));
        segments.Add(new ArcSegment(new(right, top + outerRadius), outerCorner, 0, false, SweepDirection.Clockwise, true));
        segments.Add(new LineSegment(new(right, bottom), true));
        return Freeze(figure);
    }

    /// <summary>Freezes a figure and wraps it in a frozen geometry.</summary>
    /// <param name="figure">The figure.</param>
    /// <returns>The geometry.</returns>
    private static PathGeometry Freeze(PathFigure figure)
    {
        figure.Freeze();
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Gets the shape of a tab style.</summary>
    /// <param name="style">One of the four tab styles.</param>
    /// <returns>The shape.</returns>
    private static TabShape ShapeOf(ClassicBorderStyle style)
    {
        if (style == ClassicBorderStyle.TabTop)
        {
            return TabTop;
        }

        if (style == ClassicBorderStyle.TabLeft)
        {
            return TabLeft;
        }

        return style == ClassicBorderStyle.TabRight ? TabRight : TabBottom;
    }

    /// <summary>Draws a tab: two lines with rounded corners on three sides, open towards the content the tab belongs to.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the tab.</param>
    /// <param name="style">One of the four tab styles.</param>
    /// <returns>The bounds inside the tab; the bounds themselves when the tab is too small to draw.</returns>
    private Rect DrawTab(DrawingContext dc, Rect bounds, ClassicBorderStyle style)
    {
        if (bounds.Width < MinimumTabSize || bounds.Height < MinimumTabSize)
        {
            return bounds;
        }

        var shape = ShapeOf(style);
        var cache = _tabCache ??= new();
        if (shape.Turn is not { } turn)
        {
            DrawTabLines(dc, cache, bounds, shape.Shades);
            return Deflate(bounds, shape.Inset);
        }

        // The tab is drawn as a tab at the top in a turned coordinate system that starts at one corner of the bounds.
        var origin = shape.StartsAtFarCorner ? bounds.BottomRight : bounds.TopLeft;
        dc.PushTransform(cache.GetTransform(turn, origin.X, origin.Y));
        DrawTabLines(dc, cache, shape.SwapsSize ? new(0, 0, bounds.Height, bounds.Width) : new(0, 0, bounds.Width, bounds.Height), shape.Shades);
        dc.Pop();
        return Deflate(bounds, shape.Inset);
    }

    /// <summary>Draws the two lines of a tab at the top.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="cache">The geometries of the tab.</param>
    /// <param name="bounds">The bounds of the tab in its own coordinate system.</param>
    /// <param name="shades">The shades of the outer highlight, the outer shadow, the inner highlight and the inner shadow.</param>
    private void DrawTabLines(DrawingContext dc, TabGeometryCache cache, Rect bounds, TabShades shades)
    {
        cache.Update(bounds);
        dc.DrawGeometry(ShadeBrush(shades.OuterHighlight), null, cache.OuterHighlight);
        dc.DrawGeometry(ShadeBrush(shades.OuterShadow), null, cache.OuterShadow);
        dc.DrawGeometry(ShadeBrush(shades.InnerHighlight), null, cache.InnerHighlight);
        dc.DrawGeometry(ShadeBrush(shades.InnerShadow), null, cache.InnerShadow);
    }

    /// <summary>The shades of the four parts of a tab.</summary>
    /// <param name="OuterHighlight">The shade of the lit part of the outer line.</param>
    /// <param name="OuterShadow">The shade of the shadowed part of the outer line.</param>
    /// <param name="InnerHighlight">The shade of the lit part of the inner line.</param>
    /// <param name="InnerShadow">The shade of the shadowed part of the inner line.</param>
    private readonly record struct TabShades(Shade OuterHighlight, Shade OuterShadow, Shade InnerHighlight, Shade InnerShadow);

    /// <summary>Keeps the geometries and the transform of a tab until its bounds or its place change.</summary>
    private sealed class TabGeometryCache
    {
        /// <summary>Stores the bounds the geometries were created for.</summary>
        private Rect _bounds;

        /// <summary>Stores the offsets the transform was created for.</summary>
        private Point _offset;

        /// <summary>Stores the transform.</summary>
        private MatrixTransform _transform;

        /// <summary>Gets the lit part of the outer line.</summary>
        internal Geometry OuterHighlight { get; private set; }

        /// <summary>Gets the shadowed part of the outer line.</summary>
        internal Geometry OuterShadow { get; private set; }

        /// <summary>Gets the lit part of the inner line.</summary>
        internal Geometry InnerHighlight { get; private set; }

        /// <summary>Gets the shadowed part of the inner line.</summary>
        internal Geometry InnerShadow { get; private set; }

        /// <summary>Creates the geometries for bounds, unless they exist for the same bounds.</summary>
        /// <param name="bounds">The bounds of the tab in its own coordinate system.</param>
        internal void Update(Rect bounds)
        {
            if (OuterHighlight is not null && _bounds == bounds)
            {
                return;
            }

            var inner = Deflate(bounds, new(1, 1, 1, 0));
            _bounds = bounds;
            OuterHighlight = CreateTabHighlight(bounds, OuterTabRadius);
            OuterShadow = CreateTabShadow(bounds, OuterTabRadius);
            InnerHighlight = CreateTabHighlight(inner, OuterTabRadius - 1);
            InnerShadow = CreateTabShadow(inner, OuterTabRadius - 1);
        }

        /// <summary>Gets the transform that turns the tab and moves it to its place, which is kept while the place stays the same.</summary>
        /// <param name="turn">The mirroring or turning without its offset.</param>
        /// <param name="offsetX">The horizontal offset.</param>
        /// <param name="offsetY">The vertical offset.</param>
        /// <returns>The transform.</returns>
        internal MatrixTransform GetTransform(Matrix turn, double offsetX, double offsetY)
        {
            var offset = new Point(offsetX, offsetY);
            if (_transform is not null && _offset == offset)
            {
                return _transform;
            }

            _offset = offset;
            _transform = new(new Matrix(turn.M11, turn.M12, turn.M21, turn.M22, offsetX, offsetY));
            return _transform;
        }
    }

    /// <summary>Describes how a tab at the top becomes a tab on another side.</summary>
    /// <param name="Turn">The mirroring or turning without its offset; null for the tab at the top.</param>
    /// <param name="SwapsSize">Whether width and height change places.</param>
    /// <param name="StartsAtFarCorner">Whether the turned coordinate system starts at the lower right corner of the bounds instead of the upper left one.</param>
    /// <param name="Shades">The shades of the outer highlight, the outer shadow, the inner highlight and the inner shadow.</param>
    /// <param name="Inset">The space the tab takes from its content.</param>
    private sealed record TabShape(Matrix? Turn, bool SwapsSize, bool StartsAtFarCorner, TabShades Shades, Thickness Inset);
}
