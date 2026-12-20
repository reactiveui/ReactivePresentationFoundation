// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageConstructor.cs.
using System.Collections;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Documents;

/// <summary>Finds the ruling lines of a fixed page: the horizontal and vertical lines of paths that are lines, thin rectangles or outlines.</summary>
/// <param name="lines">The collection that receives the lines.</param>
internal sealed class FixedSomLineBuilder(FixedSomLineCollection lines)
{
    /// <summary>A filled rectangle that is narrower than this can be a line.</summary>
    private const double MaxLineWidth = 10;

    /// <summary>A filled rectangle that is longer than this multiple of its width can be a line.</summary>
    private const double MinLineRatio = 5;

    /// <summary>The factor that takes the middle of a width or a height.</summary>
    private const double Half = 0.5;

    /// <summary>Whether the paths that are walked are stroked.</summary>
    private bool _stroke;

    /// <summary>Whether the paths that are walked are filled; a curve ends the search of filled lines for the rest of the path.</summary>
    private bool _fill;

    /// <summary>The transform from the path to the page.</summary>
    private Matrix _transform;

    /// <summary>The start of the figure that is walked.</summary>
    private Point _start;

    /// <summary>The end of the last segment of the figure that is walked.</summary>
    private Point _last;

    /// <summary>Whether the figure that is walked is filled.</summary>
    private bool _figureFilled;

    /// <summary>The smallest x value of the figure that is walked.</summary>
    private double _minX;

    /// <summary>The largest x value of the figure that is walked.</summary>
    private double _maxX;

    /// <summary>The smallest y value of the figure that is walked.</summary>
    private double _minY;

    /// <summary>The largest y value of the figure that is walked.</summary>
    private double _maxY;

    /// <summary>Finds the lines of the paths of a page.</summary>
    /// <param name="page">The page.</param>
    /// <param name="collection">The collection that receives the lines.</param>
    internal static void Collect(FixedPage page, FixedSomLineCollection collection) => new FixedSomLineBuilder(collection).Walk(page.Children, Matrix.Identity);

    /// <summary>Gets whether an element is an image: an image element or a path that is filled with an image.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True for an image.</returns>
    internal static bool IsImage(object? element) => element is Path path ? path.Fill is ImageBrush && path.Data is not null : element is Image;

    /// <summary>Gets the end of a curved segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="fallback">The point to return for a segment that has no points.</param>
    /// <returns>The last point of the segment.</returns>
    private static Point GetEnd(PathSegment segment, Point fallback) => segment switch
    {
        ArcSegment arc => arc.Point,
        BezierSegment bezier => bezier.Point3,
        QuadraticBezierSegment quadratic => quadratic.Point2,
        PolyBezierSegment { Points.Count: > 0 } polyBezier => polyBezier.Points[^1],
        PolyQuadraticBezierSegment { Points.Count: > 0 } polyQuadratic => polyQuadratic.Points[^1],
        _ => fallback,
    };

    /// <summary>Finds the lines of the paths among the children of a page or of a canvas, and of the canvases among them.</summary>
    /// <param name="children">The children.</param>
    /// <param name="transform">The transform from the parent to the page.</param>
    private void Walk(IEnumerable children, Matrix transform)
    {
        foreach (var child in children)
        {
            if (IsImage(child) || child is Glyphs)
            {
                continue;
            }

            if (child is Path path)
            {
                ProcessPath(path, transform);
            }
            else if (child is Canvas canvas)
            {
                var local = canvas.RenderTransform?.Value ?? Matrix.Identity;
                Walk(canvas.Children, local * transform);
            }
        }
    }

    /// <summary>Finds the lines of a path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="transform">The transform from the parent of the path to the page.</param>
    private void ProcessPath(Path path, Matrix transform)
    {
        var geometry = path.Data;
        var fill = path.Fill is not null;
        var stroke = path.Stroke is not null;
        if (geometry is null || (!fill && !stroke))
        {
            return;
        }

        if (path.RenderTransform is { } pathTransform)
        {
            transform *= pathTransform.Value;
        }

        if (fill && ProcessFilledRect(transform, geometry.Bounds))
        {
            fill = false;
            if (!stroke)
            {
                return;
            }
        }

        FindLines(geometry, transform, stroke, fill);
    }

