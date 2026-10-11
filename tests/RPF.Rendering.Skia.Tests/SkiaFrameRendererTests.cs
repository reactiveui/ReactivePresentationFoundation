// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Rendering.Skia.Tests;

/// <summary>SkiaFrameRendererTests verifies native rendering behavior.</summary>
public sealed class SkiaFrameRendererTests
{
    /// <summary>Defines SmallSurfaceSize.</summary>
    private const int SmallSurfaceSize = 8;

    /// <summary>Defines FullColorChannel.</summary>
    private const byte FullColorChannel = 255;

    /// <summary>Defines OverlapOffset.</summary>
    private const int OverlapOffset = 2;

    /// <summary>Defines ClippedRectangleSize.</summary>
    private const int ClippedRectangleSize = 6;

    /// <summary>Defines BackgroundPixelCoordinate.</summary>
    private const int BackgroundPixelCoordinate = 7;

    /// <summary>Defines HalfOpacity.</summary>
    private const byte HalfOpacity = 128;

    /// <summary>Defines BlendedColorChannel.</summary>
    private const byte BlendedColorChannel = 127;

    /// <summary>Checks clipping, paint order and untouched background pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngPaintsAndClipsRectangles()
    {
        var renderer = new SkiaFrameRenderer();
        var bytes = renderer.RenderPng(
            SmallSurfaceSize,
            SmallSurfaceSize,
            new(FullColorChannel, FullColorChannel, FullColorChannel, FullColorChannel),
            [
                new(-OverlapOffset, -OverlapOffset, ClippedRectangleSize, ClippedRectangleSize, new(FullColorChannel, 0, 0, FullColorChannel)),
                new(OverlapOffset, OverlapOffset, OverlapOffset, OverlapOffset, new(0, 0, FullColorChannel, FullColorChannel))
            ]);
        using var bitmap = SKBitmap.Decode(bytes);
        await Assert.That(bitmap.Width).IsEqualTo(SmallSurfaceSize);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(OverlapOffset, OverlapOffset)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(BackgroundPixelCoordinate, BackgroundPixelCoordinate)).IsEqualTo(SKColors.White);
    }

    /// <summary>Checks source-over alpha blending against the background.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngBlendsTransparentFill()
    {
        var renderer = new SkiaFrameRenderer();
        var bytes = renderer.RenderPng(1, 1, new(FullColorChannel, FullColorChannel, FullColorChannel, FullColorChannel), [new(0, 0, 1, 1, new(FullColorChannel, 0, 0, HalfOpacity))]);
        using var bitmap = SKBitmap.Decode(bytes);
        var pixel = bitmap.GetPixel(0, 0);
        await Assert.That(pixel.Red).IsEqualTo(FullColorChannel);
        await Assert.That(pixel.Green).IsEqualTo(BlendedColorChannel);
        await Assert.That(pixel.Blue).IsEqualTo(BlendedColorChannel);
        await Assert.That(pixel.Alpha).IsEqualTo(FullColorChannel);
    }

    /// <summary>Checks input limits before native allocation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngRejectsInvalidSurfaceSize()
    {
        var renderer = new SkiaFrameRenderer();
        await Assert.That(() => renderer.RenderPng(0, SmallSurfaceSize, default, [])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => renderer.RenderPng(int.MaxValue, int.MaxValue, default, [])).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks malformed geometry does not enter the native rasterizer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderPngRejectsNonfiniteGeometry()
    {
        var renderer = new SkiaFrameRenderer();
        await Assert.That(() => renderer.RenderPng(SmallSurfaceSize, SmallSurfaceSize, default, [new(float.NaN, 0, 1, 1, default)])).Throws<ArgumentException>();
    }
}
