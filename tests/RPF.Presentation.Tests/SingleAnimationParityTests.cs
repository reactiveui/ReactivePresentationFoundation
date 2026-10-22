// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks Single arithmetic, resource copies and paced repetition.</summary>
public sealed class SingleAnimationParityTests
{
    /// <summary>The forward duration.</summary>
    private const int Seconds = 8;

    /// <summary>The repeated midpoint sample.</summary>
    private const int RepeatedSeconds = 12;

    /// <summary>The midpoint value.</summary>
    private const float Middle = 4;

    /// <summary>The eased midpoint value.</summary>
    private const float Eased = 2;

    /// <summary>The expected additive cumulative value.</summary>
    private const float Accumulated = 13;

    /// <summary>The fractional progress.</summary>
    private const double Third = 1D / 3;

    /// <summary>A channel distinguishing cast placement.</summary>
    private const float Large = 10_000_000_000;

    /// <summary>The correctly rounded third of the large channel.</summary>
    private const float RoundedThird = 3_333_333_248;

    /// <summary>Interpolation casts the product after double progress multiplication and retains overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArithmeticAndValidation()
    {
        LinearSingleKeyFrame frame = new(Large);
        await Assert.That(frame.InterpolateValue(0, Third)).IsEqualTo(RoundedThird);
        SingleAnimation animation = new(-float.MaxValue, float.MaxValue, TimeSpan.FromSeconds(Seconds));
        await Assert.That(float.IsPositiveInfinity(Evaluate(animation, Middle))).IsTrue();
        animation.From = 0;
        animation.To = Seconds;
        animation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn };
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(Eased);
        await Assert.That(() => animation.From = float.NaN).Throws<ArgumentException>();
        frame.Value = float.NaN;
        await Assert.That(float.IsNaN(frame.InterpolateValue(0, 1))).IsTrue();
    }

    /// <summary>Spline metadata, interpolation and owned collection graph copies retain WPF semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCopiesAndDefaults()
    {
        SplineSingleKeyFrame frame = new(Seconds);
        SplineSingleKeyFrame other = new();
        await Assert.That(ReferenceEquals(frame.KeySpline, other.KeySpline)).IsTrue();
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(frame.InterpolateValue(0, 1D / Eased)).IsEqualTo(Middle);
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        frame.SetValue(SplineSingleKeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.KeySpline = new();
        SingleKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        await Assert.That(ReferenceEquals(frame, copy[0])).IsFalse();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(SingleKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteSingleKeyFrame(Seconds).InterpolateValue(0, Third)).IsEqualTo(0F);
        EasingSingleKeyFrame eased = new(Seconds, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, 1D / Eased)).IsEqualTo(Eased);
    }

    /// <summary>Paced timing and repeat composition retain typed values and independent copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimingAndRepeatedComposition()
    {
        SingleAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearSingleKeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearSingleKeyFrame(Eased, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearSingleKeyFrame(Seconds, KeyTime.Paced));
        await Assert.That(Evaluate(animation, Eased)).IsEqualTo(Eased);
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(Middle);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(Eased);
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Accumulated);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, Middle)).IsEqualTo(Middle);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused animation description.</summary>
    /// <param name="animation">The description.</param>
    /// <param name="seconds">The sample time.</param>
    /// <returns>The interpolated value.</returns>
    private static float Evaluate(SingleAnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((SingleAnimationBase)clock.Timeline).GetCurrentValue(1, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
