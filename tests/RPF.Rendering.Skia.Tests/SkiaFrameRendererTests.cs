namespace RPF.Rendering.Skia.Tests;

/// <summary>Checks real native raster output from the optional backend.</summary>
public sealed class SkiaFrameRendererTests
{
    /// <summary>Checks clipping, paint order and untouched background pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngPaintsAndClipsRectangles()
    {
        var renderer = new SkiaFrameRenderer();
        var bytes = renderer.RenderPng(8, 8, new(255, 255, 255, 255),
            [new(-2, -2, 6, 6, new(255, 0, 0, 255)), new(2, 2, 2, 2, new(0, 0, 255, 255))]);
        using var bitmap = SKBitmap.Decode(bytes);
        await Assert.That(bitmap.Width).IsEqualTo(8);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(2, 2)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(7, 7)).IsEqualTo(SKColors.White);
    }

    /// <summary>Checks source-over alpha blending against the background.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngBlendsTransparentFill()
    {
        var renderer = new SkiaFrameRenderer();
        var bytes = renderer.RenderPng(1, 1, new(255, 255, 255, 255), [new(0, 0, 1, 1, new(255, 0, 0, 128))]);
        using var bitmap = SKBitmap.Decode(bytes);
        var pixel = bitmap.GetPixel(0, 0);
        await Assert.That(pixel.Red).IsEqualTo((byte)255);
        await Assert.That(pixel.Green).IsEqualTo((byte)127);
        await Assert.That(pixel.Blue).IsEqualTo((byte)127);
        await Assert.That(pixel.Alpha).IsEqualTo((byte)255);
    }

    /// <summary>Checks input limits before native allocation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngRejectsInvalidSurfaceSize()
    {
        var renderer = new SkiaFrameRenderer();
        await Assert.That(() => renderer.RenderPng(0, 8, default, [])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => renderer.RenderPng(int.MaxValue, int.MaxValue, default, [])).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks malformed geometry does not enter the native rasterizer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngRejectsNonfiniteGeometry()
    {
        var renderer = new SkiaFrameRenderer();
        await Assert.That(() => renderer.RenderPng(8, 8, default, [new(float.NaN, 0, 1, 1, default)]))
            .Throws<ArgumentException>();
    }
}
