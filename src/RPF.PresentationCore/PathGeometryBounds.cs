// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 geometry/utils.cpp and resources/PathGeometryWrapper.cpp.

namespace System.Windows.Media;

/// <summary>Computes the tight bounds of a path with WPF's float coordinate precision.</summary>
internal static class PathGeometryBounds
{
    /// <summary>The number of points in a cubic segment after its start point.</summary>
    private const int CubicPointCount = 3;

    /// <summary>Gets the bounds of the supplied figures.</summary>
    /// <param name="figures">The source figures.</param>
    /// <param name="matrix">The geometry transform.</param>
    /// <returns>The bounds of all figures.</returns>
    internal static Rect Calculate(PathFigureCollection? figures, Matrix matrix)
    {
        if (figures is null)
        {
            return Rect.Empty;
        }

        var bounds = new Accumulator(matrix);
        foreach (var figure in figures)
        {
            var current = figure.StartPoint;
            _ = bounds.AddLine(current);
            if (figure.Segments is { } segments)
            {
                foreach (var segment in segments)
                {
                    current = bounds.AddSegment(current, segment);
                }
            }
        }

        return bounds.ToRect();
    }

    /// <summary>Accumulates the bounds of both axes in transformed coordinates.</summary>
    private struct Accumulator
    {
        /// <summary>The number of points in a quadratic segment after its start point.</summary>
        private const int QuadraticPointCount = 2;

        /// <summary>The weight of the endpoint when elevating a quadratic to a cubic.</summary>
        private const double OneThird = 1.0 / CubicPointCount;

        /// <summary>The weight of the control point when elevating a quadratic to a cubic.</summary>
        private const double TwoThirds = 2.0 / CubicPointCount;

        /// <summary>The original affine transform, narrowed before it is applied.</summary>
        private readonly Matrix _matrix;

        /// <summary>The horizontal bounds.</summary>
        private AxisBounds _x = new();

        /// <summary>The vertical bounds.</summary>
        private AxisBounds _y = new();

        /// <summary>Initializes a new instance of the <see cref="Accumulator"/> struct.</summary>
        /// <param name="matrix">The geometry transform.</param>
        internal Accumulator(Matrix matrix) =>
            _matrix = new((float)matrix.M11, (float)matrix.M12, (float)matrix.M21, (float)matrix.M22, (float)matrix.OffsetX, (float)matrix.OffsetY);

        /// <summary>Gets the accumulated bounds with float corners and double dimensions.</summary>
        /// <returns>The path bounds.</returns>
        internal readonly Rect ToRect() =>
            _x.HasBounds && _y.HasBounds
                ? new(new Point(_x.Minimum, _y.Minimum), new Point(_x.Maximum, _y.Maximum))
                : Rect.Empty;

        /// <summary>Includes the endpoint of a line or the start point of a figure.</summary>
        /// <param name="point">The untransformed point.</param>
        /// <returns>The untransformed point for use as the next segment's start.</returns>
        internal Point AddLine(Point point)
        {
            var transformed = Transform(point);
            _x.Add(transformed.X);
            _y.Add(transformed.Y);
            return point;
        }

        /// <summary>Includes the bounds of a segment and advances the figure's current point.</summary>
        /// <param name="start">The untransformed start point.</param>
        /// <param name="segment">The path segment.</param>
        /// <returns>The untransformed end point.</returns>
        internal Point AddSegment(Point start, PathSegment segment)
        {
            switch (segment)
            {
                case LineSegment line:
                    return AddLine(line.Point);

                case BezierSegment cubic:
                    return AddCubic(start, cubic.Point1, cubic.Point2, cubic.Point3);

                case QuadraticBezierSegment quadratic:
                    return AddQuadratic(start, quadratic.Point1, quadratic.Point2);

                case ArcSegment arc:
                    return AddArc(start, arc);

                case PolyLineSegment { Points: { } points }:
                    return AddLines(start, points);

                case PolyBezierSegment { Points: { } points }:
                    return AddCubics(start, points);

                case PolyQuadraticBezierSegment { Points: { } points }:
                    return AddQuadratics(start, points);
            }

            return start;
        }

