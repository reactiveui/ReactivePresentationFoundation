// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks matrix path composition and cumulative resource invalidation.</summary>
public sealed class MatrixAnimationUsingPathTests
{
    /// <summary>The tolerance for trigonometric coefficients.</summary>
    private const double Tolerance = 0.000000001;

    /// <summary>The nonuniform horizontal origin scale.</summary>
    private const double ScaleX = 2;

    /// <summary>The nonuniform vertical origin scale.</summary>
    private const double ScaleY = 3;

    /// <summary>The horizontal origin offset.</summary>
    private const double OriginX = 7;

    /// <summary>The vertical origin offset.</summary>
    private const double OriginY = 11;

    /// <summary>The vertical midpoint on the rotated line.</summary>
    private const double MidpointY = 30;

    /// <summary>The line's horizontal coordinate.</summary>
    private const double PathX = 10;

    /// <summary>The expected additive horizontal displacement.</summary>
    private const double ComposedX = 27;

    /// <summary>The expected additive vertical displacement.</summary>
    private const double ComposedY = 101;

    /// <summary>The expected repeated horizontal displacement.</summary>
    private const double RepeatedX = 90;

    /// <summary>The expected repeated vertical displacement.</summary>
    private const double RepeatedY = 80;

    /// <summary>The expected horizontal displacement after changing the nested transform.</summary>
    private const double MutatedX = 180;

    /// <summary>The elapsed time within the second iteration.</summary>
    private const double RepeatedTime = 3.5;

    /// <summary>Rotation precedes path translation and the generated matrix precedes the additive origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TangentRotationAndAdditiveMultiplicationFollowWpfOrder()
    {
        Probe animation = new()
        {
            PathGeometry = PathGeometry.CreateFromGeometry(Geometry.Parse("M10,20 L10,40")),
            DoesRotateWithTangent = true,
        };
        var value = Evaluate(animation, 1, Matrix.Identity);
        await Near(value.M11, 0);
        await Near(value.M12, 1);
        await Near(value.M21, -1);
        await Near(value.M22, 0);
        await Near(value.OffsetX, PathX);
        await Near(value.OffsetY, MidpointY);
        animation.IsAdditive = true;
        value = Evaluate(animation, 1, new(ScaleX, 0, 0, ScaleY, OriginX, OriginY));
        await Near(value.M12, ScaleY);
        await Near(value.M21, -ScaleX);
        await Near(value.OffsetX, ComposedX);
        await Near(value.OffsetY, ComposedY);
    }

    /// <summary>Both repeat differences apply and nested changes invalidate the cached displacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatsAccumulateEndpointDifferencesAndInvalidateCache()
    {
        ScaleTransform transform = new(1, 1);
        var path = PathGeometry.CreateFromGeometry(Geometry.Parse("M10,20 L50,20 L50,60"));
        path.Transform = transform;
        Probe animation = new()
        {
            PathGeometry = path,
            DoesRotateWithTangent = true,
            IsAngleCumulative = true,
            IsOffsetCumulative = true,
        };
        var value = Evaluate(animation, RepeatedTime, Matrix.Identity);
        await Near(value.OffsetX, RepeatedX);
        await Near(value.OffsetY, RepeatedY);
        await Near(value.M11, -1);
        await Near(value.M12, 0);
        transform.ScaleX = ScaleX;
        value = Evaluate(animation, RepeatedTime, Matrix.Identity);
        await Near(value.OffsetX, MutatedX);
        animation.DoesRotateWithTangent = false;
        value = Evaluate(animation, RepeatedTime, Matrix.Identity);
        await Near(value.M11, 1);
        await Near(value.M12, 0);
    }

    /// <summary>Null paths preserve destination and cloning and freezing preserve resource contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCloneAndFreezeContractsMatch()
    {
        Probe animation = new() { IsAdditive = true };
        var value = Evaluate(animation, 1, Matrix.Identity);
        await Near(value.OffsetX, OriginX);
        animation.PathGeometry = PathGeometry.CreateFromGeometry(Geometry.Parse("M10,20 L10,40"));
        var clone = animation.Clone();
        await Assert.That(clone.PathGeometry).IsNotSameReferenceAs(animation.PathGeometry);
        animation.Freeze();
        await Assert.That(animation.PathGeometry!.IsFrozen).IsTrue();
        await Assert.That(() => animation.PathGeometry!.Clear()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks a coefficient with a deterministic floating-point tolerance.</summary>
    /// <param name="actual">The computed coefficient.</param>
    /// <param name="expected">The expected coefficient.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task Near(double actual, double expected) => await Assert.That(Math.Abs(actual - expected) < Tolerance).IsTrue();

    /// <summary>Evaluates the source against a deterministic clock, preserving its cache between evaluations.</summary>
    /// <param name="animation">The animation under test.</param>
    /// <param name="seconds">The elapsed seconds.</param>
    /// <param name="origin">The underlying origin matrix.</param>
    /// <returns>The sampled matrix.</returns>
    private static Matrix Evaluate(Probe animation, double seconds, Matrix origin)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return animation.Sample(origin, new(1, 0, 0, 1, OriginX, OriginY), clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Exposes the core for checking the mutable animation's cached resource data.</summary>
    private sealed class Probe : MatrixAnimationUsingPath
    {
        /// <summary>The iteration duration in seconds.</summary>
        private const int DurationSeconds = 2;

        /// <summary>The repeat count.</summary>
        private const int RepeatSeconds = 3;

        /// <summary>Initializes a new instance of the <see cref="Probe"/> class.</summary>
        public Probe()
        {
            Duration = TimeSpan.FromSeconds(DurationSeconds);
            RepeatBehavior = new(RepeatSeconds);
        }

        /// <summary>Samples the animation with a deterministic clock snapshot.</summary>
        /// <param name="origin">The underlying origin.</param>
        /// <param name="destination">The implicit destination.</param>
        /// <param name="clock">The clock snapshot.</param>
        /// <returns>The current matrix.</returns>
        public Matrix Sample(Matrix origin, Matrix destination, AnimationClock clock) => GetCurrentValueCore(origin, destination, clock);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Probe();
    }
}
