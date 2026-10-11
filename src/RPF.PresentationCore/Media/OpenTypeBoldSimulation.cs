// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Emboldens a glyph outline to match the 1/50 em widening of the advance of a bold-simulated face.</summary>
/// <remarks>
/// This is RPF's algorithm. Each vertex of the control polygon of every contour moves along the miter of its two edges, away from the ink
/// by half of 1/50 em (so that every stem grows by 1/50 em horizontally and vertically); a miter longer than four times that
/// distance is shortened. All points then move right by the same distance, so the left side bearing stays and the right edge
/// moves by 1/50 em, as the advance does. The side of the ink follows the orientation of the whole outline, so that counters shrink
/// while outer contours grow.
/// </remarks>
internal static class OpenTypeBoldSimulation
{
    /// <summary>The divisor of the em size that gives the growth of a stem and the widening of the advance.</summary>
    private const double StrengthDivisor = 50;

    /// <summary>The share of the growth of a stem that each of its sides moves.</summary>
    private const double SideFactor = 0.5;

    /// <summary>Emboldens an outline.</summary>
    /// <param name="outline">The unmodified outline, which is not changed.</param>
    /// <param name="size">The rendering size of one em.</param>
    /// <returns>The emboldened outline, or the unmodified outline when it has no figure or the size is not finite.</returns>
    internal static PathGeometry Apply(PathGeometry outline, double size)
    {
        if (!double.IsFinite(size) || outline.Figures is not { Count: > 0 } figures)
        {
            return outline;
        }

        var side = size / StrengthDivisor * SideFactor;
        var contours = new List<Contour>(figures.Count);
        var area = 0D;
        foreach (var figure in figures)
        {
            var contour = Contour.From(figure);
            contours.Add(contour);
            area += contour.GetSignedArea();
        }

        var result = new PathGeometry { FillRule = outline.FillRule };
        var direction = area < 0 ? -1D : 1D;
        foreach (var contour in contours)
        {
            result.Figures.Add(contour.Offset(direction * side, side));
        }

        return result;
    }

    /// <summary>The control polygon of one figure.</summary>
    private sealed class Contour
    {
        /// <summary>The smallest value of one plus the cosine of the turn at a vertex that the miter length is divided by.</summary>
        private const double MinimumMiterDenominator = 0.25;

        /// <summary>The number of points of a cubic segment.</summary>
        private const int CubicPoints = 3;

        /// <summary>The number of points of a quadratic segment.</summary>
        private const int QuadraticPoints = 2;

        /// <summary>The start point followed by the points of every segment.</summary>
        private readonly Point[] _points;

        /// <summary>The number of points of each segment.</summary>
        private readonly int[] _segmentSizes;

        /// <summary>Whether the figure is closed.</summary>
        private readonly bool _isClosed;

        /// <summary>Whether the figure is filled.</summary>
        private readonly bool _isFilled;

        /// <summary>Initializes a new instance of the <see cref="Contour"/> class.</summary>
        /// <param name="points">The start point followed by the segment points.</param>
        /// <param name="segmentSizes">The number of points of each segment.</param>
        /// <param name="isClosed">Whether the figure is closed.</param>
        /// <param name="isFilled">Whether the figure is filled.</param>
        private Contour(Point[] points, int[] segmentSizes, bool isClosed, bool isFilled)
        {
            _points = points;
            _segmentSizes = segmentSizes;
            _isClosed = isClosed;
            _isFilled = isFilled;
        }

        /// <summary>Reads the points of a figure.</summary>
        /// <param name="figure">The figure of lines and Bezier curves.</param>
        /// <returns>The control polygon.</returns>
        internal static Contour From(PathFigure figure)
        {
            var points = new List<Point> { figure.StartPoint };
            var sizes = new List<int>();
            foreach (var segment in figure.Segments)
            {
                AddSegment(points, sizes, segment);
            }

            return new([.. points], [.. sizes], figure.IsClosed, figure.IsFilled);
        }

        /// <summary>Gets the signed area of the control polygon.</summary>
        /// <returns>Twice the area, positive for one orientation and negative for the other.</returns>
        internal double GetSignedArea()
        {
            var area = 0D;
            for (var i = 0; i < _points.Length; i++)
            {
                var next = _points[(i + 1) % _points.Length];
                area += (_points[i].X * next.Y) - (next.X * _points[i].Y);
            }

            return area;
        }

        /// <summary>Moves every vertex away from the ink and to the right.</summary>
        /// <param name="distance">The signed distance each vertex moves along its miter.</param>
        /// <param name="translation">The distance every point moves to the right afterwards.</param>
        /// <returns>The new figure.</returns>
        internal PathFigure Offset(double distance, double translation)
        {
            var count = _points.Length;
            var distinct = _isClosed && count > 1 && _points[^1] == _points[0] ? count - 1 : count;
            var moved = new Point[count];
            for (var i = 0; i < count; i++)
            {
                var vertex = i % distinct;
                var shift = distinct < QuadraticPoints ? default : GetShift(vertex, distinct, distance);
                moved[i] = new(_points[i].X + shift.X + translation, _points[i].Y + shift.Y);
            }

            return Build(moved);
        }

