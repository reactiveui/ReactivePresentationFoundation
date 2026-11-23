// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/PenCursorManager.cs.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// Creates the cursors of an <see cref="InkCanvas"/>: the pen, the point eraser, the stroke eraser and the selection. WPF renders a drawing of
/// the tip into a bitmap; RPF rasterizes the outline of the tip itself, so the cursors do not depend on a render backend.
/// </summary>
internal static class InkCanvasPenCursors
{
    /// <summary>The number of corners that approximate an elliptical tip.</summary>
    private const int EllipseCorners = 32;

    /// <summary>The smallest extent of a cursor in pixels.</summary>
    private const double MinimumExtent = 1;

    /// <summary>The largest extent of a cursor in pixels, which WPF takes from the screen and which the cursor file format caps.</summary>
    private const double MaximumExtent = 128;

    /// <summary>The alpha of the cursor of a highlighter, which is drawn at half opacity whatever the alpha of its colour.</summary>
    private const byte HighlighterAlpha = 128;

    /// <summary>The factor that turns an extent into a radius.</summary>
    private const double HalfExtent = 0.5;

    /// <summary>The horizontal position of the point that the stroke eraser points at.</summary>
    private const int StrokeEraserHotspot = 5;

    /// <summary>The width of the image of the stroke eraser.</summary>
    private const int StrokeEraserWidth = 32;

    /// <summary>The height of the image of the stroke eraser.</summary>
    private const int StrokeEraserHeight = 24;

    /// <summary>The angle of a full turn in radians.</summary>
    private const double FullTurn = 2 * Math.PI;

    /// <summary>The color of the outline of the eraser cursors.</summary>
    private static readonly Color OutlineColor = Color.FromRgb(128, 128, 128);

    /// <summary>The color of the upper face of the stroke eraser, which WPF fills with a gradient.</summary>
    private static readonly Color EraserFaceColor = Color.FromRgb(210, 225, 252);

    /// <summary>The color of the sides of the stroke eraser.</summary>
    private static readonly Color EraserSideColor = Color.FromRgb(180, 207, 248);

    /// <summary>The top face of the eraser of the stroke eraser cursor.</summary>
    private static readonly Point[] EraserFace = [new(5, 5), new(16, 5), new(26, 15), new(15, 15)];

    /// <summary>The left side of the eraser of the stroke eraser cursor.</summary>
    private static readonly Point[] EraserSide = [new(5, 5), new(5, 10), new(15, 19), new(15, 15)];

    /// <summary>The front of the eraser of the stroke eraser cursor.</summary>
    private static readonly Point[] EraserFront = [new(15, 15), new(15, 19), new(26, 19), new(26, 15)];

    /// <summary>The ends of the lines that mark the point that the stroke eraser cursor points at.</summary>
    private static readonly Point[] EraserWhiskers = [new(5, 0), new(0, 5), new(2, 2), new(8, 2)];

    /// <summary>The cursor of the stroke eraser, which does not depend on anything and is created once.</summary>
    private static Cursor? _strokeEraserCursor;

    /// <summary>Gets the cursor that shows the tip of the pen.</summary>
    /// <param name="drawingAttributes">The drawing attributes of the pen.</param>
    /// <param name="transform">The linear part of the transform of the canvas, which scales the tip as it scales the ink.</param>
    /// <param name="isHollow">Whether to show only the outline of the tip, as the point eraser does.</param>
    /// <param name="isRightToLeft">Whether the canvas flows from right to left, which mirrors the tip.</param>
    /// <param name="dpi">The scale of the display.</param>
    /// <returns>The cursor.</returns>
    internal static Cursor GetPenCursor(DrawingAttributes drawingAttributes, Matrix transform, bool isHollow, bool isRightToLeft, DpiScale dpi)
    {
        var tip = drawingAttributes.StylusTipTransform;
        tip.Append(transform);
        if (isRightToLeft && !isHollow)
        {
            tip.Scale(-1, 1);
        }

        tip.OffsetX = 0;
        tip.OffsetY = 0;
        var outline = CreateTipOutline(drawingAttributes.StylusTip, drawingAttributes.Width * dpi.DpiScaleX, drawingAttributes.Height * dpi.DpiScaleY, tip);
        return CreateCursor(outline, GetCursorColor(drawingAttributes), isHollow, isHollow ? "InkPointEraser" : "InkPen");
    }

    /// <summary>Gets the cursor that shows the shape of the point eraser.</summary>
    /// <param name="stylusShape">The shape of the eraser.</param>
    /// <param name="transform">The linear part of the transform of the canvas.</param>
    /// <param name="dpi">The scale of the display.</param>
    /// <returns>The cursor.</returns>
    internal static Cursor GetPointEraserCursor(StylusShape stylusShape, Matrix transform, DpiScale dpi)
    {
        var attributes = new DrawingAttributes
        {
            StylusTip = stylusShape is RectangleStylusShape ? StylusTip.Rectangle : StylusTip.Ellipse,
            Width = stylusShape.Width,
            Height = stylusShape.Height,
            Color = Colors.Black,
        };
        if (stylusShape.Rotation != 0)
        {
            var rotation = Matrix.Identity;
            rotation.Rotate(stylusShape.Rotation);
            attributes.StylusTipTransform = rotation;
        }

        return GetPenCursor(attributes, transform, true, false, dpi);
    }

    /// <summary>Gets the cursor of the stroke eraser, which is a small eraser that points at its top left corner.</summary>
    /// <returns>The cursor.</returns>
    internal static Cursor GetStrokeEraserCursor() => _strokeEraserCursor ??= CreateStrokeEraserCursor();

