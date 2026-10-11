// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical ellipse cubic structure, coordinates and snapshot ownership.</summary>
public sealed class EllipsePathConversionTests
{
    /// <summary>The unit quarter-circle control coordinate.</summary>
    private const double BezierCoefficient = 0.5522847498307933984;

    /// <summary>The asymmetric horizontal radius.</summary>
    private const double RadiusX = 2;

    /// <summary>The asymmetric vertical radius.</summary>
    private const double RadiusY = 3;

    /// <summary>The current animated horizontal radius.</summary>
    private const double AnimatedRadius = 4;

    /// <summary>The first quarter endpoint index.</summary>
    private const int BottomEndpoint = 2;

    /// <summary>The second quarter endpoint index.</summary>
    private const int LeftEndpoint = 5;

    /// <summary>The third quarter endpoint index.</summary>
    private const int TopEndpoint = 8;

    /// <summary>The final quarter endpoint index.</summary>
    private const int RightEndpoint = 11;

    /// <summary>The local source center.</summary>
    private static readonly Point Center = new(10, 20);

    /// <summary>The current animated center.</summary>
    private static readonly Point AnimatedCenter = new(13, 17);

    /// <summary>The geometry transform.</summary>
    private static readonly Matrix SourceMatrix = new(2, 0, 0, 3, 5, 7);

    /// <summary>The pinned unit-circle control coordinates in WPF path-stream order.</summary>
    private static readonly Point[] UnitControls =
    [
        new(1, BezierCoefficient), new(BezierCoefficient, 1), new(0, 1),
        new(-BezierCoefficient, 1), new(-1, BezierCoefficient), new(-1, 0),
        new(-1, -BezierCoefficient), new(-BezierCoefficient, -1), new(0, -1),
        new(BezierCoefficient, -1), new(1, -BezierCoefficient), new(1, 0),
    ];

    /// <summary>Four adjacent smooth cubics are represented by one twelve-point poly segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnitEllipsePreservesAllControlPointsAndFlags()
    {
        PathGeometry path = PathGeometry.CreateFromGeometry(new EllipseGeometry(default, 1, 1));
        PathFigure figure = path.Figures[0];
        PolyBezierSegment curve = (PolyBezierSegment)figure.Segments[0];
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(figure.StartPoint).IsEqualTo(new(1, 0));
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        await Assert.That(curve.Points.Count).IsEqualTo(UnitControls.Length);
        await Assert.That(curve.IsSmoothJoin).IsTrue();
        await Assert.That(curve.IsStroked).IsTrue();
        await Assert.That(path.MayHaveCurves()).IsTrue();
        for (int index = 0; index < UnitControls.Length; index++)
        {
            await Assert.That(curve.Points[index]).IsEqualTo(UnitControls[index]);
        }
    }

    /// <summary>Radii are absolute and zero axes still retain the cubic contour.</summary>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RadiusX, RadiusY)]
    [Arguments(-RadiusX, -RadiusY)]
    [Arguments(0, RadiusY)]
    [Arguments(RadiusX, 0)]
    public async Task PreservesAsymmetricNegativeAndZeroRadii(double radiusX, double radiusY)
    {
        PathFigure figure = PathGeometry.CreateFromGeometry(new EllipseGeometry(Center, radiusX, radiusY)).Figures[0];
        PolyBezierSegment curve = (PolyBezierSegment)figure.Segments[0];
        await Assert.That(figure.StartPoint).IsEqualTo(new(Center.X + Math.Abs(radiusX), Center.Y));
        await Assert.That(curve.Points[BottomEndpoint]).IsEqualTo(new(Center.X, Center.Y + Math.Abs(radiusY)));
        await Assert.That(curve.Points[LeftEndpoint]).IsEqualTo(new(Center.X - Math.Abs(radiusX), Center.Y));
        await Assert.That(curve.Points[TopEndpoint]).IsEqualTo(new(Center.X, Center.Y - Math.Abs(radiusY)));
        await Assert.That(curve.Points[RightEndpoint]).IsEqualTo(figure.StartPoint);
    }

    /// <summary>Local coordinates and the transform are copied independently of later changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepsSeparateIndependentTransformAndCoordinates()
    {
        MatrixTransform transform = new(SourceMatrix);
        EllipseGeometry source = new(Center, RadiusX, RadiusY, transform);
        PathGeometry path = PathGeometry.CreateFromGeometry(source);
        source.Center = AnimatedCenter;
        source.RadiusX = AnimatedRadius;
        transform.Matrix = Matrix.Identity;
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(Center.X + RadiusX, Center.Y));
        await Assert.That(path.Transform!.Value).IsEqualTo(SourceMatrix);
        await Assert.That(path.IsFrozen).IsFalse();
    }

    /// <summary>Current animated center and radius values become unanimated path coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesCurrentAnimatedValuesWithoutClocks()
    {
        EllipseGeometry source = new(Center, RadiusX, RadiusY);
        AnimationClock centerClock = new PointAnimation { From = AnimatedCenter, To = AnimatedCenter }.CreateClock();
        AnimationClock radiusClock = new DoubleAnimation { From = AnimatedRadius, To = AnimatedRadius }.CreateClock();
        source.ApplyAnimationClock(EllipseGeometry.CenterProperty, centerClock);
        source.ApplyAnimationClock(EllipseGeometry.RadiusXProperty, radiusClock);
        centerClock.Controller!.Begin();
        radiusClock.Controller!.Begin();
        centerClock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        radiusClock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        PathGeometry path = PathGeometry.CreateFromGeometry(source);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(AnimatedCenter.X + AnimatedRadius, AnimatedCenter.Y));
        await Assert.That(path.Figures[0].HasAnimatedProperties).IsFalse();
        source.ApplyAnimationClock(EllipseGeometry.CenterProperty, null);
        source.ApplyAnimationClock(EllipseGeometry.RadiusXProperty, null);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(AnimatedCenter.X + AnimatedRadius, AnimatedCenter.Y));
    }
}
