// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks Int64 rounding, unchecked arithmetic, pacing and graph copies.</summary>
public sealed class Int64AnimationParityTests
{
    /// <summary>The iteration duration in seconds.</summary>
    private const int Seconds = 8;

    /// <summary>The midpoint sample.</summary>
    private const int Middle = 4;

    /// <summary>The repeat midpoint sample.</summary>
    private const int Repeated = 12;

    /// <summary>The signed midpoint progress.</summary>
    private const double Half = 0.5D;

    /// <summary>The smallest exactly rounded displacement used in midpoint tests.</summary>
    private const long Unit = 1;

    /// <summary>The canonical repeated additive result.</summary>
    private const long Composed = 13;

    /// <summary>The number of repeated iterations.</summary>
    private const int Twice = 2;

    /// <summary>The first integer that loses a bit when converted to double.</summary>
    private const long InexactDouble = 9_007_199_254_740_993;

    /// <summary>The repeated midpoint after double conversion and scaling.</summary>
    private const long ScaledMidpoint = 13_510_798_882_111_488;

    /// <summary>WPF rounds displacement away from zero and subtracts before conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundingAndExtremeSubtraction()
    {
        LinearInt64KeyFrame frame = new(Unit);
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo(Unit);
        frame.Value = -Unit;
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo(-Unit);
        frame.Value = long.MaxValue;
        await Assert.That(frame.InterpolateValue(long.MinValue, 0)).IsEqualTo(long.MinValue);
        await Assert.That(frame.InterpolateValue(long.MinValue, 1)).IsEqualTo(long.MaxValue);
        await Assert.That(frame.InterpolateValue(long.MinValue, Half)).IsEqualTo(long.MaxValue);
        Int64Animation animation = new(long.MinValue, long.MaxValue, TimeSpan.FromSeconds(Seconds));
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(long.MaxValue);
        animation.From = null;
        animation.To = null;
        animation.By = Seconds;
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(Unit + Middle);
        animation.From = long.MaxValue;
        animation.By = Unit;
        await Assert.That(Evaluate(animation, Seconds)).IsEqualTo(long.MinValue);
    }

    /// <summary>Repeat displacement converts to double before multiplication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatScalingPreservesDoubleConversion()
    {
        Int64Animation animation = new(0, InexactDouble, TimeSpan.FromSeconds(Seconds))
        {
            IsCumulative = true,
            RepeatBehavior = new((double)Twice),
        };
        await Assert.That(Evaluate(animation, Repeated)).IsEqualTo(ScaledMidpoint);
    }

    /// <summary>Spline defaults and graph copies retain owned children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesAndCopies()
    {
        SplineInt64KeyFrame frame = new(Seconds);
        SplineInt64KeyFrame other = new();
        await Assert.That(ReferenceEquals(frame.KeySpline, other.KeySpline)).IsTrue();
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo((long)Middle);
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        frame.SetValue(SplineInt64KeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.KeySpline = new();
        Int64KeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = 0;
        await Assert.That(copy[0].Value).IsEqualTo((long)Seconds);
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(Int64KeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteInt64KeyFrame(Seconds).InterpolateValue(0, Half)).IsEqualTo(0L);
        EasingInt64KeyFrame eased = new(Seconds, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, Half)).IsEqualTo((long)(Middle / Twice));
    }

    /// <summary>Pacing preserves integer distances and repeat composition uses double scaling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedRepeatsAndDistanceOverflow()
    {
        Int64AnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearInt64KeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt64KeyFrame(Middle / Twice, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt64KeyFrame(Seconds, KeyTime.Paced));
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo((long)Middle);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new((double)Twice);
        await Assert.That(Evaluate(animation, Repeated)).IsEqualTo(Composed);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, Middle)).IsEqualTo((long)Middle);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
        Int64AnimationUsingKeyFrames overflow = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = overflow.KeyFrames.Add(new LinearInt64KeyFrame(0, KeyTime.Paced));
        _ = overflow.KeyFrames.Add(new LinearInt64KeyFrame(long.MinValue, KeyTime.Paced));
        _ = overflow.KeyFrames.Add(new LinearInt64KeyFrame(0, KeyTime.Paced));
        await Assert.That(() => Evaluate(overflow, Middle)).Throws<OverflowException>();
    }

    /// <summary>Exact duplicate boundaries select the final collection entry without dispatch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateBoundariesBypassCustomInterpolation()
    {
        Int64AnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        var boundary = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(Middle));
        _ = animation.KeyFrames.Add(new BoundaryFrame { Value = Unit, KeyTime = boundary });
        _ = animation.KeyFrames.Add(new BoundaryFrame { Value = Seconds, KeyTime = boundary });
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo((long)Seconds);
        await Assert.That(() => Evaluate(animation, Unit)).Throws<InvalidOperationException>();
    }

    /// <summary>Samples a paused timeline and removes its clock.</summary>
    /// <param name="animation">The timeline description.</param>
    /// <param name="seconds">The sample time.</param>
    /// <returns>The animated value.</returns>
    private static long Evaluate(Int64AnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((Int64AnimationBase)clock.Timeline).GetCurrentValue(Unit, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Detects interpolation calls at stored key frame boundaries.</summary>
    private sealed class BoundaryFrame : Int64KeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new BoundaryFrame();

        /// <inheritdoc/>
        protected override long InterpolateValueCore(long baseValue, double keyFrameProgress) => throw new InvalidOperationException("Boundary interpolation was dispatched.");
    }
}
