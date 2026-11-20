// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Computes the geometry, hit tests, and point runs that the stroke types share.</summary>
internal static class StrokeAlgorithms
{
    /// <summary>The factor that turns a tip's full size into its radius.</summary>
    private const double HalfSize = 0.5;

    /// <summary>The offset from a segment start to the point after its end.</summary>
    private const int NextPointOffset = 2;

    /// <summary>The percentage that covers the whole of a stroke.</summary>
    private const int FullPercentage = 100;

    /// <summary>The factor that turns a tip's radius into its diameter.</summary>
    private const double RadiusToDiameter = 2;

    /// <summary>The factor that scales the pressure of a stylus point, which WPF maps from 0 to 1 onto 0.25 to 1.75.</summary>
    private const double PressureSlope = 1.5;

    /// <summary>The smallest scale that a pressure gives the tip, which WPF uses for a pressure of zero.</summary>
    private const double PressureOffset = 0.25;

    /// <summary>The fraction of a neighbouring point's span that a Bezier control point takes.</summary>
    private const double BezierSpan = 6;

    /// <summary>Gets the radius of a stroke's stylus tip, which is half its larger dimension.</summary>
    /// <param name="attributes">The drawing attributes of the stroke.</param>
    /// <returns>The radius.</returns>
    internal static double TipRadius(DrawingAttributes attributes) => Math.Max(attributes.Width, attributes.Height) * HalfSize;

    /// <summary>Gets the radius of a stylus shape, which is half its larger dimension.</summary>
    /// <param name="shape">The stylus shape.</param>
    /// <returns>The radius.</returns>
    internal static double ShapeRadius(StylusShape shape) => Math.Max(shape.Width, shape.Height) * HalfSize;

    /// <summary>Gets the points of a stylus point collection as positions.</summary>
    /// <param name="points">The stylus points.</param>
    /// <returns>The positions, in order.</returns>
    internal static Point[] Positions(IList<StylusPoint> points)
    {
        var positions = new Point[points.Count];
        for (var index = 0; index < positions.Length; index++)
        {
            positions[index] = new(points[index].X, points[index].Y);
        }

        return positions;
    }

    /// <summary>Gets the geometry that a stroke covers: an outline for each segment, and the tip at each point.</summary>
    /// <param name="points">The stylus points of the stroke.</param>
    /// <param name="attributes">The drawing attributes that give the tip its shape.</param>
    /// <returns>The geometry.</returns>
    internal static Geometry Geometry(IList<StylusPoint> points, DrawingAttributes attributes) => IncrementalGeometry(null, points, attributes);

    /// <summary>Gets the pressure scale of the tip at a stylus point, which is one when the attributes ignore pressure.</summary>
    /// <param name="point">The stylus point.</param>
    /// <param name="attributes">The drawing attributes of the stroke.</param>
    /// <returns>The scale of the tip.</returns>
    internal static double PressureScale(StylusPoint point, DrawingAttributes attributes) =>
        attributes.IgnorePressure ? 1 : (PressureSlope * point.PressureFactor) + PressureOffset;

    /// <summary>Gets the geometry that new points add to a stroke: the tip at each point and the outline of each segment, starting at the previous point.</summary>
    /// <param name="previous">The last point that was drawn before, or none when the stroke starts with the new points.</param>
    /// <param name="points">The new stylus points.</param>
    /// <param name="attributes">The drawing attributes that give the tip its shape; the pressure of the points scales the tip unless they ignore pressure.</param>
    /// <returns>The geometry.</returns>
    internal static GeometryGroup IncrementalGeometry(StylusPoint? previous, IList<StylusPoint> points, DrawingAttributes attributes)
    {
        var group = new GeometryGroup();
        var radius = TipRadius(attributes);
        var last = previous;
        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            var scale = PressureScale(point, attributes);
            if (last is { } from)
            {
                group.Children.Add(SegmentOutline(new(from.X, from.Y), new(point.X, point.Y), radius * PressureScale(from, attributes), radius * scale));
            }

            group.Children.Add(TipGeometry(new(point.X, point.Y), attributes, scale));
            last = point;
        }

