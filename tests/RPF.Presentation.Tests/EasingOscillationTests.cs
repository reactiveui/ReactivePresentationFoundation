// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks oscillating easing curves and scalar animation integration.</summary>
public sealed class EasingOscillationTests
{
    /// <summary>Defines the permitted floating point error.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>Defines the normalized midpoint.</summary>
    private const double Midpoint = 0.5;

    /// <summary>The default bounce and oscillation count.</summary>
    private const int DefaultCount = 3;

    /// <summary>The default ratio and square-root argument.</summary>
    private const double DefaultRatio = 2;

    /// <summary>The independently calculated default bounce midpoint.</summary>
    private const double BounceMidpoint = 0.46875;

    /// <summary>The midpoint with no completed bounce intervals.</summary>
    private const double ZeroBounceMidpoint = 0.75;

    /// <summary>The double animation declares only the canonical dependency property identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubleAnimationMatchesIdentifierVisibility()
    {
        var type = typeof(DoubleAnimation);
        await Assert.That(type.GetField("IsAdditiveProperty", BindingFlags.Public | BindingFlags.Static)).IsNull();
        await Assert.That(type.GetField("IsCumulativeProperty", BindingFlags.Public | BindingFlags.Static)).IsNull();
        await Assert.That(type.GetField(nameof(DoubleAnimation.EasingFunctionProperty), BindingFlags.Public | BindingFlags.Static)).IsNotNull();
        await Assert.That(type.GetProperty(nameof(DoubleAnimation.IsDestinationDefault), BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance)).IsNull();
        await Assert.That(new DoubleAnimation().IsDestinationDefault).IsFalse();
    }

    /// <summary>Checks the registered parameter defaults.</summary>
    [Test]
    public void DefaultsMatchDependencyPropertyMetadata()
    {
        var bounce = new BounceEase();
        var elastic = new ElasticEase();
        Check(bounce.Bounces == DefaultCount && Math.Abs(bounce.Bounciness - DefaultRatio) < Tolerance, "Bounce defaults must match WPF.");
        Check(elastic.Oscillations == DefaultCount && Math.Abs(elastic.Springiness - DefaultCount) < Tolerance, "Elastic defaults must match WPF.");
        Check(new DoubleAnimation().EasingFunction is null, "Easing must be optional.");
    }

    /// <summary>Checks endpoint preservation and the last default bounce parabola.</summary>
    [Test]
    public void BouncePreservesEndpointsAndRepresentativeHeight()
    {
        var bounce = new BounceEase { EasingMode = EasingMode.EaseIn };
        Equal(bounce.Ease(0), 0);
        Equal(bounce.Ease(1), 1);
        Equal(bounce.Ease(Midpoint), BounceMidpoint);
        bounce.Bounces = -1;
        Equal(bounce.Ease(Midpoint), ZeroBounceMidpoint);
        bounce.Bounces = 0;
        bounce.Bounciness = -1;
        Equal(bounce.Ease(Midpoint), ZeroBounceMidpoint);
        Check(Math.Abs(bounce.Bounciness + 1) < Tolerance, "Evaluation clamps must not rewrite the property.");
    }

    /// <summary>Checks exponential amplitude, negative parameter clamps, and the zero-spring limit.</summary>
    [Test]
    public void ElasticPreservesEndpointsAndParameterLimits()
    {
        var elastic = new ElasticEase { EasingMode = EasingMode.EaseIn };
        Equal(elastic.Ease(0), 0);
        Equal(elastic.Ease(1), 1);
        var amplitude = (Math.Exp(DefaultCount * Midpoint) - 1) / (Math.Exp(DefaultCount) - 1);
        Equal(elastic.Ease(Midpoint), -amplitude / Math.Sqrt(DefaultRatio));
        elastic.Oscillations = -1;
        elastic.Springiness = -1;
        Equal(elastic.Ease(Midpoint), Midpoint / Math.Sqrt(DefaultRatio));
        elastic.Springiness = 0;
        Equal(elastic.Ease(Midpoint), Midpoint / Math.Sqrt(DefaultRatio));
        Check(elastic.Oscillations == -1, "Evaluation clamps must preserve assigned values.");
    }

    /// <summary>Checks that easing affects interpolation while accumulation remains a full displacement.</summary>
    [Test]
    public void DoubleAnimationEasesProgressBeforeAdditiveAndCumulativeOffsets()
    {
        const double origin = 10;
        const double destination = 30;
        const double baseValue = 100;
        var animation = new DoubleAnimation(origin, destination, new Duration(TimeSpan.FromSeconds(1)))
        {
            EasingFunction = new ElasticEase { EasingMode = EasingMode.EaseIn, Oscillations = 0, Springiness = 0 },
            IsAdditive = true,
            IsCumulative = true,
            RepeatBehavior = new(DefaultRatio),
        };
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(1 + Midpoint), TimeSeekOrigin.BeginTime);
            const double displacement = destination - origin;
            Equal((double)clock.GetCurrentValue(baseValue, baseValue), baseValue + origin + displacement + (displacement * Midpoint / Math.Sqrt(DefaultRatio)));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Compares independently calculated curve values.</summary>
    /// <param name="actual">The observed value.</param>
    /// <param name="expected">The mathematical result.</param>
    private static void Equal(double actual, double expected) => Check(Math.Abs(actual - expected) < Tolerance, $"Expected {expected}, got {actual}.");

    /// <summary>Reports an unmet behavioral contract.</summary>
    /// <param name="condition">Whether the requirement holds.</param>
    /// <param name="message">The failure detail.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
