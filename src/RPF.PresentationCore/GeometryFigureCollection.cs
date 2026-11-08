// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 managed geometry figure collectors.
namespace System.Windows.Media;

/// <summary>Collects WPF-shaped figures with source and ancestor transforms applied.</summary>
internal static class GeometryFigureCollection
{
    /// <summary>The minimum valid polyline point count.</summary>
    private const int PolyLineMinimum = 1;

    /// <summary>The minimum valid polyquadratic point count.</summary>
    private const int PolyQuadraticMinimum = 2;

    /// <summary>The minimum valid polycubic point count.</summary>
    private const int PolyBezierMinimum = 3;

    /// <summary>The number of points in one ellipse cubic.</summary>
    private const int CubicPointCount = 3;

    /// <summary>Collects figures with each source transform folded into its coordinates.</summary>
    /// <param name="source">The source geometry.</param>
    /// <returns>Figures with WPF's identity sharing behavior.</returns>
    internal static PathFigureCollection Collect(Geometry source)
    {
        PathFigureCollection result = new();
        Add(source, Matrix.Identity, result);
        return result;
    }

    /// <summary>Transforms path figures using the complete point groups consumed by flattening.</summary>
    /// <param name="source">The source path.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <returns>The transformed figures.</returns>
    internal static PathFigureCollection CollectForFlattening(PathGeometry source, Matrix matrix)
    {
        PathFigureCollection result = new();
        AddPath(source, matrix, result, completePolyCurves: true);
        return result;
    }

    /// <summary>Converts a group while retaining its outer fill rule.</summary>
    /// <param name="group">The source group.</param>
    /// <returns>A new path retaining WPF's identity figure sharing.</returns>
    internal static PathGeometry CreateGroup(GeometryGroup group)
    {
        PathGeometry path = new();
        path.AddGeometry(group);
        path.FillRule = group.FillRule;
        return path;
    }

    /// <summary>Visits a geometry with transforms from its ancestors.</summary>
    /// <param name="source">The geometry.</param>
    /// <param name="outer">Transforms applied after the source's own transform.</param>
    /// <param name="result">The receiving figures.</param>
    private static void Add(Geometry source, Matrix outer, PathFigureCollection result)
    {
        Matrix combined = Combine(source.Transform, outer);
        if (source is GeometryGroup group)
        {
            if (group.Children is not null)
            {
                foreach (Geometry child in group.Children)
                {
                    Add(child, combined, result);
                }
            }

            return;
        }

        if (source is PathGeometry path)
        {
            AddPath(path, combined, result);
            return;
        }

        if (source is StreamGeometry stream)
        {
            var streamPath = stream.GetPathGeometry();
            AddPath(combined.IsIdentity ? streamPath.CloneCurrentValue() : streamPath, combined, result);
            return;
        }

        if (source is LineGeometry line)
        {
            result.Add(new(combined.Transform(line.StartPoint), [new LineSegment(combined.Transform(line.EndPoint), true)], false));
            return;
        }

        if (source is EllipseGeometry ellipse)
        {
            AddEllipse(ellipse, combined, result);
            return;
        }

        if (source is RectangleGeometry rectangle)
        {
            AddRectangle(rectangle, combined, result);
            return;
        }

        // Flatten includes the local transform; apply only ancestor transforms afterwards.
        AddPath(GeometryAlgorithms.Flatten(source, Geometry.StandardFlatteningTolerance, ToleranceType.Absolute), outer, result);
    }

    /// <summary>Combines a local transform before all ancestor transforms.</summary>
    /// <param name="local">The source transform.</param>
    /// <param name="outer">The ancestor matrix.</param>
    /// <returns>The combined matrix.</returns>
    private static Matrix Combine(Transform? local, Matrix outer) =>
        (local?.Value ?? Matrix.Identity) * outer;

    /// <summary>Copies retained path figures.</summary>
    /// <param name="path">The source path.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="result">The receiving figures.</param>
    /// <param name="completePolyCurves">Whether to omit trailing points outside complete polycurve segments.</param>
    private static void AddPath(PathGeometry path, Matrix matrix, PathFigureCollection result, bool completePolyCurves = false)
    {
        if (path.Figures is null)
        {
            return;
        }

        foreach (PathFigure figure in path.Figures)
        {
            result.Add(matrix.IsIdentity ? figure : CopyFigure(figure, matrix, completePolyCurves));
        }
    }

    /// <summary>Copies a figure and keeps the current point in source coordinates for arcs.</summary>
    /// <param name="source">The source figure.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="completePolyCurves">Whether to omit trailing points outside complete polycurve segments.</param>
    /// <returns>An independent figure.</returns>
    private static PathFigure CopyFigure(PathFigure source, Matrix matrix, bool completePolyCurves = false)
    {
        if (matrix.IsIdentity)
        {
            return source.CloneCurrentValue();
        }

        Point current = source.StartPoint;
        PathFigure result = new()
        {
            StartPoint = matrix.Transform(current),
            IsClosed = source.IsClosed,
            IsFilled = source.IsFilled,
        };
        if (source.Segments is not null)
        {
            foreach (PathSegment segment in source.Segments)
            {
                AddSegment(segment, matrix, result, ref current, completePolyCurves);
            }
        }

        return result;
    }