        /// <summary>Includes the endpoints of consecutive line segments.</summary>
        /// <param name="start">The initial point.</param>
        /// <param name="points">The line endpoints.</param>
        /// <returns>The final point.</returns>
        private Point AddLines(Point start, PointCollection points)
        {
            foreach (var point in points)
            {
                start = AddLine(point);
            }

            return start;
        }

        /// <summary>Includes complete groups of cubic control and endpoint values.</summary>
        /// <param name="start">The initial point.</param>
        /// <param name="points">The cubic segment points.</param>
        /// <returns>The final point of the last complete segment.</returns>
        private Point AddCubics(Point start, PointCollection points)
        {
            for (var index = 0; index + QuadraticPointCount < points.Count; index += CubicPointCount)
            {
                start = AddCubic(start, points[index], points[index + 1], points[index + QuadraticPointCount]);
            }

            return start;
        }

        /// <summary>Includes complete groups of quadratic control and endpoint values.</summary>
        /// <param name="start">The initial point.</param>
        /// <param name="points">The quadratic segment points.</param>
        /// <returns>The final point of the last complete segment.</returns>
        private Point AddQuadratics(Point start, PointCollection points)
        {
            for (var index = 0; index + 1 < points.Count; index += QuadraticPointCount)
            {
                start = AddQuadratic(start, points[index], points[index + 1]);
            }

            return start;
        }

        /// <summary>Includes the cubic pieces of an arc or its degenerate line endpoint.</summary>
        /// <param name="start">The untransformed start point.</param>
        /// <param name="arc">The source arc.</param>
        /// <returns>The untransformed end point.</returns>
        private Point AddArc(Point start, ArcSegment arc)
        {
            Span<Point> points = stackalloc Point[ArcBezierConversion.MaxPointCount];
            var count = ArcBezierConversion.GetBoundsPoints(arc, start, points);
            if (count == 0)
            {
                return AddLine(arc.Point);
            }

            for (var index = 0; index < count; index += CubicPointCount)
            {
                start = AddCubic(start, points[index], points[index + 1], points[index + QuadraticPointCount]);
            }

            return arc.Point;
        }

        /// <summary>Elevates a quadratic to a cubic in double precision before applying the native transform.</summary>
        /// <param name="start">The start point.</param>
        /// <param name="control">The quadratic control point.</param>
        /// <param name="end">The end point.</param>
        /// <returns>The untransformed end point.</returns>
        private Point AddQuadratic(Point start, Point control, Point end)
        {
            var controlX = TwoThirds * control.X;
            var controlY = TwoThirds * control.Y;
            Point first = new((OneThird * start.X) + controlX, (OneThird * start.Y) + controlY);
            Point second = new(controlX + (OneThird * end.X), controlY + (OneThird * end.Y));
            return AddCubic(start, first, second, end);
        }

        /// <summary>Includes the endpoint and the interior extrema of a cubic.</summary>
        /// <param name="start">The start point.</param>
        /// <param name="first">The first control point.</param>
        /// <param name="second">The second control point.</param>
        /// <param name="end">The end point.</param>
        /// <returns>The untransformed end point.</returns>
        private Point AddCubic(Point start, Point first, Point second, Point end)
        {
            var a = Transform(start);
            var b = Transform(first);
            var c = Transform(second);
            var d = Transform(end);
            _x.AddCubic(a.X, b.X, c.X, d.X);
            _y.AddCubic(a.Y, b.Y, c.Y, d.Y);
            return end;
        }

        /// <summary>Narrows a point and applies the float affine transform.</summary>
        /// <param name="point">The untransformed point.</param>
        /// <returns>The transformed point, widened for bounds calculations.</returns>
        private readonly Point Transform(Point point)
        {
            var x = (float)point.X;
            var y = (float)point.Y;
            return _matrix.IsIdentity
                ? new(x, y)
                : new(
                    ((float)_matrix.M11 * x) + ((float)_matrix.M21 * y) + (float)_matrix.OffsetX,
                    ((float)_matrix.M12 * x) + ((float)_matrix.M22 * y) + (float)_matrix.OffsetY);
        }
    }

    /// <summary>Tracks the bounds of one axis, retaining NaN values for invalid paths.</summary>
    private struct AxisBounds
    {
        /// <summary>WPF's relative zero threshold for derivatives near the endpoints.</summary>
        private const double RelativeZero = 1e-6;

