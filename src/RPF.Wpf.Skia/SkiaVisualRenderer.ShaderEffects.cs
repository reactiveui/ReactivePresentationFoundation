// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Runs the pixel shaders of shader effects over the rendered content of a visual.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The largest edge of the surfaces a shader runs over, in pixels.</summary>
    private const int MaximumShaderEdge = 8192;

    /// <summary>The largest area of the surfaces a shader runs over, in pixels.</summary>
    private const long MaximumShaderArea = 16L * 1024 * 1024;

    /// <summary>Computes the pixel grid that covers the bounds of an effect output.</summary>
    /// <param name="bounds">The bounds in local units.</param>
    /// <param name="matrix">The current canvas matrix, which gives the device scale.</param>
    /// <param name="grid">The grid.</param>
    /// <returns>Whether the bounds are finite, not empty and of a size a shader can run over.</returns>
    private static bool TryCreateShaderGrid(Rect bounds, SKMatrix matrix, out SkiaShaderGrid grid)
    {
        grid = default;
        var scaleX = MathF.Sqrt((matrix.ScaleX * matrix.ScaleX) + (matrix.SkewY * matrix.SkewY));
        var scaleY = MathF.Sqrt((matrix.SkewX * matrix.SkewX) + (matrix.ScaleY * matrix.ScaleY));
        if (!(scaleX > 0) || !(scaleY > 0) || bounds.IsEmpty || !HasFiniteCoordinates(bounds))
        {
            return false;
        }

        var left = (int)Math.Floor(bounds.Left * scaleX);
        var top = (int)Math.Floor(bounds.Top * scaleY);
        var width = (int)Math.Ceiling(bounds.Right * scaleX) - left;
        var height = (int)Math.Ceiling(bounds.Bottom * scaleY) - top;
        if (width <= 0 || height <= 0 || width > MaximumShaderEdge || height > MaximumShaderEdge || (long)width * height > MaximumShaderArea)
        {
            return false;
        }

        grid = new(left, top, width, height, scaleX, scaleY);
        return true;
    }

    /// <summary>Rasterizes a brush that fills the whole grid, so that the brush maps onto the texture coordinates zero through one.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="grid">The pixel grid.</param>
    /// <returns>The premultiplied BGRA pixels.</returns>
    private static byte[] RasterizeShaderBrush(Brush brush, in SkiaShaderGrid grid)
    {
        using var bitmap = new SKBitmap(grid.CreateInfo());
        using var target = new SKCanvas(bitmap);
        target.Clear(SKColors.Transparent);
        target.Scale((float)grid.ScaleX, (float)grid.ScaleY);
        target.Translate((float)(-grid.Left / grid.ScaleX), (float)(-grid.Top / grid.ScaleY));
        var area = grid.GetLocalBounds();
        using var paint = SkiaBrushPaintFactory.Acquire(brush, area);
        target.DrawRect(new((float)area.Left, (float)area.Top, (float)area.Right, (float)area.Bottom), paint.Paint);
        return bitmap.Bytes;
    }

    /// <summary>Draws the output of a shader where the content was.</summary>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="output">The premultiplied BGRA pixels of the grid.</param>
    /// <param name="grid">The pixel grid.</param>
    private static void DrawShaderOutput(SKCanvas canvas, byte[] output, in SkiaShaderGrid grid)
    {
        using var image = SKImage.FromPixelCopy(grid.CreateInfo(), output);
        var saved = canvas.Save();
        try
        {
            canvas.Translate((float)(grid.Left / grid.ScaleX), (float)(grid.Top / grid.ScaleY));
            canvas.Scale((float)(1 / grid.ScaleX), (float)(1 / grid.ScaleY));
            canvas.DrawImage(image, 0, 0, SkiaHintState.ImageSampling);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Renders the content of a visual, runs the pixel shader of its effect over it, and draws the result.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="effect">The effect.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    /// <returns>Whether the shader ran. When it did not, nothing was drawn and the caller draws the content unchanged.</returns>
    private bool TryRenderShaderEffect(Visual visual, SKCanvas canvas, Effect effect, IReadOnlyList<DrawCommand>? prepared)
    {
        var executor = ShaderEffectExecutor.TryCreate(effect);
        if (executor is null || !TryCreateShaderGrid(executor.GetRenderBounds(VisualTreeHelper.GetDescendantBounds(visual)), canvas.TotalMatrix, out var grid))
        {
            return false;
        }

        var output = new byte[grid.Width * grid.Height * SkiaShaderGrid.BytesPerPixel];
        executor.Execute(grid.Width, grid.Height, RenderShaderInputs(visual, executor, in grid, prepared), output);
        DrawShaderOutput(canvas, output, in grid);
        return true;
    }

    /// <summary>Rasterizes the surfaces that the shader samples.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="executor">The shader executor.</param>
    /// <param name="grid">The pixel grid of the surfaces.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    /// <returns>The premultiplied BGRA pixels for each sampler register, which are null for a register the shader does not read.</returns>
    private byte[]?[] RenderShaderInputs(Visual visual, ShaderEffectExecutor executor, in SkiaShaderGrid grid, IReadOnlyList<DrawCommand>? prepared)
    {
        var inputs = new byte[]?[ShaderEffectExecutor.SamplerCount];
        byte[]? implicitInput = null;
        for (var register = 0; register < inputs.Length; register++)
        {
            if (!executor.IsSamplerUsed(register))
            {
                continue;
            }

            if (executor.IsImplicitInput(register))
            {
                implicitInput ??= RasterizeShaderContent(visual, in grid, prepared);
                inputs[register] = implicitInput;
            }
            else if (executor.GetSamplerBrush(register) is { } brush)
            {
                inputs[register] = RasterizeShaderBrush(brush, in grid);
            }
        }

        return inputs;
    }

    /// <summary>Rasterizes the content of a visual onto the grid.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="grid">The pixel grid.</param>
    /// <param name="prepared">The already recorded drawing, when present.</param>
    /// <returns>The premultiplied BGRA pixels.</returns>
    private byte[] RasterizeShaderContent(Visual visual, in SkiaShaderGrid grid, IReadOnlyList<DrawCommand>? prepared)
    {
        using var bitmap = new SKBitmap(grid.CreateInfo());
        using var target = new SKCanvas(bitmap);
        target.Clear(SKColors.Transparent);
        target.Scale((float)grid.ScaleX, (float)grid.ScaleY);
        target.Translate((float)(-grid.Left / grid.ScaleX), (float)(-grid.Top / grid.ScaleY));
        RenderVisualContent(visual, target, prepared);
        return bitmap.Bytes;
    }
}
