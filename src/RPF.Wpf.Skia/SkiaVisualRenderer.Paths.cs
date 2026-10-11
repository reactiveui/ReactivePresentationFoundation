// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Preserves native line and Bezier segments during path playback.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The number of points defining one cubic segment.</summary>
    private const int CubicControlPointCount = 3;

    /// <summary>The number of points defining one quadratic segment.</summary>
    private const int QuadraticControlPointCount = 2;

    /// <summary>Selects retained curves when every segment has a native backend representation.</summary>
    /// <param name="geometry">The source geometry.</param>
    /// <returns>The native-compatible path or the existing flattened fallback.</returns>
    private static PathGeometry GetRenderingPathGeometry(Geometry geometry)
    {
        var path = geometry switch
        {
            PathGeometry retained => retained,
            StreamGeometry stream => PathGeometry.CreateFromGeometry(stream),
            _ => null,
        };
        return path is not null && HasNativeSegments(path) ? path : geometry.GetFlattenedPathGeometry();
    }

    /// <summary>Checks a path before choosing native coverage construction.</summary>
    /// <param name="path">The retained path.</param>
    /// <returns>Whether every present segment has a native representation.</returns>
    private static bool HasNativeSegments(PathGeometry path)
    {
        if (path.Figures is null)
        {
            return true;
        }

        foreach (var figure in path.Figures)
        {
            if (figure.Segments is null)
            {
                continue;
            }

            foreach (var segment in figure.Segments)
            {
                if (!IsNativeSegment(segment))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Identifies segment types whose original controls are understood.</summary>
    /// <param name="segment">The retained segment.</param>
    /// <returns>Whether the backend accepts this segment without flattening.</returns>
    private static bool IsNativeSegment(PathSegment segment) => segment is LineSegment or PolyLineSegment or BezierSegment
        or QuadraticBezierSegment or PolyBezierSegment or PolyQuadraticBezierSegment;

    /// <summary>Appends a segment without subdividing its curves.</summary>
    /// <param name="path">The native builder.</param>
    /// <param name="segment">The retained segment.</param>
    /// <param name="current">The transformed previous endpoint.</param>
    /// <param name="fill">Whether unstroked segments still contribute to the contour.</param>
    /// <param name="transform">The geometry transform.</param>
    /// <returns>The transformed endpoint.</returns>
    private static Point AppendGeometrySegment(SKPathBuilder path, PathSegment segment, Point current, bool fill, Matrix transform)
    {
        var draw = fill || segment.IsStroked;
        return segment switch
        {
            LineSegment line => AppendGeometryLine(path, transform.Transform(line.Point), draw),
            BezierSegment cubic => AppendGeometryCubic(path, transform.Transform(cubic.Point1), transform.Transform(cubic.Point2), transform.Transform(cubic.Point3), draw),
            QuadraticBezierSegment quadratic => AppendGeometryQuadratic(path, transform.Transform(quadratic.Point1), transform.Transform(quadratic.Point2), draw),
            PolyLineSegment lines => AppendGeometryPolyLine(path, lines, current, draw, transform),
            PolyBezierSegment cubics => AppendGeometryPolyCubic(path, cubics, current, draw, transform),
            PolyQuadraticBezierSegment quadratics => AppendGeometryPolyQuadratic(path, quadratics, current, draw, transform),
            _ => throw new NotSupportedException($"Path segment '{segment.GetType().FullName}' requires flattening before rendering."),
        };
    }

    /// <summary>Appends a polyline using each retained endpoint.</summary>
    /// <param name="path">The target builder.</param>
    /// <param name="lines">The retained line sequence.</param>
    /// <param name="current">The previous transformed endpoint.</param>
    /// <param name="draw">Whether to stroke the sequence.</param>
    /// <param name="transform">The local geometry transform.</param>
    /// <returns>The last mapped polyline endpoint, or the previous endpoint for an empty sequence.</returns>
    private static Point AppendGeometryPolyLine(SKPathBuilder path, PolyLineSegment lines, Point current, bool draw, Matrix transform)
    {
        foreach (var point in lines.Points)
        {
            current = AppendGeometryLine(path, transform.Transform(point), draw);
        }

        return current;
    }

    /// <summary>Appends complete retained groups of cubic controls.</summary>
    /// <param name="path">The target builder.</param>
    /// <param name="cubics">The retained cubic sequence.</param>
    /// <param name="current">The previous transformed endpoint.</param>
    /// <param name="draw">Whether to stroke the curves.</param>
    /// <param name="transform">The local geometry transform.</param>
    /// <returns>The endpoint of the last complete cubic control group.</returns>
    private static Point AppendGeometryPolyCubic(SKPathBuilder path, PolyBezierSegment cubics, Point current, bool draw, Matrix transform)
    {
        for (var index = 0; index + QuadraticControlPointCount < cubics.Points.Count; index += CubicControlPointCount)
        {
            current = AppendGeometryCubic(
                path,
                transform.Transform(cubics.Points[index]),
                transform.Transform(cubics.Points[index + 1]),
                transform.Transform(cubics.Points[index + QuadraticControlPointCount]),
                draw);
        }

        return current;
    }

    /// <summary>Appends complete retained pairs of quadratic controls.</summary>
    /// <param name="path">The target builder.</param>
    /// <param name="quadratics">The retained quadratic sequence.</param>
    /// <param name="current">The previous transformed endpoint.</param>
    /// <param name="draw">Whether to stroke the curves.</param>
    /// <param name="transform">The local geometry transform.</param>
    /// <returns>The endpoint of the last complete quadratic control pair.</returns>
    private static Point AppendGeometryPolyQuadratic(SKPathBuilder path, PolyQuadraticBezierSegment quadratics, Point current, bool draw, Matrix transform)
    {
        for (var index = 0; index + 1 < quadratics.Points.Count; index += QuadraticControlPointCount)
        {
            current = AppendGeometryQuadratic(path, transform.Transform(quadratics.Points[index]), transform.Transform(quadratics.Points[index + 1]), draw);
        }

        return current;
    }

    /// <summary>Appends a line or moves across a stroke gap.</summary>
    /// <param name="path">The native builder.</param>
    /// <param name="end">The transformed endpoint.</param>
    /// <param name="draw">Whether the segment contributes.</param>
    /// <returns>The mapped end of this line or stroke gap.</returns>
    private static Point AppendGeometryLine(SKPathBuilder path, Point end, bool draw)
    {
        if (draw)
        {
            path.LineTo((float)end.X, (float)end.Y);
        }
        else
        {
            path.MoveTo((float)end.X, (float)end.Y);
        }

        return end;
    }

    /// <summary>Appends native cubic controls or moves across a stroke gap.</summary>
    /// <param name="path">The native builder.</param>
    /// <param name="first">The first transformed control.</param>
    /// <param name="second">The second transformed control.</param>
    /// <param name="end">The transformed endpoint.</param>
    /// <param name="draw">Whether the segment contributes.</param>
    /// <returns>The mapped end of this cubic curve or stroke gap.</returns>
    private static Point AppendGeometryCubic(SKPathBuilder path, Point first, Point second, Point end, bool draw)
    {
        if (draw)
        {
            path.CubicTo((float)first.X, (float)first.Y, (float)second.X, (float)second.Y, (float)end.X, (float)end.Y);
        }
        else
        {
            path.MoveTo((float)end.X, (float)end.Y);
        }

        return end;
    }

    /// <summary>Appends native quadratic controls or moves across a stroke gap.</summary>
    /// <param name="path">The native builder.</param>
    /// <param name="control">The transformed control.</param>
    /// <param name="end">The transformed endpoint.</param>
    /// <param name="draw">Whether the segment contributes.</param>
    /// <returns>The mapped end of this quadratic curve or stroke gap.</returns>
    private static Point AppendGeometryQuadratic(SKPathBuilder path, Point control, Point end, bool draw)
    {
        if (draw)
        {
            path.QuadTo((float)control.X, (float)control.Y, (float)end.X, (float)end.Y);
        }
        else
        {
            path.MoveTo((float)end.X, (float)end.Y);
        }

        return end;
    }
}
