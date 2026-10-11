// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/EllipticalNodeOperations.cs.
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Calculates with the elliptical tip of a stroke by turning the ellipse into a circle with the tip transform, the rotation and a scale.</summary>
internal partial class EllipticalNodeOperations : StrokeNodeOperations
{
    /// <summary>The factor that turns the size of the tip into its radius.</summary>
    private const double HalfSize = 0.5;

    /// <summary>The radius of the circle that the ellipse is turned into, which is the larger radius of the ellipse.</summary>
    private readonly double _radius;

    /// <summary>The matrix that turns the tip into a circle.</summary>
    private readonly Matrix _nodeShapeToCircle;

    /// <summary>The matrix that turns the circle back into the tip.</summary>
    private readonly Matrix _circleToNodeShape;

    /// <summary>Initializes a new instance of the <see cref="EllipticalNodeOperations"/> class.</summary>
    /// <param name="nodeShape">The elliptical shape of the tip.</param>
    internal EllipticalNodeOperations(StylusShape nodeShape)
        : base(nodeShape)
    {
        var radii = new Size(nodeShape.Width * HalfSize, nodeShape.Height * HalfSize);
        _radius = Math.Max(radii.Width, radii.Height);
        var transform = nodeShape.Transform;
        _nodeShapeToCircle = transform;
        _nodeShapeToCircle.Invert();
        if (DoubleUtil.AreClose(radii.Width, radii.Height))
        {
            _circleToNodeShape = transform;
            return;
        }

        if (!DoubleUtil.IsZero(nodeShape.Rotation))
        {
            _nodeShapeToCircle.Rotate(-nodeShape.Rotation);
        }

        if (radii.Width > radii.Height)
        {
            _nodeShapeToCircle.Scale(1, radii.Width / radii.Height);
        }
        else
        {
            _nodeShapeToCircle.Scale(radii.Height / radii.Width, 1);
        }

        _circleToNodeShape = _nodeShapeToCircle;
        _circleToNodeShape.Invert();
    }

    /// <summary>Gets a value indicating whether the tip is an ellipse.</summary>
    internal override bool IsNodeShapeEllipse => true;

    /// <summary>Gets the quad that connects the tips of two nodes, which is bounded by the tangents of the two circles.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>The quad, or an empty quad when one tip covers the other or the nodes are at the same position.</returns>
    internal override Quad GetConnectingQuad(in StrokeNodeData beginNode, in StrokeNodeData endNode)
    {
        if (beginNode.IsEmpty || endNode.IsEmpty || DoubleUtil.AreClose(beginNode.Position, endNode.Position))
        {
            return Quad.Empty;
        }

        var spine = endNode.Position - beginNode.Position;
        if (!_nodeShapeToCircle.IsIdentity)
        {
            spine = _nodeShapeToCircle.Transform(spine);
        }

        var beginRadius = _radius * beginNode.PressureFactor;
        var endRadius = _radius * endNode.PressureFactor;
        var distanceSquared = spine.LengthSquared;
        var delta = endRadius - beginRadius;
        var deltaSquared = DoubleUtil.IsZero(delta) ? 0 : delta * delta;
        if (DoubleUtil.LessThanOrClose(distanceSquared, deltaSquared))
        {
            return Quad.Empty;
        }

        GetTangents(spine, distanceSquared, deltaSquared, beginNode.PressureFactor < endNode.PressureFactor, out var toLeft, out var toRight);
        if (!_circleToNodeShape.IsIdentity)
        {
            toLeft = _circleToNodeShape.Transform(toLeft);
            toRight = _circleToNodeShape.Transform(toRight);
        }

        return new(
            beginNode.Position + (toLeft * beginRadius),
            endNode.Position + (toLeft * endRadius),
            endNode.Position + (toRight * endRadius),
            beginNode.Position + (toRight * beginRadius));
    }

    /// <summary>Gets the segments of the contour of a node as polygon segments of the control points of its Bezier contour.</summary>
    /// <param name="beginNode">The previous node, or an empty node.</param>
    /// <param name="endNode">The node.</param>
    /// <returns>The segments in order.</returns>
    internal override IEnumerable<ContourSegment> GetNonBezierContourSegments(StrokeNodeData beginNode, StrokeNodeData endNode)
    {
        var quad = beginNode.IsEmpty ? Quad.Empty : base.GetConnectingQuad(beginNode, endNode);
        return GetContourSegments(endNode, quad);
    }

