// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies animated bitmap and vector image destination pixels.</summary>
public sealed class DrawingAnimatedImageRenderingTests
{
    /// <summary>The canvas extent.</summary>
    private const int Extent = 24;

    /// <summary>The destination dimensions.</summary>
    private const int Size = 8;

    /// <summary>The base destination origin.</summary>
    private const int BaseOrigin = 2;

    /// <summary>The animated destination origin.</summary>
    private const int AnimatedOrigin = 12;

    /// <summary>The base rectangle interior.</summary>
    private const int BaseInterior = 4;

    /// <summary>The animated rectangle interior.</summary>
    private const int AnimatedInterior = 16;

    /// <summary>Both bitmap and vector image paths use the current destination.</summary>
    /// <param name="vector">Whether to draw a vector image.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DestinationClockMovesPixelsAndStopRestores(bool vector)
    {
        using var timing = new ClockTestTiming();
        Rect baseRectangle = new(BaseOrigin, BaseOrigin, Size, Size);
        Rect animatedRectangle = new(AnimatedOrigin, AnimatedOrigin, Size, Size);
        var clock = new RectAnimation { From = animatedRectangle, To = animatedRectangle }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        ImageSource image = vector
            ? new DrawingImage(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(baseRectangle)))
            : new RPF.Presentation.RgbaBitmapSource(1, 1, [byte.MaxValue, 0, 0, byte.MaxValue]);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(image, baseRectangle, clock);
        }

        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(BaseInterior, BaseInterior)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(AnimatedInterior, AnimatedInterior)).IsEqualTo(SKColors.Red);
        clock.Controller.Stop();
        timing.Frame();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(BaseInterior, BaseInterior)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(AnimatedInterior, AnimatedInterior)).IsEqualTo(SKColors.White);
    }
}
