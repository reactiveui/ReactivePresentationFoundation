// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/LassoHelper.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Turns the points of a lasso into equidistant dots, draws them and tells which points are inside the lasso.</summary>
internal sealed class InkCanvasLassoHelper
{
    /// <summary>The squared distance between two dots of the lasso.</summary>
    internal const double MinDistanceSquared = 49;

    /// <summary>The radius of a dot.</summary>
    private const double DotRadius = 2.5;

    /// <summary>The thickness of the circle around a dot.</summary>
    private const double DotCircumferenceThickness = 0.5;

    /// <summary>The percentage that is the whole.</summary>
    private const int FullPercentage = 100;

    /// <summary>The remainder of a percentage count from which the count is rounded up.</summary>
    private const int RoundingRemainder = 50;

    /// <summary>The brush of the dots.</summary>
    private static readonly Brush DotBrush = InkCanvasSelectionGeometry.Frozen(new SolidColorBrush(Colors.Orange));

    /// <summary>The pen of the circle around the dots.</summary>
    private static readonly Pen DotPen =
        InkCanvasSelectionGeometry.Frozen(new Pen(InkCanvasSelectionGeometry.Frozen(new SolidColorBrush(Colors.White)), DotCircumferenceThickness) { LineJoin = PenLineJoin.Round });

    /// <summary>The dots of the lasso.</summary>
    private readonly List<Point> _lasso = [];

    /// <summary>The bounds of the dots.</summary>
    private Rect _boundingBox = Rect.Empty;

    /// <summary>Gets the dots of the lasso.</summary>
    internal IReadOnlyList<Point> Dots => _lasso;

    /// <summary>Adds points to the lasso, which are turned into dots that are at least the dot distance apart.</summary>
    /// <param name="points">The points that were collected.</param>
    /// <returns>The dots that were added.</returns>
    internal Point[] AddPoints(List<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        List<Point> justAdded = [];
        foreach (var point in points)
        {
            if (_lasso.Count == 0)
            {
                AddDot(point, justAdded);
                continue;
            }

            var last = _lasso[^1];
            var last2next = point - last;
            var distanceSquared = last2next.LengthSquared;
            if (ScrollDoubleUtil.AreClose(MinDistanceSquared, distanceSquared))
            {
                AddDot(point, justAdded);
            }
            else if (MinDistanceSquared < distanceSquared)
            {
                var step = Math.Sqrt(MinDistanceSquared / distanceSquared);
                for (double index = step; index < 1; index += step)
                {
                    AddDot(last + (last2next * index), justAdded);
                }
            }
        }

        return [.. justAdded];
    }

    /// <summary>Draws the dots of the lasso.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    internal void Draw(DrawingContext drawingContext)
    {
        foreach (var dot in _lasso)
        {
            drawingContext.DrawEllipse(DotBrush, DotPen, dot, DotRadius, DotRadius);
        }
    }

    /// <summary>Determines whether enough of some points are inside the lasso.</summary>
    /// <param name="points">The points to test.</param>
    /// <param name="percentIntersect">The percentage of the points that has to be inside.</param>
    /// <returns><see langword="true"/> when enough points are inside.</returns>
    internal bool ArePointsInLasso(ReadOnlySpan<Point> points, int percentIntersect)
    {
        var marginCount = points.Length * percentIntersect / FullPercentage;
        if (marginCount == 0 || points.Length * percentIntersect % FullPercentage >= RoundingRemainder)
        {
            marginCount++;
        }

        var inside = 0;
        foreach (var point in points)
        {
            if (!Contains(point))
            {
                continue;
            }

            inside++;
            if (inside == marginCount)
            {
                break;
            }
        }

        return inside == marginCount;
    }

    /// <summary>Determines whether a point at the height of a vertex lies on that vertex or on the horizontal segment that ends in it.</summary>
    /// <param name="index">The index of the vertex.</param>
    /// <param name="previous">The previous vertex.</param>
    /// <param name="current">The vertex.</param>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when the point lies on the vertex or on the segment.</returns>
    private static bool IsOnHorizontalSegment(int index, Point previous, Point current, Point point)
    {
        if (ScrollDoubleUtil.AreClose(current.X, point.X))
        {
            return true;
        }

        return index != 0 && ScrollDoubleUtil.AreClose(previous.Y, point.Y)
            && ScrollDoubleUtil.GreaterThanOrClose(point.X, Math.Min(previous.X, current.X))
            && ScrollDoubleUtil.LessThanOrClose(point.X, Math.Max(previous.X, current.X));
    }

    /// <summary>Toggles the inside state when a segment crosses the line to the left of a point.</summary>
    /// <param name="index">The index of the end of the segment.</param>
    /// <param name="previous">The start of the segment.</param>
    /// <param name="current">The end of the segment.</param>
    /// <param name="point">The point.</param>
    /// <param name="isInside">Whether the point is inside so far.</param>
    /// <param name="isOnClosingSegment">Whether the point lies on the closing segment.</param>
    private static void CrossSegment(int index, Point previous, Point current, Point point, ref bool isInside, ref bool isOnClosingSegment)
    {
        if (ScrollDoubleUtil.GreaterThanOrClose(point.X, Math.Max(previous.X, current.X)))
        {
            isInside = !isInside;
            isOnClosingSegment |= index == 0 && ScrollDoubleUtil.AreClose(point.X, Math.Max(previous.X, current.X));
            return;
        }

        if (!ScrollDoubleUtil.GreaterThanOrClose(point.X, Math.Min(previous.X, current.X)))
        {
            return;
        }

        var segment = current - previous;
        var x = previous.X + (segment.X / segment.Y * (point.Y - previous.Y));
        if (!ScrollDoubleUtil.GreaterThanOrClose(point.X, x))
        {
            return;
        }

        isInside = !isInside;
        isOnClosingSegment |= index == 0 && ScrollDoubleUtil.AreClose(point.X, x);
    }

    /// <summary>Adds a dot.</summary>
    /// <param name="point">The dot.</param>
    /// <param name="justAdded">The dots that this call added.</param>
    private void AddDot(Point point, List<Point> justAdded)
    {
        justAdded.Add(point);
        _lasso.Add(point);
        _boundingBox.Union(point);
    }

    /// <summary>Determines whether a point is inside the lasso, which is closed from its last dot to its first.</summary>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when the point is inside.</returns>
    private bool Contains(Point point)
    {
        if (_lasso.Count == 0 || !_boundingBox.Contains(point))
        {
            return false;
        }

        var isHigher = false;
        for (var last = _lasso.Count - 1; last >= 0; last--)
        {
            if (!ScrollDoubleUtil.AreClose(_lasso[last].Y, point.Y))
            {
                isHigher = point.Y < _lasso[last].Y;
                break;
            }
        }

        var isInside = false;
        var isOnClosingSegment = false;
        var previous = _lasso[^1];
        for (var index = 0; index < _lasso.Count; index++)
        {
            var current = _lasso[index];
            if (ScrollDoubleUtil.AreClose(current.Y, point.Y))
            {
                if (IsOnHorizontalSegment(index, previous, current, point))
                {
                    isInside = true;
                    break;
                }
            }
            else if (isHigher != point.Y < current.Y)
            {
                isHigher = !isHigher;
                CrossSegment(index, previous, current, point, ref isInside, ref isOnClosingSegment);
            }

            previous = current;
        }

        return isInside && !isOnClosingSegment;
    }
}
