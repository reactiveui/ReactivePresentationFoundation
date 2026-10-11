// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Lasso.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Holds the points of a lasso, drops points that are too close to the last point, and tests which points the lasso encloses.</summary>
internal partial class Lasso
{
    /// <summary>The distance on both axes below which a new point is dropped because it lies too close to the last point.</summary>
    private const double MinDistance = 1.0;

    /// <summary>The number of points that a lasso needs to enclose an area.</summary>
    private const int MinimumPointCount = 3;

    /// <summary>Stores the points of the lasso.</summary>
    private readonly List<Point> _points = [];

    /// <summary>Stores the bounds of the lasso.</summary>
    private Rect _bounds = Rect.Empty;

    /// <summary>Gets or sets the bounds of the lasso.</summary>
    internal Rect Bounds
    {
        get => _bounds;
        set => _bounds = value;
    }

    /// <summary>Gets a value indicating whether the lasso has too few points to enclose an area.</summary>
    internal bool IsEmpty => _points.Count < MinimumPointCount;

    /// <summary>Gets the number of points of the lasso.</summary>
    internal int PointCount => _points.Count;

    /// <summary>Gets or sets a value indicating whether the points changed in a way that invalidates what was calculated from them.</summary>
    internal bool IsIncrementalLassoDirty { get; set; }

    /// <summary>Gets the points of the lasso.</summary>
    protected List<Point> PointsList => _points;

    /// <summary>Gets a point of the lasso.</summary>
    /// <param name="index">The index of the point.</param>
    internal Point this[int index] => _points[index];

    /// <summary>Adds points to the lasso, except the points that the filter drops.</summary>
    /// <param name="points">The points to add.</param>
    internal void AddPoints(IEnumerable<Point> points)
    {
        foreach (var point in points)
        {
            AddPoint(point);
        }
    }

    /// <summary>Adds a point to the lasso, unless the filter drops it.</summary>
    /// <param name="point">The point to add.</param>
    internal void AddPoint(Point point)
    {
        if (Filter(point))
        {
            return;
        }

        AddPointImpl(point);
    }

    /// <summary>Determines whether a point lies inside the lasso, with points on its outline counting as inside.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>Whether the lasso encloses the point.</returns>
    internal bool Contains(Point point)
    {
        if (!_bounds.Contains(point))
        {
            return false;
        }

        var isHigher = IsAboveLastDistinctPoint(point);
        var isInside = false;
        var previous = _points[^1];
        for (var i = 0; i < _points.Count; i++)
        {
            var lassoPoint = _points[i];
            if (DoubleUtil.AreClose(lassoPoint.Y, point.Y))
            {
                if (IsOnLassoEdge(point, previous, lassoPoint, i))
                {
                    return true;
                }
            }
            else if (isHigher != point.Y < lassoPoint.Y)
            {
                isHigher = !isHigher;
                if (IsRightOfLassoEdge(point, previous, lassoPoint))
                {
                    isInside = !isInside;
                }
            }

            previous = lassoPoint;
        }

        return isInside;
    }

    /// <summary>Determines whether a new point is dropped because it lies too close to the last point.</summary>
    /// <param name="point">The new point.</param>
    /// <returns>Whether the point is dropped.</returns>
    protected virtual bool Filter(Point point)
    {
        if (_points.Count == 0)
        {
            return false;
        }

        var vector = point - _points[^1];
        return Math.Abs(vector.X) < MinDistance && Math.Abs(vector.Y) < MinDistance;
    }

    /// <summary>Adds a point that passed the filter, and grows the bounds.</summary>
    /// <param name="point">The point to add.</param>
    protected virtual void AddPointImpl(Point point)
    {
        _points.Add(point);
        _bounds.Union(point);
    }

    /// <summary>Determines whether a point lies on a horizontal edge of the lasso or on one of its vertices.</summary>
    /// <param name="point">The point.</param>
    /// <param name="previous">The point of the lasso before the vertex.</param>
    /// <param name="vertex">The vertex at the height of the point.</param>
    /// <param name="index">The index of the vertex.</param>
    /// <returns>Whether the point lies on the outline.</returns>
    private static bool IsOnLassoEdge(Point point, Point previous, Point vertex, int index)
    {
        if (DoubleUtil.AreClose(vertex.X, point.X))
        {
            return true;
        }

        return index != 0
            && DoubleUtil.AreClose(previous.Y, point.Y)
            && DoubleUtil.GreaterThanOrClose(point.X, Math.Min(previous.X, vertex.X))
            && DoubleUtil.LessThanOrClose(point.X, Math.Max(previous.X, vertex.X));
    }

    /// <summary>Determines whether a point lies to the right of the edge of the lasso that crosses its height, so that a ray to the right does not cross it.</summary>
    /// <param name="point">The point.</param>
    /// <param name="previous">The start of the edge.</param>
    /// <param name="vertex">The end of the edge.</param>
    /// <returns>Whether the point lies on the right of the edge.</returns>
    private static bool IsRightOfLassoEdge(Point point, Point previous, Point vertex)
    {
        if (DoubleUtil.GreaterThanOrClose(point.X, Math.Max(previous.X, vertex.X)))
        {
            return true;
        }

        if (!DoubleUtil.GreaterThanOrClose(point.X, Math.Min(previous.X, vertex.X)))
        {
            return false;
        }

        var edge = vertex - previous;
        return DoubleUtil.GreaterThanOrClose(point.X, previous.X + (edge.X / edge.Y * (point.Y - previous.Y)));
    }

    /// <summary>Determines whether a point lies above the last point of the lasso that has another height.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point lies higher.</returns>
    private bool IsAboveLastDistinctPoint(Point point)
    {
        for (var last = _points.Count - 1; last >= 0; last--)
        {
            if (!DoubleUtil.AreClose(_points[last].Y, point.Y))
            {
                return point.Y < _points[last].Y;
            }
        }

        return false;
    }
}

#nullable restore annotations
