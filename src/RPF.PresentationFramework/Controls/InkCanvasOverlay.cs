// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Draws the selection frame and the stroke being collected on top of an <see cref="InkCanvas"/>.</summary>
internal sealed class InkCanvasOverlay : FrameworkElement
{
    /// <summary>The thickness of the selection frame.</summary>
    private const double FrameThickness = 1;

    /// <summary>The side length of a grip handle.</summary>
    private const double GripSize = 4;

    /// <summary>The distance from the handle position to the corner of its grip.</summary>
    private const double GripOffset = GripSize / 2;

    /// <summary>The divisor that yields the middle of an extent.</summary>
    private const double HalvingDivisor = 2;

    /// <summary>The pen used for the selection frame.</summary>
    private static readonly Pen FramePen = new(Brushes.Gray, FrameThickness);

    /// <summary>The selection bounds.</summary>
    private Rect _selection = Rect.Empty;

    /// <summary>The bounds previewed while dragging.</summary>
    private Rect _preview = Rect.Empty;

    /// <summary>The stroke previewed while collecting.</summary>
    private Stroke? _stroke;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasOverlay"/> class.</summary>
    internal InkCanvasOverlay() => IsHitTestVisible = false;

    /// <summary>Updates what the overlay draws.</summary>
    /// <param name="selection">The selection bounds, or empty.</param>
    /// <param name="preview">The dragged bounds, or empty.</param>
    /// <param name="stroke">The stroke being collected, or <see langword="null"/>.</param>
    internal void Update(Rect selection, Rect preview, Stroke? stroke)
    {
        _selection = selection;
        _preview = preview;
        _stroke = stroke;
        InvalidateVisual();
    }

    /// <summary>Draws the selection, the preview and the stroke.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        _stroke?.Draw(drawingContext);
        DrawFrame(drawingContext, _selection, drawHandles: true);
        DrawFrame(drawingContext, _preview, drawHandles: false);
    }

    /// <summary>Draws a frame with optional handles.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The frame bounds.</param>
    /// <param name="drawHandles">Whether to draw the grip handles.</param>
    private static void DrawFrame(DrawingContext drawingContext, Rect bounds, bool drawHandles)
    {
        if (bounds.IsEmpty)
        {
            return;
        }

        drawingContext.DrawRectangle(null, FramePen, bounds);
        if (!drawHandles)
        {
            return;
        }

        var midX = bounds.Left + (bounds.Width / HalvingDivisor);
        var midY = bounds.Top + (bounds.Height / HalvingDivisor);
        double[] xs = [bounds.Left, midX, bounds.Right];
        double[] ys = [bounds.Top, midY, bounds.Bottom];
        for (var row = 0; row < ys.Length; row++)
        {
            for (var column = 0; column < xs.Length; column++)
            {
                if (row != 1 || column != 1)
                {
                    drawingContext.DrawRectangle(Brushes.White, FramePen, new(xs[column] - GripOffset, ys[row] - GripOffset, GripSize, GripSize));
                }
            }
        }
    }
}
