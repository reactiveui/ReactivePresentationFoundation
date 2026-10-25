// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks opacity composition and transformed playback using production Skia rendering.</summary>
public sealed class DrawingStateScopeRenderingTests
{
    /// <summary>The bitmap extent.</summary>
    private const int Extent = 32;

    /// <summary>The translucent opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The overlap sample coordinate.</summary>
    private const int Overlap = 12;

    /// <summary>The first-only sample coordinate.</summary>
    private const int FirstOnly = 4;

    /// <summary>The rectangle size.</summary>
    private const int Size = 16;

    /// <summary>The second rectangle offset.</summary>
    private const int Offset = 8;

    /// <summary>The accepted rounding error in byte color channels.</summary>
    private const int ColorTolerance = 1;

    /// <summary>The white contribution after an 8-bit alpha of 128 is composited over white.</summary>
    private const int HalfChannel = 127;

    /// <summary>The channel value produced by quarter opacity over white.</summary>
    private const int QuarterChannel = 191;

    /// <summary>A group applies opacity once to its overlapping opaque children.</summary>
    /// <param name="nested">Whether a second opacity scope encloses the children.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverlappingChildrenComposeBeforeGroupOpacity(bool nested)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacity(HalfOpacity);
            if (nested)
            {
                context.PushOpacity(HalfOpacity);
            }

            context.DrawRectangle(Brushes.Red, null, new(0, 0, Size, Size));
            context.DrawRectangle(Brushes.Red, null, new(Offset, 0, Size, Size));
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        var single = bitmap.GetPixel(FirstOnly, FirstOnly);
        var overlap = bitmap.GetPixel(Overlap, FirstOnly);
        var expected = nested ? QuarterChannel : HalfChannel;
        await Assert.That(overlap).IsEqualTo(single);
        await Assert.That((int)overlap.Green).IsGreaterThanOrEqualTo(expected - ColorTolerance);
        await Assert.That((int)overlap.Green).IsLessThanOrEqualTo(expected + ColorTolerance);
        await Assert.That(overlap.Red).IsEqualTo(byte.MaxValue);
    }

    /// <summary>A stopped opacity clock restores its supplied base value on the same recording.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedOpacityStopsToBaseAndRetiresAfterReplacement()
    {
        using var timing = new ClockTestTiming();
        var clock = new DoubleAnimation { From = HalfOpacity, To = HalfOpacity }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushOpacity(1, clock);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Size, Size));
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        var renderer = new SkiaVisualRenderer();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        var animated = bitmap.GetPixel(FirstOnly, FirstOnly);
        clock.Controller.Stop();
        timing.Frame();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        var stopped = bitmap.GetPixel(FirstOnly, FirstOnly);
        visual.RenderOpen().Close();
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        clock.Controller.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        await Assert.That((int)animated.Green).IsGreaterThanOrEqualTo(HalfChannel - ColorTolerance);
        await Assert.That((int)animated.Green).IsLessThanOrEqualTo(HalfChannel + ColorTolerance);
        await Assert.That(stopped).IsEqualTo(SKColors.Red);
        await Assert.That(invalidations).IsEqualTo(0);
    }

    /// <summary>Transform and opacity restoration leave subsequent drawing and canvas state intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedScopesRestoreTransformAndCanvasSaveCount()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Size, 0));
            context.PushOpacity(HalfOpacity);
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Offset, Offset));
            context.Pop();
            context.Pop();
            context.DrawRectangle(Brushes.Blue, null, new(0, Size, Offset, Offset));
        }

        using SKBitmap bitmap = new(Extent, Extent);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.White);
        var saves = canvas.SaveCount;
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(canvas.SaveCount).IsEqualTo(saves);
        await Assert.That(bitmap.GetPixel(FirstOnly, FirstOnly)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(Size + FirstOnly, FirstOnly).Red).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(FirstOnly, Size + FirstOnly)).IsEqualTo(SKColors.Blue);
    }
}
