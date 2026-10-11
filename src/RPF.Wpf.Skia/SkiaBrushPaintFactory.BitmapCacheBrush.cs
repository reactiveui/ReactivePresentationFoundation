// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Snapshots bitmap-cache content on each paint using bounded raster storage.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>Creates a cache brush while sharing nested brush recursion limits.</summary>
    /// <param name="brush">The live cache brush.</param>
    /// <param name="bounds">The destination sizing bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateBitmapCacheBrush(BitmapCacheBrush brush, Rect bounds)
    {
        var active = _activeDrawingBrushes ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!active.Add(brush))
        {
            throw new InvalidOperationException("A bitmap cache brush contains a recursive resource graph.");
        }

        try
        {
            if (active.Count > MaximumBrushDepth)
            {
                throw new NotSupportedException("Tile brush graphs cannot exceed 64 nested brushes.");
            }

            return RasterizeBitmapCacheBrush(brush, bounds);
        }
        finally
        {
            _ = active.Remove(brush);
        }
    }

    /// <summary>Normalizes cache content before mapping its pixels to destination size at the origin.</summary>
    /// <param name="brush">The live cache brush.</param>
    /// <param name="bounds">The destination sizing bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint RasterizeBitmapCacheBrush(BitmapCacheBrush brush, Rect bounds)
    {
        if (brush.Target is not { } visual || !UsableImageRect(bounds))
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        visual.VerifyAccess();
        var scale = GetBitmapCacheScale(brush, visual);

        // Nonfinite scales cannot define a finite native surface; reject them as empty deterministically.
        if (!double.IsFinite(scale) || scale <= 0)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var content = VisualTreeHelper.GetDescendantBounds(visual);
        if (!UsableImageRect(content))
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        // Cap before multiplication so even very large finite scales cannot overflow allocation sizing.
        var resolution = Math.Min(scale, MaximumTileEdge / Math.Max(content.Width, content.Height));
        var width = Math.Clamp((int)Math.Ceiling(content.Width * resolution), 1, MaximumTileEdge);
        var height = Math.Clamp((int)Math.Ceiling(content.Height * resolution), 1, MaximumTileEdge);
        var pixels = (long)width * height;
        if (pixels > MaximumDrawingTilePixels - _activeDrawingTilePixels)
        {
            throw new NotSupportedException("Nested tile brushes cannot exceed 16,777,216 live pixels.");
        }

        _activeDrawingTilePixels += pixels;
        try
        {
            using SKBitmap tile = new(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (SKCanvas canvas = new(tile))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Scale((float)resolution, (float)resolution);
                canvas.Translate((float)-content.X, (float)-content.Y);
                SkiaVisualRenderer.PaintBitmapCacheVisual(canvas, visual);
            }

            var placement = new SKMatrix
            {
                ScaleX = (float)(bounds.Width / width),
                ScaleY = (float)(bounds.Height / height),
                Persp2 = 1,
            };
            using var shader = SKShader.CreateBitmap(tile, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
            using var transformed = shader.WithLocalMatrix(placement);
            return new SKPaint { Color = SKColors.White, IsAntialias = SkiaHintState.Antialias, Shader = transformed };
        }
        finally
        {
            _activeDrawingTilePixels -= pixels;
        }
    }

    /// <summary>Resolves explicit, target-owned or default cache resolution.</summary>
    /// <param name="brush">The live brush.</param>
    /// <param name="visual">The source visual.</param>
    /// <returns>The requested raster scale.</returns>
    private static double GetBitmapCacheScale(BitmapCacheBrush brush, Visual visual) =>
        (brush.BitmapCache ?? (visual as UIElement)?.CacheMode as BitmapCache)?.RenderAtScale ?? 1;
}
