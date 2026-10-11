// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks retained drawing commands repaint current DP-backed color and opacity without shallow paint snapshots.</summary>
public sealed class RetainedBrushRenderingTests
{
    /// <summary>Defines the small deterministic offscreen target.</summary>
    private const int SurfaceSize = 8;

    /// <summary>Defines the interior pixel used to avoid antialiased rectangle boundaries.</summary>
    private const int InteriorPixel = 3;

    /// <summary>Defines the expected alpha of an opaque color painted at one-half opacity.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>Defines the effective paint opacity at the clock midpoint.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Defines the midpoint of a one-second animation in milliseconds.</summary>
    private const int MidpointMilliseconds = 500;

    /// <summary>Counts both brush and owning-pen notifications for two edits, matching Microsoft WPF.</summary>
    private const int ExpectedPaintNotifications = 4;

    /// <summary>Checks independent fill/stroke notifications and replay of current color and opacity.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task RetainedCommandsReplayChangedColorAndOpacity()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var visual = CreateDrawing(brush);
        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        var initial = bitmap.GetPixel(InteriorPixel, InteriorPixel);
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        brush.Color = Colors.Blue;
        brush.Opacity = HalfOpacity;
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        var edited = bitmap.GetPixel(InteriorPixel, InteriorPixel);
        await Assert.That(initial.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(initial.Blue).IsEqualTo((byte)0);
        await Assert.That(edited.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(edited.Red).IsEqualTo((byte)0);
        await Assert.That(edited.Alpha).IsEqualTo(HalfAlpha);
        await Assert.That(invalidations).IsEqualTo(ExpectedPaintNotifications);
    }

    /// <summary>Checks replacing the command list detaches old brush invalidation and freezes global paint safely.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task ReplacingRetainedCommandsDetachesOldPaintSubscriptions()
    {
        var original = new SolidColorBrush(Colors.Red);
        var visual = CreateDrawing(original);
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.White, null, new(0, 0, SurfaceSize, SurfaceSize));
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        original.Color = Colors.Blue;
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(invalidations).IsEqualTo(0);
        await Assert.That(bitmap.GetPixel(InteriorPixel, InteriorPixel)).IsEqualTo(SKColors.White);
        await Assert.That(Brushes.White.IsFrozen).IsTrue();
    }

    /// <summary>Checks real opacity clock ticks invalidate retained paint and are consumed by replay.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    public async Task RetainedPaintConsumesActualOpacityClockValues()
    {
        using var timing = new ClockTestTiming();
        var brush = new SolidColorBrush(Colors.Blue);
        var visual = CreateDrawing(brush);
        var animation = new System.Windows.Media.Animation.DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1)));
        var clock = animation.CreateClock();
        brush.ApplyAnimationClock(Brush.OpacityProperty, clock);
        SKColor pixel;
        try
        {
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            new SkiaVisualRenderer().Render(visual, canvas);
            pixel = bitmap.GetPixel(InteriorPixel, InteriorPixel);
        }
        finally
        {
            timing.Remove(clock);
        }

        var restoredOpacity = brush.Opacity;
        await Assert.That(pixel.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(pixel.Alpha).IsEqualTo(HalfAlpha);
        await Assert.That(restoredOpacity).IsEqualTo(1.0);
    }

    /// <summary>Checks a retained shared brush cannot root a discarded drawing visual.</summary>
    /// <returns>The asynchronous assertion sequence.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forced collection verifies weak retained-brush ownership; production rendering never forces collections.")]
    public async Task RetainedBrushDoesNotKeepDiscardedDrawingOwnerAlive()
    {
        var detached = DetachedDrawing();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var collected = !detached.Visual.TryGetTarget(out _);
        detached.Brush.Color = Colors.Blue;
        var editedColor = detached.Brush.Color;
        await Assert.That(collected).IsTrue();
        await Assert.That(editedColor).IsEqualTo(Colors.Blue);
    }

    /// <summary>Creates a paint resource retained outside a temporary visual's lifetime.</summary>
    /// <returns>The retained brush and a weak visual identity.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (SolidColorBrush Brush, WeakReference<DrawingVisual> Visual) DetachedDrawing()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var visual = CreateDrawing(brush);
        return (brush, new WeakReference<DrawingVisual>(visual));
    }

    /// <summary>Creates a retained fill/stroke command that intentionally shares one paint identity.</summary>
    /// <param name="brush">The mutable or frozen paint source.</param>
    /// <returns>The retained drawing visual.</returns>
    private static DrawingVisual CreateDrawing(Brush brush)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(brush, new(brush, 1), new(0, 0, SurfaceSize, SurfaceSize));
        return visual;
    }
}
