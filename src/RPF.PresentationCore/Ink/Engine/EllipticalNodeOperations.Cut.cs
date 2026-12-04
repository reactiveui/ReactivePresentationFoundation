// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/EllipticalNodeOperations.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Finds where a hitting segment or contour cuts the elliptical tip of a stroke, by treating the tip as a circle.</summary>
internal partial class EllipticalNodeOperations
{
    /// <summary>The factor of the linear term of the quadratic equation that gives the cut index.</summary>
    private const double QuadraticTwo = 2.0;

    /// <summary>The factor of the discriminant of the quadratic equation that gives the cut index.</summary>
    private const double QuadraticFour = 4.0;

    /// <summary>Gets where a hitting segment cuts a segment of the stroke, in the coordinates of the segment (zero at its first node, one at its second).</summary>
    /// <param name="beginNode">The first node of the segment, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="hitBeginPoint">The start of the hitting segment.</param>
    /// <param name="hitEndPoint">The end of the hitting segment.</param>
    /// <returns>The range to cut out, which is empty when the hitting segment does not touch the stroke segment.</returns>
    internal override StrokeFIndices CutTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, Point hitBeginPoint, Point hitEndPoint)
    {
        var spineVector = GetSpineVector(beginNode, endNode);
        var hitBegin = ToCircle(hitBeginPoint - endNode.Position);
        var hitEnd = ToCircle(hitEndPoint - endNode.Position);
        var beginRadius = beginNode.IsEmpty ? 0 : _radius * beginNode.PressureFactor;
        var endRadius = _radius * endNode.PressureFactor;
        var result = FindCoveredEnds(!beginNode.IsEmpty, spineVector, hitBegin, hitEnd, beginRadius, endRadius);
        if (result.IsFull || quad.IsEmpty || (result.IsEmpty && !HitTestQuadSegment(quad, hitBeginPoint, hitEndPoint)))
        {
            return result;
        }

        ClipRange(ref result, spineVector, hitBegin, hitEnd, beginRadius, endRadius);
        return IsInvalidCutTestResult(result) ? StrokeFIndices.Empty : result;
    }

    /// <summary>Gets where a hitting contour cuts a segment of the stroke, in the coordinates of the segment (zero at its first node, one at its second).</summary>
    /// <param name="beginNode">The first node of the segment, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="hitContour">The segments of the contour that hits.</param>
    /// <returns>The range to cut out, which is empty when the contour does not touch the stroke segment.</returns>
    internal override StrokeFIndices CutTest(in StrokeNodeData beginNode, in StrokeNodeData endNode, Quad quad, IEnumerable<ContourSegment> hitContour)
    {
        var radii = new CutRadii(
            GetSpineVector(beginNode, endNode),
            _radius * endNode.PressureFactor,
            beginNode.IsEmpty ? 0 : _radius * beginNode.PressureFactor);
        var isInside = true;
        var result = StrokeFIndices.Empty;
        foreach (var hitSegment in hitContour)
        {
            // Upstream does not test arcs against an ellipse, and an ellipse never hits with arcs here.
            if (!hitSegment.IsArc && TestContourSegment(hitSegment, beginNode, endNode, quad, radii, ref result, ref isInside))
            {
                break;
            }
        }

        return FinishContourRange(result, isInside);
    }

    /// <summary>Completes the range that the contour cut test found: a half open range is closed, and a contour around the segment cuts all of it.</summary>
    /// <param name="result">The range found.</param>
    /// <param name="isInside">Whether the stroke segment lies inside the contour.</param>
    /// <returns>The range to cut out, which is empty when it cuts nothing.</returns>
    private static StrokeFIndices FinishContourRange(StrokeFIndices result, bool isInside)
    {
        if (!result.IsFull)
        {
            if (isInside)
            {
                result = StrokeFIndices.Full;
            }
            else if (DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.BeforeFirst) && !DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.AfterLast))
            {
                result.EndFIndex = StrokeFIndices.AfterLast;
            }
            else if (DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.AfterLast) && !DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.BeforeFirst))
            {
                result.BeginFIndex = StrokeFIndices.BeforeFirst;
            }
        }

        return IsInvalidCutTestResult(result) ? StrokeFIndices.Empty : result;
    }

    /// <summary>Finds where a segment cuts the spine of a circular tip that changes its radius, by solving a quadratic equation for a point.</summary>
    /// <param name="spine">The vector along the spine.</param>
    /// <param name="fromRadius">The radius at the start of the spine.</param>
    /// <param name="toRadius">The radius at the end of the spine.</param>
    /// <param name="hit">The point that the tip touches.</param>
    /// <returns>The fractional index along the spine.</returns>
    private static double ClipTest(Vector spine, double fromRadius, double toRadius, Vector hit)
    {
        var radDiff = toRadius - fromRadius;
        var a = (spine.X * spine.X) + (spine.Y * spine.Y) - (radDiff * radDiff);
        var b = -QuadraticTwo * ((hit.X * spine.X) + (hit.Y * spine.Y) + (fromRadius * radDiff));
        var c = (hit.X * hit.X) + (hit.Y * hit.Y) - (fromRadius * fromRadius);

        // No real solution exists, so the search stops here.
        if (DoubleUtil.IsZero(a) || !DoubleUtil.GreaterThanOrClose(b * b, QuadraticFour * a * c))
        {
            return 1;
        }

        var root = Math.Sqrt((b * b) - (QuadraticFour * a * c));
        var s1 = (-b + root) / (QuadraticTwo * a);
        var s2 = (-b - root) / (QuadraticTwo * a);

        // Upstream tests s1 twice in the first condition, so the second root only counts when the first does not lie on the spine.
        if (DoubleUtil.IsBetweenZeroAndOne(s1))
        {
            return AdjustFIndex(Math.Min(s1, s2));
        }

        if (DoubleUtil.IsBetweenZeroAndOne(s2))
        {
            return AdjustFIndex(s2);
        }

        if (s1 > 1 && s2 > 1)
        {
            return AdjustFIndex(1);
        }

        if (s1 < 0 && s2 < 0)
        {
            return AdjustFIndex(0);
        }

        return AdjustFIndex(Math.Abs(Math.Min(s1, s2)) < Math.Abs(Math.Max(s1, s2) - 1) ? 0 : 1);
    }

    /// <summary>Finds where a segment cuts the spine of a circular tip that changes its radius.</summary>
    /// <param name="spineVector">The vector along the spine.</param>
    /// <param name="fromRadius">The radius at the start of the spine.</param>
    /// <param name="toRadius">The radius at the end of the spine.</param>
    /// <param name="hitBegin">The start of the hitting segment.</param>
    /// <param name="hitEnd">The end of the hitting segment.</param>
    /// <returns>The fractional index along the spine.</returns>
    private static double ClipTest(Vector spineVector, double fromRadius, double toRadius, Vector hitBegin, Vector hitEnd)
    {
        if (DoubleUtil.IsZero(spineVector.X) && DoubleUtil.IsZero(spineVector.Y))
        {
            return ClipTestStationary(fromRadius, toRadius, hitBegin, hitEnd);
        }

        if (DoubleUtil.AreClose(hitBegin, hitEnd))
        {
            return ClipTest(spineVector, fromRadius, toRadius, hitBegin);
        }

        double findex;
        var hitVector = hitEnd - hitBegin;
        if (DoubleUtil.IsZero(Vector.Determinant(spineVector, hitVector)))
        {
            findex = ClipTest(spineVector, fromRadius, toRadius, GetNearest(hitBegin, hitEnd));
        }
        else
        {
            var x = GetProjectionFIndex(hitBegin, hitEnd);
            var nearestToBegin = hitBegin + (hitVector * x);
            findex = nearestToBegin.LengthSquared < fromRadius * fromRadius
                ? ClipTest(spineVector, fromRadius, toRadius, x < 0 ? hitBegin : hitEnd)
                : ClipTestAcross(spineVector, fromRadius, toRadius, hitBegin, hitEnd, nearestToBegin);
        }

        return AdjustFIndex(findex);
    }

    /// <summary>Finds where a segment cuts the spine when the stylus stays at one position and only its pressure changes.</summary>
    /// <param name="fromRadius">The radius at the start of the spine.</param>
    /// <param name="toRadius">The radius at the end of the spine.</param>
    /// <param name="hitBegin">The start of the hitting segment.</param>
    /// <param name="hitEnd">The end of the hitting segment.</param>
    /// <returns>The fractional index along the spine.</returns>
    private static double ClipTestStationary(double fromRadius, double toRadius, Vector hitBegin, Vector hitEnd)
    {
        var nearest = GetNearest(hitBegin, hitEnd);
        return AdjustFIndex((GetDistance(nearest) - fromRadius) / (toRadius - fromRadius));
    }

    /// <summary>Gets the length of a vector, without the square root when one coordinate is zero.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The length.</returns>
    private static double GetDistance(Vector vector)
    {
        if (DoubleUtil.IsExactlyEqual(vector.X, 0))
        {
            return Math.Abs(vector.Y);
        }

        return DoubleUtil.IsExactlyEqual(vector.Y, 0) ? Math.Abs(vector.X) : vector.Length;
    }

    /// <summary>Finds where a segment that crosses the line of the spine cuts the spine, from the point of the segment that lies nearest to the first node.</summary>
    /// <param name="spineVector">The vector along the spine.</param>
    /// <param name="fromRadius">The radius at the start of the spine.</param>
    /// <param name="toRadius">The radius at the end of the spine.</param>
    /// <param name="hitBegin">The start of the hitting segment.</param>
    /// <param name="hitEnd">The end of the hitting segment.</param>
    /// <param name="nearestToBegin">The point on the line of the hitting segment that lies nearest to the first node.</param>
    /// <returns>The fractional index along the spine.</returns>
    private static double ClipTestAcross(Vector spineVector, double fromRadius, double toRadius, Vector hitBegin, Vector hitEnd, Vector nearestToBegin)
    {
        // The projection of the second node onto the line from the first node to the nearest point.
        var projection = spineVector + GetProjection(-spineVector, nearestToBegin - spineVector);
        if (DoubleUtil.IsZero(projection.LengthSquared) || DoubleUtil.IsZero(toRadius - fromRadius + projection.Length))
        {
            return 1;
        }

        var findex = (nearestToBegin.Length - fromRadius) / (toRadius - fromRadius + projection.Length);
        var split = spineVector * findex;
        var r = GetProjectionFIndex(hitBegin - split, hitEnd - split);
        if (!DoubleUtil.IsBetweenZeroAndOne(r))
        {
            findex = ClipTest(spineVector, fromRadius, toRadius, r < 0 ? hitBegin : hitEnd);
        }

        return findex;
    }

    /// <summary>Finds out whether a node is on the left of a segment while the spine is not parallel to it, so that the segment can cut the spine.</summary>
    /// <param name="spine">The vector along the spine.</param>
    /// <param name="segBegin">The start of the segment.</param>
    /// <param name="segEnd">The end of the segment.</param>
    /// <returns>Left when the segment can cut the spine, right otherwise.</returns>
    private static HitResult WhereIsNodeAboutSegment(Vector spine, Vector segBegin, Vector segEnd)
    {
        var segVector = segEnd - segBegin;
        return WhereIsVectorAboutVector(-segBegin, segVector) == HitResult.Left && !DoubleUtil.IsZero(Vector.Determinant(spine, segVector))
            ? HitResult.Left
            : HitResult.Right;
    }

    /// <summary>Finds where a segment of a hitting contour cuts the spine, and lowers the begin and raises the end of the range accordingly.</summary>
    /// <param name="spineVector">The vector from the second node to the first, with the tip as a circle.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the second node.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the second node.</param>
    /// <param name="endRadius">The radius of the second node.</param>
    /// <param name="beginRadius">The radius of the first node.</param>
    /// <param name="result">The range to update.</param>
    private static void CalculateCutLocations(Vector spineVector, Vector hitBegin, Vector hitEnd, double endRadius, double beginRadius, ref StrokeFIndices result)
    {
        if (!DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast) && WhereIsNodeAboutSegment(spineVector, hitBegin, hitEnd) == HitResult.Left)
        {
            var findex = 1 - ClipTest(spineVector, endRadius, beginRadius, hitBegin, hitEnd);
            if (findex > result.EndFIndex)
            {
                result.EndFIndex = findex;
            }
        }

        if (DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            return;
        }

        hitBegin -= spineVector;
        hitEnd -= spineVector;
        if (WhereIsNodeAboutSegment(-spineVector, hitBegin, hitEnd) != HitResult.Left)
        {
            return;
        }

        var beginFIndex = ClipTest(-spineVector, beginRadius, endRadius, hitBegin, hitEnd);
        if (beginFIndex < result.BeginFIndex)
        {
            result.BeginFIndex = beginFIndex;
        }
    }

    /// <summary>Finds out whether a segment of a hitting contour touches the tip of the second node, and marks the end of the range when it does.</summary>
    /// <param name="hasBeginNode">Whether the segment of the stroke has a first node.</param>
    /// <param name="radii">The spine and the radii of the tips.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="result">The range to update.</param>
    /// <param name="isHit">Receives whether the tip is touched.</param>
    /// <returns>Whether the whole segment of the stroke is cut, so that the test of the contour stops.</returns>
    private static bool CoverEndNode(bool hasBeginNode, in CutRadii radii, Vector hitBegin, Vector hitEnd, ref StrokeFIndices result, out bool isHit)
    {
        isHit = GetNearest(hitBegin, hitEnd).LengthSquared < radii.EndRadiusSquared;
        if (!isHit || DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast))
        {
            return false;
        }

        result.EndFIndex = StrokeFIndices.AfterLast;
        if (!hasBeginNode)
        {
            result.BeginFIndex = StrokeFIndices.BeforeFirst;
            return true;
        }

        return DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst);
    }

    /// <summary>Finds out whether a segment of a hitting contour touches the tip of the first node, and marks the begin of the range when it does.</summary>
    /// <param name="hasBeginNode">Whether the segment of the stroke has a first node.</param>
    /// <param name="radii">The spine and the radii of the tips.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="result">The range to update.</param>
    /// <param name="isHit">Whether the tip of the second node was touched, which is set when the tip of the first node is touched.</param>
    /// <returns>Whether the whole segment of the stroke is cut, so that the test of the contour stops.</returns>
    private static bool CoverBeginNode(bool hasBeginNode, in CutRadii radii, Vector hitBegin, Vector hitEnd, ref StrokeFIndices result, ref bool isHit)
    {
        if (!hasBeginNode || (isHit && DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst)))
        {
            return false;
        }

        if (GetNearest(hitBegin - radii.SpineVector, hitEnd - radii.SpineVector).LengthSquared >= radii.BeginRadiusSquared)
        {
            return false;
        }

        isHit = true;
        if (DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            return false;
        }

        result.BeginFIndex = StrokeFIndices.BeforeFirst;
        return DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast);
    }

    /// <summary>Finds which ends of a segment of the stroke a hitting segment covers, by testing the segment against the tips of both nodes.</summary>
    /// <param name="hasBeginNode">Whether the segment of the stroke has a first node.</param>
    /// <param name="spineVector">The vector from the second node to the first, with the tip as a circle.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="beginRadius">The radius at the first node.</param>
    /// <param name="endRadius">The radius at the second node.</param>
    /// <returns>The range with the covered ends set, which is empty when no tip is touched.</returns>
    private static StrokeFIndices FindCoveredEnds(bool hasBeginNode, Vector spineVector, Vector hitBegin, Vector hitEnd, double beginRadius, double endRadius)
    {
        var result = StrokeFIndices.Empty;
        if (GetNearest(hitBegin, hitEnd).LengthSquared <= endRadius * endRadius)
        {
            result.EndFIndex = StrokeFIndices.AfterLast;
            result.BeginFIndex = hasBeginNode ? 1 : StrokeFIndices.BeforeFirst;
        }

        if (hasBeginNode && GetNearest(hitBegin - spineVector, hitEnd - spineVector).LengthSquared <= beginRadius * beginRadius)
        {
            result.BeginFIndex = StrokeFIndices.BeforeFirst;
            if (!DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast))
            {
                result.EndFIndex = 0;
            }
        }

        return result;
    }

    /// <summary>Finds where a hitting segment cuts the spine for each end of the range that the tips do not cover.</summary>
    /// <param name="result">The range, with the ends that the tips cover already set.</param>
    /// <param name="spineVector">The vector from the second node to the first, with the tip as a circle.</param>
    /// <param name="hitBegin">The start of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="hitEnd">The end of the hitting segment relative to the second node, with the tip as a circle.</param>
    /// <param name="beginRadius">The radius at the first node.</param>
    /// <param name="endRadius">The radius at the second node.</param>
    private static void ClipRange(ref StrokeFIndices result, Vector spineVector, Vector hitBegin, Vector hitEnd, double beginRadius, double endRadius)
    {
        if (!DoubleUtil.AreClose(result.BeginFIndex, StrokeFIndices.BeforeFirst))
        {
            result.BeginFIndex = ClipTest(-spineVector, beginRadius, endRadius, hitBegin - spineVector, hitEnd - spineVector);
        }

        if (!DoubleUtil.AreClose(result.EndFIndex, StrokeFIndices.AfterLast))
        {
            result.EndFIndex = 1 - ClipTest(spineVector, endRadius, beginRadius, hitBegin, hitEnd);
        }
    }

    /// <summary>Tests one segment of a hitting contour against a segment of the stroke, and updates the range to cut out.</summary>
    /// <param name="hitSegment">The segment of the hitting contour.</param>
    /// <param name="beginNode">The first node of the segment.</param>
    /// <param name="endNode">The second node of the segment.</param>
    /// <param name="quad">The quad that connects the nodes.</param>
    /// <param name="radii">The spine and the radii of the tips.</param>
    /// <param name="result">The range to update.</param>
    /// <param name="isInside">Whether the stroke segment lies inside the contour so far.</param>
    /// <returns>Whether the test of the contour stops, because the whole segment is cut.</returns>
    private bool TestContourSegment(
        in ContourSegment hitSegment,
        in StrokeNodeData beginNode,
        in StrokeNodeData endNode,
        in Quad quad,
        in CutRadii radii,
        ref StrokeFIndices result,
        ref bool isInside)
    {
        var hitBegin = ToCircle(hitSegment.Begin - endNode.Position);
        var hitEnd = ToCircle(hitSegment.Begin - endNode.Position + hitSegment.Vector);
        var hasBeginNode = !beginNode.IsEmpty;
        if (CoverEndNode(hasBeginNode, radii, hitBegin, hitEnd, ref result, out var isHit)
            || CoverBeginNode(hasBeginNode, radii, hitBegin, hitEnd, ref result, ref isHit))
        {
            return true;
        }

        if (!hasBeginNode || (!isHit && (quad.IsEmpty || !HitTestQuadSegment(quad, hitSegment.Begin, hitSegment.End))))
        {
            isInside = isInside && WhereIsVectorAboutVector(endNode.Position - hitSegment.Begin, hitSegment.Vector) == HitResult.Right;
            return false;
        }

        isInside = false;
        CalculateCutLocations(radii.SpineVector, hitBegin, hitEnd, radii.EndRadius, radii.BeginRadius, ref result);
        return result.IsFull;
    }

    /// <summary>Gets the vector from the second node to the first, with the tip as a circle.</summary>
    /// <param name="beginNode">The first node, or the empty data for the first node of the stroke.</param>
    /// <param name="endNode">The second node.</param>
    /// <returns>The vector, which is zero for the first node of the stroke.</returns>
    private Vector GetSpineVector(in StrokeNodeData beginNode, in StrokeNodeData endNode) =>
        ToCircle(beginNode.IsEmpty ? default : beginNode.Position - endNode.Position);

    /// <summary>Holds the vector along the spine and the radii of the tips, with the tip as a circle.</summary>
    private readonly record struct CutRadii
    {
        /// <summary>Initializes a new instance of the <see cref="CutRadii"/> struct.</summary>
        /// <param name="spineVector">The vector from the second node to the first.</param>
        /// <param name="endRadius">The radius at the second node.</param>
        /// <param name="beginRadius">The radius at the first node, or zero for the first node of the stroke.</param>
        internal CutRadii(Vector spineVector, double endRadius, double beginRadius)
        {
            SpineVector = spineVector;
            EndRadius = endRadius;
            BeginRadius = beginRadius;
        }

        /// <summary>Gets the vector from the second node to the first.</summary>
        internal Vector SpineVector { get; }

        /// <summary>Gets the radius at the second node.</summary>
        internal double EndRadius { get; }

        /// <summary>Gets the radius at the first node, or zero for the first node of the stroke.</summary>
        internal double BeginRadius { get; }

        /// <summary>Gets the square of the radius at the second node.</summary>
        internal double EndRadiusSquared => EndRadius * EndRadius;

        /// <summary>Gets the square of the radius at the first node.</summary>
        internal double BeginRadiusSquared => BeginRadius * BeginRadius;
    }
}

#nullable restore annotations
