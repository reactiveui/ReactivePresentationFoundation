// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNode.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Represents one point of a stroke with its tip: the position and pressure of the point and of the point before it, and the quad that connects them.</summary>
internal readonly partial record struct StrokeNode
{
    /// <summary>Stores the operations of the tip shape, which are null for the default node.</summary>
    private readonly StrokeNodeOperations _operations;

    /// <summary>Stores the position and pressure of the node.</summary>
    private readonly StrokeNodeData _thisNode;

    /// <summary>Stores the position and pressure of the previous node, or the empty data for the first node.</summary>
    private readonly StrokeNodeData _lastNode;

    /// <summary>Stores the quad that connects the previous node to this node.</summary>
    private readonly Quad _connectingQuad;

    /// <summary>Initializes a new instance of the <see cref="StrokeNode"/> struct.</summary>
    /// <param name="operations">The operations of the tip shape.</param>
    /// <param name="index">The index of the node.</param>
    /// <param name="nodeData">The position and pressure of the node.</param>
    /// <param name="lastNodeData">The position and pressure of the previous node, or the empty data.</param>
    /// <param name="isLastNode">Whether the node is the last node of the stroke.</param>
    internal StrokeNode(StrokeNodeOperations operations, int index, in StrokeNodeData nodeData, in StrokeNodeData lastNodeData, bool isLastNode)
    {
        _operations = operations;
        Index = index;
        _thisNode = nodeData;
        _lastNode = lastNodeData;
        _connectingQuad = lastNodeData.IsEmpty ? Quad.Empty : operations.GetConnectingQuad(lastNodeData, nodeData);
        IsLastNode = isLastNode;
    }

    /// <summary>Gets the position of the node.</summary>
    internal Point Position => _thisNode.Position;

    /// <summary>Gets the position of the previous node.</summary>
    internal Point PreviousPosition => _lastNode.Position;

    /// <summary>Gets the pressure factor of the node.</summary>
    internal float PressureFactor => _thisNode.PressureFactor;

    /// <summary>Gets the pressure factor of the previous node.</summary>
    internal float PreviousPressureFactor => _lastNode.PressureFactor;

    /// <summary>Gets a value indicating whether the tip of the node is an ellipse.</summary>
    internal bool IsEllipse => IsValid && _operations.IsNodeShapeEllipse;

    /// <summary>Gets a value indicating whether the node is the last node of the stroke.</summary>
    internal bool IsLastNode { get; }

    /// <summary>Gets the index of the node in the stroke.</summary>
    internal int Index { get; }

    /// <summary>Gets a value indicating whether the node was created from a stroke, as opposed to the default node.</summary>
    internal bool IsValid => _operations is not null;

    /// <summary>Gets the bounds of the tip at the node.</summary>
    /// <returns>The bounds, or an empty rectangle for the default node.</returns>
    internal Rect GetBounds() => IsValid ? _operations.GetNodeBounds(_thisNode) : Rect.Empty;

    /// <summary>Gets the bounds of the tip at the node and of the quad that connects it to the previous node.</summary>
    /// <returns>The bounds, or an empty rectangle for the default node.</returns>
    internal Rect GetBoundsConnected() => IsValid ? Rect.Union(_operations.GetNodeBounds(_thisNode), _connectingQuad.Bounds) : Rect.Empty;

    /// <summary>Adds the points of the contour of the tip at the node to a buffer.</summary>
    /// <param name="pointBuffer">The buffer to add the points to.</param>
    internal void GetContourPoints(List<Point> pointBuffer)
    {
        if (!IsValid)
        {
            return;
        }

        _operations.GetNodeContourPoints(_thisNode, pointBuffer);
    }

    /// <summary>Adds the points of the contour of the tip at the previous node to a buffer.</summary>
    /// <param name="pointBuffer">The buffer to add the points to.</param>
    internal void GetPreviousContourPoints(List<Point> pointBuffer)
    {
        if (!IsValid)
        {
            return;
        }

        _operations.GetNodeContourPoints(_lastNode, pointBuffer);
    }

    /// <summary>Gets the quad that connects the previous node to this node.</summary>
    /// <returns>The quad, or an empty quad for the first node or the default node.</returns>
    internal Quad GetConnectingQuad() => _connectingQuad;

    /// <summary>Determines whether the contour of another node touches the area of this node, its tip and the quad that connects it to the previous node.</summary>
    /// <param name="hitNode">The node that hits.</param>
    /// <returns>Whether the nodes touch.</returns>
    internal bool HitTest(in StrokeNode hitNode)
    {
        if (!IsValid || !hitNode.IsValid)
        {
            return false;
        }

        return _operations.HitTest(_lastNode, _thisNode, _connectingQuad, hitNode.GetContourSegments());
    }

    /// <summary>Gets where the contour of another node cuts the segment between the previous node and this node.</summary>
    /// <param name="hitNode">The node that hits.</param>
    /// <returns>The range of indices to cut out, which are indices of the stroke, or the index before the first point and after the last point when the nodes cover the end of the stroke.</returns>
    internal StrokeFIndices CutTest(in StrokeNode hitNode)
    {
        if (!IsValid || !hitNode.IsValid)
        {
            return StrokeFIndices.Empty;
        }

        var cutAt = _operations.CutTest(_lastNode, _thisNode, _connectingQuad, hitNode.GetContourSegments());
        return Index == 0 ? cutAt : BindFIndices(cutAt);
    }

    /// <summary>Gets where a segment of a lasso cuts the segment between the previous node and this node.</summary>
    /// <param name="begin">The start of the segment of the lasso.</param>
    /// <param name="end">The end of the segment of the lasso.</param>
    /// <returns>The range of indices to cut out, which are indices of the stroke.</returns>
    internal StrokeFIndices CutTest(Point begin, Point end)
    {
        if (!IsValid)
        {
            return StrokeFIndices.Empty;
        }

        var cutAt = _operations.CutTest(_lastNode, _thisNode, _connectingQuad, begin, end);
        return BindFIndicesForLassoHitTest(cutAt);
    }

    /// <summary>Gets the point of the spine at a fractional index between the previous node and this node.</summary>
    /// <param name="findex">The index, from the index of the previous node to the index of this node.</param>
    /// <returns>The point.</returns>
    internal Point GetPointAt(double findex)
    {
        if (_lastNode.IsEmpty || DoubleUtil.AreClose(findex, Index))
        {
            return _thisNode.Position;
        }

        // The part after the decimal point is the share of the way from the previous node, for example .75 of 2.75.
        findex -= Math.Floor(findex);
        var deltaX = (_thisNode.Position.X - _lastNode.Position.X) * findex;
        var deltaY = (_thisNode.Position.Y - _lastNode.Position.Y) * findex;
        return new(_lastNode.Position.X + deltaX, _lastNode.Position.Y + deltaY);
    }

    /// <summary>Moves the indices of a range from the coordinates of this segment (zero to one) to the indices of the stroke.</summary>
    /// <param name="fragment">The range in the coordinates of the segment.</param>
    /// <returns>The range in the indices of the stroke.</returns>
    private StrokeFIndices BindFIndices(StrokeFIndices fragment)
    {
        if (fragment.IsEmpty)
        {
            return fragment;
        }

        if (!DoubleUtil.AreClose(fragment.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            fragment.BeginFIndex += Index - 1;
        }

        if (!DoubleUtil.AreClose(fragment.EndFIndex, StrokeFIndices.AfterLast))
        {
            fragment.EndFIndex += Index - 1;
        }

        return fragment;
    }

    /// <summary>Moves the indices of a range from the coordinates of this segment to the indices of the stroke, for a lasso, where a range that covers a node reaches that node.</summary>
    /// <param name="fragment">The range in the coordinates of the segment.</param>
    /// <returns>The range in the indices of the stroke.</returns>
    private StrokeFIndices BindFIndicesForLassoHitTest(StrokeFIndices fragment)
    {
        if (fragment.IsEmpty)
        {
            return fragment;
        }

        if (DoubleUtil.AreClose(fragment.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            // The range starts at the previous node.
            fragment.BeginFIndex = Index == 0 ? StrokeFIndices.BeforeFirst : Index - 1;
        }
        else
        {
            fragment.BeginFIndex += Index - 1;
        }

        if (DoubleUtil.AreClose(fragment.EndFIndex, StrokeFIndices.AfterLast))
        {
            // The range covers the end of this node.
            fragment.EndFIndex = IsLastNode ? StrokeFIndices.AfterLast : Index;
        }
        else
        {
            fragment.EndFIndex += Index - 1;
        }

        return fragment;
    }

    /// <summary>Gets the segments of the contour of the node, as polygon segments.</summary>
    /// <returns>The segments in order.</returns>
    private IEnumerable<ContourSegment> GetContourSegments() =>
        IsEllipse ? _operations.GetNonBezierContourSegments(_lastNode, _thisNode) : _operations.GetContourSegments(_thisNode, _connectingQuad);
}

#nullable restore annotations