    /// <summary>Gets the cursor that shows what dragging the part of the selection under the pointer does.</summary>
    /// <param name="hitResult">The part of the selection under the pointer.</param>
    /// <param name="isRightToLeft">Whether the canvas flows from right to left, which mirrors the diagonal cursors.</param>
    /// <returns>The cursor.</returns>
    internal static Cursor GetSelectionCursor(InkCanvasSelectionHitResult hitResult, bool isRightToLeft) => hitResult switch
    {
        InkCanvasSelectionHitResult.TopLeft or InkCanvasSelectionHitResult.BottomRight => isRightToLeft ? Cursors.SizeNESW : Cursors.SizeNWSE,
        InkCanvasSelectionHitResult.TopRight or InkCanvasSelectionHitResult.BottomLeft => isRightToLeft ? Cursors.SizeNWSE : Cursors.SizeNESW,
        InkCanvasSelectionHitResult.Top or InkCanvasSelectionHitResult.Bottom => Cursors.SizeNS,
        InkCanvasSelectionHitResult.Left or InkCanvasSelectionHitResult.Right => Cursors.SizeWE,
        InkCanvasSelectionHitResult.Selection => Cursors.SizeAll,
        _ => Cursors.Cross,
    };

    /// <summary>Gets the colour the tip is drawn with: the colour of the pen, or that colour at half opacity for a highlighter.</summary>
    /// <param name="drawingAttributes">The drawing attributes of the pen.</param>
    /// <returns>The colour.</returns>
    private static Color GetCursorColor(DrawingAttributes drawingAttributes)
    {
        var color = drawingAttributes.Color;
        if (drawingAttributes.IsHighlighter)
        {
            color.A = HighlighterAlpha;
        }

        return color;
    }

    /// <summary>Creates the outline of a tip, transformed.</summary>
    /// <param name="stylusTip">The shape of the tip.</param>
    /// <param name="width">The width of the tip in pixels.</param>
    /// <param name="height">The height of the tip in pixels.</param>
    /// <param name="transform">The transform of the tip, without an offset.</param>
    /// <returns>The corners of the outline around the origin.</returns>
    private static Point[] CreateTipOutline(StylusTip stylusTip, double width, double height, Matrix transform)
    {
        var halfWidth = width * HalfExtent;
        var halfHeight = height * HalfExtent;
        Point[] corners;
        if (stylusTip == StylusTip.Rectangle)
        {
            corners = [new(-halfWidth, -halfHeight), new(halfWidth, -halfHeight), new(halfWidth, halfHeight), new(-halfWidth, halfHeight)];
        }
        else
        {
            corners = new Point[EllipseCorners];
            for (var index = 0; index < corners.Length; index++)
            {
                var angle = FullTurn * index / EllipseCorners;
                corners[index] = new(halfWidth * Math.Cos(angle), halfHeight * Math.Sin(angle));
            }
        }

        for (var index = 0; index < corners.Length; index++)
        {
            corners[index] = transform.Transform(corners[index]);
        }

        return corners;
    }

    /// <summary>Draws a tip outline in the middle of an image and makes a cursor of it, with the hotspot in the middle.</summary>
    /// <param name="outline">The corners of the outline around the origin.</param>
    /// <param name="color">The color of the tip.</param>
    /// <param name="isHollow">Whether to draw only the edge.</param>
    /// <param name="kind">The name of the kind of cursor.</param>
    /// <returns>The cursor.</returns>
    private static Cursor CreateCursor(Point[] outline, Color color, bool isHollow, string kind)
    {
        var bounds = Rect.Empty;
        foreach (var corner in outline)
        {
            bounds.Union(corner);
        }

        var width = InkCanvasCursorImage.AlignToBytes(Math.Clamp(bounds.Width, MinimumExtent, MaximumExtent));
        var height = InkCanvasCursorImage.AlignToBytes(Math.Clamp(bounds.Height, MinimumExtent, MaximumExtent));
        var scaleX = bounds.Width > MaximumExtent ? MaximumExtent / bounds.Width : 1;
        var scaleY = bounds.Height > MaximumExtent ? MaximumExtent / bounds.Height : 1;
        var centre = new Point(width * HalfExtent, height * HalfExtent);
        var placed = new Point[outline.Length];
        for (var index = 0; index < outline.Length; index++)
        {
            placed[index] = new(centre.X + (outline[index].X * scaleX), centre.Y + (outline[index].Y * scaleY));
        }

        var image = new InkCanvasCursorImage(width, height);
        if (isHollow)
        {
            image.OutlinePolygon(placed, color);
        }
        else
        {
            image.FillPolygon(placed, color);
        }

        return image.ToCursor((int)(width * HalfExtent), (int)(height * HalfExtent), $"{kind} {width}x{height}");
    }

    /// <summary>Draws the eraser of the stroke eraser cursor.</summary>
    /// <returns>The cursor.</returns>
    private static Cursor CreateStrokeEraserCursor()
    {
        var image = new InkCanvasCursorImage(StrokeEraserWidth, StrokeEraserHeight);
        image.FillPolygon(EraserFace, EraserFaceColor);
        image.FillPolygon(EraserSide, EraserSideColor);
        image.FillPolygon(EraserFront, EraserSideColor);
        image.OutlinePolygon(EraserFace, OutlineColor);
        image.OutlinePolygon(EraserSide, OutlineColor);
        image.OutlinePolygon(EraserFront, OutlineColor);
        var origin = new Point(StrokeEraserHotspot, StrokeEraserHotspot);
        foreach (var whisker in EraserWhiskers)
        {
            image.DrawLine(origin, whisker, OutlineColor);
        }

        return image.ToCursor(StrokeEraserHotspot, StrokeEraserHotspot, $"InkStrokeEraser {StrokeEraserWidth}x{StrokeEraserHeight}");
    }
}