        /// <summary>Adds the points of one segment of a figure.</summary>
        /// <param name="points">The points collected so far.</param>
        /// <param name="sizes">The segment sizes collected so far.</param>
        /// <param name="segment">The segment; an arc stands for a line to its end point, as it has no control polygon.</param>
        private static void AddSegment(List<Point> points, List<int> sizes, PathSegment segment)
        {
            if (segment is PolyLineSegment polyLine)
            {
                AddEach(points, sizes, 1, polyLine.Points);
            }
            else if (segment is PolyQuadraticBezierSegment polyQuadratic)
            {
                AddEach(points, sizes, QuadraticPoints, polyQuadratic.Points);
            }
            else if (segment is PolyBezierSegment polyBezier)
            {
                AddEach(points, sizes, CubicPoints, polyBezier.Points);
            }
            else if (segment is QuadraticBezierSegment quadratic)
            {
                Add(points, sizes, QuadraticPoints, quadratic.Point1, quadratic.Point2);
            }
            else if (segment is BezierSegment bezier)
            {
                Add(points, sizes, CubicPoints, bezier.Point1, bezier.Point2, bezier.Point3);
            }
            else if (segment is LineSegment line)
            {
                Add(points, sizes, 1, line.Point);
            }
            else if (segment is ArcSegment arc)
            {
                Add(points, sizes, 1, arc.Point);
            }
        }

        /// <summary>Adds one segment.</summary>
        /// <param name="points">The points collected so far.</param>
        /// <param name="sizes">The segment sizes collected so far.</param>
        /// <param name="size">The number of points of the segment.</param>
        /// <param name="added">The points of the segment.</param>
        private static void Add(List<Point> points, List<int> sizes, int size, params Point[] added)
        {
            points.AddRange(added);
            sizes.Add(size);
        }

        /// <summary>Adds the segments of a polyline or poly-Bezier segment.</summary>
        /// <param name="points">The points collected so far.</param>
        /// <param name="sizes">The segment sizes collected so far.</param>
        /// <param name="size">The number of points of each segment.</param>
        /// <param name="added">The points of all segments.</param>
        private static void AddEach(List<Point> points, List<int> sizes, int size, PointCollection added)
        {
            for (var i = 0; i + size <= added.Count; i += size)
            {
                points.Add(added[i]);
                for (var j = 1; j < size; j++)
                {
                    points.Add(added[i + j]);
                }

                sizes.Add(size);
            }
        }

        /// <summary>Gets the unit normal on the right of a direction.</summary>
        /// <param name="from">The start of the edge.</param>
        /// <param name="to">The end of the edge.</param>
        /// <returns>The normal, or zero for an edge without length.</returns>
        private static Vector GetNormal(Point from, Point to)
        {
            var edge = to - from;
            var length = edge.Length;
            return length == 0 ? default : new Vector(edge.Y / length, -edge.X / length);
        }

        /// <summary>Computes the shift of one vertex along its miter.</summary>
        /// <param name="vertex">The vertex index.</param>
        /// <param name="distinct">The number of distinct vertices of the closed polygon.</param>
        /// <param name="distance">The signed distance along an edge normal.</param>
        /// <returns>The shift.</returns>
        private Vector GetShift(int vertex, int distinct, double distance)
        {
            var here = _points[vertex];
            var previous = GetNeighbor(vertex, distinct, -1);
            var next = GetNeighbor(vertex, distinct, 1);
            var incoming = GetNormal(previous, here);
            var outgoing = GetNormal(here, next);
            if (incoming == default && outgoing == default)
            {
                return default;
            }

            var denominator = Math.Max(1 + Vector.Multiply(incoming, outgoing), MinimumMiterDenominator);
            return (incoming + outgoing) * (distance / denominator);
        }

        /// <summary>Finds the nearest vertex in a direction that differs from a vertex.</summary>
        /// <param name="vertex">The vertex index.</param>
        /// <param name="distinct">The number of distinct vertices of the closed polygon.</param>
        /// <param name="step">The direction, minus one or one.</param>
        /// <returns>The point of the neighbor, or the vertex itself when all vertices coincide.</returns>
        private Point GetNeighbor(int vertex, int distinct, int step)
        {
            var here = _points[vertex];
            for (var i = 1; i < distinct; i++)
            {
                var candidate = _points[(((vertex + (step * i)) % distinct) + distinct) % distinct];
                if (candidate != here)
                {
                    return candidate;
                }
            }

            return here;
        }

        /// <summary>Builds a figure from the moved points.</summary>
        /// <param name="moved">The moved points in the order of the original.</param>
        /// <returns>The figure.</returns>
        private PathFigure Build(Point[] moved)
        {
            var figure = new PathFigure { StartPoint = moved[0], IsClosed = _isClosed, IsFilled = _isFilled };
            var index = 1;
            foreach (var size in _segmentSizes)
            {
                figure.Segments.Add(size switch
                {
                    CubicPoints => new BezierSegment(moved[index], moved[index + 1], moved[index + QuadraticPoints], true),
                    QuadraticPoints => new QuadraticBezierSegment(moved[index], moved[index + 1], true),
                    _ => new LineSegment(moved[index], true),
                });
                index += size;
            }

            return figure;
        }
    }
}
