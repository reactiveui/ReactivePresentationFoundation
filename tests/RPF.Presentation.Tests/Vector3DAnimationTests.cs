// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks vector endpoint resolution, timing and repeated composition.</summary>
public sealed class Vector3DAnimationTests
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

    /// <summary>All explicit endpoint combinations resolve independently on all three axes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndpointModesResolve()
    {
        var origin = Pair(OriginCoordinate);
        var destination = Pair(DestinationCoordinate);
        var start = Pair(StartCoordinate);
        var end = Pair(EndCoordinate);
        var delta = Pair(DisplacementCoordinate);
        var animations = new Vector3DAnimation[]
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
            new Vector3D(origin.X + (delta.X / DurationSeconds), origin.Y + (delta.Y / DurationSeconds), origin.Z + (delta.Z / DurationSeconds)),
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
        var animation = new Vector3DAnimation(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds))
        {
            EasingFunction = new QuadraticEase(),
            IsAdditive = true,
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        const double expected = OriginCoordinate + StartCoordinate + (DisplacementCoordinate * EasedProgress) + DisplacementCoordinate;
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(Pair(expected));
    }

    /// <summary>Endpoint validation and frozen clone contracts apply to vector values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationAndCloneContracts()
    {
        var animation = new Vector3DAnimation(Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(() => animation.From = new Vector3D(double.NaN, 0, 0)).Throws<ArgumentException>();
        await Assert.That(() => animation.To = new Vector3D(0, 0, double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => animation.By = new Vector3D(0, double.NegativeInfinity, 0)).Throws<ArgumentException>();
        animation.Freeze();
        var clone = animation.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.To).IsEqualTo(animation.To);
        await Assert.That(() => animation.To = null).Throws<InvalidOperationException>();
    }

    /// <summary>Only consumed implicit values are validated, while computed overflow is returned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitValidationAndOverflowMatchVector3DArithmetic()
    {
        Vector3DAnimation animation = new(Pair(StartCoordinate), Pair(EndCoordinate), TimeSpan.FromSeconds(DurationSeconds));
        AnimationClock clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            Vector3D invalid = new(0, 0, double.NaN);
            await Assert.That(animation.GetCurrentValue(invalid, invalid, clock)).IsEqualTo(Pair(DisplacementCoordinate));
            animation.From = null;
            await Assert.That(() => animation.GetCurrentValue(invalid, default, clock)).Throws<InvalidOperationException>();
            animation.From = new(0, 0, -double.MaxValue);
            animation.To = new(0, 0, double.MaxValue);
            await Assert.That(double.IsPositiveInfinity(animation.GetCurrentValue(default, default, clock).Z)).IsTrue();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Creates distinct proportional coordinates.</summary>
    /// <param name="coordinate">The horizontal coordinate.</param>
    /// <returns>The vector.</returns>
    private static Vector3D Pair(double coordinate) => new(coordinate, coordinate * DurationSeconds, -coordinate);

    /// <summary>Computes midvector coordinates.</summary>
    /// <param name="origin">The start.</param>
    /// <param name="destination">The end.</param>
    /// <returns>The midvector.</returns>
    private static Vector3D Midpoint(Vector3D origin, Vector3D destination) => new(
        (origin.X + destination.X) / DurationSeconds,
        (origin.Y + destination.Y) / DurationSeconds,
        (origin.Z + destination.Z) / DurationSeconds);

    /// <summary>Evaluates a paused clock at an aligned time.</summary>
    /// <param name="animation">The animation.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <returns>The sampled value.</returns>
    private static Vector3D Evaluate(Vector3DAnimationBase animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (Vector3D)clock.GetCurrentValue(Pair(OriginCoordinate), Pair(DestinationCoordinate));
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