        return group;
    }

    /// <summary>Gets the bounds that a stroke covers, which are the point bounds expanded by the tip.</summary>
    /// <param name="points">The stylus points of the stroke.</param>
    /// <param name="attributes">The drawing attributes that give the tip its size.</param>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when there are no points.</returns>
    internal static Rect Bounds(IList<StylusPoint> points, DrawingAttributes attributes)
    {
        if (points.Count == 0)
        {
            return Rect.Empty;
        }

        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var maxX = double.NegativeInfinity;
        var maxY = double.NegativeInfinity;
        foreach (var point in points)
        {
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
        }

        var radius = TipRadius(attributes);
        return new(minX - radius, minY - radius, maxX - minX + (RadiusToDiameter * radius), maxY - minY + (RadiusToDiameter * radius));
    }

    /// <summary>Reports whether a position is within a distance of a stroke's path, which is the stroke's segments.</summary>
    /// <param name="point">The position to test.</param>
    /// <param name="positions">The stroke's positions, in order.</param>
    /// <param name="distance">The distance to test against.</param>
    /// <returns>Whether the path is within the distance.</returns>
    internal static bool IsWithin(Point point, Point[] positions, double distance) => DistanceToPath(point, positions) <= distance;

    /// <summary>Gets the distance from a position to the nearest point of a path.</summary>
    /// <param name="point">The position.</param>
    /// <param name="path">The path, which is a polyline through its points.</param>
    /// <returns>The distance, or positive infinity when the path is empty.</returns>
    internal static double DistanceToPath(Point point, Point[] path)
    {
        if (path.Length == 0)
        {
            return double.PositiveInfinity;
        }

        if (path.Length == 1)
        {
            return Distance(point, path[0]);
        }

        var nearest = double.PositiveInfinity;
        for (var index = 0; index + 1 < path.Length; index++)
        {
            nearest = Math.Min(nearest, DistanceToSegment(point, path[index], path[index + 1]));
        }

        return nearest;
    }

    /// <summary>Reports whether a position lies inside a polygon, using the even-odd rule.</summary>
    /// <param name="polygon">The polygon's vertices, in order.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <returns>Whether the position is inside.</returns>
    internal static bool InsidePolygon(IList<Point> polygon, double x, double y)
    {
        var inside = false;
        var previous = polygon.Count - 1;
        for (var index = 0; index < polygon.Count; index++)
        {
            var a = polygon[index];
            var b = polygon[previous];
            if ((a.Y > y) != (b.Y > y) && x < ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }

            previous = index;
        }

        return inside;
    }

    /// <summary>Splits a stroke's points into runs of consecutive points that are kept.</summary>
    /// <param name="points">The stylus points of the stroke.</param>
    /// <param name="keep">Reports whether the point at an index is kept.</param>
    /// <returns>The runs, each with at least one point.</returns>
    internal static List<List<StylusPoint>> Runs(IList<StylusPoint> points, Func<int, bool> keep)
    {
        var runs = new List<List<StylusPoint>>();
        List<StylusPoint> current = null;
        for (var index = 0; index < points.Count; index++)
        {
            if (!keep(index))
            {
                current = null;
                continue;
            }

            if (current is null)
            {
                current = [];
                runs.Add(current);
            }

            current.Add(points[index]);
        }

        return runs;
    }

    /// <summary>Gets the Bezier control points that approximate a stroke's path through its points.</summary>
    /// <param name="positions">The stroke's positions, in order.</param>
    /// <returns>The control points: the first point, then two controls and an end point for each segment.</returns>
    internal static List<Point> BezierPoints(Point[] positions)
    {
        var result = new List<Point>();
        if (positions.Length == 0)
        {
            return result;
        }

        result.Add(positions[0]);
        for (var index = 0; index + 1 < positions.Length; index++)
        {
            var before = positions[Math.Max(index - 1, 0)];
            var start = positions[index];
            var end = positions[index + 1];
            var after = positions[Math.Min(index + NextPointOffset, positions.Length - 1)];
            result.Add(new(start.X + ((end.X - before.X) / BezierSpan), start.Y + ((end.Y - before.Y) / BezierSpan)));
            result.Add(new(end.X - ((after.X - start.X) / BezierSpan), end.Y - ((after.Y - start.Y) / BezierSpan)));
            result.Add(end);
        }

        return result;
    }

    /// <summary>Checks that a stroke has stylus points, and returns them.</summary>
    /// <param name="stylusPoints">The stylus points to check.</param>
    /// <returns>The stylus points.</returns>
    internal static StylusPointCollection RequireStylusPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (stylusPoints.Count == 0)
        {
            throw new ArgumentException("StylusPointCollection cannot be empty when attached to a Stroke.", nameof(stylusPoints));
        }

        return stylusPoints;
    }

    /// <summary>Checks that a percentage is from zero to 100.</summary>
    /// <param name="percentage">The percentage to check.</param>
    internal static void RequirePercentage(int percentage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percentage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percentage, FullPercentage);
    }

    /// <summary>Converts a lasso or path into positions.</summary>
    /// <param name="points">The vertices.</param>
    /// <returns>The positions, in order.</returns>
    internal static Point[] ToPositions(IEnumerable<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        return [.. points];
    }

    /// <summary>Converts a lasso into a polygon.</summary>
    /// <param name="points">The lasso vertices.</param>
    /// <returns>The polygon.</returns>
    internal static List<Point> ToPolygon(IEnumerable<Point> points) => new(ToPositions(points));

    /// <summary>Gets the distance between two positions.</summary>
    /// <param name="a">The first position.</param>
    /// <param name="b">The second position.</param>
    /// <returns>The distance.</returns>
    private static double Distance(Point a, Point b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    /// <summary>Gets the distance from a position to a line segment.</summary>
    /// <param name="point">The position.</param>
    /// <param name="start">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    /// <returns>The distance.</returns>
    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        if (lengthSquared == 0)
        {
            return Distance(point, start);
        }

        var t = Math.Clamp((((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared, 0, 1);
        return Distance(point, new(start.X + (t * dx), start.Y + (t * dy)));
    }

    /// <summary>Gets the outline of the area that a tip sweeps between two positions.</summary>
    /// <param name="start">The start position.</param>
    /// <param name="end">The end position.</param>
    /// <param name="startRadius">The radius of the tip at the start.</param>
    /// <param name="endRadius">The radius of the tip at the end.</param>
    /// <returns>The outline.</returns>
    private static PathGeometry SegmentOutline(Point start, Point end, double startRadius, double endRadius)
    {
        var length = Distance(start, end);
        var normalX = length == 0 ? 0 : -(end.Y - start.Y) / length;
        var normalY = length == 0 ? 1 : (end.X - start.X) / length;
        var figure = new PathFigure(
            new(start.X + (normalX * startRadius), start.Y + (normalY * startRadius)),
            [
                new LineSegment(new(end.X + (normalX * endRadius), end.Y + (normalY * endRadius)), true),
                new LineSegment(new(end.X - (normalX * endRadius), end.Y - (normalY * endRadius)), true),
                new LineSegment(new(start.X - (normalX * startRadius), start.Y - (normalY * startRadius)), true),
            ],
            true);
        return new([figure]);
    }

    /// <summary>Gets the geometry of a tip at a position.</summary>
    /// <param name="position">The position of the tip.</param>
    /// <param name="attributes">The drawing attributes that give the tip its shape.</param>
    /// <param name="scale">The pressure scale of the tip.</param>
    /// <returns>The geometry of the tip.</returns>
    private static Geometry TipGeometry(Point position, DrawingAttributes attributes, double scale)
    {
        var halfWidth = attributes.Width * HalfSize * scale;
        var halfHeight = attributes.Height * HalfSize * scale;
        return attributes.StylusTip == StylusTip.Rectangle
            ? new RectangleGeometry(new(position.X - halfWidth, position.Y - halfHeight, halfWidth * RadiusToDiameter, halfHeight * RadiusToDiameter))
            : new EllipseGeometry(position, halfWidth, halfHeight);
    }
}

#nullable restore annotations
