// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Strokes that Skia cannot draw with its own stroker.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Draws the stroke of a geometry as the filled outline of its widened path when Skia cannot draw the pen itself.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="geometry">The stroked geometry.</param>
    /// <param name="pen">The pen, which has a brush.</param>
    /// <param name="bounds">The bounds that map the brush.</param>
    /// <returns>True when the stroke was drawn; false when the pen is one that Skia draws itself.</returns>
    private static bool TryDrawWidenedStroke(SKCanvas canvas, Geometry geometry, Pen pen, Rect bounds)
    {
        if (!SkiaPenStyle.RequiresWidening(pen))
        {
            return false;
        }

        var widened = geometry.GetWidenedPathGeometry(pen);
        if (widened.Figures is not { Count: > 0 })
        {
            return true;
        }

        if (pen.Brush is not { } brush)
        {
            return true;
        }

        using var paint = SkiaBrushPaintFactory.Acquire(brush, bounds);
        using var path = CreateGeometryPath(widened, filledFiguresOnly: false);
        canvas.DrawPath(path, paint.Paint);
        return true;
    }
}
