// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Finds where a hitting segment or contour cuts the polygonal tip of a stroke.</summary>
internal partial class StrokeNodeOperations
{
    /// <summary>The number of nodes of a segment of the stroke.</summary>
    private const int SegmentNodeCount = 2;

    /// <summary>Gets the point on a line through two points that lies nearest to the origin.</summary>
    /// <param name="begin">A point on the line.</param>
    /// <param name="end">Another point on the line.</param>
    /// <returns>The nearest point.</returns>
    internal static Vector GetProjection(Vector begin, Vector end)
    {
        var findex = GetProjectionFIndex(begin, end);
        return begin + ((end - begin) * findex);
    }

    /// <summary>Gets the position of a point between two lines, as the ratio of its distance to the first line and the distance between the lines.</summary>
    /// <param name="linesVector">One edge of the tip.</param>
    /// <param name="nextLine">The connection between the same vertex of the tip at the first and the second node.</param>
    /// <param name="hitPoint">The point.</param>
    /// <returns>The relative position of the point.</returns>
    internal static double GetPositionBetweenLines(Vector linesVector, Vector nextLine, Vector hitPoint)
    {
        var nearestOnFirst = GetProjection(-hitPoint, linesVector - hitPoint);
        hitPoint = nextLine - hitPoint;
        var nearestOnSecond = GetProjection(hitPoint, hitPoint + linesVector);
        var shortest = nearestOnFirst - nearestOnSecond;
        return Math.Sqrt(nearestOnFirst.LengthSquared / shortest.LengthSquared);
    }