    /// <summary>Finds the lines of the geometry of a path whose bounds are not those of a line.</summary>
    /// <param name="geometry">The geometry.</param>
    /// <param name="transform">The transform to the page.</param>
    /// <param name="stroke">Whether the path is stroked.</param>
    /// <param name="fill">Whether the path is filled and its bounds were not a line.</param>
    private void FindLines(Geometry geometry, Matrix transform, bool stroke, bool fill)
    {
        var pathGeometry = PathGeometry.CreateFromGeometry(geometry);
        if (geometry is StreamGeometry)
        {
            // WPF walks the data of a stream geometry with its geometry walker, which this walk of the figures follows.
            _transform = transform;
            _stroke = stroke;
            _fill = fill;
            for (var index = 0; index < pathGeometry.Figures.Count; index++)
            {
                WalkFigure(pathGeometry.Figures[index]);
            }

            return;
        }

        if (fill)
        {
            ProcessSolidPath(transform, pathGeometry);
        }

        if (stroke)
        {
            ProcessOutlinePath(transform, pathGeometry);
        }
    }

    /// <summary>Adds a line for each figure of a filled geometry of several figures whose bounds are those of a thin line, as <c>_ProcessSolidPath</c> of WPF does.</summary>
    /// <param name="transform">The transform to the page.</param>
    /// <param name="pathGeometry">The geometry.</param>
    private void ProcessSolidPath(Matrix transform, PathGeometry pathGeometry)
    {
        // The bounds of the whole geometry were checked already, which covers a geometry of one figure.
        var figures = pathGeometry.Figures;
        if (figures.Count <= 1)
        {
            return;
        }

        for (var index = 0; index < figures.Count; index++)
        {
            var single = new PathGeometry();
            single.Figures.Add(figures[index]);
            _ = ProcessFilledRect(transform, single.Bounds);
        }
    }

    /// <summary>
    /// Adds the straight segments of each figure of a stroked geometry and the closing segment of a closed figure, as <c>_ProcessOutlinePath</c> of WPF does:
    /// a curve only moves the current point, and a segment counts whether or not it is stroked.
    /// </summary>
    /// <param name="transform">The transform to the page.</param>
    /// <param name="pathGeometry">The geometry.</param>
    private void ProcessOutlinePath(Matrix transform, PathGeometry pathGeometry)
    {
        var figures = pathGeometry.Figures;
        for (var index = 0; index < figures.Count; index++)
        {
            var figure = figures[index];
            var segments = figure.Segments;
            var startPoint = figure.StartPoint;
            var lastPoint = startPoint;
            for (var segmentIndex = 0; segmentIndex < segments.Count; segmentIndex++)
            {
                if (segments[segmentIndex] is LineSegment line)
                {
                    AddLine(lastPoint, line.Point, transform);
                    lastPoint = line.Point;
                }
                else if (segments[segmentIndex] is PolyLineSegment poly)
                {
                    var points = poly.Points;
                    for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
                    {
                        AddLine(lastPoint, points[pointIndex], transform);
                        lastPoint = points[pointIndex];
                    }
                }
                else
                {
                    lastPoint = GetEnd(segments[segmentIndex], lastPoint);
                }
            }

            if (figure.IsClosed)
            {
                AddLine(lastPoint, startPoint, transform);
            }
        }
    }

    /// <summary>Adds a line when the bounds of a filled shape are those of a thin line.</summary>
    /// <param name="transform">The transform to the page.</param>
    /// <param name="bounds">The bounds of the shape.</param>
    /// <returns>True when the bounds are those of a line.</returns>
    private bool ProcessFilledRect(Matrix transform, Rect bounds)
    {
        if (bounds.Height > bounds.Width && bounds.Width < MaxLineWidth && bounds.Height > bounds.Width * MinLineRatio)
        {
            var center = bounds.Left + (Half * bounds.Width);
            AddLine(new(center, bounds.Top), new(center, bounds.Bottom), transform);
            return true;
        }

        if (bounds.Height < MaxLineWidth && bounds.Width > bounds.Height * MinLineRatio)
        {
            var center = bounds.Top + (Half * bounds.Height);
            AddLine(new(bounds.Left, center), new(bounds.Right, center), transform);
            return true;
        }

        return false;
    }

