// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Rasterizes live retained drawings into bounded brush tiles.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>The maximum number of nested drawing brushes.</summary>
    private const int MaximumBrushDepth = 64;

    /// <summary>The aggregate live drawing tile pixel budget.</summary>
    private const long MaximumDrawingTilePixels = 16 * 1024 * 1024;

    /// <summary>The current thread's active brush path.</summary>
    [ThreadStatic]
    private static HashSet<Brush>? _activeDrawingBrushes;

    /// <summary>The current thread's live drawing tile pixels.</summary>
    [ThreadStatic]
    private static long _activeDrawingTilePixels;

    /// <summary>Creates a mapped drawing tile while rejecting recursive brush graphs.</summary>
    /// <param name="brush">The retained drawing brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateDrawingBrush(DrawingBrush brush, Rect bounds) => CreateDrawingTileBrush(brush, brush.Drawing, bounds);

    /// <summary>Finds the kept tile that serves a drawing brush before the drawing is validated or measured, since a frozen drawing keeps its bounds.</summary>
    /// <param name="brush">The tile brush.</param>
    /// <param name="drawing">The retained vector content, or null.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">Receives the target rectangle.</param>
    /// <returns>The kept entry, or null when the tile has to be painted.</returns>
    private static CachedTile? FindKeptDrawingTile(TileBrush brush, Drawing? drawing, Rect bounds, out Rect viewport)
    {
        viewport = Rect.Empty;
        if (drawing is null || !IsTileCacheable(brush, drawing) || !CachedTiles.TryGetValue(brush, out var cached) || !ReferenceEquals(cached.Content, drawing))
        {
            return null;
        }

        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, cached.ContentBounds);
        viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        return UsableImageRect(viewbox) && UsableImageRect(viewport) && cached.CanServe(brush, viewbox, viewport, drawing, 0) ? cached : null;
    }

    /// <summary>Shares recursion protection and tile playback for retained vector brushes.</summary>
    /// <param name="brush">The live tile brush.</param>
    /// <param name="drawing">The retained vector content.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateDrawingTileBrush(TileBrush brush, Drawing? drawing, Rect bounds)
    {
        var active = _activeDrawingBrushes ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!active.Add(brush))
        {
            throw new InvalidOperationException("A drawing brush contains a recursive resource graph.");
        }

        try
        {
            if (active.Count > MaximumBrushDepth)
            {
                throw new NotSupportedException("Drawing brush graphs cannot exceed 64 nested brushes.");
            }

            return RasterizeDrawingBrush(brush, drawing, bounds);
        }
        finally
        {
            _ = active.Remove(brush);
        }
    }

    /// <summary>Validates and plays drawing content directly into its mapped tile.</summary>
    /// <param name="brush">The retained drawing brush.</param>
    /// <param name="drawing">The retained vector content.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint RasterizeDrawingBrush(TileBrush brush, Drawing? drawing, Rect bounds)
    {
        if (drawing is null)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        if (FindKeptDrawingTile(brush, drawing, bounds, out var keptViewport) is { } kept)
        {
            return kept.GetPaint(brush, bounds, keptViewport).CreateOwnedPaint();
        }

        SkiaVisualRenderer.ValidateBrushDrawing(drawing);
        var contentBounds = drawing.Bounds;
        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, contentBounds);
        var viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        if (!UsableImageRect(contentBounds) || !UsableImageRect(viewbox) || !UsableImageRect(viewport))
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var resolution = Math.Min(1, MaximumTileEdge / Math.Max(viewport.Width, viewport.Height));
        var width = Math.Clamp((int)Math.Ceiling(viewport.Width * resolution), 1, MaximumTileEdge);
        var height = Math.Clamp((int)Math.Ceiling(viewport.Height * resolution), 1, MaximumTileEdge);
        var cacheable = IsTileCacheable(brush, drawing);
        if (cacheable && TryGetCachedTile(brush, viewbox, viewport, drawing, 0) is { } cached)
        {
            return cached.GetPaint(brush, bounds, viewport).CreateOwnedPaint();
        }

        var pixels = (long)width * height;
        if (pixels > MaximumDrawingTilePixels - _activeDrawingTilePixels)
        {
            throw new NotSupportedException("Nested drawing brush tiles cannot exceed 16,777,216 live pixels.");
        }

        _activeDrawingTilePixels += pixels;
        try
        {
            return PaintDrawingTile(brush, drawing, new(width, height), viewbox, viewport, bounds, cacheable);
        }
        finally
        {
            _activeDrawingTilePixels -= pixels;
        }
    }

    /// <summary>Paints a tile and creates its paint, handing the tile to the cache when it may be kept.</summary>
    /// <param name="brush">The retained drawing brush.</param>
    /// <param name="drawing">The retained vector content.</param>
    /// <param name="size">The tile size in pixels.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="cacheable">Whether the tile is kept for the next frame.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint PaintDrawingTile(TileBrush brush, Drawing drawing, SKSizeI size, Rect viewbox, Rect viewport, Rect bounds, bool cacheable)
    {
        SKBitmap? tile = new(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        try
        {
            PaintDrawingBrushTile(tile, brush, drawing, viewbox, viewport);
            CountDrawingTileRender();
            if (!cacheable)
            {
                return CreateImageBrushPaint(tile, brush, bounds, viewport);
            }

            var kept = tile;
            tile = null;
            CacheTile(brush, kept, viewbox, viewport, drawing, 0, drawing.Bounds);
            return CreateImageBrushPaint(kept, brush, bounds, viewport);
        }
        finally
        {
            tile?.Dispose();
        }
    }

    /// <summary>Paints retained drawing coordinates through the selected tile mapping.</summary>
    /// <param name="tile">The owned tile.</param>
    /// <param name="brush">The live brush.</param>
    /// <param name="drawing">The validated content.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    private static void PaintDrawingBrushTile(SKBitmap tile, TileBrush brush, Drawing drawing, Rect viewbox, Rect viewport)
    {
        using var canvas = new SKCanvas(tile);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale((float)(tile.Width / viewport.Width), (float)(tile.Height / viewport.Height));
        var (scaleX, scaleY) = ImageBrushScale(brush.Stretch, viewport.Width / viewbox.Width, viewport.Height / viewbox.Height);
        var alignmentX = brush.AlignmentX switch { AlignmentX.Left => 0, AlignmentX.Right => 1, _ => CenterAlignment };
        var alignmentY = brush.AlignmentY switch { AlignmentY.Top => 0, AlignmentY.Bottom => 1, _ => CenterAlignment };
        var x = (viewport.Width - (viewbox.Width * scaleX)) * alignmentX;
        var y = (viewport.Height - (viewbox.Height * scaleY)) * alignmentY;
        canvas.ClipRect(new((float)x, (float)y, (float)(x + (viewbox.Width * scaleX)), (float)(y + (viewbox.Height * scaleY))));
        canvas.Translate((float)x, (float)y);
        canvas.Scale((float)scaleX, (float)scaleY);
        canvas.Translate((float)-viewbox.X, (float)-viewbox.Y);
        SkiaVisualRenderer.PaintBrushDrawing(canvas, drawing);
    }
}
