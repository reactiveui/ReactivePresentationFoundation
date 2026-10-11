// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Replays retained content for hidden bitmap cache target roots.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Paints root-local cache content while retaining ordinary descendant traversal.</summary>
    /// <param name="visual">The guarded cache target.</param>
    /// <param name="canvas">The normalized cache canvas.</param>
    private void RenderBitmapCacheRoot(Visual visual, SKCanvas canvas)
    {
        if (visual is not UIElement { Visibility: not Visibility.Visible })
        {
            RenderVisualContent(visual, canvas);
            return;
        }

        if (VisualTreeHelper.GetDrawing(visual) is { } drawing)
        {
            ValidateBrushDrawing(drawing);
            PaintBrushDrawing(canvas, drawing);
        }

        foreach (var child in visual.DrawingChildren)
        {
            RenderVisual(child, canvas);
        }
    }
}