    /// <summary>Copies one transformed segment and updates the source-space endpoint.</summary>
    /// <param name="segment">The source segment.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="figure">The receiving figure.</param>
    /// <param name="current">The current source-space point.</param>
    /// <param name="completePolyCurves">Whether to omit trailing points outside complete polycurve segments.</param>
    private static void AddSegment(PathSegment segment, Matrix matrix, PathFigure figure, ref Point current, bool completePolyCurves)
    {
        if (segment is LineSegment line)
        {
            current = line.Point;
            figure.Segments.Add(new LineSegment(matrix.Transform(current), line.IsStroked, line.IsSmoothJoin));
            return;
        }

        if (segment is BezierSegment bezier)
        {
            current = bezier.Point3;
            figure.Segments.Add(new BezierSegment(matrix.Transform(bezier.Point1), matrix.Transform(bezier.Point2), matrix.Transform(current), bezier.IsStroked, bezier.IsSmoothJoin));
            return;
        }

        if (segment is QuadraticBezierSegment quadratic)
        {
            current = quadratic.Point2;
            figure.Segments.Add(new QuadraticBezierSegment(matrix.Transform(quadratic.Point1), matrix.Transform(current), quadratic.IsStroked, quadratic.IsSmoothJoin));
            return;
        }

        if (segment is ArcSegment arc)
        {
            ArcBezierConversion.AddToFigure(arc, current, matrix, figure);
            current = arc.Point;
            return;
        }

        current = AddPolySegment(segment, matrix, figure, completePolyCurves) ?? current;
    }

    /// <summary>Copies the points of a polyline or polycurve.</summary>
    /// <param name="segment">The source segment.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="figure">The receiving figure.</param>
    /// <param name="completePolyCurves">Whether to omit trailing points outside complete polycurve segments.</param>
    /// <returns>The last source-space endpoint, or null if no segment was copied.</returns>
    private static Point? AddPolySegment(PathSegment segment, Matrix matrix, PathFigure figure, bool completePolyCurves) => segment switch
    {
        PolyLineSegment line => AddPoly(line.Points, PolyLineMinimum, matrix, figure, line, completePolyCurves),
        PolyBezierSegment cubic => AddPoly(cubic.Points, PolyBezierMinimum, matrix, figure, cubic, completePolyCurves),
        PolyQuadraticBezierSegment quadratic => AddPoly(quadratic.Points, PolyQuadraticMinimum, matrix, figure, quadratic, completePolyCurves),
        _ => null,
    };

    /// <summary>Copies a polysegment when at least one complete point group is present.</summary>
    /// <param name="points">The source points.</param>
    /// <param name="pointsPerSegment">The number of points in a complete group for this type.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="figure">The receiving figure.</param>
    /// <param name="segment">The source segment.</param>
    /// <param name="completePolyCurves">Whether to omit trailing points outside complete polycurve segments.</param>
    /// <returns>The last source-space endpoint, or null if no segment was copied.</returns>
    private static Point? AddPoly(
        PointCollection? points,
        int pointsPerSegment,
        Matrix matrix,
        PathFigure figure,
        PathSegment segment,
        bool completePolyCurves)
    {
        if (points is null || points.Count < pointsPerSegment)
        {
            return null;
        }

        var count = points.Count;
        if (completePolyCurves)
        {
            count -= count % pointsPerSegment;
        }

        PointCollection copy = new();
        for (var index = 0; index < count; index++)
        {
            copy.Add(matrix.Transform(points[index]));
        }

        PathSegment transformed = segment switch
        {
            PolyLineSegment => new PolyLineSegment(copy, segment.IsStroked) { IsSmoothJoin = segment.IsSmoothJoin },
            PolyBezierSegment => new PolyBezierSegment(copy, segment.IsStroked) { IsSmoothJoin = segment.IsSmoothJoin },
            _ => new PolyQuadraticBezierSegment(copy, segment.IsStroked) { IsSmoothJoin = segment.IsSmoothJoin },
        };
        figure.Segments.Add(transformed);
        return points[count - 1];
    }

    /// <summary>Expands an ellipse into WPF's four individual smooth cubic segments.</summary>
    /// <param name="ellipse">The source ellipse.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="result">The receiving figures.</param>
    private static void AddEllipse(EllipseGeometry ellipse, Matrix matrix, PathFigureCollection result)
    {
        PathFigure local = EllipsePathConversion.Create(ellipse).Figures[0];
        PointCollection points = ((PolyBezierSegment)local.Segments[0]).Points;
        PathFigure figure = new()
        {
            StartPoint = matrix.Transform(local.StartPoint),
            IsClosed = true,
        };
        for (int index = 0; index < points.Count; index += CubicPointCount)
        {
            figure.Segments.Add(new BezierSegment(
                matrix.Transform(points[index]),
                matrix.Transform(points[index + 1]),
                matrix.Transform(points[index + CubicPointCount - 1]),
                true) { IsSmoothJoin = true });
        }

        result.Add(figure);
    }

    /// <summary>Copies rectangle segments with WPF group figure packaging and smooth joins.</summary>
    /// <param name="rectangle">The source rectangle.</param>
    /// <param name="matrix">The combined transform.</param>
    /// <param name="result">The receiving figures.</param>
    private static void AddRectangle(RectangleGeometry rectangle, Matrix matrix, PathFigureCollection result)
    {
        PathGeometry local = RectanglePathConversion.Create(rectangle);
        if (local.Figures.Count == 0)
        {
            return;
        }

        PathFigure figure = CopyFigure(local.Figures[0], matrix);
        if (rectangle.RadiusX != 0 && rectangle.RadiusY != 0)
        {
            foreach (PathSegment segment in figure.Segments)
            {
                segment.IsSmoothJoin = true;
            }
        }

        result.Add(figure);
    }
}
