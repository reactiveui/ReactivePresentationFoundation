// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks native-WPF clock semantics on a mutable LinearGradientBrush.</summary>
public sealed class GradientAnimationClockTests
{
    /// <summary>The base opacity beneath all clocks.</summary>
    private const double BaseOpacity = 0.8;

    /// <summary>The animation destination.</summary>
    private const double DestinationOpacity = 0.2;

    /// <summary>The animation's simple-duration length.</summary>
    private const int DurationSeconds = 4;

    /// <summary>The first reverse-quarter seek position.</summary>
    private const int ReverseQuarterSeekSeconds = 5;

    /// <summary>The start of the second forward iteration.</summary>
    private const int SecondIterationSeekSeconds = 8;

    /// <summary>The end of the second forward interval.</summary>
    private const int SecondForwardEndSeekSeconds = 12;

    /// <summary>The end of the second reverse interval.</summary>
    private const int FillSeekSeconds = 16;

    /// <summary>The reversed local clock time at the reverse-quarter seek.</summary>
    private const int ReverseClockSeconds = 3;

    /// <summary>The repeated active-period count.</summary>
    private const int RepeatIterations = 2;

    /// <summary>The first forward-quarter opacity.</summary>
    private const double ForwardQuarterOpacity = 0.65;

    /// <summary>The first forward-quarter progress.</summary>
    private const double QuarterProgress = 0.25;

    /// <summary>The first reverse-quarter opacity.</summary>
    private const double ReverseQuarterOpacity = 0.35;

    /// <summary>The fixed additive clock output.</summary>
    private const double AdditiveOpacity = 0.1;

    /// <summary>The composed opacity.</summary>
    private const double ComposedOpacity = 0.75;

    /// <summary>The fixed replacement clock output.</summary>
    private const double ReplacementOpacity = 0.55;

    /// <summary>The bounded dispatcher interval used to publish a controller transition.</summary>
    private const int AnimationTickMilliseconds = 40;

    /// <summary>The tolerance used for deterministic seek results.</summary>
    private const double Tolerance = 0.0001;

    /// <summary>Checks AutoReverse/repeat boundaries, snapshots, removal, and freeze eligibility.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GradientOpacityClockMatchesWpfRepeatCloneAndFreezeSemantics()
    {
        var brush = Gradient();
        var clock = Animation().CreateClock();
        try
        {
            PauseAndPublish(clock);
            brush.ApplyAnimationClock(Brush.OpacityProperty, clock);

            Seek(clock, 1);
            var forwardQuarter = brush.Opacity;
            var firstProgress = clock.CurrentProgress;
            await AssertResumePublicationIsDeferred(clock);
            Seek(clock, DurationSeconds);
            var forwardEnd = brush.Opacity;
            Seek(clock, ReverseQuarterSeekSeconds);
            var reverseQuarter = brush.Opacity;
            var reverseTime = clock.CurrentTime;
            var baseClone = brush.Clone();
            var currentClone = brush.CloneCurrentValue();
            Seek(clock, SecondIterationSeekSeconds);
            var secondStart = brush.Opacity;
            Seek(clock, SecondForwardEndSeekSeconds);
            var secondEnd = brush.Opacity;
            Seek(clock, FillSeekSeconds);
            var fill = brush.Opacity;
            var fillState = clock.CurrentState;
            var fillIteration = clock.CurrentIteration;
            var fillProgress = clock.CurrentProgress;

            await Assert.That(Math.Abs(forwardQuarter - ForwardQuarterOpacity)).IsLessThan(Tolerance);
            await Assert.That(firstProgress).IsEqualTo(QuarterProgress);
            await Assert.That(Math.Abs(forwardEnd - DestinationOpacity)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(reverseQuarter - ReverseQuarterOpacity)).IsLessThan(Tolerance);
            await Assert.That(reverseTime).IsEqualTo(TimeSpan.FromSeconds(ReverseClockSeconds));
            await Assert.That(Math.Abs(secondStart - BaseOpacity)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(secondEnd - DestinationOpacity)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(fill - BaseOpacity)).IsLessThan(Tolerance);
            await Assert.That(fillState).IsEqualTo(ClockState.Filling);
            await Assert.That(fillIteration).IsEqualTo(RepeatIterations);
            await Assert.That(fillProgress).IsEqualTo(0);
            await Assert.That(baseClone.Opacity).IsEqualTo(BaseOpacity);
            await Assert.That(Math.Abs(currentClone.Opacity - ReverseQuarterOpacity)).IsLessThan(Tolerance);
            await Assert.That(baseClone.HasAnimatedProperties).IsFalse();
            await Assert.That(currentClone.HasAnimatedProperties).IsFalse();
            await Assert.That(baseClone.CanFreeze).IsTrue();
            await Assert.That(currentClone.CanFreeze).IsTrue();
            await Assert.That(brush.CanFreeze).IsFalse();
            baseClone.Freeze();
            currentClone.Freeze();
            await Assert.That(baseClone.IsFrozen).IsTrue();
            await Assert.That(currentClone.IsFrozen).IsTrue();
        }
        finally
        {
            RemoveAndPublish(clock);
        }

        await Assert.That(brush.Opacity).IsEqualTo(BaseOpacity);
        await Assert.That(brush.HasAnimatedProperties).IsFalse();
        await Assert.That(brush.CanFreeze).IsTrue();
    }

