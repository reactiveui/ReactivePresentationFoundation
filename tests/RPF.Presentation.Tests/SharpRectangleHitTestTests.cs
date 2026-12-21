// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that testing a point against a rectangle without rounded corners, as layout clips are, matches its flattened contour without flattening it.</summary>
[NotInParallel]
public sealed class SharpRectangleHitTestTests
{
    /// <summary>A distance far below the boundary tolerance of the contour test.</summary>
    private const double Tiny = 1e-13;

    /// <summary>A distance near the boundary tolerance of the contour test.</summary>
    private const double Small = 1e-10;

    /// <summary>A distance above the boundary tolerance of the contour test.</summary>
    private const double Clear = 1e-7;

    /// <summary>The number of hit tests that warm the path up.</summary>
    private const int WarmUp = 20;

    /// <summary>The number of measured hit tests.</summary>
    private const int Tests = 200;

    /// <summary>The number of measurement rounds, of which the lowest counts.</summary>
    private const int Rounds = 3;

    /// <summary>The edge of the square tested with unusual points and in the allocation test.</summary>
    private const double Edge = 10;

    /// <summary>The center coordinate of the square.</summary>
    private const double Center = 5;

    /// <summary>A coordinate outside the square.</summary>
    private const double Outside = 15;

    /// <summary>The rotation of the transformed square, in degrees.</summary>
    private const double Angle = 30;

    /// <summary>The corner radius of the rounded square.</summary>
    private const double Radius = 2;

    /// <summary>The divisor that gives the middle of an extent.</summary>
    private const double Halves = 2;

    /// <summary>The rectangles tested, including fractional, negative, thin, degenerate and very large ones.</summary>
    private static readonly Rect[] Rectangles =
    [
        new(0, 0, 10, 20),
        new(0.25, 1.75, 3.5, 0.125),
        new(-40.5, -7.25, 13.75, 99.5),
        new(5, 5, 0, 10),
        new(5, 5, 10, 0),
        new(1e9, -1e9, 3e9, 1e-3),
        new(0, 0, double.MaxValue, 10),
    ];

    /// <summary>The offsets of the tested points from the edges and corners of each rectangle.</summary>
    private static readonly double[] Offsets = [0, Tiny, -Tiny, Small, -Small, Clear, -Clear, 1, -1];

    /// <summary>A sharp rectangle contains exactly the points its flattened contour contains, on and near its boundary too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASharpRectangleContainsWhatItsFlattenedContourContains()
    {
        var mismatches = 0;
        var tested = 0;
        foreach (var rect in Rectangles)
        {
            var geometry = new RectangleGeometry(rect);
            var contour = geometry.GetFlattenedPathGeometry();
            foreach (var point in GetPoints(rect))
            {
                tested++;
                if (geometry.FillContains(point) != contour.FillContains(point))
                {
                    mismatches++;
                }
            }
        }

        await Assert.That(tested).IsGreaterThan(0);
        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>Points that are not finite are tested as the flattened contour tests them, and an empty or transformed rectangle keeps its contour test.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnusualPointsAndRectanglesKeepTheContourResult()
    {
        Point[] points = [new(double.NaN, 1), new(1, double.NaN), new(double.PositiveInfinity, 1), new(1, double.NegativeInfinity), new(1, 1)];
        RectangleGeometry[] geometries =
        [
            new(new(0, 0, Edge, Edge)),
            new(Rect.Empty),
            new(new(0, 0, Edge, Edge)) { Transform = new RotateTransform(Angle) },
            new(new(0, 0, Edge, Edge), Radius, Radius),
        ];
        var mismatches = 0;
        foreach (var geometry in geometries)
        {
            var contour = geometry.GetFlattenedPathGeometry();
            foreach (var point in points)
            {
                if (geometry.FillContains(point) != contour.FillContains(point))
                {
                    mismatches++;
                }
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>Testing a point against a sharp rectangle, as hit testing does for every clipped element under the pointer, allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TestingAPointAgainstASharpRectangleAllocatesNothing()
    {
        var geometry = new RectangleGeometry(new(0, 0, Edge, Edge));
        var inside = new Point(Center, Center);
        var outside = new Point(Outside, Center);
        var lowest = long.MaxValue;
        var hits = 0;
        for (var round = 0; round < Rounds; round++)
        {
            for (var index = 0; index < WarmUp; index++)
            {
                hits += geometry.FillContains(inside) ? 1 : 0;
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < Tests; index++)
            {
                hits += geometry.FillContains(inside) ? 1 : 0;
                hits += geometry.FillContains(outside) ? 1 : 0;
            }

            lowest = Math.Min(lowest, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        await Assert.That(hits).IsEqualTo(Rounds * (WarmUp + Tests));
        await Assert.That(lowest).IsEqualTo(0);
    }

    /// <summary>Gets the points at the given offsets from the corners, the edge midpoints and the center of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The points.</returns>
    private static List<Point> GetPoints(Rect rect)
    {
        double[] xs = [rect.Left, rect.Left + (rect.Width / Halves), rect.Right];
        double[] ys = [rect.Top, rect.Top + (rect.Height / Halves), rect.Bottom];
        var points = new List<Point>(xs.Length * ys.Length * Offsets.Length * Offsets.Length);
        foreach (var x in xs)
        {
            foreach (var y in ys)
            {
                foreach (var dx in Offsets)
                {
                    foreach (var dy in Offsets)
                    {
                        points.Add(new(x + (dx * Math.Max(1, Math.Abs(x))), y + (dy * Math.Max(1, Math.Abs(y)))));
                    }
                }
            }
        }

        return points;
    }
}
