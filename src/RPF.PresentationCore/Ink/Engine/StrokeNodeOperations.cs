// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations.cs.
using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Calculates with the polygonal tip of a stroke: its bounds and contour at a node, the quad that connects two nodes, and hit tests against them.</summary>
internal partial class StrokeNodeOperations
{
    /// <summary>The pressure factor of a node whose tip is not scaled.</summary>
    private const double UnscaledPressure = 1;

    /// <summary>Stores the vertices of the tip, relative to the position of a node.</summary>
    private readonly Vector[] _vertices;

    /// <summary>Stores the bounds of the tip around the origin, which are calculated when they are first needed.</summary>
    private Rect _shapeBounds = Rect.Empty;

    /// <summary>Initializes a new instance of the <see cref="StrokeNodeOperations"/> class.</summary>
    /// <param name="nodeShape">The shape of the tip.</param>
    internal StrokeNodeOperations(StylusShape nodeShape)
    {
        _vertices = nodeShape.GetVerticesAsVectors();
    }

    /// <summary>Gets a value indicating whether the tip is an ellipse, which the elliptical operations override.</summary>
    internal virtual bool IsNodeShapeEllipse => false;

    /// <summary>Creates the operations for the shape of a tip.</summary>
    /// <param name="nodeShape">The shape of the tip.</param>
    /// <returns>The elliptical operations for an ellipse, and the polygonal operations for any other shape.</returns>
    internal static StrokeNodeOperations CreateInstance(StylusShape nodeShape)
    {
        ArgumentNullException.ThrowIfNull(nodeShape);
        return nodeShape.IsEllipse ? new EllipticalNodeOperations(nodeShape) : new StrokeNodeOperations(nodeShape);
    }

    /// <summary>Gets the bounds of the tip at a node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The bounds, scaled by the pressure of the node and moved to its position.</returns>
    internal Rect GetNodeBounds(in StrokeNodeData node)
    {
        if (_shapeBounds.IsEmpty)
        {
            foreach (var vertex in _vertices)
            {
                _shapeBounds.Union((Point)vertex);
            }
        }

        var boundingBox = _shapeBounds;
        double pressureFactor = node.PressureFactor;
        if (!DoubleUtil.AreClose(pressureFactor, UnscaledPressure))
        {
            boundingBox = new(
                _shapeBounds.X * pressureFactor,
                _shapeBounds.Y * pressureFactor,
                _shapeBounds.Width * pressureFactor,
                _shapeBounds.Height * pressureFactor);
        }

        boundingBox.Location += (Vector)node.Position;
        return boundingBox;
    }

    /// <summary>Gets the vertices of the tip, as vectors from its centre at full pressure.</summary>
    /// <returns>The vertices, which the caller must not change.</returns>
    internal Vector[] GetVertices() => _vertices;

    /// <summary>Adds the points of the contour of the tip at a node to a buffer.</summary>
    /// <param name="node">The node.</param>
    /// <param name="pointBuffer">The buffer to add the points to.</param>
    internal void GetNodeContourPoints(in StrokeNodeData node, List<Point> pointBuffer)
    {
        double pressureFactor = node.PressureFactor;
        var scaled = !DoubleUtil.AreClose(pressureFactor, UnscaledPressure);
        foreach (var vertex in _vertices)
        {
            pointBuffer.Add(node.Position + (scaled ? vertex * pressureFactor : vertex));
        }
    }

    /// <summary>Gets the segments of the contour of a node, which follow the quad that connects it to the previous node when there is one.</summary>
    /// <param name="node">The node.</param>
    /// <param name="quad">The quad that connects the node to the previous node, or an empty quad.</param>
    /// <returns>The segments in order.</returns>
    internal virtual IEnumerable<ContourSegment> GetContourSegments(StrokeNodeData node, Quad quad) =>
        quad.IsEmpty ? GetPolygonSegments(node) : GetConnectedSegments(node, quad);

    /// <summary>Gets the segments of the contour of a node without the quad that connects it to its predecessor.</summary>
    /// <param name="beginNode">The previous node, or an empty node.</param>
    /// <param name="endNode">The node.</param>
    /// <returns>The segments in order.</returns>
    internal virtual IEnumerable<ContourSegment> GetNonBezierContourSegments(StrokeNodeData beginNode, StrokeNodeData endNode)
    {
        var quad = beginNode.IsEmpty ? Quad.Empty : GetConnectingQuad(beginNode, endNode);
        return GetContourSegments(endNode, quad);
    }

