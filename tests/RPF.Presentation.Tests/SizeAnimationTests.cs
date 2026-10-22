// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks size endpoint resolution, timing and repeated composition.</summary>
public sealed class SizeAnimationTests
{
    /// <summary>The forward duration in seconds.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The halfway time in the second iteration.</summary>
    private const int RepeatedSeconds = 3;

    /// <summary>The origin coordinate.</summary>
    private const double OriginCoordinate = 10;

    /// <summary>The destination coordinate.</summary>
    private const double DestinationCoordinate = 30;

    /// <summary>The explicit start coordinate.</summary>
    private const double StartCoordinate = 2;

    /// <summary>The explicit destination coordinate.</summary>
    private const double EndCoordinate = 6;

    /// <summary>The displacement coordinate.</summary>
    private const double DisplacementCoordinate = 4;

    /// <summary>The fraction after quadratic easing.</summary>
    private const double EasedProgress = 0.25;

    /// <summary>All explicit endpoint combinations resolve independently on both axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndpointModesResolve()
    {
        var origin = Pair(OriginCoordinate);
        var destination = Pair(DestinationCoordinate);
        var start = Pair(StartCoordinate);
        var end = Pair(EndCoordinate);
        var delta = Pair(DisplacementCoordinate);
        var animations = new SizeAnimation[]
        {
            new(),
            new() { From = start },
            new() { To = end },
            new() { By = delta },
            new() { From = start, To = end },
            new() { From = start, By = delta },
            new() { To = end, By = delta },
            new() { From = start, To = end, By = delta },
        };
        var expected = new[]
        {
            Midsize(origin, destination),
            Midsize(start, destination),
            Midsize(origin, end),
            new Size(origin.Width + (delta.Width / DurationSeconds), origin.Height + (delta.Height / DurationSeconds)),
            Midsize(start, end),
            Midsize(start, end),
            Midsize(origin, end),
            Midsize(start, end),
        };
        for (var index = 0; index < animations.Length; index++)
        {
            animations[index].Duration = TimeSpan.FromSeconds(DurationSeconds);
            await Assert.That(Evaluate(animations[index], 1)).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Easing transforms progress, and completed iterations accumulate displacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EasingAndRepeatedComposition()
    {
        var animation = new SizeAnimation(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds))
        {
            EasingFunction = new QuadraticEase(),
            IsAdditive = true,
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        const double expected = OriginCoordinate + StartCoordinate + (DisplacementCoordinate * EasedProgress) + DisplacementCoordinate;
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Pair(expected));
    }

    /// <summary>Endpoint validation and frozen clone contracts apply to size values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationAndCloneContracts()
    {
        var animation = new SizeAnimation(Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(() => animation.From = new Size(double.NaN, 0)).Throws<ArgumentException>();
        await Assert.That(() => animation.To = new Size(0, double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => animation.By = new Size(double.NegativeInfinity, 0)).Throws<ArgumentException>();
        animation.Freeze();
        var clone = animation.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.To).IsEqualTo(animation.To);
        await Assert.That(() => animation.To = null).Throws<InvalidOperationException>();
    }

    /// <summary>Only consumed implicit values are validated, while computed overflow is returned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitValidationAndOverflowMatchSizeArithmetic()
    {
        SizeAnimation animation = new(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        AnimationClock clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            Size invalid = new(double.NaN, 0);
            await Assert.That(animation.GetCurrentValue(invalid, invalid, clock)).IsEqualTo(Pair(DisplacementCoordinate));
            animation.From = null;
            await Assert.That(() => animation.GetCurrentValue(invalid, default, clock)).Throws<InvalidOperationException>();
            animation.From = new(0, 0);
            animation.To = new(double.MaxValue, 0);
            animation.EasingFunction = new OverflowEase();
            await Assert.That(double.IsPositiveInfinity(animation.GetCurrentValue(default, default, clock).Width)).IsTrue();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Creates distinct proportional coordinates.</summary>
    /// <param name="coordinate">The horizontal coordinate.</param>
    /// <returns>The size.</returns>
    private static Size Pair(double coordinate) => new(coordinate, coordinate * DurationSeconds);

    /// <summary>Computes midsize coordinates.</summary>
    /// <param name="origin">The start.</param>
    /// <param name="destination">The end.</param>
    /// <returns>The midsize.</returns>
    private static Size Midsize(Size origin, Size destination) => new((origin.Width + destination.Width) / DurationSeconds, (origin.Height + destination.Height) / DurationSeconds);

    /// <summary>Evaluates a paused clock at an aligned time.</summary>
    /// <param name="animation">The animation.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <returns>The sampled value.</returns>
    private static Size Evaluate(SizeAnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (Size)clock.GetCurrentValue(Pair(OriginCoordinate), Pair(DestinationCoordinate));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Amplifies progress to expose arithmetic overflow.</summary>
    private sealed class OverflowEase : IEasingFunction
    {
        /// <inheritdoc/>
        public double Ease(double normalizedTime) => double.MaxValue;
    }

    /// <summary>A deterministic progress transformation.</summary>
    private sealed class QuadraticEase : IEasingFunction
    {
        /// <inheritdoc/>
        public double Ease(double normalizedTime) => normalizedTime * normalizedTime;
    }
}
