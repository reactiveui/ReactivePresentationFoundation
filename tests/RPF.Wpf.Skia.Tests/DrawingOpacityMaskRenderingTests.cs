// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks alpha composition, relative bounds and live mask playback.</summary>
public sealed class DrawingOpacityMaskRenderingTests
{
    /// <summary>The canvas extent.</summary>
    private const int Surface = 32;

    /// <summary>The masked content extent.</summary>
    private const int Extent = 16;

    /// <summary>The inner half extent.</summary>
    private const int HalfExtent = 8;

    /// <summary>The sample and translation offset.</summary>
    private const int Offset = 4;

    /// <summary>The gradient sample in translated device space.</summary>
    private const int GradientSample = 6;

    /// <summary>The sample outside a clipped group.</summary>
    private const int Outside = 14;

    /// <summary>The unmasked sibling sample.</summary>
    private const int Sibling = 24;

    /// <summary>The fractional alpha for each of two composition stages.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The expected white contribution under quarter alpha.</summary>
    private const int QuarterWhite = 191;

    /// <summary>The expected white contribution at local pixel center 2.5 of 16.</summary>
    private const int GradientWhite = 215;

    /// <summary>The raster quantization tolerance.</summary>
    private const int Tolerance = 2;

    /// <summary>The two texels spanning opaque and transparent mask halves.</summary>
    private const int PixelWidth = 2;

    /// <summary>Masking composites all children once, nests with opacity and restores later siblings.</summary>
    /// <param name="query">Whether playback uses the queried DrawingGroup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedMaskAndOpacityRestoreSibling(bool query)
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacity(HalfOpacity);
            context.PushOpacityMask(new SolidColorBrush(Colors.Black) { Opacity = HalfOpacity });
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            context.DrawRectangle(Brushes.Blue, null, new(HalfExtent, 0, HalfExtent, Extent));
            context.Pop();
            context.Pop();
            context.DrawRectangle(Brushes.Green, null, new(Extent, 0, Extent, Extent));
        }

        using var bitmap = Render(Replay(visual, query));
        var red = bitmap.GetPixel(Offset, Offset);
        var blue = bitmap.GetPixel(Outside, Offset);
        await Assert.That(red.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(red.Green - QuarterWhite) <= Tolerance).IsTrue();
        await Assert.That(blue.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(blue.Red - QuarterWhite) <= Tolerance).IsTrue();
        await Assert.That(bitmap.GetPixel(Sibling, Offset)).IsEqualTo(SKColors.Green);
    }

    /// <summary>Outer state cannot redefine a relative mask's enclosed content bounds.</summary>
    /// <param name="query">Whether playback uses the queried DrawingGroup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RelativeMaskExcludesOuterTransformAndClip(bool query)
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Offset, 0));
            context.PushClip(new RectangleGeometry(new Rect(0, 0, HalfExtent, Extent)));
            context.PushOpacityMask(Gradient());
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }

        using var bitmap = Render(Replay(visual, query));
        await Assert.That(Math.Abs(bitmap.GetPixel(GradientSample, Offset).Green - GradientWhite) <= Tolerance).IsTrue();
        await Assert.That(bitmap.GetPixel(Outside, Offset)).IsEqualTo(SKColors.White);
    }

    /// <summary>A group's own clip is excluded from the mask brush's relative bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupMaskUsesChildrenBeforeOwnClip()
    {
        DrawingGroup group = new()
        {
            Transform = new TranslateTransform(Offset, 0),
            ClipGeometry = new RectangleGeometry(new Rect(0, 0, HalfExtent, Extent)),
            OpacityMask = Gradient(),
        };
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(0, 0, Extent, Extent))));
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(group);
        }

        using var bitmap = Render(visual);
        await Assert.That(Math.Abs(bitmap.GetPixel(GradientSample, Offset).Green - GradientWhite) <= Tolerance).IsTrue();
        await Assert.That(bitmap.GetPixel(Outside, Offset)).IsEqualTo(SKColors.White);
    }

    /// <summary>Live alpha mutation removes content without affecting subsequent sibling pixels.</summary>
    /// <param name="query">Whether playback uses the queried DrawingGroup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiveMaskMutationChangesPixels(bool query)
    {
        SolidColorBrush mask = new(Colors.Black);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacityMask(mask);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            context.Pop();
            context.DrawRectangle(Brushes.Blue, null, new(Extent, 0, Extent, Extent));
        }

        var playback = Replay(visual, query);
        using var initial = Render(playback);
        mask.Opacity = 0;
        using var changed = Render(playback);
        await Assert.That(initial.GetPixel(Offset, Offset)).IsEqualTo(SKColors.Red);
        await Assert.That(changed.GetPixel(Offset, Offset)).IsEqualTo(SKColors.White);
        await Assert.That(changed.GetPixel(Sibling, Offset)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Bitmap and vector tile brushes contribute alpha rather than their source color.</summary>
    /// <param name="vector">Whether the bitmap is enclosed in a drawing brush.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TileMasksUseImageAlpha(bool vector)
    {
        RPF.Presentation.RgbaBitmapSource source = new(PixelWidth, 1, [byte.MaxValue, 0, 0, byte.MaxValue, 0, 0, byte.MaxValue, 0]);
        Brush mask = vector
            ? new DrawingBrush(new ImageDrawing(source, new(0, 0, Extent, Extent)))
            : new ImageBrush(source);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacityMask(mask);
            context.DrawRectangle(Brushes.Blue, null, new(0, 0, Extent, Extent));
        }

        using var bitmap = Render(visual);
        await Assert.That(bitmap.GetPixel(1, Offset)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(Outside, Offset)).IsEqualTo(SKColors.White);
    }

    /// <summary>Creates a relative horizontal alpha ramp.</summary>
    /// <returns>The mask brush.</returns>
    private static LinearGradientBrush Gradient() => new(Colors.Transparent, Colors.Black, new Point(0, 0), new Point(1, 0));

    /// <summary>Optionally wraps the canonical queried drawing for resource playback.</summary>
    /// <param name="visual">The recorded visual.</param>
    /// <param name="query">Whether a resource replay is requested.</param>
    /// <returns>The playback visual.</returns>
    private static DrawingVisual Replay(DrawingVisual visual, bool query)
    {
        if (!query)
        {
            return visual;
        }

        DrawingVisual replay = new();
        using var context = replay.RenderOpen();
        context.DrawDrawing(visual.Drawing);
        return replay;
    }

    /// <summary>Paints on opaque white to expose alpha composition.</summary>
    /// <param name="visual">The playback visual.</param>
    /// <returns>The owned output bitmap.</returns>
    private static SKBitmap Render(DrawingVisual visual)
    {
        SKBitmap bitmap = new(Surface, Surface);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
