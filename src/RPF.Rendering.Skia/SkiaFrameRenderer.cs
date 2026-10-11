// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Rendering.Skia;

/// <summary>Renders portable frames using SkiaSharp's CPU raster surface.</summary>
public sealed class SkiaFrameRenderer : IFrameRenderer
{
    /// <inheritdoc/>
    public string BackendName => "SkiaSharp4.Cpu";

    /// <inheritdoc/>
    /// <param name = "width">The width value.</param>
    /// <param name = "height">The height value.</param>
    /// <param name = "background">The background value.</param>
    /// <param name = "rectangles">The rectangles value.</param>
    /// <returns>The operation result.</returns>
    public byte[] RenderPng(int width, int height, FrameColor background, ReadOnlySpan<FrameRectangle> rectangles)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        // Bound allocation before entering the native raster allocator.
        const long maximumPixels = 16_777_216;
        if ((long)width * height > maximumPixels)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "The raster surface is limited to 16 megapixels.");
        }

        foreach (var rectangle in rectangles)
        {
            if (!IsValid(rectangle))
            {
                throw new ArgumentException("Rectangle bounds must be finite with nonnegative dimensions.", nameof(rectangles));
            }
        }

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(ToSkiaColor(background));
        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = false
        };
        foreach (var rectangle in rectangles)
        {
            paint.Color = ToSkiaColor(rectangle.Color);
            canvas.DrawRect(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height, paint);
        }

        using var image = surface.Snapshot();
        const int pngQuality = 100;
        using var encoded = image.Encode(SKEncodedImageFormat.Png, pngQuality) ?? throw new InvalidOperationException("Skia could not encode the frame.");
        return encoded.ToArray();
    }

    /// <summary>Performs the to skia color operation.</summary>
    /// <param name = "color">The color value.</param>
    /// <returns>The operation result.</returns>
    private static SKColor ToSkiaColor(FrameColor color) => new(color.Red, color.Green, color.Blue, color.Alpha);

    /// <summary>Checks finite coordinates and nonnegative dimensions before native rendering.</summary>
    /// <param name="rectangle">The rectangle to validate.</param>
    /// <returns>Whether native rendering can accept the rectangle.</returns>
    private static bool IsValid(FrameRectangle rectangle) =>
        float.IsFinite(rectangle.X) && float.IsFinite(rectangle.Y) &&
        float.IsFinite(rectangle.Width) && float.IsFinite(rectangle.Height) &&
        float.IsFinite(rectangle.X + rectangle.Width) && float.IsFinite(rectangle.Y + rectangle.Height) &&
        rectangle.Width >= 0 && rectangle.Height >= 0;
}
