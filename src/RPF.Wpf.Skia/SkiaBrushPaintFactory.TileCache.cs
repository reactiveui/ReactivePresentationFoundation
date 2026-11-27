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

    /// <summary>The number of drawing tiles painted since the process started.</summary>
    private static long _drawingTileRenders;

    /// <summary>Gets the number of drawing tiles that were painted, which a cached tile does not count again.</summary>
    internal static long DrawingTileRenders => Interlocked.Read(ref _drawingTileRenders);

    /// <summary>Checks whether the tile of a brush may be kept: the brush asks for caching and neither it nor its content can change.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="drawing">The content.</param>
    /// <returns>Whether the tile can be cached.</returns>
    private static bool IsTileCacheable(TileBrush brush, Drawing drawing) =>
        RenderOptions.GetCachingHint(brush) == CachingHint.Cache && brush.IsFrozen && drawing.IsFrozen;

    /// <summary>Finds the cached tile of a brush when the size it is drawn at stays within the invalidation thresholds of the brush.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    /// <returns>The tile, or null when it has to be painted again.</returns>
    private static SKBitmap? TryGetCachedTile(TileBrush brush, Rect viewbox, Rect viewport) =>
        CachedTiles.TryGetValue(brush, out var cached) && cached.CanServe(brush, viewbox, viewport) ? cached.Tile : null;

    /// <summary>Keeps a painted tile for the next frame.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="tile">The tile; the cache owns it from now on.</param>
    /// <param name="viewbox">The source rectangle.</param>
    /// <param name="viewport">The target rectangle.</param>
    private static void CacheTile(TileBrush brush, SKBitmap tile, Rect viewbox, Rect viewport)
    {
        tile.SetImmutable();
        CachedTiles.AddOrUpdate(brush, new(tile, viewbox, viewport.Width, viewport.Height));
    }

    /// <summary>Counts a painted drawing tile.</summary>
    private static void CountDrawingTileRender() => _ = Interlocked.Increment(ref _drawingTileRenders);

    /// <summary>A tile that was painted for a viewport size.</summary>
    /// <param name="Tile">The pixels.</param>
    /// <param name="Viewbox">The source rectangle the tile shows.</param>
    /// <param name="ViewportWidth">The width of the viewport the tile was painted for.</param>
    /// <param name="ViewportHeight">The height of the viewport the tile was painted for.</param>
    private sealed record CachedTile(SKBitmap Tile, Rect Viewbox, double ViewportWidth, double ViewportHeight)
    {
        /// <summary>Checks that the tile can still be used: the same content and a size that changed by less than the invalidation thresholds.</summary>
        /// <param name="brush">The brush that holds the thresholds.</param>
        /// <param name="viewbox">The source rectangle.</param>
        /// <param name="viewport">The target rectangle.</param>
        /// <returns>Whether the tile serves the viewport.</returns>
        internal bool CanServe(TileBrush brush, Rect viewbox, Rect viewport)
        {
            if (!Viewbox.Equals(viewbox))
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