    /// <summary>Gets where a hitting segment cuts a segment of the stroke, in the coordinates of the segment (zero at its first node, one at its second).</summary>
    /// <param name="beginNode">The first node of the segment, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="hitBeginPoint">The start of the hitting segment.</param>
    /// <param name="hitEndPoint">The end of the hitting segment.</param>
    /// <returns>The range to cut out, which is empty when the hitting segment does not touch the stroke segment.</returns>
    internal virtual StrokeFIndices CutTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, Point hitBeginPoint, Point hitEndPoint)
    {
        var result = FindCoveredNodes(beginNode, endNode, hitBeginPoint, hitEndPoint);
        if (result.IsFull || (result.IsEmpty && (quad.IsEmpty || !HitTestQuadSegment(quad, hitBeginPoint, hitEndPoint))))
        {
            return result;
        }

        FindSegmentCutLocations(beginNode, endNode, hitBeginPoint, hitEndPoint, ref result);
        return IsInvalidCutTestResult(result) ? StrokeFIndices.Empty : result;
    }

    /// <summary>Gets where a hitting contour cuts a segment of the stroke, in the coordinates of the segment (zero at its first node, one at its second).</summary>
    /// <param name="beginNode">The first node of the segment, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <returns>The range to cut out, which is empty when the contour does not touch the stroke segment.</returns>
    internal virtual StrokeFIndices CutTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, IEnumerable<ContourSegment> hitContour)
    {
        if (beginNode.IsEmpty)
        {
            return HitTest(beginNode, endNode, quad, hitContour) ? StrokeFIndices.Full : StrokeFIndices.Empty;
        }

        var result = StrokeFIndices.Empty;
        var isInside = true;
        var spine = new CutSpine(beginNode, endNode);
        foreach (var hitSegment in hitContour)
        {
            if (CutWithContourSegment(hitSegment, beginNode, endNode, quad, spine, ref result, ref isInside))
            {
                return result;
            }
        }

        return FinishContourCutTest(result, isInside);
    }

    /// <summary>Determines whether a cut range is one that cannot cut anything: empty, ending before the segment, or beginning after it.</summary>
    /// <param name="result">The range.</param>
    /// <returns>Whether the range is invalid.</returns>
    protected static bool IsInvalidCutTestResult(StrokeFIndices result) =>
        DoubleUtil.AreClose(result.BeginFIndex, result.EndFIndex)
        || (DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst) && result.EndFIndex < 0)
        || (result.BeginFIndex > 1 && DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast));

    /// <summary>Closes the range that the contour cut test found: a half open range is completed, and a contour around the segment cuts all of it.</summary>
    /// <param name="result">The range found.</param>
    /// <param name="isInside">Whether the segment lies inside the contour.</param>
    /// <returns>The range to cut out.</returns>
    private static StrokeFIndices FinishContourCutTest(StrokeFIndices result, bool isInside)
    {
        if (DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.AfterLast))
        {
            if (!DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.BeforeFirst))
            {
                result.BeginFIndex = StrokeFIndices.BeforeFirst;
            }
        }
        else if (DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.BeforeFirst))
        {
            result.EndFIndex = StrokeFIndices.AfterLast;
        }

        if (IsInvalidCutTestResult(result))
        {
            return StrokeFIndices.Empty;
        }

        return result.IsEmpty && isInside ? StrokeFIndices.Full : result;
    }

    /// <summary>Tests a hitting segment against the quad between an edge of the tip at the first node and the same edge at the second node.</summary>
    /// <param name="edge">The edge and the vectors to the second node.</param>
    /// <param name="hitBegin">The start of the hitting segment.</param>
    /// <param name="hitEnd">The end of the hitting segment.</param>
    /// <param name="findex">The smallest index found so far, which is lowered when the segment cuts the quad.</param>
    /// <param name="testNextEdge">Set when the next edge has to be tested as well.</param>
    /// <returns>Whether the segment runs along the edge, so that no other edge has to be tested.</returns>
    private static bool ClipAgainstEdge(in ClipEdge edge, Vector hitBegin, Vector hitEnd, ref double findex, ref bool testNextEdge)
    {
        var side = ClipPointAgainstEdge(edge, hitBegin, ref findex, ref testNextEdge, out _);
        side += ClipPointAgainstEdge(edge, hitEnd, ref findex, ref testNextEdge, out var hit);
        if (side != 0)
        {
            return false;
        }

        if (hit == HitResult.Hit)
        {
            return true;
        }

        var hitVector = hitEnd - hitBegin;
        var det = -Vector.Determinant(edge.NextNode, hitVector);
        if (!DoubleUtil.IsZero(det))
        {
            LowerFIndex(ref findex, Vector.Determinant(hitVector, hitBegin - edge.LastVertex) / det);
        }

        return false;
    }

    /// <summary>Tests one end of a hitting segment against the quad between an edge of the tip at the first node and the same edge at the second node.</summary>
    /// <param name="edge">The edge and the vectors to the second node.</param>
    /// <param name="hitPoint">The end of the hitting segment.</param>
    /// <param name="findex">The smallest index found so far, which is lowered when the point cuts the quad.</param>
    /// <param name="testNextEdge">Set when the next edge has to be tested as well.</param>
    /// <param name="hit">Receives where the point lies about the edge.</param>
    /// <returns>Plus one when the point lies on the right of the edge, minus one when it lies on the left, and zero when it lies on the edge.</returns>
    private static int ClipPointAgainstEdge(in ClipEdge edge, Vector hitPoint, ref double findex, ref bool testNextEdge, out HitResult hit)
    {
        var fromVertex = hitPoint - edge.LastVertex;
        hit = WhereIsVectorAboutVector(fromVertex, edge.NextNode);
        if (hit == HitResult.Hit)
        {
            var r = Math.Abs(edge.NextNode.X) < Math.Abs(edge.NextNode.Y) ? fromVertex.Y / edge.NextNode.Y : fromVertex.X / edge.NextNode.X;
            LowerFIndex(ref findex, r);
            return 0;
        }

        if (hit != HitResult.Right)
        {
            return -1;
        }

        if (WhereIsVectorAboutVector(fromVertex - edge.NextVertex, edge.NextVertexNextNode) == HitResult.Left)
        {
            LowerFIndex(ref findex, GetPositionBetweenLines(edge.NextVertex, edge.NextNode, fromVertex));
        }
        else
        {
            testNextEdge = true;
        }

        return 1;
    }

    /// <summary>Lowers an index to a candidate when the candidate lies between zero and one and below the index.</summary>
    /// <param name="findex">The index.</param>
    /// <param name="candidate">The candidate.</param>
    private static void LowerFIndex(ref double findex, double candidate)
    {
        if (findex > candidate && DoubleUtil.IsBetweenZeroAndOne(candidate))
        {
            findex = candidate;
        }
    }

    /// <summary>Records that a node is covered by a hitting segment.</summary>
    /// <param name="node">The index of the node in its segment.</param>
    /// <param name="beginNode">The first node of the segment.</param>
    /// <param name="result">The range to update.</param>
    /// <returns>Whether both nodes are covered, so that the other node needs no test.</returns>
    private static bool MarkNodeCovered(int node, in StrokeNodeData beginNode, ref StrokeFIndices result)
    {
        if (node == 0)
        {
            result.BeginFIndex = StrokeFIndices.BeforeFirst;
            return DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast);
        }

        result.EndFIndex = StrokeFIndices.AfterLast;
        if (beginNode.IsEmpty)
        {
            result.BeginFIndex = StrokeFIndices.BeforeFirst;
            return true;
        }

        return DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst);
    }

    /// <summary>Gets the fractional index where a hitting contour segment cuts the spine, looking from a node of the stroke.</summary>
    /// <param name="hitSegment">The segment of the hitting contour.</param>
    /// <param name="node">The node to look from.</param>
    /// <param name="spineVector">The vector along the spine from the node to the other node, relative to the pressure of the node.</param>
    /// <param name="pressureDelta">The change of the pressure factor from the node to the other node, relative to the pressure of the node.</param>
    /// <returns>The index, or the index before the first point when the segment does not cut.</returns>
    private double CalculateClipLocation(in ContourSegment hitSegment, in StrokeNodeData node, Vector spineVector, double pressureDelta)
    {
        if (WhereIsVectorAboutVector(node.Position - hitSegment.Begin, hitSegment.Vector) != HitResult.Left)
        {
            return StrokeFIndices.BeforeFirst;
        }

        double pressureFactor = node.PressureFactor;
        var findex = ClipTest(
            spineVector,
            pressureDelta,
            (hitSegment.Begin - node.Position) / pressureFactor,
            (hitSegment.End - node.Position) / pressureFactor);

        // ClipTest reports no cut with the index after the last point, but the callers expect the index before the first.
        return DoubleUtil.IsExactlyEqual(findex, StrokeFIndices.AfterLast) ? StrokeFIndices.BeforeFirst : findex;
    }

    /// <summary>Tests a segment of a hitting contour against a segment of the stroke, and updates the range to cut out.</summary>
    /// <param name="hitSegment">The segment of the hitting contour.</param>
    /// <param name="beginNode">The first node of the segment.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="spine">The vectors along the spine.</param>
    /// <param name="result">The range to update.</param>
    /// <param name="isInside">Whether the stroke segment lies inside the contour so far.</param>
    /// <returns>Whether the whole segment of the stroke is cut, so that the test of the contour stops.</returns>
    private bool CutWithContourSegment(
        in ContourSegment hitSegment,
        in StrokeNodeData beginNode,
        in StrokeNodeData endNode,
        in Quad quad,
        in CutSpine spine,
        ref StrokeFIndices result,
        ref bool isInside)
    {
        var isHit = HitTestStrokeNodes(hitSegment, beginNode, endNode, ref result);
        if (result.IsFull)
        {
            return true;
        }

        if (!isHit && (quad.IsEmpty || !HitTestQuadSegment(quad, hitSegment.Begin, hitSegment.End)))
        {
            isInside = isInside && WhereIsVectorAboutVector(endNode.Position - hitSegment.Begin, hitSegment.Vector) == HitResult.Right;
            return false;
        }

        isInside = false;
        UpdateCutLocations(hitSegment, beginNode, endNode, spine, ref result);
        return false;
    }

    /// <summary>Moves the begin of the range down and the end of the range up to where a segment of a hitting contour cuts the spine.</summary>
    /// <param name="hitSegment">The segment of the hitting contour.</param>
    /// <param name="beginNode">The first node of the segment.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="spine">The vectors along the spine.</param>
    /// <param name="result">The range to update.</param>
    private void UpdateCutLocations(in ContourSegment hitSegment, in StrokeNodeData beginNode, in StrokeNodeData endNode, in CutSpine spine, ref StrokeFIndices result)
    {
        if (!DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            var findex = CalculateClipLocation(hitSegment, beginNode, spine.Forward, spine.PressureDelta);
            if (!DoubleUtil.IsExactlyEqual(findex, StrokeFIndices.BeforeFirst) && result.BeginFIndex > findex)
            {
                result.BeginFIndex = findex;
            }
        }

        if (!DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast))
        {
            var findex = CalculateClipLocation(hitSegment, endNode, spine.Reversed, spine.PressureDeltaReversed);
            if (!DoubleUtil.IsExactlyEqual(findex, StrokeFIndices.BeforeFirst) && result.EndFIndex < 1 - findex)
            {
                result.EndFIndex = 1 - findex;
            }
        }
    }

    /// <summary>Finds which nodes of a segment of the stroke a hitting segment touches, which are the ends of the range that it cuts.</summary>
    /// <param name="beginNode">The first node of the segment, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="hitBeginPoint">The start of the hitting segment.</param>
    /// <param name="hitEndPoint">The end of the hitting segment.</param>
    /// <returns>The range with the covered ends set, which is empty when no node is touched.</returns>
    private StrokeFIndices FindCoveredNodes(in StrokeNodeData beginNode, in StrokeNodeData endNode, Point hitBeginPoint, Point hitEndPoint)
    {
        var result = StrokeFIndices.Empty;
        for (var node = beginNode.IsEmpty ? 1 : 0; node < SegmentNodeCount; node++)
        {
            if (!IsNodeHitBySegment(node == 0 ? beginNode : endNode, hitBeginPoint, hitEndPoint))
            {
                continue;
            }

            if (node == 0)
            {
                result.BeginFIndex = StrokeFIndices.BeforeFirst;
                result.EndFIndex = 0;
                continue;
            }

            result.EndFIndex = StrokeFIndices.AfterLast;
            if (beginNode.IsEmpty)
            {
                result.BeginFIndex = StrokeFIndices.BeforeFirst;
            }
            else if (!DoubleUtil.IsExactlyEqual(result.BeginFIndex, StrokeFIndices.BeforeFirst))
            {
                result.BeginFIndex = 1;
            }
        }

        return result;
    }

    /// <summary>Determines whether a hitting segment touches the tip of a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="hitBeginPoint">The start of the hitting segment.</param>
    /// <param name="hitEndPoint">The end of the hitting segment.</param>
    /// <returns>Whether the node is touched.</returns>
    private bool IsNodeHitBySegment(in StrokeNodeData node, Point hitBeginPoint, Point hitEndPoint)
    {
        double pressureFactor = node.PressureFactor;
        var hitBegin = hitBeginPoint - node.Position;
        var hitEnd = hitEndPoint - node.Position;
        if (!DoubleUtil.IsExactlyEqual(pressureFactor, 1))
        {
            hitBegin /= pressureFactor;
            hitEnd /= pressureFactor;
        }

        return HitTestPolygonSegment(_vertices, hitBegin, hitEnd);
    }

    /// <summary>Finds the fractional indices where a hitting segment cuts the spine, for each end of the range that the nodes do not cover.</summary>
    /// <param name="beginNode">The first node of the segment.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="hitBeginPoint">The start of the hitting segment.</param>
    /// <param name="hitEndPoint">The end of the hitting segment.</param>
    /// <param name="result">The range, with the ends that the nodes cover already set.</param>
    private void FindSegmentCutLocations(in StrokeNodeData beginNode, in StrokeNodeData endNode, Point hitBeginPoint, Point hitEndPoint, ref StrokeFIndices result)
    {
        if (!DoubleUtil.IsExactlyEqual(result.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            double beginPressure = beginNode.PressureFactor;
            result.BeginFIndex = ClipTest(
                (endNode.Position - beginNode.Position) / beginPressure,
                (endNode.PressureFactor / beginNode.PressureFactor) - 1,
                (hitBeginPoint - beginNode.Position) / beginPressure,
                (hitEndPoint - beginNode.Position) / beginPressure);
        }

        if (!DoubleUtil.IsExactlyEqual(result.EndFIndex, StrokeFIndices.AfterLast))
        {
            double endPressure = endNode.PressureFactor;
            result.EndFIndex = 1 - ClipTest(
                (beginNode.Position - endNode.Position) / endPressure,
                (beginNode.PressureFactor / endNode.PressureFactor) - 1,
                (hitBeginPoint - endNode.Position) / endPressure,
                (hitEndPoint - endNode.Position) / endPressure);
        }
    }

    /// <summary>Finds where a hitting segment cuts the spine, by testing it against the quads between corresponding edges of the tips.</summary>
    /// <param name="spineVector">The vector along the spine from the node to the other node, relative to the pressure of the node.</param>
    /// <param name="pressureDelta">The change of the pressure factor from the node to the other node, relative to the pressure of the node.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the node.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the node.</param>
    /// <returns>The fractional index along the spine, or the index after the last point when the segment does not cut.</returns>
    private double ClipTest(Vector spineVector, double pressureDelta, Vector hitBegin, Vector hitEnd)
    {
        var findex = StrokeFIndices.AfterLast;
        var lastVertex = _vertices[^1];
        var nextNode = spineVector + (lastVertex * pressureDelta);
        var testNextEdge = false;
        for (int k = 0, count = _vertices.Length; k < count || (k == count && testNextEdge); k++)
        {
            var vertex = _vertices[k % count];
            var nextVertex = vertex - lastVertex;
            var nextVertexNextNode = spineVector + (vertex * pressureDelta);
            if ((DoubleUtil.IsZero(nextNode.X) && DoubleUtil.IsZero(nextNode.Y))
                || (!testNextEdge && WhereIsVectorAboutVector(nextNode, nextVertex) != HitResult.Left))
            {
                lastVertex = vertex;
                nextNode = nextVertexNextNode;
                continue;
            }

            testNextEdge = false;
            var edge = new ClipEdge(lastVertex, nextVertex, nextNode, nextVertexNextNode);
            if (ClipAgainstEdge(edge, hitBegin, hitEnd, ref findex, ref testNextEdge))
            {
                break;
            }

            lastVertex = vertex;
            nextNode = nextVertexNextNode;
        }

        return AdjustFIndex(findex);
    }

    /// <summary>Tests a segment of a hitting contour against the tips of both nodes, and records which nodes it covers.</summary>
    /// <param name="hitSegment">The segment of the hitting contour.</param>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="result">The range, which gets the begin before the first point when the first node is hit, and the end after the last point when the second node is hit.</param>
    /// <returns>Whether a node is hit.</returns>
    private bool HitTestStrokeNodes(in ContourSegment hitSegment, in StrokeNodeData beginNode, in StrokeNodeData endNode, ref StrokeFIndices result)
    {
        var isHit = false;
        for (var node = 0; node < SegmentNodeCount; node++)
        {
            var coveredAlready = node == 0
                ? DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst)
                : DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast);
            if (isHit && coveredAlready)
            {
                continue;
            }

            var nodeData = node == 0 ? beginNode : endNode;
            double pressureFactor = nodeData.PressureFactor;
            var hitBegin = hitSegment.Begin - nodeData.Position;
            var hitEnd = hitBegin + hitSegment.Vector;
            if (!DoubleUtil.IsExactlyEqual(pressureFactor, 1))
            {
                hitBegin /= pressureFactor;
                hitEnd /= pressureFactor;
            }

            if (!HitTestPolygonSegment(_vertices, hitBegin, hitEnd))
            {
                continue;
            }

            isHit = true;
            if (MarkNodeCovered(node, beginNode, ref result))
            {
                break;
            }
        }

        return isHit;
    }

    /// <summary>Holds the vectors along a segment of the spine, from each node to the other, and the change of the pressure factor, in the scale of each node.</summary>
    private readonly record struct CutSpine
    {
        /// <summary>Initializes a new instance of the <see cref="CutSpine"/> struct.</summary>
        /// <param name="beginNode">The first node of the segment.</param>
        /// <param name="endNode">The second node of the segment.</param>
        internal CutSpine(in StrokeNodeData beginNode, in StrokeNodeData endNode)
        {
            Forward = (endNode.Position - beginNode.Position) / beginNode.PressureFactor;
            Reversed = (beginNode.Position - endNode.Position) / endNode.PressureFactor;
            PressureDelta = (endNode.PressureFactor / beginNode.PressureFactor) - 1;
            PressureDeltaReversed = (beginNode.PressureFactor / endNode.PressureFactor) - 1;
        }

        /// <summary>Gets the vector from the first node to the second node, relative to the pressure of the first node.</summary>
        internal Vector Forward { get; }

        /// <summary>Gets the vector from the second node to the first node, relative to the pressure of the second node.</summary>
        internal Vector Reversed { get; }

        /// <summary>Gets the change of the pressure factor from the first node to the second, relative to the first.</summary>
        internal double PressureDelta { get; }

        /// <summary>Gets the change of the pressure factor from the second node to the first, relative to the second.</summary>
        internal double PressureDeltaReversed { get; }
    }

    /// <summary>Holds an edge of the tip at one node and the vectors that lead from its ends to the same vertices at the other node.</summary>
    private readonly record struct ClipEdge
    {
        /// <summary>Initializes a new instance of the <see cref="ClipEdge"/> struct.</summary>
        /// <param name="lastVertex">The vertex where the edge begins.</param>
        /// <param name="nextVertex">The vector along the edge.</param>
        /// <param name="nextNode">The vector from the vertex where the edge begins to the same vertex at the other node.</param>
        /// <param name="nextVertexNextNode">The vector from the node to the vertex where the edge ends at the other node.</param>
        internal ClipEdge(Vector lastVertex, Vector nextVertex, Vector nextNode, Vector nextVertexNextNode)
        {
            LastVertex = lastVertex;
            NextVertex = nextVertex;
            NextNode = nextNode;
            NextVertexNextNode = nextVertexNextNode;
        }

        /// <summary>Gets the vertex where the edge begins.</summary>
        internal Vector LastVertex { get; }

        /// <summary>Gets the vector along the edge.</summary>
        internal Vector NextVertex { get; }

        /// <summary>Gets the vector from the vertex where the edge begins to the same vertex at the other node.</summary>
        internal Vector NextNode { get; }

        /// <summary>Gets the vector from the node to the vertex where the edge ends at the other node.</summary>
        internal Vector NextVertexNextNode { get; }
    }
}

#nullable restore annotations