    /// <summary>Determines whether a contour touches the tips of two nodes and the quad between them.</summary>
    /// <param name="beginNode">The first node.</param>
    /// <param name="endNode">The second node.</param>
    /// <param name="quad">The quad that connects the nodes, or an empty quad.</param>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <returns>Whether a segment touches the area, or the area lies inside the contour.</returns>
    internal override bool HitTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, IEnumerable<ContourSegment> hitContour)
    {
        var useEndNode = beginNode.IsEmpty || (quad.IsEmpty && endNode.PressureFactor > beginNode.PressureFactor);
        var bigNode = useEndNode ? endNode : beginNode;
        var bigRadius = _radius * bigNode.PressureFactor;
        var smallRadius = _radius * endNode.PressureFactor;
        var spineVector = ToCircle(endNode.Position - beginNode.Position);
        var isInside = true;
        foreach (var hitSegment in hitContour)
        {
            if (TouchesNodes(hitSegment, bigNode.Position, bigRadius, quad, spineVector, smallRadius))
            {
                return true;
            }

            if (isInside && WhereIsVectorAboutVector(endNode.Position - hitSegment.Begin, hitSegment.Vector) != HitResult.Right)
            {
                isInside = false;
            }
        }

        return isInside;
    }

    /// <summary>Gets the directions from the centres of two circles to the points where their outer tangents touch them.</summary>
    /// <param name="spine">The vector from the first to the second centre, in the space of the circles.</param>
    /// <param name="distanceSquared">The squared distance between the centres.</param>
    /// <param name="deltaSquared">The squared difference of the radii.</param>
    /// <param name="shrinking">Whether the second circle is larger than the first.</param>
    /// <param name="toLeft">The unit direction to the tangent on the left.</param>
    /// <param name="toRight">The unit direction to the tangent on the right.</param>
    private static void GetTangents(Vector spine, double distanceSquared, double deltaSquared, bool shrinking, out Vector toLeft, out Vector toRight)
    {
        var distance = Math.Sqrt(distanceSquared);
        spine /= distance;
        var rad = new Vector(spine.Y, -spine.X);
        var sinSquared = deltaSquared / distanceSquared;
        if (DoubleUtil.IsZero(sinSquared))
        {
            toLeft = rad;
            toRight = -rad;
            return;
        }

        rad *= Math.Sqrt(1 - sinSquared);
        spine *= Math.Sqrt(sinSquared);
        if (shrinking)
        {
            spine = -spine;
        }

        toLeft = spine + rad;
        toRight = spine - rad;
    }

    /// <summary>Determines whether a segment touches the circle of the second node or the quad that connects the nodes.</summary>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="hitSegment">The segment, in the space of the contour.</param>
    /// <param name="hitBegin">The start of the segment relative to the second node, in the space of the circles.</param>
    /// <param name="hitEnd">The end of the segment relative to the second node, in the space of the circles.</param>
    /// <param name="smallRadius">The radius of the circle of the second node.</param>
    /// <returns>Whether the segment hits.</returns>
    private static bool IsHitByQuadOrSmallNode(in Quad quad, in ContourSegment hitSegment, Vector hitBegin, Vector hitEnd, double smallRadius) =>
        GetNearest(hitBegin, hitEnd).LengthSquared <= smallRadius * smallRadius || HitTestQuadSegment(quad, hitSegment.Begin, hitSegment.End);

    /// <summary>Determines whether a segment touches the circle of the larger node, the circle of the smaller node, or the quad between them.</summary>
    /// <param name="hitSegment">The segment, in the space of the contour.</param>
    /// <param name="bigPosition">The position of the node that the circle of the larger radius belongs to.</param>
    /// <param name="bigRadius">The radius of that circle.</param>
    /// <param name="quad">The quad that connects the nodes, or an empty quad.</param>
    /// <param name="spineVector">The vector from the first to the second node, in the space of the circles.</param>
    /// <param name="smallRadius">The radius of the circle of the second node.</param>
    /// <returns>Whether the segment touches.</returns>
    private bool TouchesNodes(in ContourSegment hitSegment, Point bigPosition, double bigRadius, in Quad quad, Vector spineVector, double smallRadius)
    {
        var segmentBegin = hitSegment.Begin - bigPosition;
        var hitBegin = ToCircle(segmentBegin);
        var hitEnd = ToCircle(segmentBegin + hitSegment.Vector);
        if (GetNearest(hitBegin, hitEnd).LengthSquared <= bigRadius * bigRadius)
        {
            return true;
        }

        return !quad.IsEmpty && IsHitByQuadOrSmallNode(quad, hitSegment, hitBegin - spineVector, hitEnd - spineVector, smallRadius);
    }

    /// <summary>Turns a vector from the space of the tip into the space of the circle.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The vector in the space of the circle.</returns>
    private Vector ToCircle(Vector vector) => _nodeShapeToCircle.IsIdentity ? vector : _nodeShapeToCircle.Transform(vector);
}

#nullable restore annotations