    /// <summary>Checks Compose reveals the prior clock while SnapshotAndReplace detaches it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GradientOpacityClockMatchesWpfHandoffAndRemovalSemantics()
    {
        var brush = Gradient();
        var primary = Animation().CreateClock();
        AnimationClock? additive = null;
        AnimationClock? replacement = null;
        try
        {
            PauseAndPublish(primary);
            brush.ApplyAnimationClock(Brush.OpacityProperty, primary);
            Seek(primary, 1);

            additive = new DoubleAnimation(AdditiveOpacity, AdditiveOpacity, TimeSpan.FromSeconds(DurationSeconds)) { IsAdditive = true }.CreateClock();
            PauseAndPublish(additive);
            brush.ApplyAnimationClock(Brush.OpacityProperty, additive, HandoffBehavior.Compose);
            Seek(additive, 1);
            var composed = brush.Opacity;
            RemoveAndPublish(additive);
            additive = null;
            var revealed = brush.Opacity;

            replacement = new DoubleAnimation(ReplacementOpacity, ReplacementOpacity, TimeSpan.FromSeconds(DurationSeconds)).CreateClock();
            PauseAndPublish(replacement);
            brush.ApplyAnimationClock(Brush.OpacityProperty, replacement, HandoffBehavior.SnapshotAndReplace);
            Seek(replacement, 1);
            var replaced = brush.Opacity;
            Seek(primary, ReverseQuarterSeekSeconds);
            var detachedPrimaryDidNotPublish = brush.Opacity;
            RemoveAndPublish(replacement);
            replacement = null;

            await Assert.That(Math.Abs(composed - ComposedOpacity)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(revealed - ForwardQuarterOpacity)).IsLessThan(Tolerance);
            await Assert.That(replaced).IsEqualTo(ReplacementOpacity);
            await Assert.That(detachedPrimaryDidNotPublish).IsEqualTo(ReplacementOpacity);
            await Assert.That(brush.Opacity).IsEqualTo(BaseOpacity);
            await Assert.That(brush.HasAnimatedProperties).IsFalse();
        }
        finally
        {
            additive?.Controller?.Remove();
            replacement?.Controller?.Remove();
            RemoveAndPublish(primary);
        }
    }

    /// <summary>Lets the dispatcher publish one tick-latched controller transition.</summary>
    internal static void PumpAnimationTick()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(AnimationTickMilliseconds),
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Checks WPF's deferred effective-speed publication at the resume boundary.</summary>
    /// <param name="clock">The paused clock.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertResumePublicationIsDeferred(AnimationClock clock)
    {
        var pausedSpeed = clock.CurrentGlobalSpeed;
        clock.Controller!.Resume();
        var immediateIsPaused = clock.IsPaused;
        var resumedSpeedBeforeTick = clock.CurrentGlobalSpeed;
        PumpAnimationTick();
        var publishedIsPaused = clock.IsPaused;
        var resumedSpeedAfterTick = clock.CurrentGlobalSpeed;
        clock.Controller.Pause();
        PumpAnimationTick();
        await Assert.That(pausedSpeed).IsEqualTo(0);
        await Assert.That(immediateIsPaused).IsTrue();
        await Assert.That(resumedSpeedBeforeTick).IsEqualTo(0);
        await Assert.That(publishedIsPaused).IsFalse();
        await Assert.That(Math.Abs(resumedSpeedAfterTick ?? 0)).IsGreaterThan(0);
    }

    /// <summary>Publishes a requested pause before observing paused clock state.</summary>
    /// <param name="clock">The clock to pause.</param>
    private static void PauseAndPublish(AnimationClock clock)
    {
        clock.Controller!.Pause();
        PumpAnimationTick();
    }

    /// <summary>Publishes removal before observing restored values or freeze eligibility.</summary>
    /// <param name="clock">The clock to remove.</param>
    private static void RemoveAndPublish(AnimationClock clock)
    {
        clock.Controller!.Remove();
        PumpAnimationTick();
    }

    /// <summary>Creates the exact animation used by the shared sample.</summary>
    /// <returns>The animation description.</returns>
    private static DoubleAnimation Animation() => new(BaseOpacity, DestinationOpacity, TimeSpan.FromSeconds(DurationSeconds))
    {
        AutoReverse = true,
        RepeatBehavior = new(RepeatIterations),
        FillBehavior = FillBehavior.HoldEnd,
    };

    /// <summary>Creates a mutable horizontal gradient with an explicit base opacity.</summary>
    /// <returns>The brush graph.</returns>
    private static LinearGradientBrush Gradient() => new(Colors.Red, Colors.Blue, new(0, 0), new(1, 0)) { Opacity = BaseOpacity };

    /// <summary>Seeks one paused clock from its begin time.</summary>
    /// <param name="clock">The clock to move.</param>
    /// <param name="seconds">The deterministic active-time offset.</param>
    private static void Seek(AnimationClock clock, double seconds) =>
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
}
