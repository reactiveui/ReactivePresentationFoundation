// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia;

/// <summary>Keeps the rasterized tile of a frozen drawing brush between frames when <c>RenderOptions.CachingHint</c> asks for it.</summary>
internal static partial class SkiaBrushPaintFactory
{
    /// <summary>The tiles of the brushes that ask for caching.</summary>
    private static readonly ConditionalWeakTable<TileBrush, CachedTile> CachedTiles = [];

    /// <summary>The invalidation counters of the visuals that brushes show; the counter lives as long as its visual.</summary>
    private static readonly ConditionalWeakTable<Visual, VisualWatch> VisualWatches = [];

    /// <summary>The number of drawing tiles painted since the process started.</summary>
    private static long _drawingTileRenders;

    /// <summary>The number of raster image tiles painted since the process started.</summary>
    private static long _rasterTileRenders;

    /// <summary>The number of visual tiles painted since the process started.</summary>
    private static long _visualTileRenders;

    /// <summary>Gets the number of drawing tiles that were painted, which a cached tile does not count again.</summary>
    internal static long DrawingTileRenders => Interlocked.Read(ref _drawingTileRenders);

    /// <summary>Gets the number of raster image tiles that were painted, which a cached tile does not count again.</summary>
    internal static long RasterTileRenders => Interlocked.Read(ref _rasterTileRenders);

    /// <summary>Gets the number of visual tiles that were painted, which a cached tile does not count again.</summary>
    internal static long VisualTileRenders => Interlocked.Read(ref _visualTileRenders);

    /// <summary>Checks whether the tile of a brush may be kept: the brush asks for caching and neither it nor its content can change.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="drawing">The content.</param>
    /// <returns>Whether the tile can be cached.</returns>
    private static bool IsTileCacheable(TileBrush brush, Drawing drawing) =>
        RenderOptions.GetCachingHint(brush) == CachingHint.Cache && brush.IsFrozen && drawing.IsFrozen;

    /// <summary>Checks whether the tile of a raster image brush may be kept: the brush asks for caching and the bitmap cannot change.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="source">The bitmap.</param>
    /// <returns>Whether the tile can be cached.</returns>
    private static bool IsRasterTileCacheable(TileBrush brush, ImageSource source) =>
        RenderOptions.GetCachingHint(brush) == CachingHint.Cache && source.IsFrozen;

    /// <summary>Checks whether the tile of a visual brush may be kept: the brush asks for caching; the tile is repainted when the visual is invalidated.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>Whether the tile can be cached.</returns>
    private static bool IsVisualTileCacheable(TileBrush brush) => RenderOptions.GetCachingHint(brush) == CachingHint.Cache;

    /// <summary>Finds the kept tile that serves a brush without painting or decoding anything.</summary>
    /// <param name="brush">The tile brush.</param>
    /// <param name="bounds">The painted bounds.</param>
    /// <param name="viewport">Receives the target rectangle of the kept tile.</param>
    /// <returns>The kept entry, or null when the brush has no tile that serves it.</returns>
    private static CachedTile? FindKeptTile(TileBrush brush, Rect bounds, out Rect viewport)
    {
        viewport = Rect.Empty;
        return brush switch
        {
            DrawingBrush drawing => FindKeptDrawingTile(drawing, drawing.Drawing, bounds, out viewport),
            ImageBrush { ImageSource: DrawingImage vector } image => FindKeptDrawingTile(image, vector.Drawing, bounds, out viewport),
            ImageBrush { ImageSource: { } source } image => FindKeptRasterTile(image, source, bounds, out viewport),
            VisualBrush visual => FindKeptVisualTile(visual, bounds, out viewport),
            _ => null,
        };
    }

    /// <summary>Reads the invalidation version of a visual, which changes whenever the visual or a descendant is invalidated.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The version.</returns>
    private static long GetVisualVersion(Visual visual) => VisualWatches.GetValue(visual, static key => new VisualWatch(key)).Version;

