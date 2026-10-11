// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/InkCanvasSelectionAdorner.cs.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Draws the selection frame, its eight resize handles and the hatch around selected elements, and hit tests the handles.</summary>
internal sealed class InkCanvasSelectionAdorner : Adorner
{
    /// <summary>The width of the hatch border around a selected element.</summary>
    private const double HatchBorderMargin = 6;

    /// <summary>The distance between the selection and its wire frame.</summary>
    private const double BorderMargin = HatchBorderMargin + 2;

    /// <summary>The side of the corner handles.</summary>
    private const double CornerResizeHandleSize = 8;

    /// <summary>The side of the handles in the middle of the edges.</summary>
    private const double MiddleResizeHandleSize = 6;

    /// <summary>The distance around a handle in which it is hit.</summary>
    private const double ResizeHandleTolerance = 3;

    /// <summary>The thickness of the line of the hatch tile.</summary>
    private const double LineThickness = 0.16;

    /// <summary>The divisor that yields the middle of an extent.</summary>
    private const double HalvingDivisor = 2;

    /// <summary>The thickness of the wire frame.</summary>
    private const double WireFrameThickness = 1;

    /// <summary>The length of a dash of the wire frame.</summary>
    private const double DashLength = 4.5;

    /// <summary>The offset into the dash pattern of the wire frame.</summary>
    private const double DashOffset = 2.25;

    /// <summary>The angle of the gradient of the handles.</summary>
    private const double HandleGradientAngle = 45;

    /// <summary>The pen of the dashed wire frame.</summary>
    private static readonly Pen WireFramePen = InkCanvasSelectionGeometry.Frozen(new Pen(Brushes.Black, WireFrameThickness)
    {
        DashStyle = InkCanvasSelectionGeometry.Frozen(new DashStyle(InkCanvasSelectionGeometry.Frozen(new DoubleCollection { DashLength, DashLength }), DashOffset)),
        DashCap = PenLineCap.Flat,
    });

    /// <summary>The pen of the outline of the handles.</summary>
    private static readonly Pen HandlePen = InkCanvasSelectionGeometry.Frozen(
        new Pen(InkCanvasSelectionGeometry.Frozen(new SolidColorBrush(Color.FromRgb(132, 146, 222))), WireFrameThickness));

    /// <summary>The fill of the handles.</summary>
    private static readonly Brush HandleFill = InkCanvasSelectionGeometry.Frozen(
        new LinearGradientBrush(Color.FromRgb(240, 242, 255), Color.FromRgb(180, 207, 248), HandleGradientAngle));

    /// <summary>The pen that draws the hatch around selected elements.</summary>
    private static readonly Pen HatchPen = CreateHatchPen();

    /// <summary>The bounds of the selected elements.</summary>
    private List<Rect> _elementsBounds = [];

    /// <summary>The bounds of the selected strokes.</summary>
    private Rect _strokesBounds = Rect.Empty;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasSelectionAdorner"/> class.</summary>
    /// <param name="adornedElement">The inner canvas of the ink canvas.</param>
    internal InkCanvasSelectionAdorner(InkCanvasInnerCanvas adornedElement)
        : base(adornedElement)
    {
    }

    /// <summary>Hit tests the handles and the frame of the selection.</summary>
    /// <param name="point">The point in the coordinates of the adorner.</param>
    /// <returns>The handle or the selection that is hit, or <see cref="InkCanvasSelectionHitResult.None"/>.</returns>
    internal InkCanvasSelectionHitResult SelectionHandleHitTest(Point point)
    {
        var frame = GetWireFrameRect();
        if (frame.IsEmpty)
        {
            return InkCanvasSelectionHitResult.None;
        }

        for (var hitResult = InkCanvasSelectionHitResult.TopLeft; hitResult <= InkCanvasSelectionHitResult.Left; hitResult++)
        {
            GetHandleRect(hitResult, frame, out _, out var tolerance);
            if (tolerance.Contains(point))
            {
                return hitResult;
            }
        }

        var outer = Rect.Inflate(frame, CornerResizeHandleSize / HalvingDivisor, CornerResizeHandleSize / HalvingDivisor);
        return outer.Contains(point) ? InkCanvasSelectionHitResult.Selection : InkCanvasSelectionHitResult.None;
    }

    /// <summary>Gets the bounds of one of the handles.</summary>
    /// <param name="hitResult">The handle.</param>
    /// <returns>The visible bounds of the handle in the coordinates of the adorner, or <see cref="Rect.Empty"/>.</returns>
    internal Rect GetHandleBounds(InkCanvasSelectionHitResult hitResult)
    {
        var frame = GetWireFrameRect();
        if (frame.IsEmpty)
        {
            return Rect.Empty;
        }

        GetHandleRect(hitResult, frame, out var visible, out _);
        return visible;
    }

    /// <summary>Gets the bounds of the wire frame that runs through the middle of the handles.</summary>
    /// <returns>The frame, or <see cref="Rect.Empty"/> when nothing is selected.</returns>
    internal Rect GetWireFrameRect()
    {
        var selection = ((InkCanvasInnerCanvas)AdornedElement).InkCanvas.GetSelectionBounds();
        return selection.IsEmpty ? Rect.Empty : Rect.Inflate(selection, BorderMargin, BorderMargin);
    }

    /// <summary>Updates the bounds the adorner draws and redraws it when they changed.</summary>
    /// <param name="strokesBounds">The bounds of the selected strokes.</param>
    /// <param name="hatchBounds">The bounds of the selected elements.</param>
    internal void UpdateSelectionWireFrame(Rect strokesBounds, List<Rect> hatchBounds)
    {
        var strokesDiffer = _strokesBounds != strokesBounds;
        _strokesBounds = strokesBounds;
        var elementsDiffer = !AreSame(_elementsBounds, hatchBounds);
        if (elementsDiffer)
        {
            _elementsBounds = hatchBounds;
        }

        if (!strokesDiffer && !elementsDiffer)
        {
            return;
        }

        InvalidateVisual();
    }

