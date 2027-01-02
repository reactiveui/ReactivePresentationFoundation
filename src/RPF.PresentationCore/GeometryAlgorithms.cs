// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using Clipper2Lib;
using ClipFillRule = Clipper2Lib.FillRule;

namespace System.Windows.Media;

/// <summary>Managed curve subdivision and filled-region operations.</summary>
internal static class GeometryAlgorithms
{
    /// <summary>The minimum absolute subdivision tolerance.</summary>
    private const double MinimumTolerance = 0.000001;

    /// <summary>WPF's minimum subdivision tolerance as a fraction of the path extent.</summary>
    private const double MinimumRelativeTolerance = 1e-12;

    /// <summary>The tolerance used for point-on-edge cross products.</summary>
    private const double BoundaryEpsilon = 1e-10;

    /// <summary>The number of radii spanning a diameter.</summary>
    private const int DiameterScale = 2;

    /// <summary>The number of points in each cubic control group.</summary>
    private const int CubicPointCount = 3;

    /// <summary>The minimum number of segments approximating an ellipse.</summary>
    private const int MinimumEllipseSegments = 8;

    /// <summary>The maximum number of subdivisions per curve.</summary>
    private const int MaximumCurveSegments = 65_536;

    /// <summary>The number of quadrants spanning an ellipse.</summary>
    private const int QuadrantCount = 4;

    /// <summary>The depth corresponding to WPF's minimum cubic flattening step of 1/1024.</summary>
    private const int MaximumSubdivisionDepth = 10;

    /// <summary>The midpoint interpolation fraction.</summary>
    private const double Half = 0.5;

    /// <summary>The cubic degree-elevation numerator.</summary>
    private const double CubicNumerator = 2.0;

    /// <summary>The number of degrees in a half turn.</summary>
    private const int HalfTurnDegrees = 180;

    /// <summary>The decimal precision used by polygon operations.</summary>
    private const int Precision = 6;

    /// <summary>Converts a geometry into transformed line figures.</summary>
    /// <param name="geometry">The source geometry.</param>
    /// <param name="tolerance">The approximation tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The line path.</returns>
    internal static PathGeometry Flatten(Geometry geometry, double tolerance, ToleranceType type)
    {
        var error = double.IsFinite(tolerance) && tolerance > 0 ? tolerance : Geometry.StandardFlatteningTolerance;
        return type == ToleranceType.Relative
            ? FlattenRelative(geometry, error)
            : FlattenCore(geometry, Math.Max(error, MinimumTolerance));
    }

    /// <summary>Computes the bounds of a line path without recursion.</summary>
    /// <param name="path">The flattened path.</param>
    /// <returns>The bounds.</returns>
    internal static Rect Bounds(PathGeometry path)
    {
        var bounds = Rect.Empty;
        foreach (var figure in path.Figures)
        {
            bounds.Union(figure.StartPoint);
            foreach (var segment in figure.Segments)
            {
                if (segment is LineSegment line)
                {
                    bounds.Union(line.Point);
                }
            }
        }

        return bounds;
    }

