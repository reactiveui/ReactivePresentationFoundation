// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks path bounds against the coordinates observed on WPF 10.0.13.</summary>
public sealed class PathGeometryBoundsContractTests
{
    /// <summary>An empty path has empty bounds and a move-only figure contributes a point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIncludesMoveOnlyFigureStarts()
    {
        const int farCoordinate = 100;
        const int lineStartY = 2;
        const int lineEndX = 5;
        const int lineEndY = 6;
        var path = new PathGeometry();
        await Assert.That(path.Bounds.IsEmpty).IsTrue();

        path.Figures.Add(new() { StartPoint = new(farCoordinate, farCoordinate) });
        await AssertBounds(path.Bounds, new(farCoordinate, farCoordinate, 0, 0));

        path.Figures.Add(new(new(1, lineStartY), [new LineSegment(new(lineEndX, lineEndY), true)], false));
        await AssertBounds(path.Bounds, new(1, lineStartY, farCoordinate - 1, farCoordinate - lineStartY));
    }

    /// <summary>Bounds include segments regardless of their fill and stroke flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIncludesUnfilledAndUnstrokedSegments()
    {
        var path = CreatePath(new(0, 0), new LineSegment(new(1, 1), false));
        path.Figures[0].IsFilled = false;

        await AssertBounds(path.Bounds, new(0, 0, 1, 1));
    }

    /// <summary>Line endpoints are rounded to single precision before subtracting the extrema.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsRoundsFractionalLineEndpointsBeforeComputingExtents()
    {
        const double startX = 1.123456789D;
        const double startY = 2.123456789D;
        const double endX = 5.123456789D;
        const double endY = 6.123456789D;
        var path = CreatePath(new(startX, startY), new LineSegment(new(endX, endY), true));

        await AssertBounds(path.Bounds, new((float)startX, (float)startY, (double)(float)endX - (float)startX, (double)(float)endY - (float)startY));
    }

    /// <summary>Both cubic and quadratic bounds include interior extrema after transformation.</summary>
    /// <param name="quadratic">Whether the segment is quadratic.</param>
    /// <param name="width">The expected horizontal extent.</param>
    /// <param name="height">The expected untransformed vertical extent.</param>
    /// <param name="shearedHeight">The expected vertical extent after applying a shear.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 10D, 7.5D, 14.142135620117188D)]
    [Arguments(true, 12D, 5D, 12.071428298950195D)]
    public async Task BoundsComputesCurveExtremaInTransformedCoordinates(bool quadratic, double width, double height, double shearedHeight)
    {
        const int quadraticControlX = 3;
        const int controlHeight = 10;
        const int offsetX = 3;
        const int offsetY = -2;
        PathSegment segment = quadratic
            ? new QuadraticBezierSegment(new(quadraticControlX, controlHeight), new(width, 0), true)
            : new BezierSegment(new(0, controlHeight), new(width, controlHeight), new(width, 0), true);
        var path = CreatePath(new(0, 0), segment);

        await AssertBounds(path.Bounds, new(0, 0, width, height));

        path.Transform = new MatrixTransform(new Matrix(1, 1, 0, 1, offsetX, offsetY));
        await AssertBounds(path.Bounds, new(offsetX, offsetY, width, shearedHeight));
    }

    /// <summary>Every point in a polyline can contribute to the final bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIncludesInteriorPolylineVertex()
    {
        const int right = 2;
        const int bottom = 3;
        const int left = -4;
        const int top = -1;
        var path = CreatePath(new(0, 0), new PolyLineSegment([new(right, bottom), new(left, top)], true));

        await AssertBounds(path.Bounds, new(left, top, right - left, bottom - top));
    }

    /// <summary>The bounds of a cubic poly-segment include the extrema of both constituent curves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIncludesEachPolyBezierExtremum()
    {
        const int firstEndX = 10;
        const int secondEndX = 20;
        const int lowerControlY = 10;
        const int upperControlY = -20;
        const double bottom = 7.5D;
        const int top = -15;
        var segment = new PolyBezierSegment(
            [new(0, lowerControlY), new(firstEndX, lowerControlY), new(firstEndX, 0),
             new(firstEndX, upperControlY), new(secondEndX, upperControlY), new(secondEndX, 0)],
            true);
        var path = CreatePath(new(0, 0), segment);

        await AssertBounds(path.Bounds, new(0, top, secondEndX, bottom - top));
    }

    /// <summary>The bounds of a quadratic poly-segment include the extrema of both constituent curves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIncludesEachPolyQuadraticBezierExtremum()
    {
        const int firstControlX = 3;
        const int firstControlY = 10;
        const int firstEndX = 12;
        const int secondControlX = 16;
        const int secondControlY = -20;
        const int secondEndX = 24;
        const int bottom = 5;
        const int top = -10;
        var segment = new PolyQuadraticBezierSegment(
            [new(firstControlX, firstControlY), new(firstEndX, 0), new(secondControlX, secondControlY), new(secondEndX, 0)],
            true);
        var path = CreatePath(new(0, 0), segment);

        await AssertBounds(path.Bounds, new(0, top, secondEndX, bottom - top));
    }

    /// <summary>A NaN coordinate invalidates the bounds even if the path also has finite points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsIsEmptyForNaNEndpoint()
    {
        var path = CreatePath(new(0, 0), new LineSegment(new(double.NaN, 1), true));

        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>An infinite line endpoint can produce bounds with an infinite extent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsPreservesInfiniteEndpointExtent()
    {
        var path = CreatePath(new(0, 0), new LineSegment(new(double.PositiveInfinity, 1), true));

        await AssertBounds(path.Bounds, new(0, 0, double.PositiveInfinity, 1));
    }

    /// <summary>The controlled font's curved glyph has float-rounded interior extrema at each rendering size.</summary>
    /// <param name="renderingEmSize">The requested rendering size.</param>
    /// <param name="left">The observed left edge.</param>
    /// <param name="top">The observed top edge, with the baseline at zero.</param>
    /// <param name="width">The observed horizontal extent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.1D, 0.005000000353902578D, -0.025049999356269836D, 0.040100003127008677D)]
    [Arguments(1D, 0.05000000074505806D, -0.25050002336502075D, 0.4010000340640545D)]
    [Arguments(1000D, 50D, -250.49996948242188D, 401D)]
    public async Task BoundsMatchesNativeCurvedGlyphExtrema(double renderingEmSize, double left, double top, double width)
    {
        const ushort curveGlyph = 2;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var outline = face.GetGlyphOutline(curveGlyph, renderingEmSize, 0);

        await AssertBounds(outline.Bounds, new(left, top, width, -top));
    }

    /// <summary>Creates an open, single-segment path from the supplied start point.</summary>
    /// <param name="startPoint">The path's first point.</param>
    /// <param name="segment">The only segment in the path.</param>
    /// <returns>The single-figure geometry.</returns>
    private static PathGeometry CreatePath(Point startPoint, PathSegment segment) => new([new PathFigure(startPoint, [segment], false)]);

    /// <summary>Checks each bound coordinate with scalar equality.</summary>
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
