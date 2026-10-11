// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Exercises color timeline pacing and repeat composition.</summary>
public sealed class ColorAnimationUsingKeyFramesTests
{
    /// <summary>The first channel displacement.</summary>
    private const float Alpha = 3;

    /// <summary>The second channel displacement.</summary>
    private const float Red = 4;

    /// <summary>The equal Manhattan segment length.</summary>
    private const float Segment = 7;

    /// <summary>The entire paced duration.</summary>
    private const int PacedSeconds = 14;

    /// <summary>The forward repeat duration.</summary>
    private const int IterationSeconds = 2;

    /// <summary>The time halfway through the second iteration.</summary>
    private const int RepeatSeconds = 3;

    /// <summary>Color pacing uses the sum of all four absolute scRGB channel differences.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimesUseChannelDistanceSum()
    {
        ColorAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(PacedSeconds) };
        var corner = Color.FromScRgb(Alpha, Red, 0, 0);
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(default, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(corner, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(Color.FromScRgb(Alpha, Red, Segment, 0), KeyTime.Paced));
        await Assert.That(Evaluate(animation, Segment)).IsEqualTo(corner);
        await Assert.That(Evaluate(animation, PacedSeconds).ScG).IsEqualTo(Segment);
    }

    /// <summary>Completed iterations contribute the final key value before the additive origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdditiveAndCumulativeCompose()
    {
        ColorAnimationUsingKeyFrames animation = new()
        {
            Duration = TimeSpan.FromSeconds(IterationSeconds),
            RepeatBehavior = new(IterationSeconds),
            IsAdditive = true,
            IsCumulative = true,
        };
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(default, TimeSpan.Zero));
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(Color.FromScRgb(Red, Red, Red, Red), KeyTime.FromPercent(1)));
        var result = Evaluate(animation, RepeatSeconds);
        await Assert.That(result.ScA).IsEqualTo(Segment);
        await Assert.That(result.ScR).IsEqualTo(Segment);
        await Assert.That(result.ScG).IsEqualTo(Segment);
        await Assert.That(result.ScB).IsEqualTo(Segment);
    }

    /// <summary>Timeline copies retain owned graph isolation and recursively freeze resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneAndFreezeGraphs()
    {
        ColorAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(IterationSeconds) };
        _ = animation.KeyFrames.Add(new LinearColorKeyFrame(Color.FromScRgb(Red, Red, Red, Red), TimeSpan.Zero));
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames[0].Value = default;
        await Assert.That(Evaluate(clone, 1).ScR).IsEqualTo(Red);
        await Assert.That(Evaluate(currentClone, 1).ScR).IsEqualTo(Red);
        animation.Freeze();
        await Assert.That(animation.KeyFrames[0].IsFrozen).IsTrue();
        await Assert.That(((ColorAnimationUsingKeyFrames)clone.GetAsFrozen()).KeyFrames.IsFrozen).IsTrue();
    }

    /// <summary>Samples a paused timeline deterministically.</summary>
    /// <param name="animation">The animation description.</param>
    /// <param name="seconds">The local sample time.</param>
    /// <returns>The interpolated color.</returns>
    private static Color Evaluate(ColorAnimationUsingKeyFrames animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((ColorAnimationBase)clock.Timeline).GetCurrentValue(Color.FromScRgb(1, 1, 1, 1), default, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
