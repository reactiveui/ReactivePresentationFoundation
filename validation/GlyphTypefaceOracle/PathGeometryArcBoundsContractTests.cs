// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks arc bounds against the coordinates observed on WPF 10.0.13.</summary>
public sealed class PathGeometryArcBoundsContractTests
{
    /// <summary>Both arc sizes and sweep directions determine the cubic extrema of circles and ellipses.</summary>
    /// <param name="radiusY">The vertical arc radius.</param>
    /// <param name="large">Whether the segment takes the longer arc.</param>
    /// <param name="sweep">The direction of travel along the arc.</param>
    /// <param name="left">The observed left bound.</param>
    /// <param name="top">The observed top bound.</param>
    /// <param name="width">The observed horizontal extent.</param>
    /// <param name="height">The observed vertical extent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5D, false, SweepDirection.Clockwise, 0D, -2.000000238418579D, 8D, 2.000000238418579D)]
    [Arguments(5D, false, SweepDirection.Counterclockwise, 0D, 0D, 8D, 2.000000238418579D)]
    [Arguments(5D, true, SweepDirection.Clockwise, -1.0001049041748047D, -7.999999523162842D, 10.000210762023926D, 7.999999523162842D)]
    [Arguments(5D, true, SweepDirection.Counterclockwise, -1.0001049041748047D, 0D, 10.000210762023926D, 7.999999523162842D)]
    [Arguments(3D, false, SweepDirection.Clockwise, 0D, -1.2000000476837158D, 8D, 1.2000000476837158D)]
    [Arguments(3D, false, SweepDirection.Counterclockwise, 0D, 0D, 8D, 1.2000000476837158D)]
    [Arguments(3D, true, SweepDirection.Clockwise, -1.0001049041748047D, -4.799999713897705D, 10.000210762023926D, 4.799999713897705D)]
    [Arguments(3D, true, SweepDirection.Counterclockwise, -1.0001049041748047D, 0D, 10.000210762023926D, 4.799999713897705D)]
    public async Task BoundsMatchesCircleAndEllipseSweeps(double radiusY, bool large, SweepDirection sweep, double left, double top, double width, double height)
    {
        const int endX = 8;
        const int radiusX = 5;
        var arc = new ArcSegment(new(endX, 0), new(radiusX, radiusY), 0, large, sweep, true);
        var path = CreatePath(new(0, 0), [arc]);

        await AssertBounds(path.Bounds, new(left, top, width, height));
    }

    /// <summary>A zero radius leaves a straight segment whose endpoint contributes to bounds.</summary>
    /// <param name="radiusX">The horizontal arc radius.</param>
    /// <param name="radiusY">The vertical arc radius.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D, 4D)]
    [Arguments(4D, 0D)]
    public async Task BoundsIncludesZeroRadiusArcEndpointBeforeLine(double radiusX, double radiusY)
    {
        const int startX = 2;
        const int startY = 3;
        const int arcEndX = -5;
        const int arcEndY = 11;
        const int lineEndX = 7;
        const int lineEndY = -4;
        Point arcEnd = new(arcEndX, arcEndY);
        Point lineEnd = new(lineEndX, lineEndY);
        var arc = new ArcSegment(arcEnd, new(radiusX, radiusY), 0, false, SweepDirection.Clockwise, true);
        var path = CreatePath(new(startX, startY), [arc, new LineSegment(lineEnd, true)]);

        await AssertBounds(path.Bounds, new(new Point(arcEnd.X, lineEnd.Y), new Point(lineEnd.X, arcEnd.Y)));
    }

    /// <summary>An arc with coincident endpoints contributes only the figure start point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsRemainsPointForCoincidentEndpoints()
    {
        const int startX = 2;
        const int startY = 3;
        const int radiusX = 5;
        const int radiusY = 3;
        const int rotation = 25;
        Point start = new(startX, startY);
        var arc = new ArcSegment(start, new(radiusX, radiusY), rotation, true, SweepDirection.Counterclockwise, true);
        var path = CreatePath(start, [arc]);

        await AssertBounds(path.Bounds, new(start, start));
    }

    /// <summary>The bounds include the extrema of a rotated ellipse after applying the path transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsComputesRotatedEllipseExtremaAfterShear()
    {
        const int startX = -2;
        const int endX = 7;
        const int endY = 4;
        const int radiusX = 8;
        const int radiusY = 3;
        const int rotation = 27;
        const double left = -5.836836338043213D;
        const double top = -4.981326103210449D;
        const double width = 14.514368534088135D;
        const double height = 8.98132610321045D;
        const double shearY = 0.75D;
        const double shearX = -0.5D;
        const double scaleY = 1.5D;
        const int offsetX = 3;
        const int offsetY = -4;
        const double transformedLeft = -1.3020228147506714D;
        const double transformedTop = -14.842842102050781D;
        const double transformedWidth = 11.91695487499237D;
        const double transformedHeight = 22.401103496551514D;
        var arc = new ArcSegment(new(endX, endY), new(radiusX, radiusY), rotation, true, SweepDirection.Clockwise, true);
        var path = CreatePath(new(startX, 1), [arc]);

        await AssertBounds(path.Bounds, new(left, top, width, height));

        path.Transform = new MatrixTransform(new Matrix(1, shearY, shearX, scaleY, offsetX, offsetY));

        await AssertBounds(path.Bounds, new(transformedLeft, transformedTop, transformedWidth, transformedHeight));
    }

    /// <summary>Radii too small for the chord are scaled before calculating the bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsScalesRadiiToFitChord()
    {
        const int startX = -2;
        const int endX = 7;
        const int endY = 4;
        const int radiusX = 2;
        const double top = -0.20445077121257782D;
        const double width = 9.908902168273926D;
        const double height = 4.204450771212578D;
        var arc = new ArcSegment(new(endX, endY), new(radiusX, 1), 0, false, SweepDirection.Clockwise, true);
        var path = CreatePath(new(startX, 1), [arc]);

        await AssertBounds(path.Bounds, new(startX, top, width, height));

        // Reflect the same scaled semicircle across the horizontal axis.
        var reflected = new ArcSegment(new(endX, -endY), new(radiusX, 1), 0, false, SweepDirection.Counterclockwise, true);
        await AssertBounds(CreatePath(new(startX, -1), [reflected]).Bounds, new(startX, -endY, width, height));
    }

    /// <summary>Creates an open path from the supplied figure start and segments.</summary>
    /// <param name="start">The figure start.</param>
    /// <param name="segments">The segments of the figure.</param>
    /// <returns>The single-figure geometry.</returns>
    private static PathGeometry CreatePath(Point start, PathSegment[] segments) => new([new PathFigure(start, segments, false)]);

    /// <summary>Checks the bounds with typed scalar assertions.</summary>
    /// <param name="actual">The reported bounds.</param>
    /// <param name="expected">The bounds recorded on native WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect actual, Rect expected)
    {
        await Assert.That(actual.IsEmpty).IsFalse();
        await Assert.That(actual.X).IsEqualTo(expected.X);
        await Assert.That(actual.Y).IsEqualTo(expected.Y);
        await Assert.That(actual.Width).IsEqualTo(expected.Width);
        await Assert.That(actual.Height).IsEqualTo(expected.Height);
    }
}
