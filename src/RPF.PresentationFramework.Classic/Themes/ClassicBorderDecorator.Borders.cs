// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Microsoft/Windows/Themes/ClassicBorderDecorator.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <content>Draws the bevels, the flat borders, the separator lines and the ring of a radio button.</content>
public sealed partial class ClassicBorderDecorator
{
    /// <summary>The smallest size in which the ring of a radio button is drawn.</summary>
    private const double RadioButtonSize = 12;

    /// <summary>The near end of the arcs of the ring of a radio button.</summary>
    private const double RadioArcNear = 2;

    /// <summary>The far end of the arcs of the ring of a radio button.</summary>
    private const double RadioArcFar = 10;

    /// <summary>The radius of the ring and of the face of a radio button.</summary>
    private const double RadioRadius = 4;

    /// <summary>The center of a radio button.</summary>
    private const double RadioCenter = 6;

    /// <summary>The opacity of a brush that is drawn as plain rectangles when it is opaque.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>The bevels of a raised border, from the outside in: each is the shade of its lit edges and the shade of its shadowed edges.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] RaisedBevels = [(Shade.LightLight, Shade.DarkDark), (Shade.Light, Shade.Dark)];

    /// <summary>The bevels of a sunken border.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] SunkenBevels = [(Shade.Dark, Shade.LightLight), (Shade.DarkDark, Shade.Light)];

    /// <summary>The bevels of an etched border: a groove.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] EtchedBevels = [(Shade.Dark, Shade.LightLight), (Shade.LightLight, Shade.Dark)];

    /// <summary>The bevel of a thin raised border.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] ThinRaisedBevels = [(Shade.LightLight, Shade.Dark)];

    /// <summary>The bevel of a thin pressed border.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] ThinPressedBevels = [(Shade.Dark, Shade.LightLight)];

    /// <summary>The bevels of the other raised border, whose light shades are swapped.</summary>
    private static readonly (Shade Highlight, Shade Shadow)[] AltRaisedBevels = [(Shade.Light, Shade.DarkDark), (Shade.LightLight, Shade.Dark)];

    /// <summary>The arc of the ring of a radio button that lies in shadow.</summary>
    private static readonly Geometry TopLeftArc = CreateRadioArc(SweepDirection.Clockwise);

    /// <summary>The arc of the ring of a radio button that is lit.</summary>
    private static readonly Geometry BottomRightArc = CreateRadioArc(SweepDirection.Counterclockwise);

    /// <summary>The outline of the shadowed arc of a radio button.</summary>
    private static readonly Pen RadioShadowPen = CreatePen(SystemColors.ControlDarkBrush);

    /// <summary>The outline of the lit arc of a radio button.</summary>
    private static readonly Pen RadioHighlightPen = CreatePen(SystemColors.ControlLightLightBrush);

