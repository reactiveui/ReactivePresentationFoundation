// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNode.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Adds the points that a node contributes to the two sides of the outline of a stroke whose tip has no transform.</summary>
internal readonly partial record struct StrokeNode
{
    /// <summary>The index of the last corner of a rectangular tip, which is next to the first corner.</summary>
    private const int LastCornerIndex = 3;

    /// <summary>The distance that the bounds of two nodes are grown by when they are tested for an intersection of their sides.</summary>
    private const double IntersectionMargin = 1.0;

    /// <summary>Finds the point where two lines cross, within the bounds of the segments that the lines run through.</summary>
    /// <param name="line1Start">The first point of the first line.</param>
    /// <param name="line1End">The second point of the first line.</param>
    /// <param name="line2Start">The first point of the second line.</param>
    /// <param name="line2End">The second point of the second line.</param>
    /// <returns>The crossing, the end of the first line when it ends where the second starts, or a point of NaN when they do not cross.</returns>
    internal static Point GetIntersection(Point line1Start, Point line1End, Point line2Start, Point line2End)
    {
        var a1 = line1End.Y - line1Start.Y;
        var b1 = line1Start.X - line1End.X;
        var c1 = (line1End.X * line1Start.Y) - (line1Start.X * line1End.Y);
        var a2 = line2End.Y - line2Start.Y;
        var b2 = line2Start.X - line2End.X;
        var c2 = (line2End.X * line2Start.Y) - (line2Start.X * line2End.Y);
        var d = (a1 * b2) - (a2 * b1);
        if (!DoubleUtil.IsExactlyEqual(d, 0.0))
        {
            var x = ((b1 * c2) - (b2 * c1)) / d;
            var y = ((a2 * c1) - (a1 * c2)) / d;
            if (IsWithinExtent(line1Start.X, line1End.X, x)
                && IsWithinExtent(line1Start.Y, line1End.Y, y)
                && IsWithinExtent(line2Start.X, line2End.X, x)
                && IsWithinExtent(line2Start.Y, line2End.Y, y))
            {
                return new(x, y);
            }
        }

        return (long)line1End.X == (long)line2Start.X && (long)line1End.Y == (long)line2Start.Y ? new(line1End.X, line1End.Y) : new(double.NaN, double.NaN);
    }

    /// <summary>Adds the points at the start of a segment of the outline: the corner at which the connecting quad starts on each side, and the corners of the tip between them.</summary>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    internal void GetPointsAtStartOfSegment(List<Point> firstSide, List<Point> secondSide)
    {
        if (!IsValid)
        {
            return;
        }

        if (IsEllipse)
        {
            var startNodeBounds = _operations.GetNodeBounds(_lastNode);
            firstSide.Add(_connectingQuad.D);
            firstSide.Add(StrokeRenderer.ArcToMarker);
            firstSide.Add(new(startNodeBounds.Width, startNodeBounds.Height));
            firstSide.Add(_connectingQuad.A);
            secondSide.Add(_connectingQuad.D);
            return;
        }

        AddRectangleStart(firstSide, secondSide);
    }

    /// <summary>Adds the points at the end of a segment of the outline: the corner at which the connecting quad ends on each side, and the corners of the tip between them.</summary>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    internal void GetPointsAtEndOfSegment(List<Point> firstSide, List<Point> secondSide)
    {
        if (!IsValid)
        {
            return;
        }

        var quad = _connectingQuad;
        if (IsEllipse)
        {
            var bounds = GetBounds();
            firstSide.Add(quad.B);
            firstSide.Add(StrokeRenderer.ArcToMarker);
            firstSide.Add(new(bounds.Width, bounds.Height));
            firstSide.Add(quad.C);
            return;
        }

        var vertices = _operations.GetVertices();
        var i = FindVertex(_thisNode, vertices, quad.B);
        if (i < 0)
        {
            return;
        }

        firstSide.Add(quad.B);

        // Walk on to the C corner, adding the corners in between to the first side.
        for (var j = 1; j <= vertices.Length; j++)
        {
            var point = GetVertexPosition(_thisNode, vertices[(i + j) % vertices.Length]);
            if (point == quad.C)
            {
                break;
            }

            firstSide.Add(point);
        }

        secondSide.Add(quad.C);
    }

    /// <summary>Adds the points where the connecting quad of the previous node meets the connecting quad of this node, on both sides of the outline.</summary>
    /// <param name="previous">The previous node, whose quad ends where the quad of this node starts.</param>
    /// <param name="angleBetweenNodes">The change of direction between the two quads in degrees.</param>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    /// <param name="missingIntersection">Receives whether the sides of the quads do not meet, in which case the outline has to end at the previous node.</param>
    internal void GetPointsAtMiddleSegment(in StrokeNode previous, double angleBetweenNodes, List<Point> firstSide, List<Point> secondSide, out bool missingIntersection)
    {
        missingIntersection = false;
        if (!IsValid || !previous.IsValid)
        {
            return;
        }

        var quad1 = previous._connectingQuad;
        if (quad1.IsEmpty)
        {
            return;
        }

        var quad2 = _connectingQuad;
        if (quad2.IsEmpty)
        {
            return;
        }

        if (IsEllipse)
        {
            missingIntersection = !AddEllipseMiddle(previous, angleBetweenNodes, quad1, quad2, firstSide, secondSide);
            return;
        }

        missingIntersection = !AddRectangleMiddle(previous, quad1, quad2, firstSide, secondSide);
    }

    /// <summary>Finds the corner of the tip of a node that lies at a point.</summary>
    /// <param name="node">The node.</param>
    /// <param name="vertices">The corners of the tip, relative to the node.</param>
    /// <param name="target">The point to look for.</param>
    /// <returns>The index of the corner, or minus one when no corner lies there.</returns>
    private static int FindVertex(in StrokeNodeData node, Vector[] vertices, Point target)
    {
        for (var i = 0; i < vertices.Length; i++)
        {
            if (GetVertexPosition(node, vertices[i]) == target)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the position of a corner of the tip of a node, which the pressure scales.</summary>
    /// <param name="node">The node.</param>
    /// <param name="vertex">The corner of the tip, relative to the node.</param>
    /// <returns>The position of the corner.</returns>
    private static Point GetVertexPosition(in StrokeNodeData node, Vector vertex) => node.Position + (vertex * node.PressureFactor);

    /// <summary>Determines whether a coordinate lies between two coordinates after they are rounded outwards to whole numbers.</summary>
    /// <param name="first">The first coordinate of the extent.</param>
    /// <param name="second">The second coordinate of the extent.</param>
    /// <param name="value">The coordinate to test.</param>
    /// <returns>Whether the coordinate lies within the extent.</returns>
    private static bool IsWithinExtent(double first, double second, double value)
    {
        var min = first < second ? Math.Floor(first) : Math.Floor(second);
        var max = first < second ? Math.Ceiling(second) : Math.Ceiling(first);
        return min <= value && value <= max;
    }

    /// <summary>Determines whether two corners of a rectangular tip follow each other against the order that the tip is walked in, so that both lie on the outline.</summary>
    /// <param name="first">The index of the first corner.</param>
    /// <param name="second">The index of the second corner.</param>
    /// <returns>Whether the corners are in that order.</returns>
    private static bool IsCornerSequence(int first, int second) =>
        (first == 0 && second == LastCornerIndex) || ((first != LastCornerIndex || second != 0) && first > second);

    /// <summary>Adds the arc that joins the second sides of two quads, in reverse because the second side is walked backwards when it is drawn.</summary>
    /// <param name="quad1">The connecting quad of the previous node.</param>
    /// <param name="quad2">The connecting quad of this node.</param>
    /// <param name="node2Bounds">The bounds of the node the quads meet at.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    private static void AddSecondSideArc(in Quad quad1, in Quad quad2, Rect node2Bounds, List<Point> secondSide)
    {
        secondSide.Add(quad1.C);
        if (quad1.C == quad2.D)
        {
            return;
        }

        secondSide.Add(new(node2Bounds.Width, node2Bounds.Height));
        secondSide.Add(StrokeRenderer.ArcToMarker);
        secondSide.Add(quad2.D);
    }

    /// <summary>Adds the crossing of two sides of quads, if it lies near the nodes.</summary>
    /// <param name="line1Start">The first point of the side of the first quad.</param>
    /// <param name="line1End">The second point of the side of the first quad.</param>
    /// <param name="line2Start">The first point of the side of the second quad.</param>
    /// <param name="line2End">The second point of the side of the second quad.</param>
    /// <param name="node1Bounds">The bounds of the first node.</param>
    /// <param name="node2Bounds">The bounds of the second node.</param>
    /// <param name="points">Receives the crossing.</param>
    /// <returns>Whether the crossing lies near the nodes.</returns>
    private static bool AddIntersection(Point line1Start, Point line1End, Point line2Start, Point line2End, Rect node1Bounds, Rect node2Bounds, List<Point> points)
    {
        var intersection = GetIntersection(line1Start, line1End, line2Start, line2End);
        var union = Rect.Union(node1Bounds, node2Bounds);
        union.Inflate(IntersectionMargin, IntersectionMargin);
        if (!union.Contains(intersection))
        {
            return false;
        }

        points.Add(intersection);
        return true;
    }

    /// <summary>Adds the points of one side where the quads of two nodes with a polygonal tip meet.</summary>
    /// <param name="join">The sides of the quads, the corners of the tip that they touch, and the corners where they arrive and leave.</param>
    /// <param name="node3Rect">The bounds of this node, which covers points that would not show.</param>
    /// <param name="node12">The bounds of the previous two nodes, grown by a margin.</param>
    /// <param name="points">Receives the points of the side.</param>
    /// <returns>Whether the sides met, which is false when the outline has to end at the previous node.</returns>
    private static bool AddRectangleSide(in SideJoin join, Rect node3Rect, Rect node12, List<Point> points)
    {
        if (join.FirstIndex == join.SecondIndex)
        {
            // The connection is the same, so its corner is the point of the outline.
            if (!node3Rect.Contains(join.Arrival))
            {
                points.Add(join.Arrival);
            }

            return true;
        }

        if (IsCornerSequence(join.FirstIndex, join.SecondIndex))
        {
            AddCorners(join.Arrival, join.Departure, node3Rect, points);
            return true;
        }

        var intersection = GetIntersection(join.Line1Start, join.Line1End, join.Line2Start, join.Line2End);
        if (!node12.Contains(intersection))
        {
            return false;
        }

        points.Add(intersection);
        return true;
    }

    /// <summary>Adds the corners that a side of a quad arrives at and leaves from, unless this node covers them.</summary>
    /// <param name="arrival">The corner at which the first quad arrives.</param>
    /// <param name="departure">The corner at which the second quad leaves.</param>
    /// <param name="node3Rect">The bounds of this node.</param>
    /// <param name="points">Receives the corners.</param>
    private static void AddCorners(Point arrival, Point departure, Rect node3Rect, List<Point> points)
    {
        if (!node3Rect.Contains(arrival))
        {
            points.Add(arrival);
        }

        if (!node3Rect.Contains(departure))
        {
            points.Add(departure);
        }
    }

    /// <summary>Adds the points at the start of a segment of a node with a polygonal tip.</summary>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    private void AddRectangleStart(List<Point> firstSide, List<Point> secondSide)
    {
        var quad = _connectingQuad;
        var endNodeRect = _operations.GetNodeBounds(_thisNode);
        var vertices = _operations.GetVertices();

        // Look for the D corner first. The first side always starts with it, unless it lies in the end node.
        var i = FindVertex(_lastNode, vertices, quad.D);
        if (i < 0)
        {
            return;
        }

        var startsInEndNode = true;
        if (!endNodeRect.Contains(quad.D))
        {
            startsInEndNode = false;
            firstSide.Add(quad.D);
            secondSide.Add(quad.D);
        }

        // Then walk on to the A corner, adding the corners in between unless the end node already covers them.
        for (var j = 1; j <= vertices.Length; j++)
        {
            var point = GetVertexPosition(_lastNode, vertices[(i + j) % vertices.Length]);
            if (!endNodeRect.Contains(point))
            {
                firstSide.Add(point);
            }

            if (startsInEndNode)
            {
                startsInEndNode = false;
                secondSide.Add(point);
            }

            if (point == quad.A)
            {
                break;
            }
        }
    }

    /// <summary>Adds the points that join the quads of two nodes with an elliptical tip.</summary>
    /// <param name="previous">The previous node.</param>
    /// <param name="angleBetweenNodes">The change of direction between the two quads in degrees.</param>
    /// <param name="quad1">The connecting quad of the previous node.</param>
    /// <param name="quad2">The connecting quad of this node.</param>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    /// <returns>Whether the sides met, which is false when the outline has to end at the previous node.</returns>
    private bool AddEllipseMiddle(in StrokeNode previous, double angleBetweenNodes, in Quad quad1, in Quad quad2, List<Point> firstSide, List<Point> secondSide)
    {
        var node1Bounds = _operations.GetNodeBounds(previous._lastNode);
        var node2Bounds = _operations.GetNodeBounds(_lastNode);
        if (DoubleUtil.IsExactlyEqual(angleBetweenNodes, 0.0) || (quad1.B == quad2.A && quad1.C == quad2.D))
        {
            // The quads connect, so their corners are the points of the outline.
            firstSide.Add(quad1.B);
            secondSide.Add(quad1.C);
            return true;
        }

        if (angleBetweenNodes > 0.0)
        {
            // The stroke turned towards the first side, where the quads cross. The second side follows the arc of the node.
            if (quad1.B == quad2.A)
            {
                firstSide.Add(quad1.B);
            }
            else if (!AddIntersection(quad1.A, quad1.B, quad2.A, quad2.B, node1Bounds, node2Bounds, firstSide))
            {
                return false;
            }

            AddSecondSideArc(quad1, quad2, node2Bounds, secondSide);
            return true;
        }

        // The stroke turned towards the second side, where the quads cross. The first side follows the arc of the node.
        if (quad1.C == quad2.D)
        {
            secondSide.Add(quad1.C);
        }
        else if (!AddIntersection(quad1.D, quad1.C, quad2.D, quad2.C, node1Bounds, node2Bounds, secondSide))
        {
            return false;
        }

        if (quad1.B == quad2.A)
        {
            firstSide.Add(quad1.B);
            return true;
        }

        firstSide.Add(quad1.B);
        firstSide.Add(StrokeRenderer.ArcToMarker);
        firstSide.Add(new(node2Bounds.Width, node2Bounds.Height));
        firstSide.Add(quad2.A);
        return true;
    }

    /// <summary>Adds the points that join the quads of two nodes with a polygonal tip.</summary>
    /// <param name="previous">The previous node.</param>
    /// <param name="quad1">The connecting quad of the previous node.</param>
    /// <param name="quad2">The connecting quad of this node.</param>
    /// <param name="firstSide">Receives the points of the first side.</param>
    /// <param name="secondSide">Receives the points of the second side.</param>
    /// <returns>Whether the sides met, which is false when the outline has to end at the previous node.</returns>
    private bool AddRectangleMiddle(in StrokeNode previous, in Quad quad1, in Quad quad2, List<Point> firstSide, List<Point> secondSide)
    {
        var vertices = _operations.GetVertices();
        var indexA = FindVertex(_lastNode, vertices, quad2.A);
        var indexB = FindVertex(_lastNode, vertices, quad1.B);
        var indexC = FindVertex(_lastNode, vertices, quad1.C);
        var indexD = FindVertex(_lastNode, vertices, quad2.D);
        if (indexA < 0 || indexB < 0 || indexC < 0 || indexD < 0)
        {
            return true;
        }

        var node3Rect = _operations.GetNodeBounds(_thisNode);
        var node12 = Rect.Union(_operations.GetNodeBounds(previous._lastNode), _operations.GetNodeBounds(_lastNode));
        node12.Inflate(IntersectionMargin, IntersectionMargin);
        var join1 = new SideJoin
        {
            Line1Start = quad1.A,
            Line1End = quad1.B,
            Line2Start = quad2.A,
            Line2End = quad2.B,
            FirstIndex = indexA,
            SecondIndex = indexB,
            Arrival = quad1.B,
            Departure = quad2.A,
        };
        var join2 = new SideJoin
        {
            Line1Start = quad1.D,
            Line1End = quad1.C,
            Line2Start = quad2.D,
            Line2End = quad2.C,
            FirstIndex = indexC,
            SecondIndex = indexD,
            Arrival = quad1.C,
            Departure = quad2.D,
        };
        return AddRectangleSide(join1, node3Rect, node12, firstSide) && AddRectangleSide(join2, node3Rect, node12, secondSide);
    }

    /// <summary>Holds the sides of two quads that meet at a node with a polygonal tip, and the corners of the tip that they touch.</summary>
    private readonly record struct SideJoin
    {
        /// <summary>Gets the first point of the side of the first quad.</summary>
        internal Point Line1Start { get; init; }

        /// <summary>Gets the second point of the side of the first quad.</summary>
        internal Point Line1End { get; init; }

        /// <summary>Gets the first point of the side of the second quad.</summary>
        internal Point Line2Start { get; init; }

        /// <summary>Gets the second point of the side of the second quad.</summary>
        internal Point Line2End { get; init; }

        /// <summary>Gets the index of the corner of the tip that is tested first: where the second quad leaves the first side, and where the first quad arrives at the second side.</summary>
        internal int FirstIndex { get; init; }

        /// <summary>Gets the index of the corner of the tip that is tested second.</summary>
        internal int SecondIndex { get; init; }

        /// <summary>Gets the corner at which the first quad arrives at the side.</summary>
        internal Point Arrival { get; init; }

        /// <summary>Gets the corner at which the second quad leaves the side.</summary>
        internal Point Departure { get; init; }
    }
}

#nullable restore annotations
