// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies Boolean key frame resources and deterministic timing.</summary>
public sealed class BooleanKeyFrameTests
{
    /// <summary>The starting value.</summary>
    private const bool Origin = false;

    /// <summary>The target value.</summary>
    private const bool Target = true;

    /// <summary>The normalized midpoint.</summary>
    private const double Half = .5;

    /// <summary>The full duration.</summary>
    private const int EndSeconds = 4;

    /// <summary>The intermediate boundary.</summary>
    private const int MiddleSeconds = 2;

    /// <summary>Discrete interpolation, untyped access and owned graph copies retain the value type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceAndCollectionContracts()
    {
        DiscreteBooleanKeyFrame frame = new(Target);
        await Assert.That(frame.InterpolateValue(Origin, Half)).IsFalse();
        await Assert.That(frame.InterpolateValue(Origin, 1)).IsTrue();
        IKeyFrame untyped = frame;
        await Assert.That((bool)untyped.Value).IsTrue();
        await Assert.That(() => frame.InterpolateValue(Origin, -Half)).Throws<ArgumentOutOfRangeException>();
        BooleanKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var clone = frames.Clone();
        frame.Value = Origin;
        await Assert.That(clone[0].Value).IsTrue();
        await Assert.That(ReferenceEquals(frame, clone[0])).IsFalse();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(BooleanKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(((BooleanKeyFrameCollection)clone.GetAsFrozen())[0].IsFrozen).IsTrue();
    }

    /// <summary>Equal values have zero paced distance and timelines preserve copy isolation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimelineAndCopies()
    {
        BooleanAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(EndSeconds) };
        _ = animation.KeyFrames.Add(new DiscreteBooleanKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteBooleanKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteBooleanKeyFrame(Target, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteBooleanKeyFrame(Origin, KeyTime.Paced));
        await Assert.That(Evaluate(animation, 0)).IsFalse();
        await Assert.That(Evaluate(animation, 1)).IsFalse();
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsTrue();
        await Assert.That(Evaluate(animation, EndSeconds)).IsFalse();
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(clone, MiddleSeconds)).IsTrue();
        await Assert.That(Evaluate(currentClone, MiddleSeconds)).IsTrue();
        clone.Freeze();
        await Assert.That(clone.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(((BooleanAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen()).KeyFrames[0].IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused timeline without elapsed wall time.</summary>
    /// <param name="animation">The description to sample.</param>
    /// <param name="seconds">The local time.</param>
    /// <returns>The current value.</returns>
    private static bool Evaluate(BooleanAnimationUsingKeyFrames animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((BooleanAnimationBase)clock.Timeline).GetCurrentValue(Origin, Target, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
