// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.Effects;

namespace RPF.Wpf.Skia;

/// <summary>Renders the full resolution WPF software Gaussian and shadow kernels.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>Holds at most one filtered image per live visual, invalidated with the subtree.</summary>
    private static readonly ConditionalWeakTable<Visual, SkiaBitmapCacheEntry> SoftwareLayers = new();

    /// <summary>Includes nested effect halos without changing the geometric bounds used for hit testing.</summary>
    /// <param name="visual">The layer owner.</param>
    /// <returns>Descendant output extending beyond the underlying drawing.</returns>
    private static Rect GetDescendantEffectBounds(Visual visual)
    {
        var bounds = Rect.Empty;
        foreach (var child in visual.DrawingChildren)
        {
            var affected = GetDescendantEffectBounds(child);
            if (VisualTreeHelper.GetEffect(child) is { } effect)
            {
                affected.Union(VisualTreeHelper.GetDescendantBounds(child));
                affected = SkiaEffectPaints.GetRenderBounds(effect, affected);
            }

            if (!affected.IsEmpty)
            {
                bounds.Union(PositionBounds(child, affected));
            }
        }

        return bounds;
    }

    /// <summary>Reproduces the single precision rotation length used by WpfGfx before truncating device distances.</summary>
    /// <param name="visual">A retained visual with a possible rotate transform.</param>
    /// <returns>The ratio of the native rotation length to a mathematically unit rotation.</returns>
    private static float GetRotationScale(Visual visual)
    {
        if (VisualTreeHelper.GetTransform(visual) is not RotateTransform rotation)
        {
            return 1;
        }

        // DirectXMath XMScalarSinCos minimax coefficients used by XMMatrixRotationZ (Microsoft, MIT).
        ReadOnlySpan<float> sine = [-2.3889859E-08F, 2.7525562E-06F, -0.00019840874F, 0.0083333310F, -0.16666667F, 1F];
        ReadOnlySpan<float> cosine = [-2.6051615E-07F, 2.4760495E-05F, -0.0013888378F, 0.041666638F, -0.5F, 1F];
        var radians = float.DegreesToRadians((float)rotation.Angle);
        var reduced = MathF.Abs(radians - (MathF.Tau * MathF.Round(radians / MathF.Tau)));
        var angle = Math.Min(reduced, MathF.PI - reduced);
        var squared = angle * angle;
        var sin = sine[0];
        var cos = cosine[0];
        for (var i = 1; i < sine.Length; i++)
        {
            sin = (sin * squared) + sine[i];
            cos = (cos * squared) + cosine[i];
        }

        sin *= angle;
        return MathF.Sqrt((sin * sin) + (cos * cos));
    }

    /// <summary>Attempts to draw a software effect inside the bounded layer size.</summary>
    /// <param name="visual">The affected visual.</param>
    /// <param name="canvas">The destination.</param>
    /// <param name="effect">The effect parameters.</param>
    /// <param name="prepared">Previously recorded drawing commands.</param>
    /// <returns>Whether the effect was drawn.</returns>
    private bool TryRenderSoftwareLayer(Visual visual, SKCanvas canvas, Effect effect, IReadOnlyList<DrawCommand>? prepared)
    {
        var matrix = canvas.TotalMatrix;
        var scaleX = MathF.Sqrt((matrix.ScaleX * matrix.ScaleX) + (matrix.SkewY * matrix.SkewY));
        var scaleY = MathF.Sqrt((matrix.SkewX * matrix.SkewX) + (matrix.ScaleY * matrix.ScaleY));
        if (!(scaleX > 0) || !(scaleY > 0))
        {
            return false;
        }

        var entry = SoftwareLayers.GetValue(visual, static key => new SkiaBitmapCacheEntry(key));
        var image = entry.GetValid(scaleX, scaleY, out var grid);
        if (image is null)
        {
            if (!TryCreateGrid(visual, scaleX, scaleY, out grid))
            {
                return false;
            }

            image = CreateSoftwareLayer(visual, effect, entry, grid, prepared);
        }

        DrawCacheImage(canvas, image, grid, null);
        return true;
    }

    /// <summary>Rasterizes unfiltered content and applies the effect before ancestor opacity and clipping.</summary>
    /// <param name="visual">The affected visual.</param>
    /// <param name="effect">The software effect.</param>
    /// <param name="entry">The cache owner.</param>
    /// <param name="grid">Pixel bounds.</param>
    /// <param name="prepared">Previously recorded drawing commands.</param>
    /// <returns>The filtered layer.</returns>
    private SKImage CreateSoftwareLayer(Visual visual, Effect effect, SkiaBitmapCacheEntry entry, in SkiaBitmapCacheEntry.Grid grid, IReadOnlyList<DrawCommand>? prepared)
    {
        entry.BeginRender();
        var liveBefore = _liveContent;
        using var layer = new SKBitmap(grid.Width, grid.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var target = new SKCanvas(layer))
        {
            target.Clear(SKColors.Transparent);
            target.Translate(-grid.Left, -grid.Top);
            target.Scale((float)grid.ScaleX, (float)grid.ScaleY);
            RenderVisualContent(visual, target, prepared);
        }

        SoftwareEffectKernel.Apply(layer, effect, Math.Min(grid.ScaleX, grid.ScaleY) * GetRotationScale(visual));
        layer.SetImmutable();
        var image = SKImage.FromBitmap(layer);
        entry.Store(image, grid, _liveContent == liveBefore);
        return image;
    }
}
