// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks primitive recording through production geometry playback.</summary>
public sealed class DrawingPrimitiveRenderingTests
{
    /// <summary>The square output extent.</summary>
    private const int Extent = 16;

    /// <summary>The line row and animated ellipse radius.</summary>
    private const int Radius = 4;

    /// <summary>The center sample and ellipse center.</summary>
    private const int Center = 8;

    /// <summary>The base radius and line start.</summary>
    private const int BaseRadius = 2;

    /// <summary>The endpoint before the output edge.</summary>
    private const int End = 14;

    /// <summary>A point inside only the animated ellipse.</summary>
    private const int OutsideBase = 10;

    /// <summary>Line strokes and ellipse fills use actual retained geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineAndEllipsePaintExpectedPixels()
    {
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawLine(new(Brushes.Blue, BaseRadius), new(BaseRadius, Radius), new(End, Radius));
            context.DrawEllipse(Brushes.Red, null, new(Center, End - BaseRadius), Radius, BaseRadius);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Center, Radius)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(Center, End - BaseRadius)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
    }

    /// <summary>Stopping a radius clock changes the next paint without recording again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedRadiusChangesExistingRecording()
    {
        using var timing = new ClockTestTiming();
        var radius = new DoubleAnimation { From = Radius, To = Radius }.CreateClock();
        radius.Controller!.Begin();
        radius.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawEllipse(Brushes.Red, null, new(Center, Center), null, BaseRadius, radius, Radius, null);
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(OutsideBase, Center)).IsEqualTo(SKColors.Red);
        radius.Controller.Stop();
        timing.Frame();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(OutsideBase, Center)).IsEqualTo(SKColors.White);
    }
}