    /// <summary>Combines two independently normalized fill regions.</summary>
    /// <param name="first">The first region.</param>
    /// <param name="second">The second region.</param>
    /// <param name="mode">The operation.</param>
    /// <param name="tolerance">The curve tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The combined path.</returns>
    internal static PathGeometry Combine(Geometry first, Geometry second, GeometryCombineMode mode, double tolerance, ToleranceType type)
    {
        var operation = mode switch
        {
            GeometryCombineMode.Union => ClipType.Union,
            GeometryCombineMode.Intersect => ClipType.Intersection,
            GeometryCombineMode.Xor => ClipType.Xor,
            GeometryCombineMode.Exclude => ClipType.Difference,
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        var left = Normalize(Flatten(first, tolerance, type));
        var right = Normalize(Flatten(second, tolerance, type));
        return FromPolygons(Clipper.BooleanOp(operation, left, right, ClipFillRule.NonZero, Precision));
    }

    /// <summary>Normalizes self intersections and removes interior boundaries.</summary>
    /// <param name="path">The flattened input.</param>
    /// <returns>The outline.</returns>
    internal static PathGeometry Outline(PathGeometry path) => FromPolygons(Normalize(path));

    /// <summary>Computes the signed-contour fill area.</summary>
    /// <param name="path">The flattened path.</param>
    /// <returns>The nonnegative area.</returns>
    internal static double Area(PathGeometry path) => Math.Abs(Clipper.Area(Normalize(path)));

    /// <summary>Tests a point using winding counts and inclusive boundaries.</summary>
    /// <param name="path">The flattened path.</param>
    /// <param name="point">The tested point.</param>
    /// <returns>Whether the point lies in the fill.</returns>
    internal static bool Contains(PathGeometry path, Point point)
    {
        var winding = 0;
        foreach (var polygon in ToPolygons(path))
        {
            winding += GetWinding(polygon, point, out var boundary);
            if (boundary)
            {
                return true;
            }
        }

        return path.FillRule == FillRule.Nonzero ? winding != 0 : (winding & 1) != 0;
    }

    /// <summary>Tests a point against an untransformed rectangle without rounded corners exactly as <see cref="Contains"/> tests its flattened contour, without flattening it.</summary>
    /// <param name="geometry">The rectangle.</param>
    /// <param name="point">The tested point.</param>
    /// <param name="contains">Receives whether the fill contains the point.</param>
    /// <returns>Whether the rectangle has no rounded corners and no transform, so that <paramref name="contains"/> is set.</returns>
    /// <remarks>
    /// The flattened contour of such a rectangle repeats its four corners, which adds edges of no length that change neither the winding nor
    /// the boundary, since a point on a corner lies on the edges that meet there; a contour with a corner that is not finite is dropped.
    /// </remarks>
    internal static bool TryContainsSharpRectangle(RectangleGeometry geometry, Point point, out bool contains)
    {
        contains = false;
        if (geometry.RadiusX != 0 || geometry.RadiusY != 0 || geometry.Transform?.Value.IsIdentity == false)
        {
            return false;
        }

        var rect = geometry.Rect;
        contains = HasFiniteCorners(rect) && ContainsSharpRectangle(rect, point);
        return true;
    }

    /// <summary>Classifies fill intersection by polygon differences.</summary>
    /// <param name="first">The containing candidate.</param>
    /// <param name="second">The tested region.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The intersection detail.</returns>
    internal static IntersectionDetail Detail(Geometry first, Geometry second, double tolerance, ToleranceType type)
    {
        ArgumentNullException.ThrowIfNull(second);
        if (TryGetRectangle(first, out var target) && TryGetRectangle(second, out var query))
        {
            return RectangleDetail(target, query);
        }

        var left = Normalize(Flatten(first, tolerance, type));
        var right = Normalize(Flatten(second, tolerance, type));
        if (Clipper.Intersect(left, right, ClipFillRule.NonZero, Precision).Count == 0)
        {
            return IntersectionDetail.Empty;
        }

        if (Clipper.Difference(right, left, ClipFillRule.NonZero, Precision).Count == 0)
        {
            return IntersectionDetail.FullyContains;
        }

        return Clipper.Difference(left, right, ClipFillRule.NonZero, Precision).Count == 0 ? IntersectionDetail.FullyInside : IntersectionDetail.Intersects;
    }

    /// <summary>Recognizes a sharp rectangle or the equivalent path produced by rectangle conversion.</summary>
    /// <param name="geometry">The fill to inspect.</param>
    /// <param name="rect">The local rectangle.</param>
    /// <returns>Whether the fill is a finite, positive rectangle.</returns>
    internal static bool TryGetRectangle(Geometry geometry, out Rect rect)
    {
        rect = Rect.Empty;
        if (geometry is RectangleGeometry rectangle && !rectangle.MayHaveCurves())
        {
            rect = rectangle.Rect;
        }
        else if (geometry is PathGeometry { Figures: [{ IsClosed: true, IsFilled: true, StartPoint: var start,
            Segments: [PolyLineSegment { Points: [var topRight, var end, var bottomLeft] }] }] } &&
            topRight == new Point(end.X, start.Y) && bottomLeft == new Point(start.X, end.Y))
        {
            rect = new(start, end);
        }

        return IsFiniteRectangle(rect) &&
            geometry.Transform is null or MatrixTransform { Matrix.IsIdentity: true };
    }

    /// <summary>Checks that both fill dimensions are positive and the far edges are finite.</summary>
    /// <param name="rect">The candidate fill.</param>
    /// <returns>Whether the rectangle supports direct classification.</returns>
    internal static bool IsFiniteRectangle(Rect rect) =>
        rect.Width > 0 && rect.Height > 0 && HasFiniteCorners(rect);

    /// <summary>Classifies rectangle edges before polygon clipping can discard a zero-area contact.</summary>
    /// <param name="target">The filled target.</param>
    /// <param name="query">The query rectangle.</param>
    /// <returns>The relation of the query to the target.</returns>
    internal static IntersectionDetail RectangleDetail(Rect target, Rect query)
    {
        if (!target.IntersectsWith(query))
        {
            return IntersectionDetail.Empty;
        }

        if (target.Right <= query.Left || query.Right <= target.Left)
        {
            return target.Right <= query.Left
                ? EdgeDetail(target.Bottom, query.Top, query.Bottom)
                : EdgeDetail(query.Bottom, target.Top, target.Bottom);
        }

        if (target.Bottom <= query.Top || query.Bottom <= target.Top)
        {
            return target.Bottom <= query.Top
                ? EdgeDetail(target.Right, query.Left, query.Right)
                : EdgeDetail(query.Right, target.Left, target.Right);
        }

        if (target.Contains(query))
        {
            return IntersectionDetail.FullyContains;
        }

        return query.Contains(target) ? IntersectionDetail.FullyInside : IntersectionDetail.Intersects;
    }

    /// <summary>Turns the stroked runs into filled outlines with the caps, joins, miter limit and dashes of the pen.</summary>
    /// <param name="path">The flattened path.</param>
    /// <param name="pen">The stroke pen.</param>
    /// <returns>The filled stroke outline.</returns>
    internal static PathGeometry Widen(PathGeometry path, Pen pen) =>
        pen is null || !double.IsFinite(pen.Thickness) || pen.Thickness == 0
            ? new()
            : FromPolygons(Clipper.BooleanOp(ClipType.Union, StrokeWidener.Build(path, pen), null, ClipFillRule.NonZero, Precision));

    /// <summary>Locates a point along a flattened path.</summary>
    /// <param name="path">The source path.</param>
    /// <param name="progress">The clamped path fraction.</param>
    /// <param name="point">The resulting point.</param>
    /// <param name="tangent">The unit tangent.</param>
    internal static void GetPointAtFractionLength(PathGeometry path, double progress, out Point point, out Point tangent)
    {
        var lines = new List<(Point Start, Point End, double Length)>();
        var total = 0.0;
        foreach (var figure in Flatten(path, Geometry.StandardFlatteningTolerance, ToleranceType.Absolute).Figures)
        {
            var current = figure.StartPoint;
            foreach (var segment in figure.Segments)
            {
                var end = ((LineSegment)segment).Point;
                AddLine(current, end);
                current = end;
            }

            if (figure.IsClosed)
            {
                AddLine(current, figure.StartPoint);
            }
        }

        point = default;
        tangent = default;
        var remaining = Math.Clamp(progress, 0, 1) * total;
        foreach (var line in lines)
        {
            point = line.End;
            tangent = new((line.End.X - line.Start.X) / line.Length, (line.End.Y - line.Start.Y) / line.Length);
            if (remaining <= line.Length)
            {
                point = Lerp(line.Start, line.End, remaining / line.Length);
                return;
            }

            remaining -= line.Length;
        }

        void AddLine(Point start, Point end)
        {
            var length = Distance(start, end);
            if (length <= 0)
            {
                return;
            }

            lines.Add((start, end, length));
            total += length;
        }
    }

    /// <summary>Formats path commands without approximating curves.</summary>
    /// <param name="path">The path.</param>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The path markup.</returns>
    internal static string Format(PathGeometry path, string? format, IFormatProvider? provider)
    {
        var text = new StringBuilder(path.FillRule == FillRule.Nonzero ? "F1" : string.Empty);
        if (path.Figures is not null)
        {
            foreach (var figure in path.Figures)
            {
                _ = text.Append(figure.ConvertToString(format, provider));
            }
        }

        return text.ToString();
    }

    /// <summary>For adjoining fills the shared edge must reach the lower-right vertex from its interior.</summary>
    /// <param name="end">The far endpoint on the left or upper rectangle.</param>
    /// <param name="near">The start of the opposing edge.</param>
    /// <param name="far">The end of the opposing edge.</param>
    /// <returns>The observed WPF edge relation, excluding corner-only contact.</returns>
    private static IntersectionDetail EdgeDetail(double end, double near, double far) =>
        near < end && end <= far ? IntersectionDetail.Intersects : IntersectionDetail.Empty;

    /// <summary>Computes the winding contribution of one polygon.</summary>
    /// <param name="polygon">The closed contour.</param>
    /// <param name="point">The query point.</param>
    /// <param name="boundary">Whether the point lies on an edge.</param>
    /// <returns>The signed winding count.</returns>
    private static int GetWinding(PathD polygon, Point point, out bool boundary)
    {
        boundary = false;
        var winding = 0;
        for (var i = 0; i < polygon.Count; i++)
        {
            if (AddEdgeWinding(polygon[i], polygon[(i + 1) % polygon.Count], point, ref winding))
            {
                boundary = true;
                return 0;
            }
        }

        return winding;
    }

    /// <summary>Checks that a rectangle is not empty and that its corners are finite, as a flattened contour that is not dropped is.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>Whether the rectangle has a contour.</returns>
    private static bool HasFiniteCorners(Rect rect) =>
        !rect.IsEmpty && double.IsFinite(rect.Left) && double.IsFinite(rect.Top) && double.IsFinite(rect.Right) && double.IsFinite(rect.Bottom);

    /// <summary>Tests a point against the four edges of a rectangle's contour, in the order of its flattened contour.</summary>
    /// <param name="rect">The rectangle, with finite corners.</param>
    /// <param name="point">The tested point.</param>
    /// <returns>Whether the point is on an edge or inside under the even-odd rule of the flattened rectangle.</returns>
    private static bool ContainsSharpRectangle(Rect rect, Point point)
    {
        var winding = 0;
        return AddEdgeWinding(new(rect.Left, rect.Top), new(rect.Right, rect.Top), point, ref winding) ||
            AddEdgeWinding(new(rect.Right, rect.Top), new(rect.Right, rect.Bottom), point, ref winding) ||
            AddEdgeWinding(new(rect.Right, rect.Bottom), new(rect.Left, rect.Bottom), point, ref winding) ||
            AddEdgeWinding(new(rect.Left, rect.Bottom), new(rect.Left, rect.Top), point, ref winding) ||
            (winding & 1) != 0;
    }

    /// <summary>Adds the winding of one contour edge around a point, unless the point lies on the edge.</summary>
    /// <param name="a">The first endpoint.</param>
    /// <param name="b">The second endpoint.</param>
    /// <param name="point">The query point.</param>
    /// <param name="winding">The winding count to update.</param>
    /// <returns>Whether the point lies on the edge.</returns>
    private static bool AddEdgeWinding(PointD a, PointD b, Point point, ref int winding)
    {
        var cross = ((b.x - a.x) * (point.Y - a.y)) - ((point.X - a.x) * (b.y - a.y));
        if (IsOnEdge(a, b, point, cross))
        {
            return true;
        }

        if (a.y <= point.Y && b.y > point.Y && cross > 0)
        {
            winding++;
        }
        else if (a.y > point.Y && b.y <= point.Y && cross < 0)
        {
            winding--;
        }

        return false;
    }

    /// <summary>Tests the boundary of one finite line segment.</summary>
    /// <param name="a">The first endpoint.</param>
    /// <param name="b">The second endpoint.</param>
    /// <param name="point">The query point.</param>
    /// <param name="cross">The signed cross product.</param>
    /// <returns>Whether the point lies on the segment.</returns>
    private static bool IsOnEdge(PointD a, PointD b, Point point, double cross) =>
        Math.Abs(cross) < BoundaryEpsilon && point.X >= Math.Min(a.x, b.x) && point.X <= Math.Max(a.x, b.x) &&
        point.Y >= Math.Min(a.y, b.y) && point.Y <= Math.Max(a.y, b.y);

    /// <summary>Flattens a geometry using a fraction of its extent as the tolerance.</summary>
    /// <param name="geometry">The source geometry.</param>
    /// <param name="tolerance">The fraction of the extent.</param>
    /// <returns>The line path.</returns>
    private static PathGeometry FlattenRelative(Geometry geometry, double tolerance)
    {
        if (geometry is PathGeometry path)
        {
            return FlattenRelativePath(path, path, tolerance);
        }

        if (geometry is StreamGeometry stream)
        {
            return FlattenRelativePath(stream, stream.GetPathGeometry(), tolerance);
        }

        // Some geometry bounds depend on flattening.
        var coarse = FlattenCore(geometry, Geometry.StandardFlatteningTolerance);
        var bounds = Bounds(coarse);
        var extent = bounds.IsEmpty ? 1 : Math.Max(bounds.Width, bounds.Height);
        return FlattenCore(geometry, Math.Max(tolerance * extent, MinimumTolerance));
    }

    /// <summary>Measures a path's relative tolerance in the coordinate space of its subdivision.</summary>
    /// <param name="geometry">The path or stream geometry.</param>
    /// <param name="path">The path data.</param>
    /// <param name="tolerance">The fraction of the extent.</param>
    /// <returns>The transformed line path.</returns>
    private static PathGeometry FlattenRelativePath(Geometry geometry, PathGeometry path, double tolerance)
    {
        var matrix = geometry.Transform?.Value ?? Matrix.Identity;
        if (matrix.IsIdentity)
        {
            return FlattenCore(geometry, tolerance, relativePath: true);
        }

        if (HasInvalidFlatteningBounds(geometry.Bounds))
        {
            return new();
        }

        if (geometry is StreamGeometry)
        {
            matrix = (path.Transform?.Value ?? Matrix.Identity) * matrix;
        }

        var transformed = new PathGeometry { FillRule = path.FillRule, Figures = GeometryFigureCollection.CollectForFlattening(path, matrix) };
        return FlattenPath(transformed, tolerance, relative: true);
    }

    /// <summary>Flattens concrete geometry data and applies its own transform.</summary>
    /// <param name="geometry">The source geometry.</param>
    /// <param name="error">The curve approximation tolerance.</param>
    /// <param name="relativePath">Whether a path should scale the tolerance by its extent.</param>
    /// <returns>The transformed line path.</returns>
    private static PathGeometry FlattenCore(Geometry geometry, double error, bool relativePath = false)
    {
        var result = geometry switch
        {
            PathGeometry path => FlattenPath(path, error, relativePath),
            StreamGeometry stream when stream.Transform?.Value.IsIdentity == false && HasInvalidFlatteningBounds(stream.Bounds) => new PathGeometry(),
            StreamGeometry stream => FlattenCore(stream.GetPathGeometry(), error, relativePath),
            LineGeometry line => new PathGeometry([new PathFigure(line.StartPoint, [new LineSegment(line.EndPoint, true)], false) { IsFilled = false }]),
            RectangleGeometry rectangle => FlattenRectangle(rectangle, error),
            EllipseGeometry ellipse => new PathGeometry([Ellipse(ellipse, error)]),
            GeometryGroup group => FlattenGroup(group, error),
            CombinedGeometry combined => FlattenCombined(combined, error),
            _ => new PathGeometry(),
        };
        ApplyTransform(result, geometry.Transform);
        return result;
    }

    /// <summary>Flattens a path's individual figures.</summary>
    /// <param name="path">The source path.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <param name="relative">Whether to scale the tolerance by the path extent.</param>
    /// <returns>The path in local coordinates.</returns>
    private static PathGeometry FlattenPath(PathGeometry path, double error, bool relative)
    {
        // Subdivision precedes ApplyTransform, so derive its tolerance from the local extent.
        var localBounds = PathGeometryBounds.Calculate(path.Figures, Matrix.Identity);
        if (HasInvalidFlatteningBounds(localBounds)
            || (path.Transform?.Value.IsIdentity == false && HasInvalidFlatteningBounds(path.Bounds)))
        {
            return new();
        }

        var extent = Math.Max(localBounds.Width, localBounds.Height);
        error = relative
            ? Math.Max(Math.Max(error, MinimumRelativeTolerance) * extent, MinimumTolerance)
            : Math.Max(error, extent * MinimumRelativeTolerance);

        var result = new PathGeometry { FillRule = path.FillRule };
        foreach (var figure in path.Figures)
        {
            result.Figures.Add(FlattenFigure(figure, error));
        }

        return result;
    }

    /// <summary>Checks for empty or undefined bounds before flattening a path.</summary>
    /// <param name="bounds">The path bounds.</param>
    /// <returns>Whether the bounds prevent flattening.</returns>
    private static bool HasInvalidFlatteningBounds(Rect bounds) =>
        bounds.IsEmpty || double.IsNaN(bounds.Width) || double.IsNaN(bounds.Height);

    /// <summary>Flattens a rectangle, preserving empty-rectangle semantics.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <returns>The line contours.</returns>
    private static PathGeometry FlattenRectangle(RectangleGeometry rectangle, double error) =>
        rectangle.Rect.IsEmpty ? new PathGeometry() : new PathGeometry([Rectangle(rectangle, error)]);

    /// <summary>Combines transformed child contours under a group's fill rule.</summary>
    /// <param name="group">The source group.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <returns>The grouped contours.</returns>
    private static PathGeometry FlattenGroup(GeometryGroup group, double error)
    {
        var result = new PathGeometry { FillRule = group.FillRule };
        if (group.Children is null)
        {
            return result;
        }

        foreach (var child in group.Children)
        {
            foreach (var figure in FlattenCore(child, error).Figures)
            {
                result.Figures.Add(figure);
            }
        }

        return result;
    }

    /// <summary>Resolves the filled Boolean combination of two child geometries.</summary>
    /// <param name="combined">The Boolean geometry.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <returns>The resulting line contours.</returns>
    private static PathGeometry FlattenCombined(CombinedGeometry combined, double error) =>
        Combine(combined.Geometry1 ?? Geometry.Empty, combined.Geometry2 ?? Geometry.Empty, combined.GeometryCombineMode, error, ToleranceType.Absolute);

    /// <summary>Applies an affine transform to line contours.</summary>
    /// <param name="path">The line path.</param>
    /// <param name="transform">The optional transform.</param>
    private static void ApplyTransform(PathGeometry path, Transform? transform)
    {
        var matrix = transform?.Value ?? Matrix.Identity;
        if (matrix.IsIdentity)
        {
            return;
        }

        foreach (var figure in path.Figures)
        {
            figure.StartPoint = matrix.Transform(figure.StartPoint);
            foreach (var segment in figure.Segments)
            {
                var line = (LineSegment)segment;
                line.Point = matrix.Transform(line.Point);
            }
        }
    }

    /// <summary>Subdivides a connected figure while retaining stroke flags.</summary>
    /// <param name="source">The connected figure.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <returns>The flattened figure.</returns>
    private static PathFigure FlattenFigure(PathFigure source, double error)
    {
        var result = new PathFigure { StartPoint = source.StartPoint, IsClosed = source.IsClosed, IsFilled = source.IsFilled };
        var current = source.StartPoint;
        if (source.Segments is null)
        {
            return result;
        }

        foreach (var segment in source.Segments)
        {
            foreach (var point in FlattenSegment(current, segment, error))
            {
                result.Segments.Add(new LineSegment(point, segment.IsStroked) { IsSmoothJoin = segment.IsSmoothJoin });
                current = point;
            }
        }

        return result;
    }

    /// <summary>Subdivides one segment into its ordered endpoints.</summary>
    /// <param name="start">The previous endpoint.</param>
    /// <param name="segment">The segment.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <returns>The subdivision endpoints.</returns>
    private static List<Point> FlattenSegment(Point start, PathSegment segment, double error)
    {
        var points = new List<Point>();
        if (segment is LineSegment line)
        {
            points.Add(line.Point);
        }
        else if (segment is PolyLineSegment poly)
        {
            points.AddRange(poly.Points);
        }
        else if (segment is BezierSegment cubic)
        {
            Cubic(start, cubic.Point1, cubic.Point2, cubic.Point3, error, points, 0);
        }
        else if (segment is QuadraticBezierSegment quadratic)
        {
            Quadratic(start, quadratic.Point1, quadratic.Point2, error, points);
        }
        else if (segment is ArcSegment arc)
        {
            Arc(start, arc, error, points);
        }
        else
        {
            FlattenPolyCurve(start, segment, error, points);
        }

        return points;
    }

    /// <summary>Subdivides repeated cubic or quadratic control-point groups.</summary>
    /// <param name="current">The previous endpoint.</param>
    /// <param name="segment">The poly-curve segment.</param>
    /// <param name="error">The curve tolerance.</param>
    /// <param name="points">The destination endpoints.</param>
    private static void FlattenPolyCurve(Point current, PathSegment segment, double error, List<Point> points)
    {
        if (segment is PolyBezierSegment cubic)
        {
            for (var i = 0; i + DiameterScale < cubic.Points.Count; i += CubicPointCount)
            {
                Cubic(current, cubic.Points[i], cubic.Points[i + 1], cubic.Points[i + DiameterScale], error, points, 0);
                current = cubic.Points[i + DiameterScale];
            }
        }
        else if (segment is PolyQuadraticBezierSegment quadratic)
        {
            for (var i = 0; i + 1 < quadratic.Points.Count; i += DiameterScale)
            {
                Quadratic(current, quadratic.Points[i], quadratic.Points[i + 1], error, points);
                current = quadratic.Points[i + 1];
            }
        }
    }

    /// <summary>Creates a rounded rectangle contour.</summary>
    /// <param name="geometry">The geometry input.</param>
    /// <param name="error">The error input.</param>
    /// <returns>The computed geometry result.</returns>
    private static PathFigure Rectangle(RectangleGeometry geometry, double error)
    {
        var rect = geometry.Rect;
        var rx = Math.Min(Math.Abs(geometry.RadiusX), rect.Width / DiameterScale);
        var ry = Math.Min(Math.Abs(geometry.RadiusY), rect.Height / DiameterScale);
        var figure = new PathFigure { StartPoint = new(rect.Left + rx, rect.Top), IsClosed = true };
        figure.Segments.Add(new LineSegment(new(rect.Right - rx, rect.Top), true));
        figure.Segments.Add(new ArcSegment(new(rect.Right, rect.Top + ry), new(rx, ry), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new(rect.Right, rect.Bottom - ry), true));
        figure.Segments.Add(new ArcSegment(new(rect.Right - rx, rect.Bottom), new(rx, ry), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new(rect.Left + rx, rect.Bottom), true));
        figure.Segments.Add(new ArcSegment(new(rect.Left, rect.Bottom - ry), new(rx, ry), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new(rect.Left, rect.Top + ry), true));
        figure.Segments.Add(new ArcSegment(figure.StartPoint, new(rx, ry), 0, false, SweepDirection.Clockwise, true));
        return FlattenFigure(figure, error);
    }

    /// <summary>Creates an ellipse contour.</summary>
    /// <param name="geometry">The geometry input.</param>
    /// <param name="error">The error input.</param>
    /// <returns>The computed geometry result.</returns>
    private static PathFigure Ellipse(EllipseGeometry geometry, double error)
    {
        var rx = Math.Abs(geometry.RadiusX);
        var ry = Math.Abs(geometry.RadiusY);
        var center = geometry.Center;
        var figure = new PathFigure { StartPoint = new(center.X + rx, center.Y), IsClosed = true };
        var count = Math.Clamp((int)Math.Ceiling(Math.PI / Math.Acos(Math.Clamp(1 - (error / Math.Max(Math.Max(rx, ry), error)), -1, 1))), MinimumEllipseSegments, MaximumCurveSegments);

        // Multiples of four retain the cardinal extrema exactly.
        count = ((count + CubicPointCount) / QuadrantCount) * QuadrantCount;
        for (var i = 1; i < count; i++)
        {
            var angle = Math.Tau * i / count;
            figure.Segments.Add(new LineSegment(new(center.X + (rx * Math.Cos(angle)), center.Y + (ry * Math.Sin(angle))), true));
        }

        return figure;
    }

    /// <summary>Subdivides a cubic using the control polygon's distance from the chord.</summary>
    /// <param name="a">The a input.</param>
    /// <param name="b">The b input.</param>
    /// <param name="c">The c input.</param>
    /// <param name="d">The d input.</param>
    /// <param name="error">The error input.</param>
    /// <param name="points">The points input.</param>
    /// <param name="depth">The depth input.</param>
    private static void Cubic(Point a, Point b, Point c, Point d, double error, List<Point> points, int depth)
    {
        if (depth >= MaximumSubdivisionDepth || double.IsPositiveInfinity(error) || Math.Max(LineDistance(b, a, d), LineDistance(c, a, d)) <= error)
        {
            points.Add(d);
            return;
        }

        var ab = Lerp(a, b, Half);
        var bc = Lerp(b, c, Half);
        var cd = Lerp(c, d, Half);
        var abc = Lerp(ab, bc, Half);
        var bcd = Lerp(bc, cd, Half);
        var middle = Lerp(abc, bcd, Half);
        Cubic(a, ab, abc, middle, error, points, depth + 1);
        Cubic(middle, bcd, cd, d, error, points, depth + 1);
    }

    /// <summary>Elevates a quadratic into a cubic before subdivision.</summary>
    /// <param name="start">The start input.</param>
    /// <param name="control">The control input.</param>
    /// <param name="end">The end input.</param>
    /// <param name="error">The error input.</param>
    /// <param name="points">The points input.</param>
    private static void Quadratic(Point start, Point control, Point end, double error, List<Point> points) =>
        Cubic(start, Lerp(start, control, CubicNumerator / CubicPointCount), Lerp(end, control, CubicNumerator / CubicPointCount), end, error, points, 0);

    /// <summary>Converts endpoint elliptical arc data to a center and subdivides it.</summary>
    /// <param name="start">The start input.</param>
    /// <param name="arc">The arc input.</param>
    /// <param name="error">The error input.</param>
    /// <param name="points">The points input.</param>
    private static void Arc(Point start, ArcSegment arc, double error, List<Point> points)
    {
        var rx = Math.Abs(arc.Size.Width);
        var ry = Math.Abs(arc.Size.Height);
        if (rx == 0 || ry == 0 || start == arc.Point)
        {
            points.Add(arc.Point);
            return;
        }

        var phi = arc.RotationAngle * Math.PI / HalfTurnDegrees;
        var cos = Math.Cos(phi);
        var sin = Math.Sin(phi);
        var dx = (start.X - arc.Point.X) / DiameterScale;
        var dy = (start.Y - arc.Point.Y) / DiameterScale;
        var x = (cos * dx) + (sin * dy);
        var y = (-sin * dx) + (cos * dy);
        var scale = ((x * x) / (rx * rx)) + ((y * y) / (ry * ry));
        if (scale > 1)
        {
            rx *= Math.Sqrt(scale);
            ry *= Math.Sqrt(scale);
        }

        var clockwise = arc.SweepDirection == SweepDirection.Clockwise;
        var numerator = (rx * rx * ry * ry) - (rx * rx * y * y) - (ry * ry * x * x);
        var denominator = (rx * rx * y * y) + (ry * ry * x * x);
        var factor = Math.Sqrt(Math.Max(0, numerator / denominator)) * (arc.IsLargeArc == clockwise ? -1 : 1);
        var cx = factor * rx * y / ry;
        var cy = -factor * ry * x / rx;
        var center = new Point((cos * cx) - (sin * cy) + ((start.X + arc.Point.X) / DiameterScale), (sin * cx) + (cos * cy) + ((start.Y + arc.Point.Y) / DiameterScale));
        var begin = Math.Atan2((y - cy) / ry, (x - cx) / rx);
        var end = Math.Atan2((-y - cy) / ry, (-x - cx) / rx);
        var sweep = NormalizeSweep(end - begin, clockwise);

        var step = DiameterScale * Math.Acos(Math.Clamp(1 - (error / Math.Max(Math.Max(rx, ry), error)), -1, 1));
        var count = Math.Clamp((int)Math.Ceiling(Math.Abs(sweep) / step), 1, MaximumCurveSegments);
        for (var i = 1; i < count; i++)
        {
            var angle = begin + (sweep * i / count);
            var px = rx * Math.Cos(angle);
            var py = ry * Math.Sin(angle);
            points.Add(new(center.X + (cos * px) - (sin * py), center.Y + (sin * px) + (cos * py)));
        }

        points.Add(arc.Point);
    }

    /// <summary>Computes the distance to a finite chord.</summary>
    /// <param name="point">The point input.</param>
    /// <param name="a">The a input.</param>
    /// <param name="b">The b input.</param>
    /// <returns>The computed geometry result.</returns>
    private static double LineDistance(Point point, Point a, Point b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        var fraction = lengthSquared == 0 ? 0 : Math.Clamp((((point.X - a.X) * dx) + ((point.Y - a.Y) * dy)) / lengthSquared, 0, 1);
        return Distance(point, Lerp(a, b, fraction));
    }

    /// <summary>Interpolates coordinates.</summary>
    /// <param name="a">The a input.</param>
    /// <param name="b">The b input.</param>
    /// <param name="fraction">The fraction input.</param>
    /// <returns>The computed geometry result.</returns>
    private static Point Lerp(Point a, Point b, double fraction) => new(a.X + ((b.X - a.X) * fraction), a.Y + ((b.Y - a.Y) * fraction));

    /// <summary>Computes Euclidean distance.</summary>
    /// <param name="a">The a input.</param>
    /// <param name="b">The b input.</param>
    /// <returns>The computed geometry result.</returns>
    private static double Distance(Point a, Point b) => Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));

    /// <summary>Converts filled figures into closed contours.</summary>
    /// <param name="path">The path input.</param>
    /// <returns>The computed geometry result.</returns>
    private static PathsD ToPolygons(PathGeometry path)
    {
        var polygons = new PathsD();
        foreach (var figure in path.Figures)
        {
            if (!figure.IsFilled)
            {
                continue;
            }

            var polygon = new PathD { new(figure.StartPoint.X, figure.StartPoint.Y) };
            foreach (var segment in figure.Segments)
            {
                var point = ((LineSegment)segment).Point;
                polygon.Add(new(point.X, point.Y));
            }

            if (polygon.Count >= CubicPointCount && IsFinitePolygon(polygon))
            {
                polygons.Add(polygon);
            }
        }

        return polygons;
    }

    /// <summary>Resolves fill-rule winding into canonical contours.</summary>
    /// <param name="path">The path input.</param>
    /// <returns>The computed geometry result.</returns>
    private static PathsD Normalize(PathGeometry path) =>
        Clipper.BooleanOp(ClipType.Union, ToPolygons(path), null, path.FillRule == FillRule.Nonzero ? ClipFillRule.NonZero : ClipFillRule.EvenOdd, Precision);

    /// <summary>Normalizes an arc's angular sweep to its requested direction.</summary>
    /// <param name="sweep">The raw angular difference.</param>
    /// <param name="clockwise">Whether the arc runs clockwise.</param>
    /// <returns>The directed angular sweep.</returns>
    private static double NormalizeSweep(double sweep, bool clockwise)
    {
        if (clockwise && sweep < 0)
        {
            return sweep + Math.Tau;
        }

        return !clockwise && sweep > 0 ? sweep - Math.Tau : sweep;
    }

    /// <summary>Rejects contours containing coordinates that cannot be clipped.</summary>
    /// <param name="polygon">The candidate contour.</param>
    /// <returns>Whether all coordinates are finite.</returns>
    private static bool IsFinitePolygon(PathD polygon)
    {
        foreach (var point in polygon)
        {
            if (!double.IsFinite(point.x) || !double.IsFinite(point.y))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Converts canonical contours into filled line figures.</summary>
    /// <param name="polygons">The polygons input.</param>
    /// <returns>The computed geometry result.</returns>
    private static PathGeometry FromPolygons(PathsD polygons)
    {
        var path = new PathGeometry { FillRule = FillRule.Nonzero };
        foreach (var polygon in polygons)
        {
            if (polygon.Count == 0)
            {
                continue;
            }

            var figure = new PathFigure { StartPoint = new(polygon[0].x, polygon[0].y), IsClosed = true };
            for (var i = 1; i < polygon.Count; i++)
            {
                figure.Segments.Add(new LineSegment(new(polygon[i].x, polygon[i].y), true));
            }

            path.Figures.Add(figure);
        }

        return path;
    }
}
