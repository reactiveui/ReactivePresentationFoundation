// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Lasso.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>A lasso that closes when the path crosses itself, and ignores the points after that.</summary>
internal sealed class SingleLoopLasso : Lasso
{
    /// <summary>The value that reports that two segments do not cross.</summary>
    private const double NoIntersection = double.MinValue;

    /// <summary>The number of points before the last point of the path that its last segment is not tested against.</summary>
    private const int LastSegmentOffset = 2;

    /// <summary>Stores whether the path crossed itself.</summary>
    private bool _hasLoop;

    /// <summary>Stores the bounds before the last point was added.</summary>
    private Rect _prevBounds = Rect.Empty;

    /// <summary>Determines whether a new point is dropped: when the lasso already closed, when it lies too close to the last point, or when it closes the lasso by crossing the path.</summary>
    /// <param name="point">The new point.</param>
    /// <returns>Whether the point is dropped.</returns>
    protected override bool Filter(Point point)
    {
        var points = PointsList;
        if (points.Count == 0)
        {
            return false;
        }

        if (_hasLoop || base.Filter(point))
        {
            return true;
        }

        var intersection = 0.0;
        if (!GetIntersectionWithExistingLasso(point, ref intersection))
        {
            return false;
        }

        if (DoubleUtil.IsExactlyEqual(intersection, points.Count - LastSegmentOffset))
        {
            return true;
        }

        CloseLoopAt(intersection);
        return true;
    }

    /// <summary>Remembers the bounds before the point is added.</summary>
    /// <param name="point">The point to add.</param>
    protected override void AddPointImpl(Point point)
    {
        _prevBounds = Bounds;
        base.AddPointImpl(point);
    }

    /// <summary>Finds where a segment crosses another segment.</summary>
    /// <param name="hitBegin">The start of the segment.</param>
    /// <param name="hitEnd">The end of the segment.</param>
    /// <param name="orgBegin">The start of the other segment.</param>
    /// <param name="orgEnd">The end of the other segment.</param>
    /// <returns>The fractional position on the segment where it crosses, or the position before the first point when it does not cross.</returns>
    private static double FindIntersection(Vector hitBegin, Vector hitEnd, Vector orgBegin, Vector orgEnd)
    {
        var orgVector = orgEnd - orgBegin;
        var beginToOrg = orgBegin - hitBegin;
        var hitVector = hitEnd - hitBegin;
        var determinant = Vector.Determinant(orgVector, hitVector);
        if (DoubleUtil.IsZero(determinant))
        {
            return NoIntersection;
        }

        var r = StrokeNodeOperations.AdjustFIndex(Vector.Determinant(orgVector, beginToOrg) / determinant);
        if (r < 0 || r > 1)
        {
            return NoIntersection;
        }

        var s = StrokeNodeOperations.AdjustFIndex(Vector.Determinant(hitVector, beginToOrg) / determinant);
        return s >= 0 && s <= 1 ? s : NoIntersection;
    }

    /// <summary>Removes the points before the crossing, moves the first point onto it, and marks the lasso as closed.</summary>
    /// <param name="intersection">The fractional index of the crossing in the points.</param>
    private void CloseLoopAt(double intersection)
    {
        var points = PointsList;
        var i = (int)intersection;
        if (!DoubleUtil.AreClose(i, intersection))
        {
            points[i] = new(
                points[i].X + ((intersection - i) * (points[i + 1].X - points[i].X)),
                points[i].Y + ((intersection - i) * (points[i + 1].Y - points[i].Y)));
            IsIncrementalLassoDirty = true;
        }

        if (i > 0)
        {
            points.RemoveRange(0, i);
            IsIncrementalLassoDirty = true;
        }

        if (IsIncrementalLassoDirty)
        {
            var bounds = Rect.Empty;
            foreach (var point in points)
            {
                bounds.Union(point);
            }

            Bounds = bounds;
        }

        _hasLoop = true;
    }

    /// <summary>Finds where the segment from the last point to a new point crosses the path of the lasso.</summary>
    /// <param name="point">The new point.</param>
    /// <param name="crossingIndex">The fractional index of the crossing in the points.</param>
    /// <returns>Whether the segment crosses the path.</returns>
    private bool GetIntersectionWithExistingLasso(Point point, ref double crossingIndex)
    {
        var points = PointsList;
        var count = points.Count;
        var newRect = new Rect(points[count - 1], point);
        if (!_prevBounds.IntersectsWith(newRect))
        {
            return false;
        }

        for (var i = 0; i < count - LastSegmentOffset; i++)
        {
            if (!new Rect(points[i], points[i + 1]).IntersectsWith(newRect))
            {
                continue;
            }

            var s = FindIntersection(points[count - 1] - points[i], point - points[i], default, points[i + 1] - points[i]);
            if (s >= 0 && s <= 1)
            {
                crossingIndex = i + s;
                return true;
            }
        }

        return false;
    }
}

#nullable restore annotations
