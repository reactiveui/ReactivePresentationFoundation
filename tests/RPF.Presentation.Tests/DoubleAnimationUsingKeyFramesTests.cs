// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies key frame timing and ownership with deterministic clock seeks.</summary>
public sealed class DoubleAnimationUsingKeyFramesTests
{
    /// <summary>Defines a complete explicit animation duration.</summary>
    private const int DurationSeconds = 4;

    /// <summary>Defines a middle frame's value.</summary>
    private const double MiddleValue = 10;

    /// <summary>Defines an endpoint's value.</summary>
    private const double EndValue = 40;

    /// <summary>Defines the intermediate expected value.</summary>
    private const double InterpolatedValue = 25;

    /// <summary>Defines the default destination when no key frames exist.</summary>
    private const double DefaultDestination = 80;

    /// <summary>Defines the permitted floating point error.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The elapsed time halfway through the test duration.</summary>
    private const int MidpointSeconds = 2;

    /// <summary>The elapsed time of the later interpolation sample.</summary>
    private const int LaterSeconds = 3;

    /// <summary>The normalized half interval.</summary>
    private const double Half = 0.5;

    /// <summary>Explicit times are sorted without reordering the retained collection.</summary>
    [Test]
    public void ExplicitUnsortedAndDuplicateTimesAreStable()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, TimeSpan.FromSeconds(DurationSeconds)));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(MiddleValue, TimeSpan.FromSeconds(MidpointSeconds)));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(InterpolatedValue, TimeSpan.FromSeconds(MidpointSeconds)));
        Equal(Evaluate(animation, 1), MiddleValue / MidpointSeconds);
        Equal(Evaluate(animation, MidpointSeconds), InterpolatedValue);
        Equal(Evaluate(animation, LaterSeconds), (InterpolatedValue + EndValue) / MidpointSeconds);
        Equal(animation.KeyFrames[0].Value, EndValue);
    }

    /// <summary>Percentages use the explicit duration and interpolate from the supplied origin.</summary>
    [Test]
    public void PercentTimesUseDurationAndOrigin()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(MiddleValue, KeyTime.FromPercent(Half)));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, KeyTime.FromPercent(1)));
        Equal(Evaluate(animation, 1), MiddleValue / MidpointSeconds);
        Equal(Evaluate(animation, LaterSeconds), InterpolatedValue);
    }

    /// <summary>Uniform runs divide their surrounding anchors into equal intervals.</summary>
    [Test]
    public void UniformTimesResolveBetweenExplicitAnchors()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(MiddleValue, KeyTime.Uniform));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, KeyTime.Uniform));
        Equal(Evaluate(animation, 1), MiddleValue / MidpointSeconds);
        Equal(Evaluate(animation, LaterSeconds), InterpolatedValue);
        animation.KeyFrames.Insert(0, new LinearDoubleKeyFrame(0, TimeSpan.Zero));
        Equal(Evaluate(animation, MidpointSeconds), MiddleValue);
    }

    /// <summary>Paced interpolation apportions time by absolute value distance.</summary>
    [Test]
    public void PacedTimesUseDistancesAndInitialZeroAnchor()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(MiddleValue, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, KeyTime.Paced));
        Equal(Evaluate(animation, 0), 0);
        Equal(Evaluate(animation, 1), MiddleValue);
        Equal(Evaluate(animation, MidpointSeconds), EndValue / MidpointSeconds);
        Equal(Evaluate(animation, LaterSeconds), EndValue - MiddleValue);
    }

    /// <summary>Automatic duration uses the latest absolute key time or a one second fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaturalDurationUsesAbsoluteTimes()
    {
        var animation = new DoubleAnimationUsingKeyFrames();
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(MiddleValue, TimeSpan.FromSeconds(MidpointSeconds)));
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, TimeSpan.FromSeconds(DurationSeconds)));
        var explicitClock = animation.CreateClock();
        var percentAnimation = new DoubleAnimationUsingKeyFrames();
        _ = percentAnimation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, KeyTime.FromPercent(1)));
        var percentClock = percentAnimation.CreateClock();
        try
        {
            await Assert.That(explicitClock.NaturalDuration.TimeSpan).IsEqualTo(TimeSpan.FromSeconds(DurationSeconds));
            await Assert.That(percentClock.NaturalDuration.TimeSpan).IsEqualTo(TimeSpan.FromSeconds(1));
        }
        finally
        {
            explicitClock.Controller!.Remove();
            percentClock.Controller!.Remove();
        }
    }

    /// <summary>Additive and cumulative values use the origin and completed iteration count.</summary>
    [Test]
    public void AdditiveAndCumulativeValuesCompose()
    {
        var animation = Animation();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(MidpointSeconds);
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(EndValue, TimeSpan.FromSeconds(DurationSeconds)));
        Equal(Evaluate(animation, DurationSeconds + 1, MiddleValue), MiddleValue + EndValue + MiddleValue);
    }

    /// <summary>Child changes propagate and cloning preserves an independent editable graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildChangesCloneAndFreezePreserveOwnership()
    {
        var animation = Animation();
        var frame = new LinearDoubleKeyFrame(EndValue, TimeSpan.FromSeconds(DurationSeconds));
        _ = animation.KeyFrames.Add(frame);
        var changes = 0;
        animation.Changed += (_, _) => changes++;
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        frame.Value = MiddleValue;
        Equal(Evaluate(animation, MidpointSeconds), MiddleValue / MidpointSeconds);
        Equal(Evaluate(clone, MidpointSeconds), EndValue / MidpointSeconds);
        Equal(Evaluate(currentClone, MidpointSeconds), EndValue / MidpointSeconds);
        await Assert.That(changes).IsGreaterThan(0);
        await Assert.That(ReferenceEquals(clone.KeyFrames, animation.KeyFrames)).IsFalse();
        await Assert.That(ReferenceEquals(clone.KeyFrames[0], frame)).IsFalse();
        animation.Freeze();
        await Assert.That(animation.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(frame.IsFrozen).IsTrue();
        var frozen = (DoubleAnimationUsingKeyFrames)clone.GetAsFrozen();
        var currentFrozen = (DoubleAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen();
        await Assert.That(frozen.KeyFrames[0].IsFrozen).IsTrue();
        await Assert.That(currentFrozen.KeyFrames[0].IsFrozen).IsTrue();
    }

    /// <summary>Markup and untyped access populate the same owned key frame collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupAndEmptyCollectionBehavior()
    {
        var animation = Animation();
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsFalse();
        Equal(Evaluate(animation, 1), DefaultDestination);
        var frame = new LinearDoubleKeyFrame(EndValue, TimeSpan.FromSeconds(DurationSeconds));
        ((IAddChild)animation).AddChild(frame);
        await Assert.That(() => ((IAddChild)animation).AddText(" \t\r\n")).Throws<InvalidOperationException>();
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsTrue();
        await Assert.That(ReferenceEquals(((IKeyFrameAnimation)animation).KeyFrames, animation.KeyFrames)).IsTrue();
        animation.KeyFrames.Clear();
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsFalse();
        animation.Freeze();
        await Assert.That(animation.KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Creates an animation with a four second explicit duration.</summary>
    /// <returns>The animation description.</returns>
    private static DoubleAnimationUsingKeyFrames Animation() => new() { Duration = TimeSpan.FromSeconds(DurationSeconds) };

    /// <summary>Evaluates the immutable clock snapshot at a deterministic elapsed time.</summary>
    /// <param name="animation">The source description.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <param name="origin">The underlying origin.</param>
    /// <returns>The interpolated output.</returns>
    private static double Evaluate(DoubleAnimationUsingKeyFrames animation, double seconds, double origin = 0)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (double)clock.GetCurrentValue(origin, DefaultDestination);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Checks an interpolated double within rounding tolerance.</summary>
    /// <param name="actual">The observed output.</param>
    /// <param name="expected">The expected output.</param>
    private static void Equal(double actual, double expected)
    {
        if (Math.Abs(actual - expected) <= Tolerance)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {expected}, received {actual}.");
    }
}
