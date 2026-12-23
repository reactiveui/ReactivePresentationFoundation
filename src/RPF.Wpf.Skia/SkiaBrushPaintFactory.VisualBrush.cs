// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Rasterizes visual content with the shared tile mapping and allocation budget.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>Creates a visual tile, rejecting recursive brush references.</summary>
    /// <param name="brush">The live visual brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint CreateVisualBrush(VisualBrush brush, Rect bounds)
    {
        var active = _activeDrawingBrushes ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!active.Add(brush))
        {
            throw new InvalidOperationException("A visual brush contains a recursive resource graph.");
        }

        try
        {
            if (active.Count > MaximumBrushDepth)
            {
                throw new NotSupportedException("Tile brush graphs cannot exceed 64 nested brushes.");
            }

            return RasterizeVisualBrush(brush, bounds);
        }
        finally
        {
            _ = active.Remove(brush);
        }
    }

    /// <summary>Finds the kept tile that serves a visual brush while the visual is unchanged, without painting.</summary>
    /// <param name="brush">The live visual brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">Receives the target rectangle.</param>
    /// <returns>The kept entry, or null when the tile has to be painted.</returns>
    private static CachedTile? FindKeptVisualTile(VisualBrush brush, Rect bounds, out Rect viewport)
    {
        viewport = Rect.Empty;
        if (brush.Visual is not { } visual || !IsVisualTileCacheable(brush) || !CachedTiles.TryGetValue(brush, out var cached))
        {
            return null;
        }

        // CanServe checks the source identity and invalidation version before this mapping can be reused.
        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, cached.ContentBounds);
        viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        return UsableImageRect(viewbox) && UsableImageRect(viewport) && cached.CanServe(brush, viewbox, viewport, visual, GetVisualVersion(visual)) ? cached : null;
    }

    /// <summary>Maps positioned visual bounds and plays the existing visual traversal.</summary>
    /// <param name="brush">The live brush.</param>
    /// <param name="bounds">The destination bounds.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint RasterizeVisualBrush(VisualBrush brush, Rect bounds)
    {
        if (brush.Visual is not { } visual)
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var contentBounds = SkiaVisualRenderer.GetBrushVisualBounds(visual);
        var viewbox = ImageBrushRect(brush.Viewbox, brush.ViewboxUnits, contentBounds);
        var viewport = ImageBrushRect(brush.Viewport, brush.ViewportUnits, bounds);
        if (!UsableImageRect(contentBounds) || !UsableImageRect(viewbox) || !UsableImageRect(viewport))
        {
            return CreateSolid(Colors.Transparent, 1);
        }

        var cacheable = IsVisualTileCacheable(brush);
        var version = cacheable ? GetVisualVersion(visual) : 0;
        if (cacheable && TryGetCachedTile(brush, viewbox, viewport, visual, version) is { } cached)
        {
            return cached.GetPaint(brush, bounds, viewport).CreateOwnedPaint();
        }

        var resolution = Math.Min(1, MaximumTileEdge / Math.Max(viewport.Width, viewport.Height));
        var width = Math.Clamp((int)Math.Ceiling(viewport.Width * resolution), 1, MaximumTileEdge);
        var height = Math.Clamp((int)Math.Ceiling(viewport.Height * resolution), 1, MaximumTileEdge);
        var pixels = (long)width * height;
        if (pixels > MaximumDrawingTilePixels - _activeDrawingTilePixels)
        {
            throw new NotSupportedException("Nested tile brushes cannot exceed 16,777,216 live pixels.");
        }

        _activeDrawingTilePixels += pixels;
        try
        {
            var mapping = new TileMapping(viewbox, viewport, bounds);
            return PaintVisualTile(new(width, height), brush, visual, in mapping, contentBounds, cacheable, version);
        }
        finally
        {
            _activeDrawingTilePixels -= pixels;
        }
    }

    /// <summary>Paints a visual tile and creates its paint, handing the tile to the cache when it may be kept.</summary>
    /// <param name="size">The tile size in pixels.</param>
    /// <param name="brush">The live brush.</param>
    /// <param name="visual">The source visual.</param>
    /// <param name="mapping">The source rectangle, the target rectangle and the painted bounds.</param>
    /// <param name="contentBounds">The visual bounds used to resolve the viewbox before painting.</param>
    /// <param name="cacheable">Whether the tile is kept for the next frame.</param>
    /// <param name="version">The invalidation version of the visual before painting.</param>
    /// <returns>The owned paint.</returns>
    private static SKPaint PaintVisualTile(SKSizeI size, VisualBrush brush, Visual visual, in TileMapping mapping, Rect contentBounds, bool cacheable, long version)
    {
        SKBitmap? tile = new(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        try
        {
            PaintVisualBrushTile(tile, brush, visual, mapping.Viewbox, mapping.Viewport);
            CountVisualTileRender();
            if (!cacheable)
            {
                return CreateImageBrushPaint(tile, brush, mapping.Bounds, mapping.Viewport);
            }

            var kept = tile;
            tile = null;
            CacheTile(brush, kept, mapping.Viewbox, mapping.Viewport, visual, version, contentBounds);
            return CreateImageBrushPaint(kept, brush, mapping.Bounds, mapping.Viewport);
        }
        finally
        {
            tile?.Dispose();
        }
    }

    /// <summary>Paints visual coordinates through the tile's stretch and alignment.</summary>
    /// <param name="tile">The destination pixels.</param>
    /// <param name="brush">The live brush.</param>
    /// <param name="visual">The source visual.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The destination rectangle.</param>
    private static void PaintVisualBrushTile(SKBitmap tile, VisualBrush brush, Visual visual, Rect viewbox, Rect viewport)
    {
        using SKCanvas canvas = new(tile);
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
        SkiaVisualRenderer.PaintBrushVisual(canvas, visual);
    }
}
