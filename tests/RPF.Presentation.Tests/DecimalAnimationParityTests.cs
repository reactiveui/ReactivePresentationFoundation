// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks decimal precision, overflow, graph copies and paced repetition.</summary>
public sealed class DecimalAnimationParityTests
{
    /// <summary>The forward duration.</summary>
    private const int Seconds = 8;

    /// <summary>The repeated midpoint sample.</summary>
    private const int RepeatedSeconds = 12;

    /// <summary>The midpoint.</summary>
    private const decimal Middle = 4;

    /// <summary>The eased midpoint.</summary>
    private const decimal Eased = 2;

    /// <summary>The expected additive cumulative value.</summary>
#if NET11_0_OR_GREATER
    private const decimal Accumulated = 12.999999999999999888977697537M;
#else
    private const decimal Accumulated = 12.999999999999998M;
#endif

    /// <summary>The paced midpoint after conversion of one-third segment progress.</summary>
#if NET11_0_OR_GREATER
    private const decimal PacedMiddle = 3.9999999999999998889776975372M;
#else
    private const decimal PacedMiddle = 3.999999999999998M;
#endif

    /// <summary>The fractional progress.</summary>
    private const double Third = 1D / 3;

    /// <summary>The decimal conversion of fractional double progress.</summary>
#if NET11_0_OR_GREATER
    // .NET 11 preserves more double precision in decimal conversion. These exact values
    // are also produced by Microsoft WPF on the corresponding target runtime.
    private const decimal DecimalThird = 0.3333333333333333148296162562M;
#else
    private const decimal DecimalThird = 0.333333333333333M;
#endif

    /// <summary>Progress converts to decimal before interpolation; arithmetic overflow is preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrecisionAndOverflow()
    {
        LinearDecimalKeyFrame frame = new(1);
        await Assert.That(frame.InterpolateValue(0, Third)).IsEqualTo(DecimalThird);
        frame.Value = decimal.MaxValue;
        await Assert.That(frame.InterpolateValue(0, 1)).IsEqualTo(decimal.MaxValue);
        await Assert.That(() => frame.InterpolateValue(decimal.MinValue, Third)).Throws<OverflowException>();
        DecimalAnimation animation = new(decimal.MinValue, decimal.MaxValue, TimeSpan.FromSeconds(Seconds));
        await Assert.That(() => Evaluate(animation, (double)Middle)).Throws<OverflowException>();
        animation.From = 0;
        animation.To = Seconds;
        animation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn };
        await Assert.That(Evaluate(animation, (double)Middle)).IsEqualTo(Eased);
    }

    /// <summary>All interpolators and collection graph copies retain decimal values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesAndCopies()
    {
        SplineDecimalKeyFrame frame = new(Seconds);
        await Assert.That(frame.InterpolateValue(0, 1D / (double)Eased)).IsEqualTo(Middle);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        frame.SetValue(SplineDecimalKeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.KeySpline = new();
        DecimalKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = 0;
        await Assert.That(copy[0].Value).IsEqualTo((decimal)Seconds);
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(DecimalKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteDecimalKeyFrame(Seconds).InterpolateValue(0, Third)).IsEqualTo(0M);
        EasingDecimalKeyFrame eased = new(Seconds, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, 1D / (double)Eased)).IsEqualTo(Eased);
    }

    /// <summary>Paced decimal distances and cumulative output use the canonical arithmetic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimingAndRepeatedComposition()
    {
        DecimalAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearDecimalKeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearDecimalKeyFrame(Eased, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearDecimalKeyFrame(Seconds, KeyTime.Paced));
        await Assert.That(Evaluate(animation, (double)Eased)).IsEqualTo(Eased);
        await Assert.That(Evaluate(animation, (double)Middle)).IsEqualTo(PacedMiddle);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new((double)Eased);
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Accumulated);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, (double)Middle)).IsEqualTo(PacedMiddle);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused timeline.</summary>
    /// <param name="animation">The description.</param>
    /// <param name="seconds">The sample time.</param>
    /// <returns>The interpolated decimal.</returns>
    private static decimal Evaluate(DecimalAnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((DecimalAnimationBase)clock.Timeline).GetCurrentValue(1, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
