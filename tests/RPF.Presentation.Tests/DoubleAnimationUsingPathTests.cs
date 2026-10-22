// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks path-length sampling, tangent angles and repeated path animation.</summary>
public sealed class DoubleAnimationUsingPathTests
{
    /// <summary>The iteration duration.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The underlying value used for additive composition.</summary>
    private const double Origin = 100;

    /// <summary>The implicit destination for an animation without geometry.</summary>
    private const double Destination = 80;

    /// <summary>The transformed horizontal midpoint.</summary>
    private const double MidpointX = 50;

    /// <summary>The transformed vertical midpoint.</summary>
    private const double MidpointY = 27;

    /// <summary>The expected additive and cumulative output.</summary>
    private const double RepeatedOutput = 170;

    /// <summary>The elapsed time halfway through the second iteration.</summary>
    private const int RepeatedSeconds = 3;

    /// <summary>The positive angle of an upward tangent.</summary>
    private const double UpwardAngle = 270;

    /// <summary>The positive angle of a leftward tangent.</summary>
    private const double LeftwardAngle = 180;

    /// <summary>The value outside the canonical source enumeration.</summary>
    private const int InvalidSource = 3;

    /// <summary>The horizontal translation applied to the sampled geometry.</summary>
    private const double TranslationX = 5;

    /// <summary>The vertical translation applied to the sampled geometry.</summary>
    private const double TranslationY = 7;

    /// <summary>Progress is measured along total path length and includes its geometry transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoordinatesFollowTransformedPathLength()
    {
        var path = PathGeometry.CreateFromGeometry(Geometry.Parse("M10,20 L50,20 L50,50"));
        path.Transform = new TranslateTransform(TranslationX, TranslationY);
        var animation = Create(path);
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(MidpointX);
        animation.Source = PathAnimationSource.Y;
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(MidpointY);
    }

    /// <summary>Angles use clockwise degrees in the positive full-turn convention.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnglesCoverNegativeCoordinateQuadrants()
    {
        var animation = Create(PathGeometry.CreateFromGeometry(Geometry.Parse("M0,0 L0,-20")));
        animation.Source = PathAnimationSource.Angle;
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(UpwardAngle);
        animation.PathGeometry = PathGeometry.CreateFromGeometry(Geometry.Parse("M0,0 L-20,0"));
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(LeftwardAngle);
    }

    /// <summary>Each completed iteration contributes endpoint displacement before additive origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedDisplacementComposesWithOrigin()
    {
        var animation = Create(PathGeometry.CreateFromGeometry(Geometry.Parse("M10,0 L50,0")));
        animation.RepeatBehavior = new(DurationSeconds);
        animation.IsAdditive = true;
        animation.IsCumulative = true;
        await Assert.That(Evaluate(animation, RepeatedSeconds)).IsEqualTo(RepeatedOutput);
    }

    /// <summary>Null geometry returns the destination and assigned geometry copies and freezes deeply.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndResourceContractsMatch()
    {
        var animation = Create(null);
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Destination);
        await Assert.That(() => animation.Source = (PathAnimationSource)InvalidSource).Throws<ArgumentException>();
        animation.PathGeometry = PathGeometry.CreateFromGeometry(Geometry.Parse("M0,0 L50,0"));
        var clone = animation.Clone();
        await Assert.That(clone.PathGeometry).IsNotSameReferenceAs(animation.PathGeometry);
        animation.Freeze();
        await Assert.That(animation.PathGeometry!.IsFrozen).IsTrue();
        await Assert.That(() => animation.PathGeometry!.Clear()).Throws<InvalidOperationException>();
    }

    /// <summary>Creates an animation with a deterministic duration.</summary>
    /// <param name="path">The optional source path.</param>
    /// <returns>The path animation.</returns>
    private static DoubleAnimationUsingPath Create(PathGeometry? path) => new()
    {
        PathGeometry = path,
        Duration = TimeSpan.FromSeconds(DurationSeconds),
    };

    /// <summary>Evaluates an immutable clock snapshot at an aligned paused time.</summary>
    /// <param name="animation">The source animation.</param>
    /// <param name="seconds">The elapsed time.</param>
    /// <returns>The sampled output.</returns>
    private static double Evaluate(DoubleAnimationUsingPath animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return (double)clock.GetCurrentValue(Origin, Destination);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
