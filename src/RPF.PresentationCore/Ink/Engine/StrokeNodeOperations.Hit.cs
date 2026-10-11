// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations2.cs.
using System.Windows;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Holds the planar geometry that hit tests of nodes are built from.</summary>
internal partial class StrokeNodeOperations
{
    /// <summary>The number of corners of a quad.</summary>
    private const int QuadCornerCount = 4;

    /// <summary>Determines whether a segment touches a convex polygon or lies inside it.</summary>
    /// <param name="vertices">The vertices of the polygon, in clockwise order.</param>
    /// <param name="hitBegin">The start of the segment.</param>
    /// <param name="hitEnd">The end of the segment.</param>
    /// <returns>Whether the segment hits the polygon.</returns>
    internal static bool HitTestPolygonSegment(Vector[] vertices, Vector hitBegin, Vector hitEnd)
    {
        var count = vertices.Length;
        var vertex = vertices[count - 1];
        var hitResult = HitResult.Right;
        var firstResult = HitResult.Right;
        var previousResult = HitResult.Right;
        for (var i = 0; i < count; i++)
        {
            var nextVertex = vertices[i];
            hitResult = WhereIsSegmentAboutSegment(hitBegin, hitEnd, vertex, nextVertex);
            if (hitResult == HitResult.Hit)
            {
                return true;
            }

            if (IsOutside(hitResult, previousResult))
            {
                return false;
            }

            if (i == 0)
            {
                firstResult = hitResult;
            }

            previousResult = hitResult;
            vertex = nextVertex;
        }

        return !IsOutside(firstResult, hitResult);
    }

    /// <summary>Determines whether a segment touches a quad or lies inside it.</summary>
    /// <param name="quad">The quad.</param>
    /// <param name="hitBegin">The start of the segment.</param>
    /// <param name="hitEnd">The end of the segment.</param>
    /// <returns>Whether the segment hits the quad.</returns>
    internal static bool HitTestQuadSegment(in Quad quad, Point hitBegin, Point hitEnd)
    {
        Vector zeroVector = default;
        var hitVector = hitEnd - hitBegin;
        var vertex = quad[QuadCornerCount - 1] - hitBegin;
        var hitResult = HitResult.Right;
        var firstResult = HitResult.Right;
        var previousResult = HitResult.Right;
        for (var i = 0; i < QuadCornerCount; i++)
        {
            var nextVertex = quad[i] - hitBegin;
            hitResult = WhereIsSegmentAboutSegment(zeroVector, hitVector, vertex, nextVertex);
            if (hitResult == HitResult.Hit)
            {
                return true;
            }

            if (IsOutside(hitResult, previousResult))
            {
                return false;
            }

            if (i == 0)
            {
                firstResult = hitResult;
            }

            previousResult = hitResult;
            vertex = nextVertex;
        }

        return !IsOutside(firstResult, hitResult);
    }

    /// <summary>Locates a segment relative to another segment, as seen from the begin of the other segment.</summary>
    /// <param name="hitBegin">The start of the segment to locate.</param>
    /// <param name="hitEnd">The end of the segment to locate.</param>
    /// <param name="orgBegin">The start of the other segment.</param>
    /// <param name="orgEnd">The end of the other segment.</param>
    /// <returns>Where the segment lies.</returns>
    internal static HitResult WhereIsSegmentAboutSegment(Vector hitBegin, Vector hitEnd, Vector orgBegin, Vector orgEnd)
    {
        if (hitEnd == hitBegin)
        {
            return WhereIsCircleAboutSegment(hitBegin, default, orgBegin, orgEnd);
        }

        var orgVector = orgEnd - orgBegin;
        var beginToOrg = orgBegin - hitBegin;
        var hitVector = hitEnd - hitBegin;
        var determinant = Vector.Determinant(orgVector, hitVector);
        if (DoubleUtil.IsZero(determinant))
        {
            return IsParallelOnTheLeft(orgVector, beginToOrg, hitVector) ? HitResult.Left : HitResult.Right;
        }

        return WhereIsCrossing(hitBegin, hitEnd, orgBegin, orgEnd);
    }

    /// <summary>Locates a circle relative to a segment.</summary>
    /// <param name="center">The centre of the circle.</param>
    /// <param name="radius">The radius vector of the circle.</param>
    /// <param name="segBegin">The start of the segment.</param>
    /// <param name="segEnd">The end of the segment.</param>
    /// <returns>Where the circle lies.</returns>
    internal static HitResult WhereIsCircleAboutSegment(Vector center, Vector radius, Vector segBegin, Vector segEnd)
    {
        segBegin -= center;
        segEnd -= center;
        var radiusSquared = radius.LengthSquared;
        if (radiusSquared > GetNearest(segBegin, segEnd).LengthSquared)
        {
            return HitResult.Hit;
        }

        var segVector = segEnd - segBegin;
        var side = WhereIsVectorAboutVector(-segBegin, segVector);
        if (side == HitResult.Hit)
        {
            return DoubleUtil.LessThan(segBegin.LengthSquared, segEnd.LengthSquared) ? HitResult.InFront : HitResult.Behind;
        }

        var findex = GetProjectionFIndex(segBegin, segEnd);
        var normal = segBegin + (segVector * findex);
        if (radiusSquared <= normal.LengthSquared)
        {
            return side;
        }

        return findex > 0 ? HitResult.InFront : HitResult.Behind;
    }

