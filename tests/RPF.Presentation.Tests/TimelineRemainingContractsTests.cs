// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks timeline metadata, frozen snapshots and acceleration timing.</summary>
public sealed class TimelineRemainingContractsTests
{
    /// <summary>The deterministic iteration duration.</summary>
    private const int DurationSeconds = 8;

    /// <summary>The accelerated sample time.</summary>
    private const int SampleSeconds = 2;

    /// <summary>The acceleration and deceleration interval fraction.</summary>
    private const double RampRatio = 0.5;

    /// <summary>The accelerated quarter-time progress.</summary>
    private const double AcceleratedProgress = 0.125;

    /// <summary>The requested publication frequency.</summary>
    private const int FrameRate = 20;

    /// <summary>Properties validate independently and the combined interval validates during freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataAndFreezeValidation()
    {
        DoubleAnimation timeline = new();
        await Assert.That(timeline.AccelerationRatio).IsEqualTo(0D);
        await Assert.That(timeline.DecelerationRatio).IsEqualTo(0D);
        await Assert.That(timeline.Name).IsNull();
        await Assert.That(Timeline.GetDesiredFrameRate(timeline)).IsNull();
        Timeline.SetDesiredFrameRate(timeline, FrameRate);
        timeline.Name = "a\u0301";
        await Assert.That(Timeline.GetDesiredFrameRate(timeline)).IsEqualTo(FrameRate);
        await Assert.That(() => timeline.Name = "1a").Throws<ArgumentException>();
        await Assert.That(() => timeline.AccelerationRatio = double.NaN).Throws<ArgumentException>();
        await Assert.That(() => timeline.DecelerationRatio = double.PositiveInfinity).Throws<ArgumentException>();
        await Assert.That(() => Timeline.SetDesiredFrameRate(timeline, 0)).Throws<ArgumentException>();
        timeline.AccelerationRatio = 1;
        timeline.DecelerationRatio = RampRatio;
        await Assert.That(() => timeline.CanFreeze).Throws<InvalidOperationException>();
        await Assert.That(() => timeline.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(() => timeline.GetAsFrozen()).Throws<InvalidOperationException>();
        await Assert.That(() => timeline.GetCurrentValueAsFrozen()).Throws<InvalidOperationException>();
        await Assert.That(() => timeline.CreateClock()).Throws<InvalidOperationException>();
    }

    /// <summary>Paused seek samples follow the integrated acceleration profile and snapshot original properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceleratedSeekAndSnapshot()
    {
        using var timing = new ClockTestTiming();
        DoubleAnimation timeline = new(0, DurationSeconds, TimeSpan.FromSeconds(DurationSeconds))
        {
            AccelerationRatio = RampRatio,
            DecelerationRatio = RampRatio,
        };
        var clock = timeline.CreateClock();
        try
        {
            clock.Controller!.Pause();
            timing.Frame();
            timeline.AccelerationRatio = 0;
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(SampleSeconds), TimeSeekOrigin.BeginTime);
            await Assert.That(clock.CurrentProgress).IsEqualTo(AcceleratedProgress);
            await Assert.That(clock.CurrentTime).IsEqualTo(TimeSpan.FromSeconds(1));
            await Assert.That(clock.CurrentGlobalSpeed).IsEqualTo(0D);
            await Assert.That(clock.Timeline.AccelerationRatio).IsEqualTo(RampRatio);
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(DurationSeconds - SampleSeconds), TimeSeekOrigin.BeginTime);
            await Assert.That(clock.CurrentProgress).IsEqualTo(1 - AcceleratedProgress);
        }
        finally
        {
            clock.Controller!.Remove();
            timing.Frame();
        }

        await Assert.That(clock.CurrentState).IsEqualTo(ClockState.Stopped);
    }

    /// <summary>Immediate seeks publish the derivative of the ramp with the reverse direction sign.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RampSpeedAndReverse()
    {
        using var timing = new ClockTestTiming();
        DoubleAnimation timeline = new(0, 1, TimeSpan.FromSeconds(DurationSeconds))
        {
            AccelerationRatio = RampRatio,
            DecelerationRatio = RampRatio,
            AutoReverse = true,
        };
        var clock = timeline.CreateClock();
        try
        {
            await Assert.That(clock.CurrentGlobalSpeed).IsNull();
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(SampleSeconds), TimeSeekOrigin.BeginTime);
            await Assert.That(clock.CurrentGlobalSpeed).IsEqualTo(1D);
            await Assert.That(clock.CurrentProgress).IsEqualTo(AcceleratedProgress);
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(DurationSeconds + SampleSeconds), TimeSeekOrigin.BeginTime);
            await Assert.That(clock.CurrentGlobalSpeed).IsEqualTo(-1D);
            await Assert.That(clock.CurrentProgress).IsEqualTo(1 - AcceleratedProgress);
        }
        finally
        {
            clock.Controller!.Remove();
            timing.Frame();
        }
    }

    /// <summary>Frozen copies preserve captured timeline subscriptions while ordinary clones start fresh.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCopiesRetainHandlers()
    {
        using var timing = new ClockTestTiming();
        DoubleAnimation timeline = new(0, 1, TimeSpan.FromSeconds(DurationSeconds));
        var completions = 0;
        timeline.Completed += (_, _) => completions++;
        var frozen = (Timeline)timeline.GetAsFrozen();
        var clock = frozen.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SkipToFill();
            timing.Frame();
            await Assert.That(completions).IsEqualTo(1);
        }
        finally
        {
            clock.Controller!.Remove();
            timing.Frame();
        }

        var cloneClock = timeline.Clone().CreateClock();
        try
        {
            cloneClock.Controller!.Pause();
            cloneClock.Controller.SkipToFill();
            timing.Frame();
            await Assert.That(completions).IsEqualTo(1);
        }
        finally
        {
            cloneClock.Controller!.Remove();
            timing.Frame();
        }
    }
}