    /// <summary>Draws the hatch, the wire frame and the handles.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        DrawBackground(drawingContext);
        var frame = GetWireFrameRect();
        if (frame.IsEmpty)
        {
            return;
        }

        drawingContext.DrawRectangle(null, WireFramePen, frame);
        for (var hitResult = InkCanvasSelectionHitResult.TopLeft; hitResult <= InkCanvasSelectionHitResult.Left; hitResult++)
        {
            GetHandleRect(hitResult, frame, out var visible, out _);
            drawingContext.DrawRectangle(HandleFill, HandlePen, visible);
        }
    }

    /// <summary>Creates the pen that draws the diagonal hatch.</summary>
    /// <returns>The pen.</returns>
    private static Pen CreateHatchPen()
    {
        var tile = new DrawingGroup();
        using (var context = tile.Open())
        {
            context.DrawRectangle(Brushes.Transparent, null, new(0, 0, 1, 1));
            var capPen = InkCanvasSelectionGeometry.Frozen(new Pen(Brushes.Black, LineThickness) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square });
            context.DrawLine(capPen, new(1, 0), new(0, 1));
        }

        tile.Freeze();

        var brush = new DrawingBrush(tile)
        {
            TileMode = TileMode.Tile,
            Viewport = new(0, 0, HatchBorderMargin, HatchBorderMargin),
            ViewportUnits = BrushMappingMode.Absolute,
        };
        brush.Freeze();
        return InkCanvasSelectionGeometry.Frozen(new Pen(brush, HatchBorderMargin));
    }

    /// <summary>Determines whether two lists hold the same rectangles.</summary>
    /// <param name="first">The first list.</param>
    /// <param name="second">The second list.</param>
    /// <returns><see langword="true"/> when both lists hold equal rectangles in the same order.</returns>
    private static bool AreSame(List<Rect> first, List<Rect> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (var index = 0; index < first.Count; index++)
        {
            if (first[index] != second[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the visible and the hit tested bounds of a handle.</summary>
    /// <param name="hitResult">The handle.</param>
    /// <param name="frame">The wire frame.</param>
    /// <param name="visibleRect">The bounds that are drawn.</param>
    /// <param name="toleranceRect">The bounds in which the handle is hit.</param>
    private static void GetHandleRect(InkCanvasSelectionHitResult hitResult, Rect frame, out Rect visibleRect, out Rect toleranceRect)
    {
        var middleX = frame.Left + (frame.Width / HalvingDivisor);
        var middleY = frame.Top + (frame.Height / HalvingDivisor);
        var isCorner = hitResult is InkCanvasSelectionHitResult.TopLeft or InkCanvasSelectionHitResult.TopRight
            or InkCanvasSelectionHitResult.BottomLeft or InkCanvasSelectionHitResult.BottomRight;
        var size = isCorner ? CornerResizeHandleSize : MiddleResizeHandleSize;
        var tolerance = isCorner ? ResizeHandleTolerance : (CornerResizeHandleSize - MiddleResizeHandleSize) + ResizeHandleTolerance;
        var center = hitResult switch
        {
            InkCanvasSelectionHitResult.TopLeft => new Point(frame.Left, frame.Top),
            InkCanvasSelectionHitResult.Top => new Point(middleX, frame.Top),
            InkCanvasSelectionHitResult.TopRight => new Point(frame.Right, frame.Top),
            InkCanvasSelectionHitResult.Left => new Point(frame.Left, middleY),
            InkCanvasSelectionHitResult.Right => new Point(frame.Right, middleY),
            InkCanvasSelectionHitResult.BottomLeft => new Point(frame.Left, frame.Bottom),
            InkCanvasSelectionHitResult.Bottom => new Point(middleX, frame.Bottom),
            _ => new Point(frame.Right, frame.Bottom),
        };

        visibleRect = new(center.X - (size / HalvingDivisor), center.Y - (size / HalvingDivisor), size, size);
        toleranceRect = visibleRect;
        toleranceRect.Inflate(tolerance, tolerance);
    }

    /// <summary>Draws the hatch around the selected elements and the transparent area around them, so that elements under the selection still get input.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawBackground(DrawingContext drawingContext)
    {
        PathGeometry? hatch = null;
        foreach (var bounds in _elementsBounds)
        {
            if (bounds.IsEmpty)
            {
                continue;
            }

            var rect = Rect.Inflate(bounds, HatchBorderMargin / HalvingDivisor, HatchBorderMargin / HalvingDivisor);
            var geometry = new RectangleGeometry(rect);
            hatch = hatch is null ? geometry.GetOutlinedPathGeometry() : Geometry.Combine(hatch, geometry, GeometryCombineMode.Union, null);
        }

        var outline = hatch?.GetOutlinedPathGeometry();
        var children = new GeometryCollection { new RectangleGeometry(new(0, 0, RenderSize.Width, RenderSize.Height)) };
        if (outline is not null && _elementsBounds.Count == 1 && ((InkCanvasInnerCanvas)AdornedElement).InkCanvas.SelectedStrokeCount == 0)
        {
            children.Add(outline);
        }

        drawingContext.DrawGeometry(Brushes.Transparent, null, new GeometryGroup { Children = children });
        if (outline is null)
        {
            return;
        }

        drawingContext.DrawGeometry(null, HatchPen, outline);
    }
}
