// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace System.Windows.Media.Media3D;

/// <summary>Projects a box into viewport coordinates using the native WPF depth clipping convention.</summary>
internal static class ProjectedBounds
{
    /// <summary>Counts the vertices of a box.</summary>
    private const int CornerCount = 8;

    /// <summary>Selects the second coordinate of a corner along the y axis.</summary>
    private const int UpperYMask = 1 << 1;

    /// <summary>Selects the second coordinate of a corner along the z axis.</summary>
    private const int UpperZMask = UpperYMask << 1;

    /// <summary>Expands each depth plane to account for single-precision projection.</summary>
    private const double DepthMargin = 0.0001;

    /// <summary>Projects the visible portions of the box edges.</summary>
    /// <param name="bounds">The local three-dimensional bounds.</param>
    /// <param name="projection">The mapping to homogeneous viewport coordinates.</param>
    /// <returns>The axis-aligned viewport bounds.</returns>
    internal static Rect Project(Rect3D bounds, Matrix3D projection)
    {
        Span<Vector4> corners = stackalloc Vector4[CornerCount];
        return TryProjectCorners(bounds, projection, corners)
            ? BoundEdges(corners)
            : new(-float.MaxValue, -float.MaxValue, double.PositiveInfinity, double.PositiveInfinity);
    }

    /// <summary>Transforms all eight corners using single-precision coordinates and coefficients.</summary>
    /// <param name="bounds">The local three-dimensional bounds.</param>
    /// <param name="projection">The mapping to homogeneous viewport coordinates.</param>
    /// <param name="corners">The projected corners in axis-bit order.</param>
    /// <returns>Whether the projected coordinates lie inside the finite range.</returns>
    private static bool TryProjectCorners(Rect3D bounds, Matrix3D projection, Span<Vector4> corners)
    {
        Matrix4x4 singlePrecision = new(
            (float)projection.M11,
            (float)projection.M12,
            (float)projection.M13,
            (float)projection.M14,
            (float)projection.M21,
            (float)projection.M22,
            (float)projection.M23,
            (float)projection.M24,
            (float)projection.M31,
            (float)projection.M32,
            (float)projection.M33,
            (float)projection.M34,
            (float)projection.OffsetX,
            (float)projection.OffsetY,
            (float)projection.OffsetZ,
            (float)projection.M44);
        var x = (float)bounds.X;
        var y = (float)bounds.Y;
        var z = (float)bounds.Z;
        var right = x + (float)bounds.SizeX;
        var top = y + (float)bounds.SizeY;
        var back = z + (float)bounds.SizeZ;
        for (var i = 0; i < corners.Length; i++)
        {
            var corner = new Vector4((i & 1) == 0 ? x : right, (i & UpperYMask) == 0 ? y : top, (i & UpperZMask) == 0 ? z : back, 1);
            var projected = Vector4.Transform(corner, singlePrecision);
            if (!IsRepresentable(projected.X) || !IsRepresentable(projected.Y) ||
                !IsRepresentable(projected.Z) || !IsRepresentable(projected.W))
            {
                return false;
            }

            corners[i] = projected;
        }

        return true;
    }

    /// <summary>Clips each of the twelve edges and collects the projected endpoints.</summary>
    /// <param name="corners">The projected corners in axis-bit order.</param>
    /// <returns>The axis-aligned viewport bounds.</returns>
    private static Rect BoundEdges(ReadOnlySpan<Vector4> corners)
    {
        var min = new Vector2(float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity);

        // A corner on the projective horizon resets the bounds, so visit edges in WPF's order.
        const int x = 1;
        const int y = UpperYMask;
        const int z = UpperZMask;
        const int xy = x | y;
        const int xz = x | z;
        const int yz = y | z;
        const int xyz = xy | z;
        ReadOnlySpan<(int Start, int End)> edges =
        [
            (0, x), (x, xy), (xy, y), (y, 0),
            (x, xz), (xz, xyz), (xyz, xy), (xyz, yz),
            (yz, z), (z, xz), (yz, y), (0, z),
        ];
        foreach (var (startIndex, endIndex) in edges)
        {
            var start = corners[startIndex];
            var end = corners[endIndex];
            double from = 0;
            double to = 1;
            if (Clip(start.Z + (DepthMargin * start.W), end.Z + (DepthMargin * end.W), ref from, ref to)
                && Clip(((1 + DepthMargin) * start.W) - start.Z, ((1 + DepthMargin) * end.W) - end.Z, ref from, ref to)
                && from <= to)
            {
                Include(from > 0 ? Interpolate(start, end, from) : start, ref min, ref max);
                Include(to < 1 ? Interpolate(start, end, to) : end, ref min, ref max);
            }
        }

        return min.X >= max.X || min.Y >= max.Y ? Rect.Empty : new Rect(min.X, min.Y, max.X - min.X, max.Y - min.Y);
    }

    /// <summary>Checks the range accepted by the single-precision bounds calculation.</summary>
    /// <param name="value">A homogeneous coordinate.</param>
    /// <returns>Whether the coordinate lies strictly within the finite range.</returns>
    private static bool IsRepresentable(float value) => value > -float.MaxValue && value < float.MaxValue;

    /// <summary>Restricts the edge parameter to the half-space on the visible side of a depth plane.</summary>
    /// <param name="startDistance">The signed boundary coordinate of the start point.</param>
    /// <param name="endDistance">The signed boundary coordinate of the end point.</param>
    /// <param name="from">The current entry parameter.</param>
    /// <param name="to">The current exit parameter.</param>
    /// <returns>Whether the plane leaves any portion of the edge visible.</returns>
    private static bool Clip(double startDistance, double endDistance, ref double from, ref double to)
    {
        if (startDistance < 0)
        {
            if (endDistance < 0)
            {
                return false;
            }

            from = Math.Max(from, startDistance / (startDistance - endDistance));
        }
        else if (endDistance < 0)
        {
            to = Math.Min(to, startDistance / (startDistance - endDistance));
        }

        return true;
    }

    /// <summary>Interpolates a clipped endpoint before the perspective divide.</summary>
    /// <param name="start">The first homogeneous endpoint.</param>
    /// <param name="end">The second homogeneous endpoint.</param>
    /// <param name="fraction">The parameter along the edge.</param>
    /// <returns>The clipped endpoint.</returns>
    private static Vector4 Interpolate(Vector4 start, Vector4 end, double fraction)
    {
        var complement = 1 - fraction;
        return new(
            (float)((complement * start.X) + (fraction * end.X)),
            (float)((complement * start.Y) + (fraction * end.Y)),
            (float)((complement * start.Z) + (fraction * end.Z)),
            (float)((complement * start.W) + (fraction * end.W)));
    }

    /// <summary>Includes a clipped point in the projected bounds.</summary>
    /// <param name="point">The homogeneous viewport point.</param>
    /// <param name="min">The minimum corner of the projected bounds.</param>
    /// <param name="max">The maximum corner of the projected bounds.</param>
    private static void Include(Vector4 point, ref Vector2 min, ref Vector2 max)
    {
        if (point.W == 0)
        {
            const float halfMaximum = float.MaxValue * 0.5F;
            min = new(-halfMaximum);
            max = new(halfMaximum);
            return;
        }

        var projected = new Vector2(point.X / point.W, point.Y / point.W);
        min = Vector2.Min(min, projected);
        max = Vector2.Max(max, projected);
    }
}
