// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies string timeline pacing and graph copies.</summary>
public sealed class StringAnimationUsingKeyFramesTests
{
    /// <summary>The full duration.</summary>
    private const int EndSeconds = 4;

    /// <summary>The midpoint.</summary>
    private const int MiddleSeconds = 2;

    /// <summary>The last string.</summary>
    private const string EndValue = "end";

    /// <summary>The implicit origin.</summary>
    private const string Origin = "origin";

    /// <summary>Equal strings have zero paced distance, including null strings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedEqualityAndNullValues()
    {
        var animation = Create();
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(null!, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(null!, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(EndValue, KeyTime.Paced));
        await Assert.That(Evaluate(animation, 0)).IsNull();
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsNull();
        await Assert.That(Evaluate(animation, EndSeconds)).IsEqualTo(EndValue);
        animation.KeyFrames[0].Value = Origin;
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsNull();
    }

    /// <summary>Unsorted duplicate times preserve the last collection value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformPercentAndDuplicateTiming()
    {
        var animation = Create();
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(Origin, KeyTime.Uniform));
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(EndValue, KeyTime.FromPercent(1)));
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(Origin);
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(null!, TimeSpan.FromSeconds(MiddleSeconds)));
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsNull();
        await Assert.That(Evaluate(animation, EndSeconds)).IsEqualTo(EndValue);
    }

    /// <summary>Cloning retains independent owned frames and frozen graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloningAndFreezing()
    {
        var animation = Create();
        await Assert.That(Evaluate(animation, 1)).IsNull();
        _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(EndValue, TimeSpan.Zero));
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames[0].Value = null!;
        await Assert.That(Evaluate(animation, 1)).IsNull();
        await Assert.That(Evaluate(clone, 1)).IsEqualTo(EndValue);
        await Assert.That(Evaluate(currentClone, 1)).IsEqualTo(EndValue);
        animation.Freeze();
        await Assert.That(animation.KeyFrames[0].IsFrozen).IsTrue();
        await Assert.That(((StringAnimationUsingKeyFrames)clone.GetAsFrozen()).KeyFrames.IsFrozen).IsTrue();
        await Assert.That(((StringAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen()).KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Creates a timeline with a deterministic duration.</summary>
    /// <returns>The mutable timeline.</returns>
    private static StringAnimationUsingKeyFrames Create() => new() { Duration = TimeSpan.FromSeconds(EndSeconds) };

    /// <summary>Samples a paused clock without elapsed wall time.</summary>
    /// <param name="animation">The animation description.</param>
    /// <param name="seconds">The desired local time.</param>
    /// <returns>The resulting string.</returns>
    private static string Evaluate(StringAnimationUsingKeyFrames animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((StringAnimationBase)clock.Timeline).GetCurrentValue(Origin, null!, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
