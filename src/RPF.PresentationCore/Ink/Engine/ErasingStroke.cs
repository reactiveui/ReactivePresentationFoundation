// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/ErasingStroke.cs.
using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Represents the path that an eraser follows as the nodes of a stroke, and tests which strokes it touches.</summary>
internal sealed class ErasingStroke
{
    /// <summary>The squared distance below which a point that lies on the line of its neighbours is dropped.</summary>
    private const double CollinearTolerance = 0.1F;

    /// <summary>The number of points that a path needs to be filtered.</summary>
    private const int FirstSegmentPoints = 2;

    /// <summary>Stores the nodes of the eraser.</summary>
    private readonly List<StrokeNode> _erasingStrokeNodes = [];

    /// <summary>Stores the iterator that makes the nodes of the eraser.</summary>
    private StrokeNodeIterator _nodeIterator;

    /// <summary>Stores the bounds of the eraser along its path.</summary>
    private Rect _bounds = Rect.Empty;

    /// <summary>Initializes a new instance of the <see cref="ErasingStroke"/> class.</summary>
    /// <param name="erasingShape">The shape of the eraser.</param>
    internal ErasingStroke(StylusShape erasingShape)
    {
        _nodeIterator = new(erasingShape);
    }

    /// <summary>Initializes a new instance of the <see cref="ErasingStroke"/> class with a path.</summary>
    /// <param name="erasingShape">The shape of the eraser.</param>
    /// <param name="path">The points of the path.</param>
    internal ErasingStroke(StylusShape erasingShape, IEnumerable<Point> path)
        : this(erasingShape)
    {
        MoveTo(path);
    }

    /// <summary>Gets the bounds of the eraser along its path.</summary>
    internal Rect Bounds => _bounds;

    /// <summary>Sets the path of the eraser.</summary>
    /// <param name="path">The points of the path.</param>
    internal void MoveTo(IEnumerable<Point> path)
    {
        var points = IEnumerablePointHelper.GetPointArray(path);
        _erasingStrokeNodes.Clear();
        _bounds = Rect.Empty;
        _nodeIterator = _nodeIterator.GetIteratorForNextSegment(points.Length > 1 ? FilterPoints(points) : points);
        for (var i = 0; i < _nodeIterator.Count; i++)
        {
            var strokeNode = _nodeIterator[i];
            _bounds.Union(strokeNode.GetBoundsConnected());
            _erasingStrokeNodes.Add(strokeNode);
        }
    }

    /// <summary>Determines whether the eraser touches the nodes of a stroke.</summary>
    /// <param name="iterator">The nodes of the stroke.</param>
    /// <returns>Whether the eraser touches the stroke.</returns>
    internal bool HitTest(StrokeNodeIterator iterator)
    {
        if (_erasingStrokeNodes.Count == 0)
        {
            return false;
        }

        var inkSegmentBounds = Rect.Empty;
        for (var i = 0; i < iterator.Count; i++)
        {
            var inkStrokeNode = iterator[i];
            inkSegmentBounds.Union(inkStrokeNode.GetBounds());
            if (inkSegmentBounds.IntersectsWith(_bounds) && IsTouchedByEraser(inkStrokeNode, inkSegmentBounds))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether the point at the end of a vector lies on the line through the origin and another vector, between them.</summary>
    /// <param name="begin">The vector to the previous point.</param>
    /// <param name="end">The vector to the next point.</param>
    /// <returns>Whether the points are collinear.</returns>
    private static bool IsCollinear(Vector begin, Vector end)
    {
        var findex = StrokeNodeOperations.GetProjectionFIndex(begin, end);
        return DoubleUtil.IsBetweenZeroAndOne(findex) && (begin + ((end - begin) * findex)).LengthSquared < CollinearTolerance;
    }

    /// <summary>Determines whether a node of the stroke is touched by a node of the eraser that lies within bounds.</summary>
    /// <param name="inkStrokeNode">The node of the stroke.</param>
    /// <param name="inkSegmentBounds">The bounds of the stroke up to the node.</param>
    /// <returns>Whether the node is touched.</returns>
    private bool IsTouchedByEraser(in StrokeNode inkStrokeNode, Rect inkSegmentBounds)
    {
        foreach (var erasingStrokeNode in _erasingStrokeNodes)
        {
            if (inkSegmentBounds.IntersectsWith(erasingStrokeNode.GetBoundsConnected()) && erasingStrokeNode.HitTest(inkStrokeNode))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Drops the points of a path that lie on the line between their neighbours, and the points that repeat their predecessor.</summary>
    /// <param name="path">The points of the path, of which there are at least two.</param>
    /// <returns>The remaining points.</returns>
    private Point[] FilterPoints(Point[] path)
    {
        var newPath = new List<Point> { path[0] };
        Point back2;
        Point back1;
        int i;
        if (_nodeIterator.Count == 0)
        {
            newPath.Add(path[1]);
            back2 = path[0];
            back1 = path[1];
            i = FirstSegmentPoints;
        }
        else
        {
            back2 = _nodeIterator[_nodeIterator.Count - 1].Position;
            back1 = path[0];
            i = 1;
        }

        while (i < path.Length)
        {
            if (DoubleUtil.AreClose(back1, path[i]))
            {
                i++;
                continue;
            }

            if (IsCollinear(back2 - back1, path[i] - back1))
            {
                newPath[^1] = path[i];
                back1 = path[i];
            }
            else
            {
                newPath.Add(path[i]);
                back2 = back1;
                back1 = path[i];
            }

            i++;
        }

        return [.. newPath];
    }
}

#nullable restore annotations
