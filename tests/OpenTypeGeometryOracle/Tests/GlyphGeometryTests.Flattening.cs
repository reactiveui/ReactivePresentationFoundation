// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks flattening at native coordinate and subdivision limits.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Invalid native bounds discard the whole path.</summary>
    /// <param name="coordinate">The coordinate that invalidates the path bounds.</param>
    /// <param name="isCubic">Whether the coordinate appears in a cubic control point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, false)]
    [Arguments(double.NaN, true)]
    [Arguments(double.PositiveInfinity, false)]
    [Arguments(double.NegativeInfinity, false)]
    [Arguments(double.PositiveInfinity, true)]
    public async Task FlatteningRejectsInvalidPathBounds(double coordinate, bool isCubic)
    {
        const double EndpointCoordinate = 2;

        // The infinite line keeps its x coordinate constant, so its bounds have width infinity minus infinity.
        var invalid = isCubic
            ? new PathFigure(new(1, 1), [new BezierSegment(new(coordinate, 1), new(coordinate, 1), new(EndpointCoordinate, EndpointCoordinate), true)], true)
            : new PathFigure(new(coordinate, 1), [new LineSegment(new(coordinate, EndpointCoordinate), true)], true);
        var path = new PathGeometry([invalid], FillRule.Nonzero, null);
        if (double.IsNaN(coordinate))
        {
            path.Figures.Insert(0, new(default, [new LineSegment(new(1, 1), true)], false));
        }

        var flattened = path.GetFlattenedPathGeometry();

        await Assert.That(flattened.Figures.Count).IsEqualTo(0);
        await Assert.That(flattened.FillRule).IsEqualTo(FillRule.EvenOdd);
    }

    /// <summary>Flattening an invalid individual figure returns a fresh empty figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningInvalidFigureReturnsEmptyFigure()
    {
        var source = new PathFigure(new(double.NaN, 1), [new LineSegment(new(1, 1), true)], true) { IsFilled = false };
        var flattened = source.GetFlattenedPathFigure();

        await Assert.That(flattened.StartPoint).IsEqualTo(default(Point));
        await Assert.That(flattened.Segments.Count).IsEqualTo(0);
        await Assert.That(flattened.IsClosed).IsFalse();
        await Assert.That(flattened.IsFilled).IsTrue();
    }

    /// <summary>Flattening a valid figure returns its polygonal approximation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningValidFigureReturnsItsSingleContour()
    {
        const double Extent = 16;
        var start = new Point(0, 1);
        var end = new Point(Extent, 1);
        var source = new PathFigure(start, [new BezierSegment(new(0, Extent), new(Extent, Extent), end, false)], false);
        var flattened = source.GetFlattenedPathFigure();
        var points = LinePoints(flattened);

        await Assert.That(flattened.StartPoint).IsEqualTo(start);
        await Assert.That(flattened.IsClosed).IsFalse();
        await Assert.That(flattened.IsFilled).IsTrue();
        await Assert.That(flattened.Segments[0].IsStroked).IsFalse();
        await Assert.That(points.Count).IsGreaterThan(1);
        await Assert.That(points[^1]).IsEqualTo(end);
    }

    /// <summary>A cubic with valid infinite bounds retains its terminal endpoint.</summary>
    /// <param name="startX">The x coordinate of the figure start.</param>
    /// <param name="toleranceType">The coordinate system used for the tolerance.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1D, ToleranceType.Absolute)]
    [Arguments(double.NegativeInfinity, ToleranceType.Absolute)]
    [Arguments(1D, ToleranceType.Relative)]
    [Arguments(double.NegativeInfinity, ToleranceType.Relative)]
    public async Task FlatteningKeepsInfiniteCubicEndpoint(double startX, ToleranceType toleranceType)
    {
        const double NextCoordinate = 2;
        var start = new Point(startX, 1);
        var end = new Point(double.PositiveInfinity, NextCoordinate);
        var control = new Point(NextCoordinate, 1);
        var source = new PathFigure(start, [new BezierSegment(control, control, end, true)], false);
        var flattened = new PathGeometry([source], FillRule.Nonzero, null).GetFlattenedPathGeometry(Geometry.StandardFlatteningTolerance, toleranceType);

        await Assert.That(flattened.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(flattened.Figures.Count).IsEqualTo(1);
        var figure = flattened.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(start);
        await Assert.That(figure.IsClosed).IsFalse();
        var points = LinePoints(figure);
        await Assert.That(points.Count).IsEqualTo(1);
        await Assert.That(points[0]).IsEqualTo(end);
    }

    /// <summary>Extreme finite curves stop subdividing while retaining the contour and its original endpoint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningBoundsSubdivisionOfHugeFiniteCubic()
    {
        const int MaximumCubicEndpoints = 1024;
        const int ExtentExponent = 120;
        var extent = Math.ScaleB(1, ExtentExponent);
        var end = new Point(extent, 0);
        var cubic = new BezierSegment(new(0, extent), new(extent, extent), end, false);
        var source = new PathFigure(default, [cubic], true);
        var flattened = new PathGeometry([source], FillRule.Nonzero, null).GetFlattenedPathGeometry();

        await Assert.That(flattened.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(flattened.Figures.Count).IsEqualTo(1);
        var figure = flattened.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(default(Point));
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.Segments[0].IsStroked).IsFalse();

        var points = LinePoints(figure);
        if (points[^1] == figure.StartPoint)
        {
            // WPF can encode the closing edge as an explicit endpoint as well as setting IsClosed.
            points.RemoveAt(points.Count - 1);
        }

        await Assert.That(points.Count).IsEqualTo(MaximumCubicEndpoints);
        await Assert.That(points[^1]).IsEqualTo(end);
        await Assert.That(AreFiniteAndIncreasing(figure.StartPoint, points)).IsTrue();
    }

    /// <summary>A smaller tolerance adds ordered vertices while preserving ordinary finite endpoints.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningFiniteCubicRespondsToTolerance()
    {
        const double Extent = 16;
        const double Baseline = 2;
        const double FineTolerance = 0.01;
        var start = new Point(1, Baseline);
        var end = new Point(Extent, Baseline);
        var figure = new PathFigure(start, [new BezierSegment(new(1, Extent), new(Extent, Extent), end, true)], false);
        var path = new PathGeometry([figure], FillRule.Nonzero, null);
        var coarse = path.GetFlattenedPathGeometry().Figures[0];
        var fine = path.GetFlattenedPathGeometry(FineTolerance, ToleranceType.Absolute).Figures[0];
        var coarsePoints = LinePoints(coarse);
        var finePoints = LinePoints(fine);

        await Assert.That(coarse.StartPoint).IsEqualTo(start);
        await Assert.That(fine.StartPoint).IsEqualTo(start);
        await Assert.That(finePoints.Count).IsGreaterThan(coarsePoints.Count);
        await Assert.That(coarsePoints[^1]).IsEqualTo(end);
        await Assert.That(finePoints[^1]).IsEqualTo(end);
        await Assert.That(AreFiniteAndIncreasing(fine.StartPoint, finePoints)).IsTrue();
    }

    /// <summary>Absolute tolerance is applied in the same coordinate space as the transformed curve.</summary>
    /// <param name="isStream">Whether to stream the geometry instead of constructing a figure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FlatteningSubdividesScaledFiniteCubic(bool isStream)
    {
        const double Extent = 16;
        const double Height = 12;
        const int ScaleExponent = 40;
        var scale = Math.ScaleB(1, ScaleExponent);
        var geometry = CreateScaledCubic(isStream, scale, Extent);
        var flattened = geometry.GetFlattenedPathGeometry().Figures[0];
        var points = LinePoints(flattened);

        await Assert.That(geometry.Bounds).IsEqualTo(new(0, 0, Extent * scale, Height * scale));
        await Assert.That(points.Count).IsGreaterThan(1);
        await Assert.That(points[^1]).IsEqualTo(new(Extent * scale, 0));
        await Assert.That(AreFiniteAndIncreasing(flattened.StartPoint, points)).IsTrue();
    }

    /// <summary>Uniform scaling preserves the normalized cubic vertices with relative tolerance.</summary>
    /// <param name="isStream">Whether to stream the geometry instead of constructing a figure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FlatteningRelativeToleranceIsInvariantUnderUniformScale(bool isStream)
    {
        const double Extent = 16;
        const double Scale = 1000;
        const double Tolerance = 0.01;
        var identity = CreateScaledCubic(isStream, 1, Extent).GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative);
        var scaled = CreateScaledCubic(isStream, Scale, Extent).GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative);
        var identityPoints = LinePoints(identity.Figures[0]);
        var scaledPoints = LinePoints(scaled.Figures[0]);

        await Assert.That(identityPoints.Count).IsGreaterThan(1);
        await Assert.That(scaledPoints.Count).IsEqualTo(identityPoints.Count);
        for (var index = 0; index < identityPoints.Count; index++)
        {
            var scaledPoint = scaledPoints[index];
            await Assert.That(new Point(scaledPoint.X / Scale, scaledPoint.Y / Scale)).IsEqualTo(identityPoints[index]);
        }
    }

    /// <summary>Relative tolerance controls ellipse subdivision while preserving the closed contour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningEllipseRespondsToRelativeTolerance()
    {
        const double RadiusX = 12;
        const double RadiusY = 8;
        const double CoarseTolerance = 0.1;
        const double FineTolerance = 0.001;
        var ellipse = new EllipseGeometry(default, RadiusX, RadiusY);
        var coarse = ellipse.GetFlattenedPathGeometry(CoarseTolerance, ToleranceType.Relative);
        var fine = ellipse.GetFlattenedPathGeometry(FineTolerance, ToleranceType.Relative);

        await Assert.That(coarse.Figures.Count).IsEqualTo(1);
        await Assert.That(fine.Figures.Count).IsEqualTo(1);
        var figure = fine.Figures[0];
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(LinePoints(figure).Count).IsGreaterThan(LinePoints(coarse.Figures[0]).Count);
    }

    /// <summary>Relative flattening keeps an empty rectangle free of contours.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningEmptyRectangleWithRelativeToleranceReturnsEmptyPath()
    {
        const double Tolerance = 0.01;
        var rectangle = new RectangleGeometry(Rect.Empty);
        var flattened = rectangle.GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative);

        await Assert.That(flattened.Figures.Count).IsEqualTo(0);
        await Assert.That(flattened.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Relative flattening rejects a path whose transform invalidates its bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningRelativeToleranceRejectsInvalidTransformedBounds()
    {
        const double Tolerance = 0.01;
        var figure = new PathFigure(default, [new LineSegment(new(1, 1), true)], false);
        var path = new PathGeometry([figure], FillRule.Nonzero, null);
        await Assert.That(path.Bounds.IsEmpty).IsFalse();

        path.Transform = new TranslateTransform(double.NaN, 0);
        var flattened = path.GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
        await Assert.That(flattened.Figures.Count).IsEqualTo(0);
        await Assert.That(flattened.FillRule).IsEqualTo(FillRule.EvenOdd);
    }

    /// <summary>A nonuniformly scaled arc retains its endpoints, sweep and flags with relative tolerance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningRelativeTolerancePreservesNonuniformlyScaledArc()
    {
        const double Extent = 16;
        const double Radius = 8;
        const double HorizontalScale = 1000;
        const double VerticalScale = 500;
        const double Tolerance = 0.01;
        var arc = new ArcSegment(new(Extent, 0), new(Radius, Radius), 0, false, SweepDirection.Clockwise, true);
        var source = new PathFigure(default, [arc], false);
        var path = new PathGeometry([source], FillRule.Nonzero, new ScaleTransform(HorizontalScale, VerticalScale));
        var flattened = path.GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative);

        await Assert.That(flattened.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(flattened.Figures.Count).IsEqualTo(1);
        var figure = flattened.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(default(Point));
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsClosed).IsFalse();
        await Assert.That(figure.Segments[0].IsStroked).IsTrue();
        var points = LinePoints(figure);
        await Assert.That(points.Count).IsGreaterThan(1);
        await Assert.That(points[^1]).IsEqualTo(new(Extent * HorizontalScale, 0));
        await Assert.That(AreFiniteAndIncreasing(figure.StartPoint, points)).IsTrue();
        await Assert.That(points[0].Y).IsLessThan(0);
    }

    /// <summary>Trailing incomplete polycurve controls do not change the following transformed arc.</summary>
    /// <param name="isCubic">Whether to use cubic control groups.</param>
    /// <param name="controlCount">The number of points including incomplete groups.</param>
    /// <param name="completeCount">The number of points in complete groups.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, 1, 0)]
    [Arguments(true, 2, 0)]
    [Arguments(true, 4, 3)]
    [Arguments(true, 5, 3)]
    [Arguments(false, 1, 0)]
    [Arguments(false, 3, 2)]
    public async Task FlatteningIgnoresIncompletePolyCurveControlsBeforeArc(bool isCubic, int controlCount, int completeCount)
    {
        var expected = FlattenArcAfterPolyCurve(isCubic, completeCount);
        var actual = FlattenArcAfterPolyCurve(isCubic, controlCount);

        await Assert.That(actual.Count).IsEqualTo(expected.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            await Assert.That(actual[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Stream bounds distinguish NaN coordinates from a constant infinite axis.</summary>
    /// <param name="coordinate">The common horizontal coordinate of the endpoints.</param>
    /// <param name="isEmpty">Whether native bounds are empty.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, true)]
    [Arguments(double.PositiveInfinity, false)]
    [Arguments(double.NegativeInfinity, false)]
    public async Task FlatteningKeepsStreamBoundsIndependentOfInvalidFlattening(double coordinate, bool isEmpty)
    {
        var stream = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var context = stream.Open())
        {
            context.BeginFigure(new(coordinate, 0), true, true);
            context.LineTo(new(coordinate, 1), true, false);
        }

        var bounds = stream.Bounds;
        await Assert.That(bounds.IsEmpty).IsEqualTo(isEmpty);
        if (!isEmpty)
        {
            await Assert.That(double.IsNaN(bounds.Width)).IsTrue();
            await Assert.That(bounds.Height).IsEqualTo(1);
        }

        await Assert.That(stream.GetFlattenedPathGeometry().Figures.Count).IsEqualTo(0);
    }

    /// <summary>A stream recovers its absolute flattening and bounds when its invalid transform is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlatteningStreamRecoversWhenInvalidTransformIsCleared()
    {
        var stream = new StreamGeometry { FillRule = FillRule.Nonzero };
        var end = new Point(1, 1);
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.LineTo(end, true, false);
        }

        var originalBounds = stream.Bounds;
        stream.Transform = new TranslateTransform(double.NaN, 0);
        var invalid = stream.GetFlattenedPathGeometry();
        await Assert.That(stream.Bounds.IsEmpty).IsTrue();
        await Assert.That(invalid.Figures.Count).IsEqualTo(0);
        await Assert.That(invalid.FillRule).IsEqualTo(FillRule.EvenOdd);

        stream.Transform = null!;
        var restored = stream.GetFlattenedPathGeometry();
        await Assert.That(stream.Bounds).IsEqualTo(originalBounds);
        await Assert.That(restored.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(restored.Figures.Count).IsEqualTo(1);
        var figure = restored.Figures[0];
        await Assert.That(figure.StartPoint).IsEqualTo(default(Point));
        var points = LinePoints(figure);
        await Assert.That(points.Count).IsEqualTo(1);
        await Assert.That(points[0]).IsEqualTo(end);
    }

    /// <summary>Constructs the same cubic through the path or stream entry point.</summary>
    /// <param name="isStream">Whether to construct a stream geometry.</param>
    /// <param name="scale">The uniform transform scale.</param>
    /// <param name="extent">The cubic's local horizontal extent.</param>
    /// <returns>A cubic in the selected representation.</returns>
    private static Geometry CreateScaledCubic(bool isStream, double scale, double extent)
    {
        var control1 = new Point(0, extent);
        var control2 = new Point(extent, extent);
        var end = new Point(extent, 0);
        var transform = new ScaleTransform(scale, scale);
        if (isStream)
        {
            var stream = new StreamGeometry { FillRule = FillRule.Nonzero, Transform = transform };
            using var context = stream.Open();
            context.BeginFigure(default, true, false);
            context.BezierTo(control1, control2, end, true, false);
            return stream;
        }

        var figure = new PathFigure(default, [new BezierSegment(control1, control2, end, true)], false);
        return new PathGeometry([figure], FillRule.Nonzero, transform);
    }

    /// <summary>Flattens a transformed arc after the selected number of polycurve points.</summary>
    /// <param name="isCubic">Whether the controls form cubics.</param>
    /// <param name="controlCount">The number of controls to include.</param>
    /// <returns>The flattened endpoints of both segments.</returns>
    private static List<Point> FlattenArcAfterPolyCurve(bool isCubic, int controlCount)
    {
        const double CubicEndX = 2;
        const double TrailingX = 40;
        const double TrailingY = 80;
        const double FinalTrailingY = 120;
        const double ArcEndX = 16;
        const double ArcRadius = 8;
        const double HorizontalScale = 1000;
        const double VerticalScale = 500;
        const double Tolerance = 0.01;
        Point[] controls = [new(0, 1), new(1, 1), new(CubicEndX, 0), new(TrailingX, TrailingY), new(TrailingY, FinalTrailingY)];
        var figure = new PathFigure();
        if (controlCount > 0)
        {
            var points = controls[..controlCount];
            figure.Segments.Add(isCubic ? new PolyBezierSegment(points, true) : new PolyQuadraticBezierSegment(points, true));
        }

        figure.Segments.Add(new ArcSegment(new(ArcEndX, 0), new(ArcRadius, ArcRadius), 0, false, SweepDirection.Clockwise, true));
        var path = new PathGeometry([figure], FillRule.Nonzero, new ScaleTransform(HorizontalScale, VerticalScale));
        return LinePoints(path.GetFlattenedPathGeometry(Tolerance, ToleranceType.Relative).Figures[0]);
    }

    /// <summary>Checks the flattened vertices in traversal order.</summary>
    /// <param name="start">The starting point of the figure.</param>
    /// <param name="points">The ordered endpoints.</param>
    /// <returns>Whether every coordinate is finite and each vertex advances horizontally.</returns>
    private static bool AreFiniteAndIncreasing(Point start, List<Point> points)
    {
        var previous = start.X;
        foreach (var point in points)
        {
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y) || point.X <= previous)
            {
                return false;
            }

            previous = point.X;
        }

        return true;
    }
}
