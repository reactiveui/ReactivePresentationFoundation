// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies object timeline timing and graph ownership using deterministic seeks.</summary>
public sealed class ObjectAnimationUsingKeyFramesTests
{
    /// <summary>The complete duration in seconds.</summary>
    private const int End = 4;

    /// <summary>The midpoint in seconds.</summary>
    private const int Middle = 2;

    /// <summary>A later sample in seconds.</summary>
    private const int Later = 3;

    /// <summary>A percentage midpoint.</summary>
    private const double Half = 0.5;

    /// <summary>The intermediate string value.</summary>
    private const string MiddleValue = "middle";

    /// <summary>Discrete frames retain origins, null values, and stable duplicate ordering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscreteNullAndDuplicateTimes()
    {
        var animation = Animation();
        object origin = new();
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame("end", TimeSpan.FromSeconds(End)));
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame("first", TimeSpan.FromSeconds(Middle)));
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(null!, TimeSpan.FromSeconds(Middle)));
        await Assert.That(ReferenceEquals(Evaluate(animation, 1, origin), origin)).IsTrue();
        await Assert.That(Evaluate(animation, Middle)).IsNull();
        await Assert.That(Evaluate(animation, Later)).IsNull();
        await Assert.That(Evaluate(animation, End)).IsEqualTo("end");
        await Assert.That(animation.KeyFrames[0].Value).IsEqualTo("end");
    }

    /// <summary>Uniform and percentage frames divide explicit duration into equal segments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformAndPercentTiming()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(MiddleValue, KeyTime.Uniform));
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame("end", KeyTime.Uniform));
        await Assert.That(Evaluate(animation, 1)).IsEqualTo("origin");
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(MiddleValue);
        animation.KeyFrames[0].KeyTime = KeyTime.FromPercent(Half);
        animation.KeyFrames[1].KeyTime = KeyTime.FromPercent(1);
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(MiddleValue);
        await Assert.That(Evaluate(animation, End)).IsEqualTo("end");
    }

    /// <summary>Paced object distances are always one, including equal and null values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimesHaveEqualDistances()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(null!, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(null!, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame("last", KeyTime.Paced));
        await Assert.That(Evaluate(animation, 0)).IsNull();
        await Assert.That(Evaluate(animation, Later)).IsNull();
        await Assert.That(Evaluate(animation, End)).IsEqualTo("last");
        animation.KeyFrames[1].Value = MiddleValue;
        await Assert.That(Evaluate(animation, 1)).IsNull();
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(MiddleValue);
    }

    /// <summary>Custom key frames control interpolation but exact key times return stored values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomInterpolationAndExactBoundaries()
    {
        var animation = Animation();
        _ = animation.KeyFrames.Add(new ProgressFrame { Value = MiddleValue, KeyTime = TimeSpan.FromSeconds(Middle) });
        _ = animation.KeyFrames.Add(new ProgressFrame { Value = "end", KeyTime = TimeSpan.FromSeconds(End) });
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Half);
        await Assert.That(Evaluate(animation, Middle)).IsEqualTo(MiddleValue);
        await Assert.That(Evaluate(animation, Later)).IsEqualTo(Half);
        await Assert.That(Evaluate(animation, End)).IsEqualTo("end");
    }

    /// <summary>Natural duration uses the largest explicit time or a one second fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaturalDuration()
    {
        ObjectAnimationUsingKeyFrames animation = new();
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame("end", TimeSpan.FromSeconds(End)));
        var clock = animation.CreateClock();
        try
        {
            await Assert.That(clock.NaturalDuration.TimeSpan).IsEqualTo(TimeSpan.FromSeconds(End));
        }
        finally
        {
            clock.Controller!.Remove();
        }

        animation.KeyFrames[0].KeyTime = KeyTime.FromPercent(1);
        clock = animation.CreateClock();
        try
        {
            await Assert.That(clock.NaturalDuration.TimeSpan).IsEqualTo(TimeSpan.FromSeconds(1));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Markup, clone modes, and freezing retain independent owned graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnershipCloningFreezingAndMarkup()
    {
        var animation = Animation();
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsFalse();
        await Assert.That(Evaluate(animation, 1)).IsEqualTo("destination");
        ((IAddChild)animation).AddChild(new DiscreteObjectKeyFrame("old", TimeSpan.Zero));
        await Assert.That(() => ((IAddChild)animation).AddText(" \t\r\n")).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(((IKeyFrameAnimation)animation).KeyFrames, animation.KeyFrames)).IsTrue();
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsTrue();
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames[0].Value = "new";
        await Assert.That(Evaluate(animation, 1)).IsEqualTo("new");
        await Assert.That(Evaluate(clone, 1)).IsEqualTo("old");
        await Assert.That(Evaluate(currentClone, 1)).IsEqualTo("old");
        await Assert.That(ReferenceEquals(animation.KeyFrames[0], clone.KeyFrames[0])).IsFalse();
        animation.Freeze();
        await Assert.That(animation.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(animation.KeyFrames[0].IsFrozen).IsTrue();
        var frozen = (ObjectAnimationUsingKeyFrames)clone.GetAsFrozen();
        var currentFrozen = (ObjectAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen();
        await Assert.That(frozen.KeyFrames[0].IsFrozen).IsTrue();
        await Assert.That(currentFrozen.KeyFrames[0].IsFrozen).IsTrue();
    }

    /// <summary>Creates an explicitly timed animation.</summary>
    /// <returns>The animation.</returns>
    private static ObjectAnimationUsingKeyFrames Animation() => new() { Duration = TimeSpan.FromSeconds(End) };

    /// <summary>Evaluates a clock at a deterministic elapsed time.</summary>
    /// <param name="animation">The source timeline.</param>
    /// <param name="seconds">The seek time.</param>
    /// <param name="origin">The underlying origin.</param>
    /// <returns>The current value.</returns>
    private static object Evaluate(ObjectAnimationUsingKeyFrames animation, double seconds, object? origin = null)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return clock.GetCurrentValue(origin ?? "origin", "destination");
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Returns progress to prove interpolation dispatch and boundary bypass.</summary>
    private sealed class ProgressFrame : ObjectKeyFrame
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProgressFrame();

        /// <inheritdoc/>
        protected override object InterpolateValueCore(object baseValue, double keyFrameProgress) => keyFrameProgress;
    }
}
