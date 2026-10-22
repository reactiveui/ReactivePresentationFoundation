// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies stored-value boundaries and integral uniform tick division.</summary>
public sealed class KeyFrameBoundaryTests
{
    /// <summary>An odd duration that cannot be divided evenly in ticks.</summary>
    private const long DurationTicks = 7;

    /// <summary>The truncated halfway boundary.</summary>
    private const long MiddleTicks = 3;

    /// <summary>A deliberately distinct custom interpolation result.</summary>
    private const double Interpolated = 42;

    /// <summary>Uniform double key times use integral ticks and bypass custom interpolation at boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubleBoundariesUseStoredValues()
    {
        DoubleAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromTicks(DurationTicks) };
        _ = animation.KeyFrames.Add(new CustomDoubleFrame { Value = 1, KeyTime = KeyTime.Uniform });
        _ = animation.KeyFrames.Add(new CustomDoubleFrame { Value = 0, KeyTime = KeyTime.Uniform });
        var clock = animation.CreateClock();
        try
        {
            Seek(clock, 1);
            await Assert.That(((DoubleAnimationBase)clock.Timeline).GetCurrentValue(0, 0, clock)).IsEqualTo(Interpolated);
            Seek(clock, MiddleTicks);
            await Assert.That(((DoubleAnimationBase)clock.Timeline).GetCurrentValue(0, 0, clock)).IsEqualTo(1);
            Seek(clock, DurationTicks);
            await Assert.That(((DoubleAnimationBase)clock.Timeline).GetCurrentValue(0, 0, clock)).IsEqualTo(0);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Point boundaries follow the same tick and custom interpolation rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointBoundariesUseStoredValues()
    {
        PointAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromTicks(DurationTicks) };
        _ = animation.KeyFrames.Add(new CustomPointFrame { Value = new(1, 1), KeyTime = KeyTime.Uniform });
        _ = animation.KeyFrames.Add(new CustomPointFrame { Value = default, KeyTime = KeyTime.Uniform });
        var clock = animation.CreateClock();
        try
        {
            Seek(clock, 1);
            await Assert.That(((PointAnimationBase)clock.Timeline).GetCurrentValue(default(Point), default(Point), clock)).IsEqualTo(new(Interpolated, Interpolated));
            Seek(clock, MiddleTicks);
            await Assert.That(((PointAnimationBase)clock.Timeline).GetCurrentValue(default(Point), default(Point), clock)).IsEqualTo(new(1, 1));
            Seek(clock, DurationTicks);
            await Assert.That(((PointAnimationBase)clock.Timeline).GetCurrentValue(default(Point), default(Point), clock)).IsEqualTo(default(Point));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Seeks without advancing wall time.</summary>
    /// <param name="clock">The clock to position.</param>
    /// <param name="ticks">The local time.</param>
    private static void Seek(AnimationClock clock, long ticks)
    {
        clock.Controller!.Pause();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromTicks(ticks), TimeSeekOrigin.BeginTime);
    }

    /// <summary>Returns a sentinel even at zero progress to detect unwanted interpolation calls.</summary>
    private sealed class CustomDoubleFrame : DoubleKeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CustomDoubleFrame();

        /// <inheritdoc/>
        protected override double InterpolateValueCore(double baseValue, double keyFrameProgress) => Interpolated;
    }

    /// <summary>Returns a point sentinel even at zero progress.</summary>
    private sealed class CustomPointFrame : PointKeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CustomPointFrame();

        /// <inheritdoc/>
        protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress) => new(Interpolated, Interpolated);
    }
}
