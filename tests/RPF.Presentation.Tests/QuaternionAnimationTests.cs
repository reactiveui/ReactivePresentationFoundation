// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks quaternion arc selection, composition and owned graph copies.</summary>
public sealed class QuaternionAnimationTests
{
    /// <summary>The forward duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The sample in the second iteration.</summary>
    private const int RepeatedSeconds = 3;

    /// <summary>The rotation angle.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The midpoint interpolation progress.</summary>
    private const double HalfProgress = 0.5;

    /// <summary>The time of the paced middle frame.</summary>
    private const double PacedSeconds = 0.5;

    /// <summary>The component tolerance.</summary>
    private const double Tolerance = 1e-10;

    /// <summary>Each interpolating frame exposes its own shortest arc switch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FramesSelectShortestArc()
    {
        Quaternion destination = new(new Vector3D(0, 0, 1), -QuarterTurn);
        destination = new(-destination.X, -destination.Y, -destination.Z, -destination.W);
        var linear = new LinearQuaternionKeyFrame(destination);
        var spline = new SplineQuaternionKeyFrame(destination);
        var easing = new EasingQuaternionKeyFrame(destination);
        var expected = new Quaternion(new Vector3D(0, 0, 1), -QuarterTurn / DurationSeconds);
        await AssertClose(linear.InterpolateValue(Quaternion.Identity, HalfProgress), expected);
        await AssertClose(spline.InterpolateValue(Quaternion.Identity, HalfProgress), expected);
        await AssertClose(easing.InterpolateValue(Quaternion.Identity, HalfProgress), expected);
        linear.UseShortestPath = false;
        await Assert.That(linear.InterpolateValue(Quaternion.Identity, HalfProgress).Z > 0).IsTrue();
        await Assert.That(linear.InterpolateValue(Quaternion.Identity, 1)).IsEqualTo(destination);
    }

    /// <summary>The animation selects shortest arcs and preserves interpolated magnitude.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationArcAndMagnitude()
    {
        Quaternion destination = new(new Vector3D(0, 0, 1), -QuarterTurn);
        destination = new(-destination.X, -destination.Y, -destination.Z, -destination.W);
        var animation = new QuaternionAnimation(Quaternion.Identity, destination, TimeSpan.FromSeconds(DurationSeconds));
        var expected = new Quaternion(new Vector3D(0, 0, 1), -QuarterTurn / DurationSeconds);
        await AssertClose(Evaluate(animation, Quaternion.Identity, 1), expected);
        animation.UseShortestPath = false;
        await Assert.That(Evaluate(animation, Quaternion.Identity, 1).Z > 0).IsTrue();
        animation.From = new Quaternion(0, 0, 0, DurationSeconds);
        animation.To = new Quaternion(0, 0, 0, DurationSeconds * DurationSeconds * DurationSeconds);
        animation.UseShortestPath = true;
        await AssertClose(Evaluate(animation, Quaternion.Identity, 1), new(0, 0, 0, DurationSeconds * DurationSeconds));
    }

    /// <summary>By animation multiplies its foundation before the interpolated rotation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ByCompositionAndCumulativeRepeat()
    {
        Quaternion origin = new(new Vector3D(1, 0, 0), QuarterTurn);
        Quaternion delta = new(new Vector3D(0, 1, 0), QuarterTurn);
        var animation = new QuaternionAnimation { By = delta, Duration = TimeSpan.FromSeconds(DurationSeconds), IsCumulative = true, RepeatBehavior = new(DurationSeconds) };
        var partial = new Quaternion(new Vector3D(0, 1, 0), QuarterTurn / DurationSeconds);
        await AssertClose(Evaluate(animation, origin, RepeatedSeconds), origin * (delta * partial));
        await Assert.That((origin * partial).Z > 0).IsTrue();
        await Assert.That((partial * origin).Z < 0).IsTrue();
    }

    /// <summary>Core accumulation precedes interpolation while key frame accumulation follows it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CumulativeMultiplicationOrder()
    {
        Quaternion start = new(new Vector3D(1, 0, 0), QuarterTurn);
        Quaternion end = new(new Vector3D(0, 1, 0), QuarterTurn);
        var inverse = start;
        inverse.Invert();
        var displacement = end * inverse;
        var accumulated = new Quaternion(displacement.Axis, displacement.Angle);
        var value = Quaternion.Slerp(start, end, HalfProgress);
        var animation = new QuaternionAnimation(start, end, TimeSpan.FromSeconds(DurationSeconds))
        {
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        await AssertClose(Evaluate(animation, Quaternion.Identity, RepeatedSeconds), accumulated * value);
        var frames = new QuaternionAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromSeconds(DurationSeconds),
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        _ = frames.KeyFrames.Add(new DiscreteQuaternionKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        _ = frames.KeyFrames.Add(new LinearQuaternionKeyFrame(end, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(DurationSeconds))));
        await AssertClose(Evaluate(frames, Quaternion.Identity, RepeatedSeconds), value * end);
    }

    /// <summary>Paced quaternion times use relative rotation angles, and clones own their children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacingAndCopies()
    {
        Quaternion middle = new(new Vector3D(0, 0, 1), QuarterTurn / DurationSeconds);
        Quaternion end = new(new Vector3D(0, 0, 1), QuarterTurn * DurationSeconds);
        var animation = new QuaternionAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(DurationSeconds) };
        _ = animation.KeyFrames.Add(new DiscreteQuaternionKeyFrame(Quaternion.Identity, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        _ = animation.KeyFrames.Add(new LinearQuaternionKeyFrame(middle, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearQuaternionKeyFrame(end, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(DurationSeconds))));
        await AssertClose(Evaluate(animation, Quaternion.Identity, HalfProgress), middle);
        var copy = animation.CloneCurrentValue();
        await Assert.That(ReferenceEquals(copy.KeyFrames, animation.KeyFrames)).IsFalse();
        await Assert.That(ReferenceEquals(copy.KeyFrames[1], animation.KeyFrames[1])).IsFalse();
        copy.KeyFrames[1].Value = end;
        await Assert.That(animation.KeyFrames[1].Value).IsEqualTo(middle);
        animation.Freeze();
        var frozen = (QuaternionAnimationUsingKeyFrames)animation.GetAsFrozen();
        await Assert.That(frozen.KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused clock and releases it deterministically.</summary>
    /// <param name="animation">The sampled animation.</param>
    /// <param name="origin">The foundation rotation.</param>
    /// <param name="seconds">The sample time.</param>
    /// <returns>The animation output.</returns>
    private static Quaternion Evaluate(QuaternionAnimationBase animation, Quaternion origin, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return animation.GetCurrentValue(origin, Quaternion.Identity, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Compares quaternion components with a numerical tolerance.</summary>
    /// <param name="actual">The output.</param>
    /// <param name="expected">The expected quaternion.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertClose(Quaternion actual, Quaternion expected)
    {
        await Assert.That(Math.Abs(actual.X - expected.X) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(actual.Y - expected.Y) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(actual.Z - expected.Z) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(actual.W - expected.W) < Tolerance).IsTrue();
    }
}
