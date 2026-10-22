// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks reference-valued rotation animation and owned resources.</summary>
public sealed class Rotation3DAnimationTests
{
    /// <summary>The full rotation angle.</summary>
    private const double Angle = 90;

    /// <summary>The interpolation midpoint.</summary>
    private const double Half = 0.5;

    /// <summary>The deterministic duration in seconds.</summary>
    private const int Seconds = 4;

    /// <summary>The deterministic midpoint in seconds.</summary>
    private const int MiddleSeconds = 2;

    /// <summary>The floating point comparison tolerance.</summary>
    private const double Tolerance = 1e-10;

    /// <summary>The number of repeated iterations.</summary>
    private const double Repeats = 2;

    /// <summary>Keyframe timelines compose repeated rotations and invalidate nested resource changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyframeTimelineAndNestedMutation()
    {
        QuaternionRotation3D middle = new(new(new(0, 0, 1), Angle * Half));
        Rotation3DAnimationUsingKeyFrames animation = new()
        {
            Duration = TimeSpan.FromSeconds(Seconds),
            RepeatBehavior = new(Repeats),
            IsCumulative = true,
        };
        _ = animation.KeyFrames.Add(new LinearRotation3DKeyFrame(Rotation3D.Identity, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        _ = animation.KeyFrames.Add(new LinearRotation3DKeyFrame(middle, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(MiddleSeconds))));
        _ = animation.KeyFrames.Add(new LinearRotation3DKeyFrame(new QuaternionRotation3D(new(new(0, 0, 1), Angle)), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(Seconds))));
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(Seconds + MiddleSeconds), TimeSeekOrigin.BeginTime);
            var value = (QuaternionRotation3D)animation.GetCurrentValue(Rotation3D.Identity, Rotation3D.Identity, clock);
            await Assert.That(Math.Abs(value.Quaternion.Angle - (Angle + (Angle * Half))) < Tolerance).IsTrue();
            middle.Quaternion = new(new(0, 0, 1), Angle);
            value = (QuaternionRotation3D)animation.GetCurrentValue(Rotation3D.Identity, Rotation3D.Identity, clock);
            await Assert.That(Math.Abs(value.Quaternion.Angle - (Angle + Angle)) < Tolerance).IsTrue();
            var copy = animation.Clone();
            await Assert.That(ReferenceEquals(copy.KeyFrames[1].Value, middle)).IsFalse();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Exact boundaries preserve rotation references and intermediate values use quaternion interpolation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationAndReferenceBoundaries()
    {
        QuaternionRotation3D target = new(new(new(0, 0, 1), Angle));
        LinearRotation3DKeyFrame frame = new(target);
        await Assert.That(ReferenceEquals(frame.InterpolateValue(Rotation3D.Identity, 0), Rotation3D.Identity)).IsTrue();
        await Assert.That(ReferenceEquals(frame.InterpolateValue(Rotation3D.Identity, 1), target)).IsTrue();
        var middle = (QuaternionRotation3D)frame.InterpolateValue(Rotation3D.Identity, Half);
        await Assert.That(Math.Abs(middle.Quaternion.Angle - (Angle * Half)) < Tolerance).IsTrue();
        frame.Value = null!;
        await Assert.That(frame.InterpolateValue(Rotation3D.Identity, 1)).IsNull();
        await Assert.That(() => frame.InterpolateValue(Rotation3D.Identity, Half)).Throws<NullReferenceException>();
    }

    /// <summary>Collections clone mutable rotation children and freeze the owned graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotationResourcesAndCopies()
    {
        QuaternionRotation3D rotation = new(new(new(0, 0, 1), Angle));
        SplineRotation3DKeyFrame frame = new(rotation);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        Rotation3DKeyFrameCollection collection = new();
        _ = collection.Add(frame);
        var copy = collection.Clone();
        rotation.Quaternion = Quaternion.Identity;
        await Assert.That(Math.Abs(((QuaternionRotation3D)copy[0].Value).Quaternion.Angle - Angle) < Tolerance).IsTrue();
        collection.Freeze();
        await Assert.That(rotation.IsFrozen).IsTrue();
        await Assert.That(frame.IsFrozen).IsTrue();
    }

    /// <summary>Core animation samples use shortest quaternion interpolation with reference endpoints.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreClockAndValidation()
    {
        QuaternionRotation3D target = new(new(new(0, 0, 1), Angle));
        Rotation3DAnimation animation = new(Rotation3D.Identity, target, TimeSpan.FromSeconds(Seconds));
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(MiddleSeconds), TimeSeekOrigin.BeginTime);
            var value = (QuaternionRotation3D)animation.GetCurrentValue(Rotation3D.Identity, Rotation3D.Identity, clock);
            await Assert.That(Math.Abs(value.Quaternion.Angle - (Angle * Half)) < Tolerance).IsTrue();
            await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(Rotation3D));
            await Assert.That(() => animation.To = new QuaternionRotation3D(new(double.NaN, 0, 0, 1))).Throws<ArgumentException>();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