    /// <summary>What draws each border style, by style: it gets the decorator, the drawing context, the thickness of one line and the bounds, and returns the bounds inside the border.</summary>
    private static readonly Func<ClassicBorderDecorator, DrawingContext, Thickness, Rect, Rect>[] Drawers =
    [
        static (_, _, _, bounds) => bounds,
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, RaisedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawFlat(dc, line, bounds),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, RaisedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, SunkenBevels),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, EtchedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawHorizontalLine(dc, line, bounds),
        static (decorator, dc, line, bounds) => decorator.DrawVerticalLine(dc, line, bounds),
        static (decorator, dc, _, bounds) => decorator.DrawTab(dc, bounds, ClassicBorderStyle.TabRight),
        static (decorator, dc, _, bounds) => decorator.DrawTab(dc, bounds, ClassicBorderStyle.TabTop),
        static (decorator, dc, _, bounds) => decorator.DrawTab(dc, bounds, ClassicBorderStyle.TabLeft),
        static (decorator, dc, _, bounds) => decorator.DrawTab(dc, bounds, ClassicBorderStyle.TabBottom),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, ThinRaisedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, ThinPressedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawBevels(dc, line, bounds, AltRaisedBevels),
        static (decorator, dc, line, bounds) => decorator.DrawFlat(dc, line, bounds),
        static (_, _, _, bounds) => bounds,
    ];

    /// <summary>Stores the frame geometry of the last border drawn in a brush that is not a plain color.</summary>
    private (Rect Bounds, Thickness Thickness, Geometry Geometry) _borderGeometryCache;

    /// <summary>Creates one arc of the ring of a radio button, from the lower left to the upper right.</summary>
    /// <param name="direction">The way the arc turns: clockwise over the upper left, counterclockwise over the lower right.</param>
    /// <returns>The frozen geometry.</returns>
    private static StreamGeometry CreateRadioArc(SweepDirection direction)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new(RadioArcNear, RadioArcFar), true, false);
            context.ArcTo(new(RadioArcFar, RadioArcNear), new(RadioRadius, RadioRadius), 0, false, direction, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates a frozen pen of one unit.</summary>
    /// <param name="brush">The brush of the pen.</param>
    /// <returns>The pen.</returns>
    private static Pen CreatePen(Brush brush)
    {
        var pen = new Pen(brush, 1);
        pen.Freeze();
        return pen;
    }

    /// <summary>Gets the mean of two color channels.</summary>
    /// <param name="first">The first channel.</param>
    /// <param name="second">The second channel.</param>
    /// <returns>The mean, cut off.</returns>
    private static byte Average(byte first, byte second) => (byte)((first + second) / (int)TwoLines);

    /// <summary>Takes a thickness off the sides of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="thickness">The thickness.</param>
    /// <returns>The rectangle inside; a dimension that would be negative is zero.</returns>
    private static Rect Deflate(Rect rect, Thickness thickness) => new(
        rect.Left + thickness.Left,
        rect.Top + thickness.Top,
        Math.Max(0.0, rect.Width - thickness.Left - thickness.Right),
        Math.Max(0.0, rect.Height - thickness.Top - thickness.Bottom));

    /// <summary>Creates the geometry of a frame: a rectangle with the rectangle inside its border cut out.</summary>
    /// <param name="rect">The outer rectangle.</param>
    /// <param name="thickness">The thickness of the frame.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateFrame(Rect rect, Thickness thickness)
    {
        var geometry = new PathGeometry();
        geometry.Figures.Add(CreateRectangleFigure(rect));
        geometry.Figures.Add(CreateRectangleFigure(Deflate(rect, thickness)));
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the closed figure of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The frozen figure.</returns>
    private static PathFigure CreateRectangleFigure(Rect rect)
    {
        var figure = new PathFigure { StartPoint = rect.TopLeft, IsClosed = true };
        figure.Segments.Add(new LineSegment(rect.TopRight, true));
        figure.Segments.Add(new LineSegment(rect.BottomRight, true));
        figure.Segments.Add(new LineSegment(rect.BottomLeft, true));
        figure.Freeze();
        return figure;
    }

    /// <summary>Draws the edges of a border as four rectangles.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="thickness">The thickness of each edge; an edge without thickness is left out.</param>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the border.</param>
    private static void DrawEdges(Brush brush, Thickness thickness, DrawingContext dc, Rect bounds)
    {
        if (thickness.Top > 0)
        {
            dc.DrawRectangle(brush, null, new(bounds.Left, bounds.Top, bounds.Width, thickness.Top));
        }

        if (thickness.Left > 0)
        {
            dc.DrawRectangle(brush, null, new(bounds.Left, bounds.Top, thickness.Left, bounds.Height));
        }

        if (thickness.Right > 0)
        {
            dc.DrawRectangle(brush, null, new(bounds.Right - thickness.Right, bounds.Top, thickness.Right, bounds.Height));
        }

        if (thickness.Bottom <= 0)
        {
            return;
        }

        dc.DrawRectangle(brush, null, new(bounds.Left, bounds.Bottom - thickness.Bottom, bounds.Width, thickness.Bottom));
    }

    /// <summary>Draws a border in one brush.</summary>
    /// <param name="brush">The brush; may be null, which draws nothing but still takes the space.</param>
    /// <param name="thickness">The thickness of the border.</param>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the border.</param>
    /// <returns>The bounds inside the border; empty when the border did not fit and filled the bounds instead.</returns>
    private Rect DrawBorder(Brush brush, Thickness thickness, DrawingContext dc, Rect bounds)
    {
        var width = thickness.Left + thickness.Right;
        var height = thickness.Top + thickness.Bottom;
        if (width <= 0 && height <= 0)
        {
            return bounds;
        }

        if (width > bounds.Width || height > bounds.Height)
        {
            if (brush is not null && bounds.Width > 0 && bounds.Height > 0)
            {
                dc.DrawRectangle(brush, null, bounds);
            }

            return Rect.Empty;
        }

        // A color that is opaque or invisible can be drawn edge by edge; anything else would show where the edges overlap.
        if (brush is SolidColorBrush { Color.A: Opaque or 0 })
        {
            DrawEdges(brush, thickness, dc, bounds);
        }
        else
        {
            dc.DrawGeometry(brush, null, GetFrame(bounds, thickness));
        }

        return Deflate(bounds, thickness);
    }

    /// <summary>Gets the frame geometry for a border, which is kept until the bounds or the thickness change.</summary>
    /// <param name="bounds">The bounds of the border.</param>
    /// <param name="thickness">The thickness of the border.</param>
    /// <returns>The geometry.</returns>
    private Geometry GetFrame(Rect bounds, Thickness thickness)
    {
        if (_borderGeometryCache.Geometry is null || _borderGeometryCache.Bounds != bounds || _borderGeometryCache.Thickness != thickness)
        {
            _borderGeometryCache = (bounds, thickness, CreateFrame(bounds, thickness));
        }

        return _borderGeometryCache.Geometry;
    }

    /// <summary>Draws bevels from the outside in: the shadowed far edges of each first, then its lit near edges.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="line">The thickness of one line.</param>
    /// <param name="bounds">The bounds of the border.</param>
    /// <param name="bevels">The shades of the bevels.</param>
    /// <returns>The bounds inside the bevels; the bounds themselves when the bevels do not fit.</returns>
    private Rect DrawBevels(DrawingContext dc, Thickness line, Rect bounds, (Shade Highlight, Shade Shadow)[] bevels)
    {
        if (bounds.Width < bevels.Length * (line.Left + line.Right) || bounds.Height < bevels.Length * (line.Top + line.Bottom))
        {
            return bounds;
        }

        foreach (var (highlight, shadow) in bevels)
        {
            bounds = DrawBorder(ShadeBrush(shadow), new(0, 0, line.Right, line.Bottom), dc, bounds);
            bounds = DrawBorder(ShadeBrush(highlight), new(line.Left, line.Top, 0, 0), dc, bounds);
        }

        return bounds;
    }

    /// <summary>Draws the flat dark border of a pressed button.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="line">The thickness of one line.</param>
    /// <param name="bounds">The bounds of the border.</param>
    /// <returns>The bounds inside the border; the bounds themselves when the border does not fit.</returns>
    private Rect DrawFlat(DrawingContext dc, Thickness line, Rect bounds) =>
        bounds.Width < line.Left + line.Right || bounds.Height < line.Top + line.Bottom ? bounds : DrawBorder(ShadeBrush(Shade.Dark), line, dc, bounds);

    /// <summary>Draws a groove along the top and the bottom edge.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="line">The thickness of one line.</param>
    /// <param name="bounds">The bounds of the border.</param>
    /// <returns>The bounds between the lines; the bounds themselves when the lines do not fit.</returns>
    private Rect DrawHorizontalLine(DrawingContext dc, Thickness line, Rect bounds)
    {
        if (bounds.Height < line.Top + line.Bottom)
        {
            return bounds;
        }

        dc.DrawRectangle(ShadeBrush(Shade.Dark), null, new(bounds.Left, bounds.Top, bounds.Width, line.Top));
        dc.DrawRectangle(ShadeBrush(Shade.LightLight), null, new(bounds.Left, bounds.Bottom - line.Bottom, bounds.Width, line.Bottom));
        return new(bounds.X, bounds.Y + line.Top, bounds.Width, bounds.Height - (line.Top + line.Bottom));
    }

    /// <summary>Draws a groove along the left and the right edge.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="line">The thickness of one line.</param>
    /// <param name="bounds">The bounds of the border.</param>
    /// <returns>The bounds between the lines; the bounds themselves when the lines do not fit.</returns>
    private Rect DrawVerticalLine(DrawingContext dc, Thickness line, Rect bounds)
    {
        if (bounds.Width < line.Left + line.Right)
        {
            return bounds;
        }

        dc.DrawRectangle(ShadeBrush(Shade.Dark), null, new(bounds.Left, bounds.Top, line.Left, bounds.Height));
        dc.DrawRectangle(ShadeBrush(Shade.LightLight), null, new(bounds.Right - line.Right, bounds.Top, line.Right, bounds.Height));
        return new(bounds.X + line.Left, bounds.Y, bounds.Width - (line.Left + line.Right), bounds.Height);
    }

    /// <summary>Draws the sunken ring of a radio button and its face, at a fixed place and size. A radio button always uses the shades of the system.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the decorator.</param>
    private void DrawRadioButtonBorder(DrawingContext dc, Rect bounds)
    {
        if (bounds.Width < RadioButtonSize || bounds.Height < RadioButtonSize)
        {
            return;
        }

        dc.DrawGeometry(SystemColors.ControlDarkDarkBrush, RadioShadowPen, TopLeftArc);
        dc.DrawGeometry(SystemColors.ControlLightBrush, RadioHighlightPen, BottomRightArc);
        dc.DrawEllipse(Background, null, new(RadioCenter, RadioCenter), RadioRadius, RadioRadius);
    }
}