    /// <summary>Finds the cached tile of a brush when the size it is drawn at stays within the invalidation thresholds of the brush.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    /// <param name="content">The identity of the content the tile shows.</param>
    /// <param name="version">The version of the content; a live visual changes it whenever it is invalidated.</param>
    /// <returns>The tile, or null when it has to be painted again.</returns>
    private static CachedTile? TryGetCachedTile(TileBrush brush, Rect viewbox, Rect viewport, object content, long version) =>
        CachedTiles.TryGetValue(brush, out var cached) && cached.CanServe(brush, viewbox, viewport, content, version) ? cached : null;

    /// <summary>Keeps a painted tile for the next frame.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="tile">The tile; the cache owns it from now on.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    /// <param name="content">The identity of the content the tile shows.</param>
    /// <param name="version">The version of the content.</param>
    /// <param name="contentBounds">The bounds of the content that the viewbox was resolved against.</param>
    private static void CacheTile(TileBrush brush, SKBitmap tile, Rect viewbox, Rect viewport, object content, long version, Rect contentBounds)
    {
        tile.SetImmutable();
        CachedTiles.AddOrUpdate(brush, new(tile, viewbox, viewport.Width, viewport.Height, content, version, brush.Stretch, brush.AlignmentX, brush.AlignmentY, contentBounds));
    }

    /// <summary>Counts a painted raster image tile.</summary>
    private static void CountRasterTileRender() => _ = Interlocked.Increment(ref _rasterTileRenders);

    /// <summary>Counts a painted visual tile.</summary>
    private static void CountVisualTileRender() => _ = Interlocked.Increment(ref _visualTileRenders);

    /// <summary>Counts a painted drawing tile.</summary>
    private static void CountDrawingTileRender() => _ = Interlocked.Increment(ref _drawingTileRenders);

    /// <summary>The rectangles that map a brush onto its painted bounds.</summary>
    /// <param name="Viewbox">The source rectangle.</param>
    /// <param name="Viewport">The target rectangle.</param>
    /// <param name="Bounds">The painted bounds.</param>
    private readonly record struct TileMapping(Rect Viewbox, Rect Viewport, Rect Bounds);

    /// <summary>The values a paint around a tile depends on, so that an unchanged key keeps the paint.</summary>
    /// <param name="Matrix">The local matrix of the shader.</param>
    /// <param name="Alpha">The opacity of the brush as an alpha channel.</param>
    /// <param name="TileX">The horizontal tile mode.</param>
    /// <param name="TileY">The vertical tile mode.</param>
    /// <param name="Antialias">Whether the paint smooths edges.</param>
    private readonly record struct PaintKey(SKMatrix Matrix, byte Alpha, SKShaderTileMode TileX, SKShaderTileMode TileY, bool Antialias);

    /// <summary>Counts the invalidations of one visual and of its descendants, which report to it through their parents.</summary>
    private sealed class VisualWatch
    {
        /// <summary>Initializes a new instance of the <see cref="VisualWatch"/> class and subscribes to the visual.</summary>
        /// <param name="visual">The watched visual; the watch does not keep it alive.</param>
        internal VisualWatch(Visual visual) => visual.Invalidated += OnInvalidated;

        /// <summary>Gets the number of invalidations seen.</summary>
        internal long Version { get; private set; }

        /// <summary>Counts one invalidation.</summary>
        /// <param name="sender">The visual.</param>
        /// <param name="e">The event data.</param>
        private void OnInvalidated(object? sender, EventArgs e) => Version++;
    }

    /// <summary>A paint around a kept tile with the shader it uses; both are released when the entry that holds them is collected.</summary>
    private sealed class KeptPaint
    {
        /// <summary>Initializes a new instance of the <see cref="KeptPaint"/> class.</summary>
        /// <param name="tile">The immutable tile.</param>
        /// <param name="key">The values the paint is built from.</param>
        internal KeptPaint(SKBitmap tile, in PaintKey key)
        {
            Key = key;
            using var bitmapShader = SKShader.CreateBitmap(tile, key.TileX, key.TileY);
            Shader = bitmapShader.WithLocalMatrix(key.Matrix);
            Paint = new() { Color = SKColors.White.WithAlpha(key.Alpha), IsAntialias = key.Antialias, Shader = Shader };
        }