        /// <summary>The minimum coordinate before narrowing.</summary>
        private double _min = double.PositiveInfinity;

        /// <summary>The maximum coordinate before narrowing.</summary>
        private double _max = double.NegativeInfinity;

        /// <summary>Initializes a new instance of the <see cref="AxisBounds"/> struct.</summary>
        public AxisBounds()
        {
        }

        /// <summary>Gets a value indicating whether the bounds are valid.</summary>
        internal readonly bool HasBounds => _min <= _max;

        /// <summary>Gets the narrowed minimum.</summary>
        internal readonly float Minimum => (float)_min;

        /// <summary>Gets the narrowed maximum.</summary>
        internal readonly float Maximum => (float)_max;

        /// <summary>Includes a coordinate.</summary>
        /// <param name="value">The coordinate.</param>
        internal void Add(double value)
        {
            if (double.IsNaN(value))
            {
                _min = value;
                _max = value;
            }
            else
            {
                if (value < _min)
                {
                    _min = value;
                }

                if (value > _max)
                {
                    _max = value;
                }
            }
        }

        /// <summary>Includes the endpoint and the extrema of the cubic coordinate.</summary>
        /// <param name="a">The start coordinate.</param>
        /// <param name="b">The first control coordinate.</param>
        /// <param name="c">The second control coordinate.</param>
        /// <param name="d">The end coordinate.</param>
        internal void AddCubic(double a, double b, double c, double d)
        {
            Add(d);
            if (double.IsNaN(b) || double.IsNaN(c))
            {
                Add(double.NaN);
                return;
            }

            if (ControlsWithinEndpoints(a, b, c, d))
            {
                return;
            }

            var first = b - a;
            var middle = c - b;
            var last = d - c;
            var fuzz = Math.Abs(middle) * RelativeZero;
            if (Math.Abs(first) < fuzz && Math.Abs(last) < fuzz)
            {
                return;
            }

            // Substituting s = t / (1 - t) or its reciprocal keeps the leading
            // coefficient as large as possible. Only positive roots map to (0, 1).
            var reciprocal = Math.Abs(first) > Math.Abs(last);
            var leading = reciprocal ? first : last;
            var constant = reciprocal ? last : first;
            var discriminant = (middle * middle) - (leading * constant);
            if (double.IsNaN(discriminant))
            {
                Add(double.NaN);
            }
            else if (discriminant > 0)
            {
                var root = Math.Sqrt(discriminant);
                AddAtRoot(a, b, c, d, (-middle - root) / leading, reciprocal);
                AddAtRoot(a, b, c, d, (-middle + root) / leading, reciprocal);
            }
        }

        /// <summary>Checks whether both control coordinates lie between the endpoints.</summary>
        /// <param name="a">The start coordinate.</param>
        /// <param name="b">The first control coordinate.</param>
        /// <param name="c">The second control coordinate.</param>
        /// <param name="d">The end coordinate.</param>
        /// <returns>Whether both control coordinates lie between the endpoints.</returns>
        private static bool ControlsWithinEndpoints(double a, double b, double c, double d) =>
            ((b - a) * (d - b) >= 0) && ((c - a) * (d - c) >= 0);

        /// <summary>Includes the cubic coordinate at a positive derivative root.</summary>
        /// <param name="a">The start coordinate.</param>
        /// <param name="b">The first control coordinate.</param>
        /// <param name="c">The second control coordinate.</param>
        /// <param name="d">The end coordinate.</param>
        /// <param name="root">The root in the substituted variable.</param>
        /// <param name="reciprocal">Whether the substitution used the reciprocal.</param>
        private void AddAtRoot(double a, double b, double c, double d, double root, bool reciprocal)
        {
            if (double.IsNaN(root))
            {
                Add(double.NaN);
            }
            else if (root > 0)
            {
                var parameter = reciprocal ? 1.0 / (1.0 + root) : root / (1.0 + root);
                var parameterSquared = parameter * parameter;
                var complement = 1.0 - parameter;
                var complementSquared = complement * complement;
                Add(
                    (a * complement * complementSquared)
                    + (CubicPointCount * b * parameter * complementSquared)
                    + (CubicPointCount * c * parameterSquared * complement)
                    + (d * parameter * parameterSquared));
            }
        }
    }
}
