// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF arithmetic overflow and consumed implicit-value validation.</summary>
public sealed class AnimationArithmeticParityTests
{
    /// <summary>The deterministic duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The expected finite midpoint.</summary>
    private const double Half = .5;

    /// <summary>Computed double overflow is preserved while invalid consumed defaults are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoubleArithmeticAndImplicitValidation()
    {
        DoubleAnimation animation = new(-double.MaxValue, double.MaxValue, TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(double.IsPositiveInfinity((double)Evaluate(animation, 0D, 0D))).IsTrue();
        animation.From = 0;
        animation.To = 1;
        await Assert.That((double)Evaluate(animation, double.NaN, double.NaN)).IsEqualTo(Half);
        animation.From = null;
        await Assert.That(() => Evaluate(animation, double.NaN, 0D)).Throws<InvalidOperationException>();
        animation.From = 0;
        animation.To = null;
        await Assert.That(() => Evaluate(animation, 0D, double.NaN)).Throws<InvalidOperationException>();
    }

    /// <summary>Point arithmetic retains subtraction overflow and ignores unused implicit coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointArithmeticAndImplicitValidation()
    {
        PointAnimation animation = new(new(-double.MaxValue, 0), new(double.MaxValue, 1), TimeSpan.FromSeconds(DurationSeconds));
        var result = (Point)Evaluate(animation, default(Point), default(Point));
        await Assert.That(double.IsPositiveInfinity(result.X)).IsTrue();
        await Assert.That(result.Y).IsEqualTo(Half);
        animation.From = default(Point);
        animation.To = new(1, 1);
        Point invalid = new(double.NaN, double.NaN);
        await Assert.That((Point)Evaluate(animation, invalid, invalid)).IsEqualTo(new(Half, Half));
        animation.From = null;
        await Assert.That(() => Evaluate(animation, invalid, default(Point))).Throws<InvalidOperationException>();
        animation.From = default(Point);
        animation.To = null;
        await Assert.That(() => Evaluate(animation, default(Point), invalid)).Throws<InvalidOperationException>();
    }

    /// <summary>Samples the frozen description at the forward midpoint.</summary>
    /// <param name="animation">The animation description.</param>
    /// <param name="origin">The underlying origin.</param>
    /// <param name="destination">The underlying destination.</param>
    /// <returns>The animated value.</returns>
    private static object Evaluate(AnimationTimeline animation, object origin, object destination)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            return clock.Timeline.GetCurrentValue(origin, destination, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
