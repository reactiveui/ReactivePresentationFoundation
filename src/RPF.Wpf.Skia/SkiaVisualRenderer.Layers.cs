// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia;

/// <summary>Applies guideline snapping, effects and bitmap caching around a visual's content.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The largest cache bitmap edge in pixels.</summary>
    private const int MaximumCacheEdge = 8192;

    /// <summary>The largest cache bitmap area in pixels.</summary>
    private const long MaximumCacheArea = 16L * 1024 * 1024;

    /// <summary>The margin added around cached content so antialiased edges are kept, in device pixels.</summary>
    private const double CacheMargin = 1;

    /// <summary>The cached subtrees keyed by visual.</summary>
    private static readonly ConditionalWeakTable<Visual, SkiaBitmapCacheEntry> CacheEntries = new();

    /// <summary>Counts content that can change without invalidating its owner, so it must not be cached.</summary>
    [ThreadStatic]
    private static int _liveContent;

    /// <summary>The device scale of the canvas the render started on, which is the DPI scale.</summary>
    private (double X, double Y) _rootScale = (1, 1);

    /// <summary>Records that live content was drawn.</summary>
    internal static void NoteLiveContent() => _liveContent++;

    /// <summary>Computes the pixel grid that covers a visual's rendered bounds.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="scaleX">The horizontal pixels per local unit.</param>
    /// <param name="scaleY">The vertical pixels per local unit.</param>
    /// <param name="grid">The grid.</param>
    /// <returns>Whether the visual has finite, non-empty bounds of a cacheable size.</returns>
    private static bool TryCreateGrid(Visual visual, double scaleX, double scaleY, out SkiaBitmapCacheEntry.Grid grid)
    {
        grid = default;
        var bounds = SkiaEffectPaints.GetRenderBounds(VisualTreeHelper.GetEffect(visual), VisualTreeHelper.GetDescendantBounds(visual));
        if (bounds.IsEmpty || !HasFiniteCoordinates(bounds))
        {
            return false;
        }

        var left = (int)Math.Floor((bounds.Left * scaleX) - CacheMargin);
        var top = (int)Math.Floor((bounds.Top * scaleY) - CacheMargin);
        var width = (int)Math.Ceiling((bounds.Right * scaleX) + CacheMargin) - left;
        var height = (int)Math.Ceiling((bounds.Bottom * scaleY) + CacheMargin) - top;
        if (width <= 0 || height <= 0 || width > MaximumCacheEdge || height > MaximumCacheEdge || (long)width * height > MaximumCacheArea)
        {
            return false;
        }

        grid = new(left, top, width, height, scaleX, scaleY);
        return true;
    }

    /// <summary>Draws a cache image at its local position.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="image">The cache image.</param>
    /// <param name="grid">The grid the image covers.</param>
    /// <param name="cache">The cache description.</param>
    private static void DrawCacheImage(SKCanvas canvas, SKImage image, in SkiaBitmapCacheEntry.Grid grid, BitmapCache cache)
    {
        var saved = canvas.Save();
        try
        {
            canvas.Translate((float)(grid.Left / grid.ScaleX), (float)(grid.Top / grid.ScaleY));
            canvas.Scale((float)(1 / grid.ScaleX), (float)(1 / grid.ScaleY));
            if (cache.SnapsToDevicePixels)
            {
                var matrix = canvas.TotalMatrix;
                if (matrix.SkewX == 0 && matrix.SkewY == 0)
                {
                    matrix.TransX = (float)SkiaGuidelinePlan.Snap(matrix.TransX);
                    matrix.TransY = (float)SkiaGuidelinePlan.Snap(matrix.TransY);
                    canvas.SetMatrix(matrix);
                }
            }

            canvas.DrawImage(image, 0, 0, SkiaHintState.ImageSampling);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Renders a visual's body once per guideline cell.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The canvas with offset and transform applied.</param>
    private void RenderGuidedVisual(Visual visual, SKCanvas canvas)
    {
        var xs = VisualTreeHelper.GetXSnappingGuidelines(visual);
        var ys = VisualTreeHelper.GetYSnappingGuidelines(visual);
        if (xs is not { Count: > 0 } && ys is not { Count: > 0 })
        {
            RenderVisualBody(visual, canvas);
            return;
        }

        var plan = SkiaGuidelinePlan.Create(canvas.TotalMatrix, SkiaGuidelinePlan.Read(xs, false), SkiaGuidelinePlan.Read(ys, false));
        if (plan is null)
        {
            RenderVisualBody(visual, canvas);
            return;
        }

        for (var cell = 0; cell < plan.Count; cell++)
        {
            var saved = canvas.Save();
            try
            {
                plan.Enter(canvas, cell);
                RenderVisualBody(visual, canvas);
            }
            finally
            {
                canvas.RestoreToCount(saved);
            }
        }
    }

    /// <summary>Replays a pushed guideline scope once per guideline cell.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="commands">The retained commands.</param>
    /// <param name="start">The first enclosed command.</param>
    /// <param name="end">The matching pop index.</param>
    /// <param name="guidelines">The pushed guidelines.</param>
    /// <param name="depth">The active nesting depth.</param>
    private void RenderGuidedCommands(SKCanvas canvas, IReadOnlyList<DrawCommand> commands, int start, int end, GuidelineSet guidelines, int depth)
    {
        var dynamic = HasDynamicGuidelines(guidelines);
        var plan = SkiaGuidelinePlan.Create(
            canvas.TotalMatrix,
            SkiaGuidelinePlan.Read(guidelines.GuidelinesX, dynamic),
            SkiaGuidelinePlan.Read(guidelines.GuidelinesY, dynamic));
        if (plan is null)
        {
            RenderCommands(canvas, commands, start, end, depth);
            return;
        }

        for (var cell = 0; cell < plan.Count; cell++)
        {
            var saved = canvas.Save();
            try
            {
                plan.Enter(canvas, cell);
                RenderCommands(canvas, commands, start, end, depth);
            }
            finally
            {
                canvas.RestoreToCount(saved);
            }
        }
    }

    /// <summary>Renders the content layer, from the bitmap cache when the visual has one.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderVisualLayer(Visual visual, SKCanvas canvas)
    {
        if (VisualTreeHelper.GetCacheMode(visual) is BitmapCache cache && TryRenderCached(visual, canvas, cache))
        {
            return;
        }

        RenderEffectedContent(visual, canvas);
    }

    /// <summary>Renders the content and applies the visual's effect to the whole subtree.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The target canvas.</param>
    private void RenderEffectedContent(Visual visual, SKCanvas canvas)
    {
        var effect = VisualTreeHelper.GetEffect(visual);
        var paint = effect is null ? null : SkiaEffectPaints.GetLayerPaint(effect, canvas.TotalMatrix);
        if (paint is null)
        {
            RenderVisualContent(visual, canvas);
            return;
        }

        var saved = canvas.SaveLayer(paint);
        try
        {
            RenderVisualContent(visual, canvas);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Draws a visual from its cached bitmap, rasterizing it first when stale.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="cache">The cache description.</param>
    /// <returns>Whether the cache path handled the visual.</returns>
    private bool TryRenderCached(Visual visual, SKCanvas canvas, BitmapCache cache)
    {
        var scaleX = _rootScale.X * cache.RenderAtScale;
        var scaleY = _rootScale.Y * cache.RenderAtScale;
        if (!(scaleX > 0) || !(scaleY > 0))
        {
            return false;
        }

        var entry = CacheEntries.GetValue(visual, static key => new SkiaBitmapCacheEntry(key));
        var image = entry.GetValid(scaleX, scaleY, out var grid);
        if (image is not null)
        {
            DrawCacheImage(canvas, image, grid, cache);
            return true;
        }

        if (!TryCreateGrid(visual, scaleX, scaleY, out grid))
        {
            return false;
        }

        image = RenderCacheImage(visual, entry, grid, cache);
        DrawCacheImage(canvas, image, grid, cache);
        return true;
    }

    /// <summary>Rasterizes a visual into a new cache image.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="entry">The cache entry.</param>
    /// <param name="grid">The pixel grid.</param>
    /// <param name="cache">The cache description.</param>
    /// <returns>The image, owned by the entry.</returns>
    private SKImage RenderCacheImage(Visual visual, SkiaBitmapCacheEntry entry, in SkiaBitmapCacheEntry.Grid grid, BitmapCache cache)
    {
        entry.BeginRender();
        var liveBefore = _liveContent;
        var hints = SkiaHintState.Current;
        if (!cache.EnableClearType && hints.TextRenderingMode is TextRenderingMode.Auto or TextRenderingMode.ClearType)
        {
            SkiaHintState.Current = hints with { TextRenderingMode = TextRenderingMode.Grayscale };
        }

        try
        {
            using var surface = SKSurface.Create(new SKImageInfo(grid.Width, grid.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            var target = surface.Canvas;
            target.Clear(SKColors.Transparent);
            target.Translate(-grid.Left, -grid.Top);
            target.Scale((float)grid.ScaleX, (float)grid.ScaleY);
            RenderEffectedContent(visual, target);
            var image = surface.Snapshot();
            entry.Store(image, grid, _liveContent == liveBefore);
            return image;
        }
        finally
        {
            SkiaHintState.Current = hints;
        }
    }
}
