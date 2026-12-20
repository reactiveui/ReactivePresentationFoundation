// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>
/// Checks that a border repaints a brush whose color changes, also by an animation, without recording its drawing again, as the brushes of
/// WPF's border do not affect its rendering through their subproperties; a new brush still records the drawing again.
/// </summary>
[NotInParallel]
public sealed class BorderBrushRepaintTests
{
    /// <summary>The width and height of the border and the surface.</summary>
    private const int Extent = 16;

    /// <summary>A pixel inside the background, away from the border edges.</summary>
    private const int Interior = 8;

    /// <summary>The thickness of the border edges.</summary>
    private const double EdgeThickness = 3;

    /// <summary>A pixel on the left border edge.</summary>
    private const int EdgePixel = 1;

    /// <summary>The midpoint of the one-second animation, in milliseconds.</summary>
    private const int MidpointMilliseconds = 500;

    /// <summary>An animated background is drawn in its current color while the border keeps the drawing it recorded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnAnimatedBackgroundRepaintsWithoutRecordingTheBorderAgain()
    {
        using var timing = new ClockTestTiming();
        var background = new SolidColorBrush(Colors.Red);
        var border = CreateBorder(background, Brushes.Black);
        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        renderer.Render(border, canvas);
        var renders = border.Renders;
        var repaints = 0;
        border.Invalidated += (_, _) => repaints++;
        var clock = new ColorAnimation(Colors.Red, Colors.Blue, new Duration(TimeSpan.FromSeconds(1))).CreateClock();
        background.ApplyAnimationClock(SolidColorBrush.ColorProperty, clock);
        SKColor animated;
        try
        {
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(MidpointMilliseconds), TimeSeekOrigin.BeginTime);
            border.UpdateLayout();
            canvas.Clear(SKColors.Transparent);
            renderer.Render(border, canvas);
            animated = bitmap.GetPixel(Interior, Interior);
        }
        finally
        {
            timing.Remove(clock);
        }

        await Assert.That(repaints).IsGreaterThan(0);
        await Assert.That(border.Renders).IsEqualTo(renders);
        await Assert.That(animated.Blue).IsGreaterThan((byte)0);
        await Assert.That(animated.Red).IsLessThan(byte.MaxValue);
    }

    /// <summary>A border brush whose color changes is drawn in the new color without recording the border again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AChangedBorderBrushColorRepaintsWithoutRecordingTheBorderAgain()
    {
        var edge = new SolidColorBrush(Colors.Red);
        var border = CreateBorder(Brushes.White, edge);
        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        renderer.Render(border, canvas);
        var renders = border.Renders;
        var repaints = 0;
        border.Invalidated += (_, _) => repaints++;
        edge.Color = Colors.Lime;
        border.UpdateLayout();
        canvas.Clear(SKColors.Transparent);
        renderer.Render(border, canvas);
        await Assert.That(repaints).IsGreaterThan(0);
        await Assert.That(border.Renders).IsEqualTo(renders);
        await Assert.That(bitmap.GetPixel(EdgePixel, Interior)).IsEqualTo(SKColors.Lime);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.White);
    }

    /// <summary>A new background brush records the border again and is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewBackgroundBrushRecordsTheBorderAgain()
    {
        var border = CreateBorder(Brushes.Red, Brushes.Black);
        var renderer = new SkiaVisualRenderer();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        renderer.Render(border, canvas);
        var renders = border.Renders;
        border.Background = Brushes.Blue;
        border.UpdateLayout();
        canvas.Clear(SKColors.Transparent);
        renderer.Render(border, canvas);
        await Assert.That(border.Renders).IsEqualTo(renders + 1);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Creates a laid out border of the size of the surface whose size change notifications, which record it again, are delivered.</summary>
    /// <param name="background">The background.</param>
    /// <param name="edge">The border brush.</param>
    /// <returns>The border.</returns>
    private static CountingBorder CreateBorder(Brush background, Brush edge)
    {
        var border = new CountingBorder { Background = background, BorderBrush = edge, BorderThickness = new(EdgeThickness), Width = Extent, Height = Extent };
        border.Measure(new(Extent, Extent));
        border.Arrange(new(0, 0, Extent, Extent));
        border.UpdateLayout();
        return border;
    }

    /// <summary>A border that counts the recordings of its drawing.</summary>
    private sealed class CountingBorder : Controls.Border
    {
        /// <summary>Gets the number of recordings.</summary>
        internal int Renders { get; private set; }

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            Renders++;
            base.OnRender(drawingContext);
        }
    }
}
