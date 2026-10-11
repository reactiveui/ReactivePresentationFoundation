// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies Char key frame resources and deterministic timing.</summary>
public sealed class CharKeyFrameTests
{
    /// <summary>The starting value.</summary>
    private const char Origin = 'a';

    /// <summary>The target value.</summary>
    private const char Target = 'b';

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
        DiscreteCharKeyFrame frame = new(Target);
        await Assert.That(frame.InterpolateValue(Origin, Half)).IsEqualTo(Origin);
        await Assert.That(frame.InterpolateValue(Origin, 1)).IsEqualTo(Target);
        IKeyFrame untyped = frame;
        await Assert.That((char)untyped.Value).IsEqualTo(Target);
        await Assert.That(() => frame.InterpolateValue(Origin, -Half)).Throws<ArgumentOutOfRangeException>();
        CharKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var clone = frames.Clone();
        frame.Value = Origin;
        await Assert.That(clone[0].Value).IsEqualTo(Target);
        await Assert.That(ReferenceEquals(frame, clone[0])).IsFalse();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(CharKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(((CharKeyFrameCollection)clone.GetAsFrozen())[0].IsFrozen).IsTrue();
    }

    /// <summary>Equal values have zero paced distance and timelines preserve copy isolation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimelineAndCopies()
    {
        CharAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(EndSeconds) };
        _ = animation.KeyFrames.Add(new DiscreteCharKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteCharKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteCharKeyFrame(Target, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteCharKeyFrame(Origin, KeyTime.Paced));
        await Assert.That(Evaluate(animation, 0)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(Target);
        await Assert.That(Evaluate(animation, EndSeconds)).IsEqualTo(Origin);
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(clone, MiddleSeconds)).IsEqualTo(Target);
        await Assert.That(Evaluate(currentClone, MiddleSeconds)).IsEqualTo(Target);
        clone.Freeze();
        await Assert.That(clone.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(((CharAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen()).KeyFrames[0].IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused timeline without elapsed wall time.</summary>
    /// <param name="animation">The description to sample.</param>
    /// <param name="seconds">The local time.</param>
    /// <returns>The current value.</returns>
    private static char Evaluate(CharAnimationUsingKeyFrames animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((CharAnimationBase)clock.Timeline).GetCurrentValue(Origin, Target, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
