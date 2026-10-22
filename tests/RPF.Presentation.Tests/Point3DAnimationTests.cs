// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks point endpoint resolution, timing and path composition.</summary>
public sealed class Point3DAnimationTests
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
        var animations = new Point3DAnimation[]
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
            Midpoint(origin, destination),
            Midpoint(start, destination),
            Midpoint(origin, end),
            new Point3D(origin.X + (delta.X / DurationSeconds), origin.Y + (delta.Y / DurationSeconds), origin.Z + (delta.Z / DurationSeconds)),
            Midpoint(start, end),
            Midpoint(start, end),
            Midpoint(origin, end),
            Midpoint(start, end),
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
        var animation = new Point3DAnimation(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds))
        {
            EasingFunction = new QuadraticEase(),
            IsAdditive = true,
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        const double expected = OriginCoordinate + StartCoordinate + (DisplacementCoordinate * EasedProgress) + DisplacementCoordinate;
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Pair(expected));
    }

    /// <summary>Endpoint validation and frozen clone contracts apply to point values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationAndCloneContracts()
    {
        var animation = new Point3DAnimation(Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(() => animation.From = new Point3D(double.NaN, 0, 0)).Throws<ArgumentException>();
        await Assert.That(() => animation.To = new Point3D(0, 0, double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => animation.By = new Point3D(0, double.NegativeInfinity, 0)).Throws<ArgumentException>();
        animation.Freeze();
        var clone = animation.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.To).IsEqualTo(animation.To);
        await Assert.That(() => animation.To = null).Throws<InvalidOperationException>();
    }

    /// <summary>Explicit modes ignore unused nonfinite inputs and preserve subtraction overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitValidationFollowsConsumedInputsAndArithmetic()
    {
        var animation = new Point3DAnimation(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            var invalid = new Point3D(double.NaN, double.PositiveInfinity, double.NegativeInfinity);
            await Assert.That(animation.GetCurrentValue(invalid, invalid, clock)).IsEqualTo(Pair(DisplacementCoordinate));
            animation.From = null;
            await Assert.That(() => animation.GetCurrentValue(invalid, invalid, clock)).Throws<InvalidOperationException>();
            animation.From = new(-double.MaxValue, -double.MaxValue, -double.MaxValue);
            animation.To = new(double.MaxValue, double.MaxValue, double.MaxValue);
            var overflow = animation.GetCurrentValue(invalid, invalid, clock);
            await Assert.That(double.IsPositiveInfinity(overflow.X)).IsTrue();
            await Assert.That(double.IsPositiveInfinity(overflow.Y)).IsTrue();
            await Assert.That(double.IsPositiveInfinity(overflow.Z)).IsTrue();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Creates distinct proportional coordinates.</summary>
    /// <param name="coordinate">The horizontal coordinate.</param>
    /// <returns>The point.</returns>
    private static Point3D Pair(double coordinate) => new(coordinate, coordinate * DurationSeconds, -coordinate * RepeatedSeconds);

    /// <summary>Computes midpoint coordinates.</summary>
    /// <param name="origin">The start.</param>
    /// <param name="destination">The end.</param>
    /// <returns>The midpoint.</returns>
    private static Point3D Midpoint(Point3D origin, Point3D destination) => new(
        (origin.X + destination.X) / DurationSeconds,
        (origin.Y + destination.Y) / DurationSeconds,
        (origin.Z + destination.Z) / DurationSeconds);

    /// <summary>Evaluates a paused clock at an aligned time.</summary>
    /// <param name="animation">The animation.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <returns>The sampled value.</returns>
    private static Point3D Evaluate(Point3DAnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (Point3D)clock.GetCurrentValue(Pair(OriginCoordinate), Pair(DestinationCoordinate));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>A deterministic progress transformation.</summary>
    private sealed class QuadraticEase : IEasingFunction
    {
        /// <inheritdoc/>
        public double Ease(double normalizedTime) => normalizedTime * normalizedTime;
    }
}
