// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks integer rounding, operation order, timing and resource copies.</summary>
public sealed class Int32AnimationParityTests
{
    /// <summary>The interpolation midpoint.</summary>
    private const double Half = 0.5D;

    /// <summary>The forward duration in seconds.</summary>
    private const int Seconds = 8;

    /// <summary>The midpoint sample in seconds.</summary>
    private const int MiddleSeconds = 4;

    /// <summary>The sample in the second repeat.</summary>
    private const int RepeatedSeconds = 12;

    /// <summary>The repeat count.</summary>
    private const double RepeatCount = 2D;

    /// <summary>The final composed value.</summary>
    private const int RepeatedValue = 13;

    /// <summary>The midpoint with an additive underlying value.</summary>
    private const int AdditiveMidpoint = 6;

    /// <summary>Paced resolution occurs while checking and freezing the graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezingResolvesPacedTimes()
    {
        Int32AnimationUsingKeyFrames animation = new();
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(int.MinValue, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(0, KeyTime.Paced));
        await Assert.That(() => animation.CanFreeze).Throws<OverflowException>();
        var invalidCopy = animation.Clone();
        await Assert.That(invalidCopy.Freeze).Throws<OverflowException>();
        animation.KeyFrames[1].Value = 1;
        await Assert.That(animation.CanFreeze).IsTrue();
        animation.Freeze();
        await Assert.That(animation.KeyFrames[1].IsFrozen).IsTrue();
    }

    /// <summary>Half-unit displacements round away from zero before adding the origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedDisplacementRoundingAndExtremes()
    {
        await Assert.That(new LinearInt32KeyFrame(1).InterpolateValue(0, Half)).IsEqualTo(1);
        await Assert.That(new LinearInt32KeyFrame(0).InterpolateValue(1, Half)).IsEqualTo(0);
        await Assert.That(new LinearInt32KeyFrame(-1).InterpolateValue(0, Half)).IsEqualTo(-1);
        await Assert.That(new LinearInt32KeyFrame(0).InterpolateValue(-1, Half)).IsEqualTo(0);
        LinearInt32KeyFrame frame = new(int.MaxValue);
        await Assert.That(frame.InterpolateValue(int.MinValue, 0)).IsEqualTo(int.MinValue);
        await Assert.That(frame.InterpolateValue(int.MinValue, 1)).IsEqualTo(int.MaxValue);
        await Assert.That(frame.InterpolateValue(int.MinValue, Half)).IsEqualTo(int.MaxValue);
        Int32Animation animation = new(int.MinValue, int.MaxValue, TimeSpan.FromSeconds(Seconds));
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(int.MaxValue);
    }

    /// <summary>Shared splines, easing, discrete values and independent graph copies are preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesAndGraphCopies()
    {
        SplineInt32KeyFrame frame = new(Seconds);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(frame.KeySpline, new SplineInt32KeyFrame().KeySpline)).IsTrue();
        await Assert.That(frame.InterpolateValue(0, Half)).IsEqualTo(MiddleSeconds);
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        frame.SetValue(SplineInt32KeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.KeySpline = new();
        Int32KeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = 0;
        await Assert.That(copy[0].Value).IsEqualTo(Seconds);
        var currentCopy = (Int32KeyFrameCollection)copy.CloneCurrentValue();
        await Assert.That(ReferenceEquals(copy[0], currentCopy[0])).IsFalse();
        var frozenCopy = (Int32KeyFrameCollection)copy.GetAsFrozen();
        await Assert.That(frozenCopy[0].IsFrozen).IsTrue();
        var currentFrozenCopy = (Int32KeyFrameCollection)copy.GetCurrentValueAsFrozen();
        await Assert.That(currentFrozenCopy[0].IsFrozen).IsTrue();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(Int32KeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(new DiscreteInt32KeyFrame(Seconds).InterpolateValue(0, Half)).IsEqualTo(0);
        EasingInt32KeyFrame eased = new(Seconds, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Assert.That(eased.InterpolateValue(0, Half)).IsEqualTo(Seconds / MiddleSeconds);
    }

    /// <summary>Paced distances, stable duplicates and repeat composition use integer operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimingDuplicatesAndRepeatedComposition()
    {
        Int32AnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(1, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(Seconds, KeyTime.Paced));
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(1);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(MiddleSeconds);
        var copy = animation.Clone();
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(RepeatCount);
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(RepeatedValue);
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(copy, MiddleSeconds)).IsEqualTo(MiddleSeconds);
        copy.Freeze();
        await Assert.That(copy.KeyFrames.IsFrozen).IsTrue();
        Int32AnimationUsingKeyFrames duplicate = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = duplicate.KeyFrames.Add(new LinearInt32KeyFrame(1, TimeSpan.FromSeconds(MiddleSeconds)));
        _ = duplicate.KeyFrames.Add(new ThrowingFrame { Value = Seconds, KeyTime = TimeSpan.FromSeconds(MiddleSeconds) });
        await Assert.That(Evaluate(duplicate, MiddleSeconds)).IsEqualTo(Seconds);
    }

    /// <summary>Nullable endpoint modes and cumulative displacement compose in source order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullableEndpointsAndRepeatedDisplacement()
    {
        Int32Animation animation = new() { Duration = TimeSpan.FromSeconds(Seconds), By = Seconds };
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(MiddleSeconds + 1);
        animation.From = 1;
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(MiddleSeconds + 1);
        animation.To = Seconds;
        animation.By = int.MaxValue;
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(MiddleSeconds + 1);
        animation.IsAdditive = true;
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(AdditiveMidpoint);
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(RepeatCount);
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(RepeatedValue);
        animation.From = null;
        animation.To = null;
        animation.By = null;
        animation.IsAdditive = false;
        animation.IsCumulative = false;
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(0);
    }

    /// <summary>Pacing preserves Math.Abs overflow for the minimum integer distance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedMinimumDistanceOverflow()
    {
        Int32AnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(Seconds) };
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(0, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(int.MinValue, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearInt32KeyFrame(0, KeyTime.Paced));
        await Assert.That(() => Evaluate(animation, MiddleSeconds)).Throws<OverflowException>();
    }

    /// <summary>Samples an owned paused clock and always removes it.</summary>
    /// <param name="animation">The animation.</param>
    /// <param name="seconds">The sample time.</param>
    /// <returns>The animated integer.</returns>
    private static int Evaluate(Int32AnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((Int32AnimationBase)clock.Timeline).GetCurrentValue(1, 0, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Rejects interpolation so exact boundary dispatch is observable.</summary>
    private sealed class ThrowingFrame : Int32KeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ThrowingFrame();

        /// <inheritdoc/>
        protected override int InterpolateValueCore(int baseValue, double keyFrameProgress) => throw new InvalidOperationException();
    }
}
