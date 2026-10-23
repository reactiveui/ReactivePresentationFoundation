// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks transformed arc collection through the public path API.</summary>
public sealed class ArcBezierConversionTests
{
    /// <summary>The 10 sample value.</summary>
    private const int SampleInt10 = 10;

    /// <summary>The 5 sample value.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 2 sample value.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 3 sample value.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 7 sample value.</summary>
    private const int SampleInt7 = 7;

    /// <summary>The 12 sample value.</summary>
    private const int SampleInt12 = 12;

    /// <summary>The 10.1 sample value.</summary>
    private const double SampleDouble10Point1 = 10.1;

    /// <summary>The 4.2 sample value.</summary>
    private const double SampleDouble4Point2 = 4.2;

    /// <summary>The 8 sample value.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 1e-9 sample value.</summary>
    private const double SampleDouble1eMinus9 = 1e-9;

    /// <summary>Tolerance for float trigonometric endpoint rounding.</summary>
    private const double PointTolerance = 1e-4;

    /// <summary>A semicircle is split into two cubic pieces with native endpoint rounding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TransformedSemicircleProducesTwoCubics()
    {
        ArcSegment arc = new(
            new Point(SampleInt10, 0),
            new Size(SampleInt5, SampleInt5),
            0,
            false,
            SweepDirection.Clockwise,
            false) { IsSmoothJoin = false };
        PathGeometry source = new([new PathFigure(new Point(0, 0), [arc], false)])
        {
            Transform = new MatrixTransform(new Matrix(1, 0, 0, 1, SampleInt2, SampleInt3)),
        };
        PathGeometry destination = new();

        destination.AddGeometry(source);

        PathFigure figure = destination.Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(SampleInt2);
        BezierSegment first = (BezierSegment)figure.Segments[0];
        BezierSegment second = (BezierSegment)figure.Segments[1];
        await Assert.That(Math.Abs(first.Point3.X - SampleInt7)).IsLessThan(PointTolerance);
        await Assert.That(Math.Abs(first.Point3.Y + SampleInt2)).IsLessThan(PointTolerance);
        await Assert.That(second.Point3).IsEqualTo(new(SampleInt12, SampleInt3));
        await Assert.That(first.IsSmoothJoin).IsTrue();
        await Assert.That(second.IsSmoothJoin).IsFalse();
        await Assert.That(first.IsStroked).IsFalse();
        await Assert.That(second.IsStroked).IsFalse();
    }

    /// <summary>A zero radius produces a deterministic line at the narrowed endpoint.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZeroRadiusProducesTransformedLine()
    {
        ArcSegment arc = new(
            new Point(SampleDouble10Point1, SampleDouble4Point2),
            new Size(0, SampleInt8),
            0,
            false,
            SweepDirection.Counterclockwise,
            true) { IsSmoothJoin = true };
        PathGeometry source = new([new PathFigure(new Point(0, 0), [arc], false)])
        {
            Transform = new MatrixTransform(new Matrix(SampleInt2, 0, 0, SampleInt3, 1, -1)),
        };
        PathGeometry destination = new();

        destination.AddGeometry(source);

        await Assert.That(destination.Figures[0].Segments.Count).IsEqualTo(1);
        LineSegment line = (LineSegment)destination.Figures[0].Segments[0];
        Point expected = new(
            ((float)SampleInt2 * (float)SampleDouble10Point1) + 1F,
            ((float)SampleInt3 * (float)SampleDouble4Point2) - 1F);
        await Assert.That(line.Point).IsEqualTo(expected);
        await Assert.That(line.IsStroked).IsTrue();
        await Assert.That(line.IsSmoothJoin).IsTrue();
    }

    /// <summary>A coincident float chord emits no segment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CoincidentNarrowedEndpointsOmitArc()
    {
        ArcSegment arc = new(
            new Point(1 + SampleDouble1eMinus9, 1),
            new Size(SampleInt5, SampleInt5),
            0,
            true,
            SweepDirection.Clockwise,
            true);
        PathGeometry source = new([new PathFigure(new Point(1, 1), [arc], false)])
        {
            Transform = new MatrixTransform(new Matrix(SampleInt2, 0, 0, SampleInt2, 0, 0)),
        };
        PathGeometry destination = new();

        destination.AddGeometry(source);

        await Assert.That(destination.Figures[0].Segments.Count).IsEqualTo(0);
    }
}
