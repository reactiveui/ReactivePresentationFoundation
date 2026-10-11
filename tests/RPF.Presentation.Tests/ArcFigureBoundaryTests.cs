// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks native arc piece selection and precision at the public figure boundary.</summary>
public sealed class ArcFigureBoundaryTests
{
    /// <summary>The native large quarter-chord piece count.</summary>
    private const int LargePieceCount = 4;

    /// <summary>The number of cubic pieces in a small semicircle.</summary>
    private const int SemicirclePieces = 2;

    /// <summary>A double input distinguishable from one but narrowed to float one.</summary>
    private const double AlmostOne = 1.00000001;

    /// <summary>The final X input before native float narrowing.</summary>
    private const double InputEndX = 16_777_219;

    /// <summary>The final X coordinate after native float narrowing.</summary>
    private const double FloatEndX = 16_777_220;

    /// <summary>The initial X coordinate at the float integer boundary.</summary>
    private const double StartX = 16_777_216;

    /// <summary>The final Y input before native float narrowing.</summary>
    private const double EndY = 4.2;

    /// <summary>The horizontal radius used by the precision case.</summary>
    private const double RadiusX = 3;

    /// <summary>The vertical radius used by the precision case.</summary>
    private const double RadiusY = 4;

    /// <summary>The source-derived quarter-circle tangent distance narrowed to float.</summary>
    private const float CubicFactor = 0.5522848F;

    /// <summary>Both sweep directions use the native quadrant-based piece-count rule.</summary>
    /// <param name="large">Whether to select the larger arc.</param>
    /// <param name="clockwise">Whether to increase the unit-circle angle.</param>
    /// <param name="count">The source-derived native piece count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, 1)]
    [Arguments(false, true, 1)]
    [Arguments(true, false, LargePieceCount)]
    [Arguments(true, true, LargePieceCount)]
    public async Task QuarterChordUsesNativePieceCount(bool large, bool clockwise, int count)
    {
        ArcSegment arc = new(new(1, 1), new Size(1, 1), 0, large, clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, false);
        PathGeometry source = new([new PathFigure(default, [arc], false)]) { Transform = new TranslateTransform(1, 1) };
        PathGeometry result = new();
        result.AddGeometry(source);
        await Assert.That(result.Figures[0].Segments.Count).IsEqualTo(count);
        for (var index = 0; index < count; index++)
        {
            var segment = (BezierSegment)result.Figures[0].Segments[index];
            await Assert.That(segment.IsStroked).IsFalse();
            await Assert.That(segment.IsSmoothJoin).IsEqualTo(index < count - 1);
        }

        await Assert.That(((BezierSegment)result.Figures[0].Segments[^1]).Point3).IsEqualTo(new(SemicirclePieces, SemicirclePieces));
    }

    /// <summary>Native input and matrix coefficients narrow before the final endpoint transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndpointUsesNativeFloatBoundary()
    {
        ArcSegment arc = new(new(InputEndX, EndY), new Size(RadiusX, RadiusY), 0, false, SweepDirection.Clockwise, true);
        PathGeometry source = new([new PathFigure(new(StartX, 0), [arc], false)])
        {
            Transform = new MatrixTransform(AlmostOne, 0, 0, AlmostOne, 0, 0),
        };
        PathGeometry result = new();
        result.AddGeometry(source);
        Point endpoint = ((BezierSegment)result.Figures[0].Segments[^1]).Point3;
        await Assert.That(endpoint).IsEqualTo(new(FloatEndX, (double)(float)EndY));
        await Assert.That(result.Figures[0].StartPoint.X).IsEqualTo(StartX * AlmostOne);
    }

    /// <summary>A skipped short polycubic does not advance the following arc's start point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortPolycurveKeepsArcStartPoint()
    {
        PathFigure figure = new(
            default,
            [new PolyBezierSegment([new Point(RadiusX, RadiusY)], true),
                new ArcSegment(new(SemicirclePieces, 0), new Size(1, 1), 0, false, SweepDirection.Clockwise, true)],
            false);
        PathGeometry source = new([figure]) { Transform = new TranslateTransform(1, 1) };
        PathGeometry result = new();
        result.AddGeometry(source);
        await Assert.That(result.Figures[0].Segments.Count).IsEqualTo(SemicirclePieces);
        await Assert.That(((BezierSegment)result.Figures[0].Segments[0]).Point3).IsEqualTo(new(SemicirclePieces, 0));
    }

    /// <summary>An analytic quarter ellipse retains both native cubic controls through rotation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QuarterEllipseControlsUseNativeTangentDistance()
    {
        ArcSegment arc = new(new(SemicirclePieces, 0), new Size(SemicirclePieces, 1), 0, false, SweepDirection.Counterclockwise, true)
        {
            IsSmoothJoin = true,
        };
        PathGeometry source = new([new PathFigure(new(0, 1), [arc], false)])
        {
            Transform = new MatrixTransform(0, 1, -1, 0, 0, 0),
        };
        PathGeometry result = new();
        result.AddGeometry(source);
        await Assert.That(result.Figures[0].Segments.Count).IsEqualTo(1);
        var curve = (BezierSegment)result.Figures[0].Segments[0];
        await Assert.That(curve.Point1).IsEqualTo(new(-1, SemicirclePieces * CubicFactor));
        await Assert.That(curve.Point2).IsEqualTo(new(-CubicFactor, SemicirclePieces));
        await Assert.That(curve.Point3).IsEqualTo(new(0, SemicirclePieces));
        await Assert.That(curve.IsSmoothJoin).IsTrue();
    }
}