    /// <summary>Locates a vector relative to another vector.</summary>
    /// <param name="vector1">The vector to locate.</param>
    /// <param name="vector2">The other vector.</param>
    /// <returns>Left when the first vector turns anticlockwise from the second, right when it turns clockwise, and hit when they are parallel.</returns>
    internal static HitResult WhereIsVectorAboutVector(Vector vector1, Vector vector2)
    {
        var determinant = Vector.Determinant(vector1, vector2);
        if (DoubleUtil.IsZero(determinant))
        {
            return HitResult.Hit;
        }

        return determinant > 0 ? HitResult.Left : HitResult.Right;
    }

    /// <summary>Determines whether a segment that follows another segment has left the area that is walked along.</summary>
    /// <param name="hitResult">The position of the current segment.</param>
    /// <param name="prevHitResult">The position of the segment before.</param>
    /// <returns>Whether the area was left.</returns>
    internal static bool IsOutside(HitResult hitResult, HitResult prevHitResult) =>
        hitResult == HitResult.Left || (hitResult == HitResult.Behind && prevHitResult == HitResult.InFront);

    /// <summary>Gets the position of the projection of the origin on a segment.</summary>
    /// <param name="begin">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    /// <returns>The fractional position along the segment, which is zero at its start and one at its end.</returns>
    internal static double GetProjectionFIndex(Vector begin, Vector end)
    {
        var segment = end - begin;
        var lengthSquared = segment.LengthSquared;
        return DoubleUtil.IsZero(lengthSquared) ? 0 : AdjustFIndex(-(begin * segment) / lengthSquared);
    }

    /// <summary>Gets the point of a segment that is nearest to the origin.</summary>
    /// <param name="begin">The start of the segment.</param>
    /// <param name="end">The end of the segment.</param>
    /// <returns>The nearest point.</returns>
    internal static Vector GetNearest(Vector begin, Vector end)
    {
        var findex = GetProjectionFIndex(begin, end);
        if (findex <= 0)
        {
            return begin;
        }

        return findex >= 1 ? end : begin + ((end - begin) * findex);
    }

    /// <summary>Snaps a fractional position that is close to zero or one onto it.</summary>
    /// <param name="findex">The fractional position.</param>
    /// <returns>The adjusted position.</returns>
    internal static double AdjustFIndex(double findex)
    {
        if (DoubleUtil.IsZero(findex))
        {
            return 0;
        }

        return DoubleUtil.IsOne(findex) ? 1 : findex;
    }

    /// <summary>Locates a segment whose line crosses the line of another segment.</summary>
    /// <param name="hitBegin">The start of the segment to locate.</param>
    /// <param name="hitEnd">The end of the segment to locate.</param>
    /// <param name="orgBegin">The start of the other segment.</param>
    /// <param name="orgEnd">The end of the other segment.</param>
    /// <returns>Where the segment lies.</returns>
    private static HitResult WhereIsCrossing(Vector hitBegin, Vector hitEnd, Vector orgBegin, Vector orgEnd)
    {
        var orgVector = orgEnd - orgBegin;
        var beginToOrg = orgBegin - hitBegin;
        var hitVector = hitEnd - hitBegin;
        var determinant = Vector.Determinant(orgVector, hitVector);
        var r = AdjustFIndex(Vector.Determinant(orgVector, beginToOrg) / determinant);
        if (r > 0 && r < 1)
        {
            var s = AdjustFIndex(Vector.Determinant(hitVector, beginToOrg) / determinant);
            if (s > 0 && s < 1)
            {
                return HitResult.Hit;
            }

            return s > 0 ? HitResult.InFront : HitResult.Behind;
        }

        var endsOnTheLeft = WhereIsVectorAboutVector(hitBegin - orgBegin, orgVector) == HitResult.Left
            || WhereIsVectorAboutVector(hitEnd - orgBegin, orgVector) == HitResult.Left;
        return endsOnTheLeft ? HitResult.Left : HitResult.Right;
    }

    /// <summary>Determines whether a segment that runs parallel to another segment lies on its left or on top of it.</summary>
    /// <param name="orgVector">The vector of the other segment.</param>
    /// <param name="beginToOrg">The vector from the start of the segment to the start of the other segment.</param>
    /// <param name="hitVector">The vector of the segment.</param>
    /// <returns>Whether the segment is on the left or collinear.</returns>
    private static bool IsParallelOnTheLeft(Vector orgVector, Vector beginToOrg, Vector hitVector) =>
        DoubleUtil.IsZero(Vector.Determinant(hitVector, beginToOrg)) || DoubleUtil.GreaterThan(Vector.Determinant(orgVector, beginToOrg), 0);
}

#nullable restore annotations