    /// <summary>Adds a line when its ends have exactly the same x or the same y value, as <c>_AddLine</c> of WPF compares them.</summary>
    /// <param name="start">The first end.</param>
    /// <param name="end">The second end.</param>
    /// <param name="transform">The transform to the page.</param>
    private void AddLine(Point start, Point end, Matrix transform)
    {
        start = transform.Transform(start);
        end = transform.Transform(end);
        if (FixedSomCompare.AreExactlyEqual(start.X, end.X))
        {
            lines.AddVertical(start, end);
        }
        else if (FixedSomCompare.AreExactlyEqual(start.Y, end.Y))
        {
            lines.AddHorizontal(start, end);
        }
    }

    /// <summary>Finds the lines of a figure of a path: its straight stroked segments, its closing segment and its filled bounds.</summary>
    /// <param name="figure">The figure.</param>
    private void WalkFigure(PathFigure figure)
    {
        if (figure.Segments.Count == 0)
        {
            return;
        }

        _start = figure.StartPoint;
        _last = _start;
        _figureFilled = figure.IsFilled;
        _minX = _start.X;
        _maxX = _start.X;
        _minY = _start.Y;
        _maxY = _start.Y;
        for (var index = 0; index < figure.Segments.Count; index++)
        {
            WalkSegment(figure.Segments[index]);
        }

        if (_stroke && figure.IsClosed)
        {
            AddLine(_start, _last, _transform);
        }

        if (!_fill || !_figureFilled)
        {
            return;
        }

        _ = ProcessFilledRect(_transform, new(_minX, _minY, _maxX - _minX, _maxY - _minY));
    }

    /// <summary>Follows a segment of a figure.</summary>
    /// <param name="segment">The segment.</param>
    private void WalkSegment(PathSegment segment)
    {
        if (segment is LineSegment line)
        {
            WalkLine(line.Point, line.IsStroked);
        }
        else if (segment is PolyLineSegment poly)
        {
            WalkPolyLine(poly);
        }
        else
        {
            _fill = false;
            _last = GetEnd(segment, _last);
        }
    }

    /// <summary>Follows a straight segment.</summary>
    /// <param name="point">The end of the segment.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    private void WalkLine(Point point, bool isStroked)
    {
        if (isStroked && _stroke)
        {
            AddLine(_last, point, _transform);
        }

        if (_figureFilled && _fill)
        {
            GatherBounds(point);
        }

        _last = point;
    }

    /// <summary>Follows a segment of several straight lines.</summary>
    /// <param name="segment">The segment.</param>
    private void WalkPolyLine(PolyLineSegment segment)
    {
        var points = segment.Points;
        if (points.Count == 0)
        {
            return;
        }

        if (segment.IsStroked && _stroke)
        {
            for (var index = 0; index < points.Count; index++)
            {
                AddLine(_last, points[index], _transform);
                _last = points[index];
            }
        }
        else
        {
            _last = points[^1];
        }

        if (_figureFilled && _fill)
        {
            for (var index = 0; index < points.Count; index++)
            {
                GatherBounds(points[index]);
            }
        }
    }

    /// <summary>Makes the bounds of the figure include a point.</summary>
    /// <param name="point">The point.</param>
    private void GatherBounds(Point point)
    {
        if (point.X < _minX)
        {
            _minX = point.X;
        }
        else if (point.X > _maxX)
        {
            _maxX = point.X;
        }

        if (point.Y < _minY)
        {
            _minY = point.Y;
        }
        else if (point.Y > _maxY)
        {
            _maxY = point.Y;
        }
    }
}
