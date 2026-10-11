namespace RPF.Rendering.Skia;

/// <summary>Renders portable frames using SkiaSharp's CPU raster surface.</summary>
public sealed class SkiaFrameRenderer : IFrameRenderer
{
    /// <inheritdoc />
    public string BackendName => "SkiaSharp4.Cpu";

    /// <inheritdoc />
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
            if (!float.IsFinite(rectangle.X) || !float.IsFinite(rectangle.Y)
                || !float.IsFinite(rectangle.Width) || !float.IsFinite(rectangle.Height)
                || !float.IsFinite(rectangle.X + rectangle.Width) || !float.IsFinite(rectangle.Y + rectangle.Height)
                || rectangle.Width < 0 || rectangle.Height < 0)
            {
                throw new ArgumentException("Rectangle bounds must be finite with nonnegative dimensions.", nameof(rectangles));
            }
        }

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(ToSkiaColor(background));
        using var paint = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false };
        foreach (var rectangle in rectangles)
        {
            paint.Color = ToSkiaColor(rectangle.Color);
            canvas.DrawRect(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height, paint);
        }

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("Skia could not encode the frame.");
        return encoded.ToArray();
    }

    private static SKColor ToSkiaColor(FrameColor color) => new(color.Red, color.Green, color.Blue, color.Alpha);
}
