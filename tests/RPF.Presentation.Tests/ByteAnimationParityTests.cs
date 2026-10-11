// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks byte rounding, narrowing and keyframe resource behavior.</summary>
public sealed class ByteAnimationParityTests
{
    /// <summary>The short forward duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The decreasing origin.</summary>
    private const byte DecreasingOrigin = 10;

    /// <summary>The decreasing halfway result.</summary>
    private const byte DecreasingMiddle = 6;

    /// <summary>The accumulated second-iteration result.</summary>
    private const byte WrappedRepeat = 252;

    /// <summary>The second iteration sample.</summary>
    private const int RepeatSeconds = 3;

    /// <summary>The normalized halfway progress.</summary>
    private const double Half = .5;

    /// <summary>The long paced duration and final value.</summary>
    private const byte End = 8;

    /// <summary>The paced midpoint.</summary>
    private const byte Middle = 4;

    /// <summary>The additive cumulative paced result.</summary>
    private const byte PacedRepeat = 13;

    /// <summary>The repeated paced midpoint time.</summary>
    private const int PacedRepeatSeconds = 12;

    /// <summary>Byte interpolation's pre-scaling half offset differs from ordinary integer rounding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecreasingInterpolationAndExactFrameEndpoint()
    {
        LinearByteKeyFrame frame = new(0);
        await Assert.That(frame.InterpolateValue(DecreasingOrigin, Half)).IsEqualTo(DecreasingMiddle);
        await Assert.That(frame.InterpolateValue(DecreasingOrigin, 1)).IsEqualTo((byte)0);
        ByteAnimation animation = new(DecreasingOrigin, 0, TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(DecreasingMiddle);
        await Assert.That(Evaluate(animation, DurationSeconds)).IsEqualTo((byte)1);
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(DurationSeconds);
        await Assert.That(Evaluate(animation, RepeatSeconds)).IsEqualTo(WrappedRepeat);
    }

    /// <summary>Spline defaults, nullable endpoints and graph copies retain canonical contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceDefaultsAndCopies()
    {
        ByteAnimation animation = new();
        await Assert.That(animation.From).IsNull();
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(byte));
        SplineByteKeyFrame frame = new(End);
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo(Middle);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        frame.SetValue(SplineByteKeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.KeySpline = new();
        ByteKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = 0;
        await Assert.That(copy[0].Value).IsEqualTo(End);
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(ByteKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteByteKeyFrame(End).InterpolateValue(0, Half)).IsEqualTo((byte)0);
        EasingByteKeyFrame eased = new(End, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, Half)).IsEqualTo((byte)DurationSeconds);
    }

    /// <summary>Pacing uses promoted integer differences before cumulative and additive byte composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimingAndRepeatedComposition()
    {
        ByteAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(End) };
        _ = animation.KeyFrames.Add(new LinearByteKeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearByteKeyFrame(DurationSeconds, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearByteKeyFrame(End, KeyTime.Paced));
        await Assert.That(Evaluate(animation, DurationSeconds)).IsEqualTo((byte)DurationSeconds);
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(Middle);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(DurationSeconds);
        await Assert.That(Evaluate(animation, PacedRepeatSeconds, 1)).IsEqualTo(PacedRepeat);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, Middle)).IsEqualTo(Middle);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused description without elapsed wall time.</summary>
    /// <param name="animation">The animation.</param>
    /// <param name="seconds">The local time.</param>
    /// <param name="origin">The underlying origin.</param>
    /// <returns>The animated byte.</returns>
    private static byte Evaluate(ByteAnimationBase animation, double seconds, byte origin = 0)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((ByteAnimationBase)clock.Timeline).GetCurrentValue(origin, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
