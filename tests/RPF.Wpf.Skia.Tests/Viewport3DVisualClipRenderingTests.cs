// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies viewport clipping in the desktop compositor.</summary>
public sealed class Viewport3DVisualClipRenderingTests
{
    /// <summary>The canvas extent containing the complete positioned viewport.</summary>
    private const int BitmapExtent = 40;

    /// <summary>The viewport's scale before placement in the parent.</summary>
    private const int Scale = 3;

    /// <summary>The initial radius of the circular clip.</summary>
    private const int ClipRadius = 3;

    /// <summary>The parent-relative horizontal viewport position.</summary>
    private const int OffsetX = 10;

    /// <summary>The parent-relative vertical viewport position.</summary>
    private const int OffsetY = 6;

    /// <summary>The local coordinate of the clip center along either axis.</summary>
    private const int Center = 4;

    /// <summary>A pixel inside the scaled clip bounds but outside the fill along either axis.</summary>
    private const int CornerInset = 4;

    /// <summary>A pixel inside the original clip fill that is excluded after editing the vertical radius.</summary>
    private const int LowerInset = 18;

    /// <summary>Verifies that a live clip masks the painted frame after local scaling and parent-relative positioning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClipMasksTheFrameAndTracksGeometryEdits()
    {
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        var viewport = ViewportRasterFixture.Visual();
        viewport.Transform = new ScaleTransform(Scale, Scale);
        viewport.Offset = new(OffsetX, OffsetY);
        var root = new ContainerVisual();
        _ = root.Children.Add(viewport);
        using var bitmap = new SKBitmap(BitmapExtent, BitmapExtent);
        using var canvas = new SKCanvas(bitmap);
        var original = RenderAlpha(renderer, root, bitmap, canvas);

        var clip = new EllipseGeometry(new(Center, Center), ClipRadius, ClipRadius);
        viewport.Clip = clip;
        var clipped = RenderAlpha(renderer, root, bitmap, canvas);
        clip.RadiusY = 1;
        var edited = RenderAlpha(renderer, root, bitmap, canvas);
        viewport.Clip = new RectangleGeometry(Rect.Empty);
        var empty = RenderAlpha(renderer, root, bitmap, canvas);
        viewport.Clip = null;
        var restored = RenderAlpha(renderer, root, bitmap, canvas);
        var retirements = provider.Retired;

        await Assert.That(original.Corner).IsEqualTo(byte.MaxValue);
        await Assert.That(clipped.Center).IsEqualTo(byte.MaxValue);
        await Assert.That(clipped.Corner).IsEqualTo((byte)0);
        await Assert.That(clipped.Lower).IsEqualTo(byte.MaxValue);
        await Assert.That(edited.Center).IsEqualTo(byte.MaxValue);
        await Assert.That(edited.Lower).IsEqualTo((byte)0);
        await Assert.That(empty).IsEqualTo(default((byte Center, byte Corner, byte Lower)));
        await Assert.That(restored).IsEqualTo(original);
        await Assert.That(retirements).IsEqualTo(0);
    }

    /// <summary>Renders one pass and samples pixels well inside or outside the clip fill.</summary>
    /// <param name="renderer">The desktop compositor.</param>
    /// <param name="root">The parent of the positioned viewport.</param>
    /// <param name="bitmap">The compositor's bitmap.</param>
    /// <param name="canvas">The canvas writing into the bitmap.</param>
    /// <returns>The sampled alpha channels.</returns>
    private static (byte Center, byte Corner, byte Lower) RenderAlpha(SkiaVisualRenderer renderer, Visual root, SKBitmap bitmap, SKCanvas canvas)
    {
        canvas.Clear(SKColors.Transparent);
        renderer.Render(root, canvas);
        return (
            bitmap.GetPixel(OffsetX + (Center * Scale), OffsetY + (Center * Scale)).Alpha,
            bitmap.GetPixel(OffsetX + CornerInset, OffsetY + CornerInset).Alpha,
            bitmap.GetPixel(OffsetX + (Center * Scale), OffsetY + LowerInset).Alpha);
    }
}