    /// <summary>Gets the quad that connects the tips of two nodes: its first side is the tangent on the left, and its third side the tangent on the right.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>The quad, or an empty quad when one tip covers the other or the nodes are at the same position.</returns>
    internal virtual Quad GetConnectingQuad(in StrokeNodeData beginNode, in StrokeNodeData endNode)
    {
        if (CannotConnect(beginNode, endNode))
        {
            return Quad.Empty;
        }

        QuadSides sides = default;
        var spine = endNode.Position - beginNode.Position;
        double pressureDelta = endNode.PressureFactor - beginNode.PressureFactor;
        for (var i = 0; i < _vertices.Length && !(sides.FoundAb && sides.FoundCd); i++)
        {
            var connection = spine + (_vertices[i] * pressureDelta);
            if (pressureDelta != 0 && IsZeroVector(connection))
            {
                return Quad.Empty;
            }

            RecordSides(i, connection, beginNode, endNode, ref sides);
        }

        if (!sides.FoundAb || !sides.FoundCd)
        {
            return Quad.Empty;
        }

        var quad = new Quad(sides.A, sides.B, sides.C, sides.D);
        return IsCollapsed(quad, pressureDelta) ? Quad.Empty : quad;
    }

    /// <summary>Determines whether a tip hit by the segments of a contour, which is the contour of another node, touches the tips of two nodes and the quad between them.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="quad">The quad that connects the nodes, or an empty quad.</param>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <returns>Whether the contour touches or encloses the area of the nodes.</returns>
    internal virtual bool HitTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, IEnumerable<ContourSegment> hitContour) =>
        quad.IsEmpty ? HitTestPolygonContourSegments(hitContour, beginNode, endNode) : HitTestInkContour(hitContour, quad, beginNode, endNode);

    /// <summary>Determines whether no quad connects two nodes because one of them is empty or both are at the same position.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>Whether the nodes cannot be connected.</returns>
    private static bool CannotConnect(in StrokeNodeData beginNode, in StrokeNodeData endNode) =>
        beginNode.IsEmpty || endNode.IsEmpty || DoubleUtil.AreClose(beginNode.Position, endNode.Position);

    /// <summary>Determines whether both components of a vector are zero.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>Whether the vector is the zero vector.</returns>
    private static bool IsZeroVector(Vector vector) => vector.X == 0 && vector.Y == 0;

    /// <summary>Determines whether a quad of two nodes of different pressure has no area.</summary>
    /// <param name="quad">The quad.</param>
    /// <param name="pressureDelta">The difference between the pressure factors of the nodes.</param>
    /// <returns>Whether the quad is flat although the pressure differs.</returns>
    private static bool IsCollapsed(in Quad quad, double pressureDelta) =>
        pressureDelta != 0 && Vector.Determinant(quad.B - quad.A, quad.D - quad.A) == 0;

    /// <summary>Records the corners of the quad that lie on the tip at a vertex, when the vertex is where a side of the quad touches the tip.</summary>
    /// <param name="i">The index of the vertex.</param>
    /// <param name="connection">The vector from the vertex at the first node to the vertex at the second node.</param>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="sides">The sides found so far, which receive the corners.</param>
    private void RecordSides(int i, Vector connection, in StrokeNodeData beginNode, in StrokeNodeData endNode, ref QuadSides sides)
    {
        var count = _vertices.Length;
        var goingToLeft = WhereIsVectorAboutVector(connection, _vertices[(i + 1) % count] - _vertices[i]) == HitResult.Left;
        var comingFrom = WhereIsVectorAboutVector(_vertices[i] - _vertices[(i + count - 1) % count], connection);
        if (goingToLeft && !sides.FoundAb && comingFrom != HitResult.Right)
        {
            sides.FoundAb = true;
            sides.A = beginNode.Position + (_vertices[i] * beginNode.PressureFactor);
            sides.B = endNode.Position + (_vertices[i] * endNode.PressureFactor);
        }
        else if (!goingToLeft && !sides.FoundCd && comingFrom == HitResult.Right)
        {
            sides.FoundCd = true;
            sides.C = endNode.Position + (_vertices[i] * endNode.PressureFactor);
            sides.D = beginNode.Position + (_vertices[i] * beginNode.PressureFactor);
        }
    }

    /// <summary>Gets the segments of the contour of a node that has no connecting quad.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The segments between the vertices of the tip, in order.</returns>
    private IEnumerable<ContourSegment> GetPolygonSegments(StrokeNodeData node)
    {
        var vertex = node.Position + (_vertices[^1] * node.PressureFactor);
        for (var i = 0; i < _vertices.Length; i++)
        {
            var nextVertex = node.Position + (_vertices[i] * node.PressureFactor);
            yield return new ContourSegment(vertex, nextVertex);
            vertex = nextVertex;
        }
    }

    /// <summary>Gets the segments of the contour of a node that is connected to its predecessor: the outer sides of the quad and the part of the tip that lies beyond it.</summary>
    /// <param name="node">The node.</param>
    /// <param name="quad">The quad that connects the node to its predecessor.</param>
    /// <returns>The segments in order.</returns>
    private IEnumerable<ContourSegment> GetConnectedSegments(StrokeNodeData node, Quad quad)
    {
        yield return new ContourSegment(quad.A, quad.B);
        var count = _vertices.Length;
        for (var i = 0; i < count; i++)
        {
            var vertex = node.Position + (_vertices[i] * node.PressureFactor);
            if (vertex != quad.B)
            {
                continue;
            }

            for (var j = 0; j < count && vertex != quad.C; j++)
            {
                i = (i + 1) % count;
                var nextVertex = node.Position + (_vertices[i] * node.PressureFactor);
                yield return new ContourSegment(vertex, nextVertex);
                vertex = nextVertex;
            }

            break;
        }

        yield return new ContourSegment(quad.C, quad.D);
        yield return new ContourSegment(quad.D, quad.A);
    }

    /// <summary>Determines whether a contour touches the tip of a node that has no connecting quad.</summary>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>Whether a segment touches the tip, or the tip lies inside the contour.</returns>
    private bool HitTestPolygonContourSegments(IEnumerable<ContourSegment> hitContour, in StrokeNodeData beginNode, in StrokeNodeData endNode)
    {
        var node = beginNode.IsEmpty || endNode.PressureFactor > beginNode.PressureFactor ? endNode : beginNode;
        var position = node.Position;
        double pressureFactor = node.PressureFactor;
        var isInside = true;
        foreach (var hitSegment in hitContour)
        {
            var hitBegin = hitSegment.Begin - position;
            var hitEnd = hitBegin + hitSegment.Vector;
            if (!DoubleUtil.AreClose(pressureFactor, UnscaledPressure))
            {
                hitBegin /= pressureFactor;
                hitEnd /= pressureFactor;
            }

            if (HitTestPolygonSegment(_vertices, hitBegin, hitEnd))
            {
                return true;
            }

            if (isInside && WhereIsVectorAboutVector(position - hitSegment.Begin, hitSegment.Vector) != HitResult.Right)
            {
                isInside = false;
            }
        }

        return isInside;
    }

    /// <summary>Determines whether a contour touches the tips of two nodes and the quad between them.</summary>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>Whether a segment touches the area, or the area lies inside the contour.</returns>
    private bool HitTestInkContour(IEnumerable<ContourSegment> hitContour, in Quad quad, in StrokeNodeData beginNode, in StrokeNodeData endNode)
    {
        var isInside = true;
        foreach (var hitSegment in hitContour)
        {
            var hitBegin = hitSegment.Begin - beginNode.Position;
            var walk = new ContourWalk(hitBegin, hitBegin + hitSegment.Vector);
            var hitResult = WhereIsSegmentAboutSegment(walk.HitBegin, walk.HitEnd, quad.C - beginNode.Position, quad.D - beginNode.Position);
            if (hitResult != HitResult.Left && HitTestAlongInkContour(beginNode, endNode, quad, ref walk, hitResult))
            {
                return true;
            }

            if (isInside)
            {
                isInside = WhereIsVectorAboutVector(-walk.HitBegin, hitSegment.Vector) == HitResult.Right;
            }
        }

        return isInside;
    }

    /// <summary>Walks along the contour of the area of two nodes and tests a segment against each edge.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="walk">The segment relative to the first node, which is moved to the second node while walking.</param>
    /// <param name="firstResult">The position of the segment about the side of the quad that closes the area.</param>
    /// <returns>Whether the segment touches the contour or lies inside the area.</returns>
    private bool HitTestAlongInkContour(in StrokeNodeData beginNode, in StrokeNodeData endNode, in Quad quad, ref ContourWalk walk, HitResult firstResult)
    {
        walk.Result = firstResult;
        walk.LastResult = firstResult;
        walk.Index = FindVertexOnQuad(beginNode, quad.D, beginNode.PressureFactor, out var vertex);
        walk.Vertex = vertex;
        var status = WalkSide(beginNode.Position, quad.A, beginNode.PressureFactor, ref walk);
        if (status == WalkStatus.Completed)
        {
            MoveToSecondNode(beginNode, endNode, quad, ref walk);
            status = WalkSide(endNode.Position, quad.C, endNode.PressureFactor, ref walk);
        }

        return status switch
        {
            WalkStatus.Hit => true,
            WalkStatus.Outside => false,
            _ => !IsOutside(firstResult, walk.Result),
        };
    }

    /// <summary>Walks along the vertices of the tip of one node until a corner of the quad, and tests the segment against each edge.</summary>
    /// <param name="nodePosition">The position of the node.</param>
    /// <param name="end">The corner of the quad where the walk ends.</param>
    /// <param name="pressureFactor">The scale of the tip.</param>
    /// <param name="walk">The walk, which is advanced.</param>
    /// <returns>Whether the segment hits an edge, leaves the area, or the walk completed.</returns>
    private WalkStatus WalkSide(Point nodePosition, Point end, double pressureFactor, ref ContourWalk walk)
    {
        for (var count = _vertices.Length; nodePosition + walk.Vertex != end && count != 0; count--)
        {
            walk.Index = (walk.Index + 1) % _vertices.Length;
            var nextVertex = _vertices[walk.Index] * pressureFactor;
            walk.Result = WhereIsSegmentAboutSegment(walk.HitBegin, walk.HitEnd, walk.Vertex, nextVertex);
            if (walk.Result == HitResult.Hit)
            {
                return WalkStatus.Hit;
            }

            if (IsOutside(walk.Result, walk.LastResult))
            {
                return WalkStatus.Outside;
            }

            walk.LastResult = walk.Result;
            walk.Vertex = nextVertex;
        }

        return WalkStatus.Completed;
    }

    /// <summary>Finds the index of the vertex of a node that lies on a corner of the quad.</summary>
    /// <param name="node">The node.</param>
    /// <param name="corner">The corner of the quad.</param>
    /// <param name="pressureFactor">The scale of the tip.</param>
    /// <param name="vertex">The vertex relative to the node, or the last vertex when no vertex lies on the corner.</param>
    /// <returns>The index of the vertex.</returns>
    private int FindVertexOnQuad(in StrokeNodeData node, Point corner, double pressureFactor, out Vector vertex)
    {
        var index = 0;
        vertex = default;
        for (; index < _vertices.Length; index++)
        {
            vertex = _vertices[index] * pressureFactor;
            if (DoubleUtil.AreClose(node.Position + vertex, corner))
            {
                break;
            }
        }

        return index;
    }

    /// <summary>Moves the walk along the contour from the first node to the second node, and finds the vertex of the second node where the quad begins.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="walk">The walk, which receives the segment, the vertex and the index relative to the second node.</param>
    private void MoveToSecondNode(in StrokeNodeData beginNode, in StrokeNodeData endNode, in Quad quad, ref ContourWalk walk)
    {
        var spineVector = endNode.Position - beginNode.Position;
        walk.Vertex -= spineVector;
        walk.HitBegin -= spineVector;
        walk.HitEnd -= spineVector;
        double pressureFactor = endNode.PressureFactor;
        for (var count = _vertices.Length; !DoubleUtil.AreClose(endNode.Position + (_vertices[walk.Index] * pressureFactor), quad.B) && count != 0; count--)
        {
            walk.Index = (walk.Index + 1) % _vertices.Length;
        }

        walk.Index--;
    }
}

#nullable restore annotations
