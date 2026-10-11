// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks real rectangle clocks through production Skia playback.</summary>
public sealed class DrawingAnimatedRectangleRenderingTests
{
    /// <summary>The output extent.</summary>
    private const int Extent = 24;

    /// <summary>The rectangle edge length.</summary>
    private const int Size = 8;

    /// <summary>The wider asymmetric rectangle dimension.</summary>
    private const int WideSize = 16;

    /// <summary>The base rectangle origin.</summary>
    private const int BaseOrigin = 2;

    /// <summary>The animated rectangle origin.</summary>
    private const int AnimatedOrigin = 12;

    /// <summary>The center offset.</summary>
    private const int HalfSize = 4;

    /// <summary>A rectangle clock changes existing pixels and restores the base rectangle when stopped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleClockMovesExistingRecording()
    {
        using var timing = new ClockTestTiming();
        var target = new Rect(AnimatedOrigin, AnimatedOrigin, Size, Size);
        var clock = new RectAnimation { From = target, To = target }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(BaseOrigin, BaseOrigin, Size, Size), clock);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(AnimatedOrigin + HalfSize, AnimatedOrigin + HalfSize)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(BaseOrigin + HalfSize, BaseOrigin + HalfSize)).IsEqualTo(SKColors.White);
        clock.Controller.Stop();
        timing.Frame();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(AnimatedOrigin + HalfSize, AnimatedOrigin + HalfSize)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(BaseOrigin + HalfSize, BaseOrigin + HalfSize)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Static negative radii and asymmetric oversized radii use independent absolute clamps.</summary>
    /// <param name="radiusX">The requested horizontal corner radius.</param>
    /// <param name="radiusY">The requested vertical corner radius.</param>
    /// <param name="animated">Whether radius clocks supply the corner values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-HalfSize, -HalfSize, false)]
    [Arguments(Extent * HalfSize, BaseOrigin, false)]
    [Arguments(Extent * HalfSize, BaseOrigin, true)]
    public async Task CornerRadiiClampIndependently(double radiusX, double radiusY, bool animated)
    {
        var horizontal = new DoubleAnimation { From = radiusX, To = radiusX }.CreateClock();
        var vertical = new DoubleAnimation { From = radiusY, To = radiusY }.CreateClock();
        horizontal.Controller!.Begin();
        vertical.Controller!.Begin();
        horizontal.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        vertical.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            var rectangle = new Rect(BaseOrigin, BaseOrigin, WideSize, Size);
            if (animated)
            {
                context.DrawRoundedRectangle(Brushes.Red, null, rectangle, null, 0, horizontal, 0, vertical);
            }
            else
            {
                context.DrawRoundedRectangle(Brushes.Red, null, rectangle, radiusX, radiusY);
            }
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(BaseOrigin, BaseOrigin)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(BaseOrigin + Size, BaseOrigin + HalfSize)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Rounded radius clocks change corner pixels for positive and negative radii.</summary>
    /// <param name="radiusValue">The radius supplied by the clock.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(HalfSize)]
    [Arguments(-HalfSize)]
    public async Task RadiusClockChangesCornerPixels(double radiusValue)
    {
        using var timing = new ClockTestTiming();
        var radius = new DoubleAnimation { From = radiusValue, To = radiusValue }.CreateClock();
        radius.Controller!.Begin();
        radius.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRoundedRectangle(Brushes.Red, null, new(BaseOrigin, BaseOrigin, Size, Size), null, 0, radius, 0, radius);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(BaseOrigin, BaseOrigin)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(BaseOrigin + HalfSize, BaseOrigin + HalfSize)).IsEqualTo(SKColors.Red);
        radius.Controller.Stop();
        timing.Frame();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(BaseOrigin, BaseOrigin)).IsEqualTo(SKColors.Red);
    }
}