        /// <summary>Gets the values the paint was built from.</summary>
        internal PaintKey Key { get; }

        /// <summary>Gets the shader that places the tile; the paint holds it too.</summary>
        internal SKShader Shader { get; }

        /// <summary>Gets the shared paint, which a caller must not change or dispose.</summary>
        internal SKPaint Paint { get; }

        /// <summary>Creates a paint that a caller may change and dispose; it uses the kept shader.</summary>
        /// <returns>The owned paint.</returns>
        internal SKPaint CreateOwnedPaint() => new() { Color = SKColors.White.WithAlpha(Key.Alpha), IsAntialias = Key.Antialias, Shader = Shader };
    }

    /// <summary>A tile that was painted for a viewport size.</summary>
    /// <param name="Tile">The pixels.</param>
    /// <param name="Viewbox">The source rectangle the tile shows.</param>
    /// <param name="ViewportWidth">The width of the viewport the tile was painted for.</param>
    /// <param name="ViewportHeight">The height of the viewport the tile was painted for.</param>
    /// <param name="Content">The identity of the content the tile shows.</param>
    /// <param name="Version">The version of the content when the tile was painted.</param>
    /// <param name="Stretch">The stretch the tile was painted with.</param>
    /// <param name="AlignmentX">The horizontal alignment the tile was painted with.</param>
    /// <param name="AlignmentY">The vertical alignment the tile was painted with.</param>
    /// <param name="ContentBounds">The bounds of the content that the viewbox was resolved against, which a frozen content keeps.</param>
    private sealed record CachedTile(
        SKBitmap Tile,
        Rect Viewbox,
        double ViewportWidth,
        double ViewportHeight,
        object Content,
        long Version,
        Stretch Stretch,
        AlignmentX AlignmentX,
        AlignmentY AlignmentY,
        Rect ContentBounds)
    {
        /// <summary>The paint and shader that wrap the tile; replaced as a whole and never changed, so a draw on another thread keeps the one it took.</summary>
        private KeptPaint? _paint;

        /// <summary>Gets the paint that wraps the tile for a brush and bounds; it is rebuilt only when the mapping, the opacity, the tile modes or the antialias hint changed.</summary>
        /// <param name="brush">The brush.</param>
        /// <param name="bounds">The painted bounds.</param>
        /// <param name="viewport">The target rectangle.</param>
        /// <returns>The kept paint, shared by every draw until the brush or the hint changes; this entry owns it and it is finalized with the entry.</returns>
        internal KeptPaint GetPaint(TileBrush brush, Rect bounds, Rect viewport)
        {
            var key = CreatePaintKey(Tile, brush, bounds, viewport);
            var kept = Volatile.Read(ref _paint);
            if (kept is not null && kept.Key.Equals(key))
            {
                return kept;
            }

            kept = new(Tile, key);
            Volatile.Write(ref _paint, kept);
            return kept;
        }

        /// <summary>Checks that the tile can still be used: the same content and a size that changed by less than the invalidation thresholds.</summary>
        /// <param name="brush">The brush that holds the thresholds.</param>
        /// <param name="viewbox">The source rectangle.</param>
        /// <param name="viewport">The target rectangle.</param>
        /// <param name="content">The identity of the content.</param>
        /// <param name="version">The version of the content.</param>
        /// <returns>Whether the tile serves the viewport.</returns>
        internal bool CanServe(TileBrush brush, Rect viewbox, Rect viewport, object content, long version)
        {
            if (!Viewbox.Equals(viewbox) || !ReferenceEquals(Content, content) || Version != version ||
                Stretch != brush.Stretch || AlignmentX != brush.AlignmentX || AlignmentY != brush.AlignmentY)
            {
                return false;
            }

            var minimum = RenderOptions.GetCacheInvalidationThresholdMinimum(brush);
            var maximum = RenderOptions.GetCacheInvalidationThresholdMaximum(brush);
            var horizontal = viewport.Width / ViewportWidth;
            var vertical = viewport.Height / ViewportHeight;
            return horizontal >= minimum && horizontal <= maximum && vertical >= minimum && vertical <= maximum;
        }
    }
}
