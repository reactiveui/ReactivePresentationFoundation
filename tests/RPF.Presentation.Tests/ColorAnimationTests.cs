// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Exercises linear color animation endpoints and resource contracts.</summary>
public sealed class ColorAnimationTests
{
    /// <summary>The forward iteration duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The halfway time in the second iteration.</summary>
    private const int RepeatedSeconds = 3;

    /// <summary>The implicit origin channel.</summary>
    private const float OriginChannel = 4;

    /// <summary>The implicit destination channel.</summary>
    private const float DestinationChannel = 8;

    /// <summary>The explicit destination channel.</summary>
    private const float ToChannel = 6;

    /// <summary>The automatic midpoint channel.</summary>
    private const float AutomaticMidpoint = 6;

    /// <summary>The from-only midpoint channel.</summary>
    private const float FromMidpoint = 5;

    /// <summary>The explicit midpoint channel.</summary>
    private const float ExplicitMidpoint = 4;

    /// <summary>The from-by midpoint channel.</summary>
    private const float FromByMidpoint = 3;

    /// <summary>The repeated additive midpoint channel.</summary>
    private const float RepeatedMidpoint = 12;

    /// <summary>The squared-progress midpoint channel.</summary>
    private const float EasedMidpoint = 3;

    /// <summary>All endpoint modes use scRGB channels and To takes precedence over By.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndpointModesUseLinearChannels()
    {
        var animation = Create();
        await AssertColor(Evaluate(animation, 1), AutomaticMidpoint);
        animation.From = Channels(DurationSeconds);
        await AssertColor(Evaluate(animation, 1), FromMidpoint);
        animation.To = Channels(ToChannel);
        await AssertColor(Evaluate(animation, 1), ExplicitMidpoint);
        animation.By = Channels(DurationSeconds);
        await AssertColor(Evaluate(animation, 1), ExplicitMidpoint);
        animation.To = null;
        await AssertColor(Evaluate(animation, 1), FromByMidpoint);
        animation.From = null;
        await AssertColor(Evaluate(animation, 1), FromMidpoint);
        animation.To = Channels(ToChannel);
        await AssertColor(Evaluate(animation, 1), FromMidpoint);
    }

    /// <summary>Accumulation uses endpoint displacement and easing transforms only progress.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EasingAndRepeatOffsetsCompose()
    {
        var animation = Create();
        animation.From = Channels(DurationSeconds);
        animation.To = Channels(ToChannel);
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        animation.RepeatBehavior = new(DurationSeconds);
        await AssertColor(Evaluate(animation, RepeatedSeconds), RepeatedMidpoint);
        animation.IsAdditive = false;
        animation.IsCumulative = false;
        animation.EasingFunction = new SquaredProgress();
        await AssertColor(Evaluate(animation, 1), EasedMidpoint);
    }

    /// <summary>Colors retain nonfinite and unbounded scRGB channels under WPF validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorValuesAreNotClampedOrRejected()
    {
        var animation = Create();
        animation.From = Color.FromScRgb(float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1);
        animation.To = Channels(ToChannel);
        var result = Evaluate(animation, 1);
        await Assert.That(float.IsNaN(result.ScA)).IsTrue();
        await Assert.That(float.IsNaN(result.ScR)).IsTrue();
        await Assert.That(float.IsNaN(result.ScG)).IsTrue();
    }

    /// <summary>Dependency properties carry nullable endpoint defaults and clones are mutable copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataCloneAndFreezeContractsMatch()
    {
        var animation = Create();
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(Color));
        await Assert.That(ColorAnimation.FromProperty.PropertyType).IsEqualTo(typeof(Color?));
        await Assert.That(ColorAnimation.ToProperty.GetMetadata(typeof(ColorAnimation)).DefaultValue).IsNull();
        await Assert.That(ColorAnimation.ByProperty.GetMetadata(typeof(ColorAnimation)).DefaultValue).IsNull();
        await Assert.That(ColorAnimation.EasingFunctionProperty.GetMetadata(typeof(ColorAnimation)).DefaultValue).IsNull();
        await Assert.That(animation.IsAdditive).IsFalse();
        await Assert.That(animation.IsCumulative).IsFalse();
        animation.From = Channels(DurationSeconds);
        animation.Freeze();
        var clone = animation.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.From).IsEqualTo(animation.From);
        clone.To = Channels(ToChannel);
        await Assert.That(() => animation.To = Channels(ToChannel)).Throws<InvalidOperationException>();
        await Assert.That(((ColorAnimationBase)animation).Clone().GetType()).IsEqualTo(typeof(ColorAnimation));
    }

    /// <summary>Creates an animation with a deterministic duration.</summary>
    /// <returns>The animation.</returns>
    private static ColorAnimation Create() => new() { Duration = TimeSpan.FromSeconds(DurationSeconds) };

    /// <summary>Creates distinct signed linear channels from an analytical scalar.</summary>
    /// <param name="value">The analytical scalar.</param>
    /// <returns>The color.</returns>
    private static Color Channels(float value) => Color.FromScRgb(value, -value, value * DurationSeconds, -value * DurationSeconds);

    /// <summary>Checks every analytical scRGB channel independently.</summary>
    /// <param name="actual">The sampled color.</param>
    /// <param name="expected">The analytical scalar.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertColor(Color actual, float expected)
    {
        await Assert.That(actual.ScA).IsEqualTo(expected);
        await Assert.That(actual.ScR).IsEqualTo(-expected);
        await Assert.That(actual.ScG).IsEqualTo(expected * DurationSeconds);
        await Assert.That(actual.ScB).IsEqualTo(-expected * DurationSeconds);
    }

    /// <summary>Samples a paused immutable clock snapshot.</summary>
    /// <param name="animation">The source animation.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <returns>The sampled color.</returns>
    private static Color Evaluate(ColorAnimation animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (Color)clock.GetCurrentValue(Channels(OriginChannel), Channels(DestinationChannel));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Uses squared progress to expose easing in the sampled channels.</summary>
    private sealed class SquaredProgress : IEasingFunction
    {
        /// <inheritdoc/>
        public double Ease(double normalizedTime) => normalizedTime * normalizedTime;
    }
}
