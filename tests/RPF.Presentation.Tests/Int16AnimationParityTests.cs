// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks signed rounding, narrowing, repetition and graph ownership.</summary>
public sealed class Int16AnimationParityTests
{
    /// <summary>The normalized midpoint.</summary>
    private const double Half = 0.5D;

    /// <summary>The duration in seconds.</summary>
    private const int Seconds = 8;

    /// <summary>The repeated midpoint sample.</summary>
    private const int RepeatedSeconds = 12;

    /// <summary>The midpoint value and time.</summary>
    private const short Middle = 4;

    /// <summary>The eased midpoint.</summary>
    private const short Eased = 2;

    /// <summary>The composed repeat result.</summary>
    private const short Repeated = 13;

    /// <summary>Signed half increments round away from zero before adding the origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedRoundingAndExtremes()
    {
        LinearInt16KeyFrame positive = new(1);
        LinearInt16KeyFrame negative = new(-1);
        await Assert.That(positive.InterpolateValue(0, Half)).IsEqualTo((short)1);
        await Assert.That(negative.InterpolateValue(0, Half)).IsEqualTo((short)-1);
        await Assert.That(positive.InterpolateValue(Eased, Half)).IsEqualTo((short)1);
        positive.Value = short.MaxValue;
        await Assert.That(positive.InterpolateValue(short.MinValue, 0)).IsEqualTo(short.MinValue);
        await Assert.That(positive.InterpolateValue(short.MinValue, 1)).IsEqualTo(short.MaxValue);

        // The rounded displacement narrows before the origin is added. Microsoft WPF
        // follows the runtime's floating-point-to-short conversion at this overflow.
#if NET11_0_OR_GREATER
        await Assert.That(positive.InterpolateValue(short.MinValue, Half)).IsEqualTo((short)-1);
#else
        await Assert.That(positive.InterpolateValue(short.MinValue, Half)).IsEqualTo((short)0);
#endif
        negative.Value = short.MinValue;
        await Assert.That(negative.InterpolateValue(short.MaxValue, Half)).IsEqualTo((short)-1);
        Int16Animation animation = new(0, 1, TimeSpan.FromSeconds(Seconds));
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo((short)1);
        animation.To = -1;
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo((short)-1);
        animation.From = short.MaxValue;
        animation.To = null;
        animation.By = 1;
        await Assert.That(Evaluate(animation, Seconds)).IsEqualTo(short.MinValue);
    }

    /// <summary>All interpolators and collection copies retain integer values and ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolatorsAndCopies()
    {
        SplineInt16KeyFrame frame = new(Seconds);
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo(Middle);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(frame.KeySpline, new SplineInt16KeyFrame().KeySpline)).IsTrue();
        frame.KeySpline = new();
        Int16KeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = 0;
        await Assert.That(copy[0].Value).IsEqualTo((short)Seconds);
        await Assert.That(ReferenceEquals(frame, copy[0])).IsFalse();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(Int16KeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteInt16KeyFrame(Seconds).InterpolateValue(0, Half)).IsEqualTo((short)0);
        EasingInt16KeyFrame eased = new(Seconds, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, Half)).IsEqualTo(Eased);
    }

    /// <summary>Paced distances, stable duplicate boundaries and cumulative composition remain exact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimingAndRepeats()
    {
        Int16AnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearInt16KeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt16KeyFrame(Eased, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt16KeyFrame(Seconds, KeyTime.Paced));
        await Assert.That(Evaluate(animation, Eased)).IsEqualTo(Eased);
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(Middle);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(Eased);
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Repeated);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, Middle)).IsEqualTo(Middle);
        _ = copy.KeyFrames.Add(new DiscreteInt16KeyFrame(Eased, TimeSpan.FromSeconds(Middle)));
        _ = copy.KeyFrames.Add(new DiscreteInt16KeyFrame(Middle, TimeSpan.FromSeconds(Middle)));
        await Assert.That(Evaluate(copy, Middle)).IsEqualTo(Middle);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
        Int16Animation direct = new(0, Seconds, TimeSpan.FromSeconds(Seconds))
        {
            IsAdditive = true,
            IsCumulative = true,
            RepeatBehavior = new(Eased),
        };
        await Assert.That(Evaluate(direct, RepeatedSeconds)).IsEqualTo(Repeated);
        Int16AnimationUsingKeyFrames boundary = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = boundary.KeyFrames.Add(new BoundaryFrame { Value = Middle, KeyTime = TimeSpan.FromSeconds(Middle) });
        await Assert.That(Evaluate(boundary, Middle)).IsEqualTo(Middle);
    }

    /// <summary>Samples the paused clock and always releases its controller.</summary>
    /// <param name="animation">The timeline description.</param>
    /// <param name="seconds">The local sample time.</param>
    /// <returns>The sampled integer value.</returns>
    private static short Evaluate(Int16AnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((Int16AnimationBase)clock.Timeline).GetCurrentValue(1, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Detects unwanted custom interpolation at a resolved frame boundary.</summary>
    private sealed class BoundaryFrame : Int16KeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new BoundaryFrame();

        /// <inheritdoc/>
        protected override short InterpolateValueCore(short baseValue, double keyFrameProgress)
            => throw new InvalidOperationException("Exact frame boundaries must bypass interpolation.");
    }
}
