// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies retained image destination animations.</summary>
public sealed class DrawingAnimatedImageTests
{
    /// <summary>The destination dimensions.</summary>
    private const int Size = 8;

    /// <summary>The base destination origin.</summary>
    private const int BaseOrigin = 2;

    /// <summary>The animated destination origin.</summary>
    private const int AnimatedOrigin = 12;

    /// <summary>The active clock seek offset.</summary>
    private const int SeekMilliseconds = 100;

    /// <summary>The base destination.</summary>
    private static readonly Rect BaseRectangle = new(BaseOrigin, BaseOrigin, Size, Size);

    /// <summary>The animated destination.</summary>
    private static readonly Rect AnimatedRectangle = new(AnimatedOrigin, AnimatedOrigin, Size, Size);

    /// <summary>Validates null images, static paths and atomic typed-clock rejection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullImagesAndTypedClocks()
    {
        using DrawingRecorder context = new();
        var wrong = new DoubleAnimation().CreateClock();
        context.DrawImage(null!, BaseRectangle);
        context.DrawImage(null!, BaseRectangle, wrong);
        await Assert.That(context.Commands.Count).IsEqualTo(0);
        RgbaBitmapSource image = new(1, 1, [byte.MaxValue, 0, 0, byte.MaxValue]);
        context.DrawImage(image, BaseRectangle, null);
        await Assert.That(context.Commands[0] is ImageDrawCommand).IsTrue();
        await Assert.That(() => context.DrawImage(image, BaseRectangle, wrong)).Throws<ArgumentException>();
        await Assert.That(context.Commands.Count).IsEqualTo(1);
        context.Close();
        await Assert.That(() => context.DrawImage(null!, BaseRectangle, null)).Throws<ObjectDisposedException>();
    }

    /// <summary>Retained ink and independently queried nodes follow the same live clock.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClockUpdatesInkAndIndependentQueries()
    {
        var clock = new RectAnimation { From = AnimatedRectangle, To = AnimatedRectangle }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        RgbaBitmapSource image = new(1, 1, [byte.MaxValue, 0, 0, byte.MaxValue]);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(image, BaseRectangle, clock);
        }

        var first = (ImageDrawing)visual.Drawing.Children[0];
        var second = (ImageDrawing)visual.Drawing.Children[0];
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first.ImageSource, image)).IsTrue();
        await Assert.That(first.Rect).IsEqualTo(AnimatedRectangle);
        await Assert.That(visual.ContentBounds).IsEqualTo(AnimatedRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, AnimatedRectangle.Location)?.VisualHit).IsSameReferenceAs(visual);
        first.Rect = Rect.Empty;
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        clock.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        await Assert.That(first.Rect).IsEqualTo(Rect.Empty);
        await Assert.That(second.Rect).IsEqualTo(BaseRectangle);
        await Assert.That(visual.ContentBounds).IsEqualTo(BaseRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, AnimatedRectangle.Location)).IsNull();
        await Assert.That(invalidations).IsGreaterThan(0);
        visual.RenderOpen().Close();

        invalidations = 0;
        clock.Controller.Begin();
        await Assert.That(invalidations).IsEqualTo(0);
        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();
    }

    /// <summary>Multiple image and video destinations share one rollback-owned clock observer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedImageAndVideoClockInvalidatesOnce()
    {
        var clock = new RectAnimation { From = AnimatedRectangle, To = AnimatedRectangle }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        RgbaBitmapSource image = new(1, 1, [byte.MaxValue, 0, 0, byte.MaxValue]);
        MediaPlayer player = new();
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(image, BaseRectangle, clock);
            context.DrawImage(image, AnimatedRectangle, clock);
            context.DrawVideo(player, BaseRectangle, clock);
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        var observed = invalidations;
        visual.RenderOpen().Close();
        invalidations = 0;
        clock.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        var retired = invalidations;
        player.Close();
        await Assert.That(observed).IsEqualTo(1);
        await Assert.That(retired).IsEqualTo(0);
    }
}
