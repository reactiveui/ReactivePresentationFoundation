// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Provides independently authored scene preparation mathematics.</summary>
internal static class SceneMath
{
    /// <summary>Counts the corners of a three-dimensional axis-aligned box.</summary>
    private const int CornerCount = 8;

    /// <summary>Selects the upper y coordinate in the corner bit mask.</summary>
    private const int UpperYMask = 2;

    /// <summary>Selects the upper z coordinate in the corner bit mask.</summary>
    private const int UpperZMask = 4;

    /// <summary>Transforms all eight corners and unions their axis-aligned bounds.</summary>
    /// <param name="bounds">The source axis-aligned bounds.</param>
    /// <param name="matrix">The transformation matrix.</param>
    /// <returns>The transformed bounds, or empty when the source is empty.</returns>
    internal static Rect3D TransformBounds(Rect3D bounds, Matrix3D matrix)
    {
        if (bounds.IsEmpty)
        {
            return Rect3D.Empty;
        }

        if (!matrix.IsAffine)
        {
            return TransformProjectiveBounds(bounds, matrix);
        }

        var result = Rect3D.Empty;
        for (var index = 0; index < CornerCount; index++)
        {
            var x = bounds.X + ((index & 1) == 0 ? 0 : bounds.SizeX);
            var y = bounds.Y + ((index & UpperYMask) == 0 ? 0 : bounds.SizeY);
            var z = bounds.Z + ((index & UpperZMask) == 0 ? 0 : bounds.SizeZ);
            result.Union(matrix.Transform(new Point3D(x, y, z)));
        }

        return result;
    }

    /// <summary>Determines whether every matrix component is finite.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>Whether all sixteen components are finite.</returns>
    internal static bool IsFinite(Matrix3D value) =>
    IsFiniteRow(value.M11, value.M12, value.M13, value.M14) &&
    IsFiniteRow(value.M21, value.M22, value.M23, value.M24) &&
    IsFiniteRow(value.M31, value.M32, value.M33, value.M34) &&
    IsFiniteRow(value.OffsetX, value.OffsetY, value.OffsetZ, value.M44);

    /// <summary>Determines whether every vector component is finite.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>Whether all three components are finite.</returns>
    internal static bool IsFinite(Vector3D value) => double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);

    /// <summary>Determines whether every point coordinate is finite.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>Whether all three coordinates are finite.</returns>
    internal static bool IsFinite(Point3D value) => double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);

    /// <summary>Checks one complete matrix row without changing short-circuit evaluation.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <param name="third">The third value.</param>
    /// <param name="fourth">The fourth value.</param>
    /// <returns>Whether all four components are finite.</returns>
    private static bool IsFiniteRow(double first, double second, double third, double fourth) =>
    double.IsFinite(first) && double.IsFinite(second) && double.IsFinite(third) && double.IsFinite(fourth);

    /// <summary>Projects the corners of a nonempty box and accumulates its bounds in WPF corner order.</summary>
    /// <param name="bounds">The source axis-aligned bounds.</param>
    /// <param name="matrix">The projective transformation matrix.</param>
    /// <returns>The transformed bounds.</returns>
    private static Rect3D TransformProjectiveBounds(Rect3D bounds, Matrix3D matrix)
    {
        const int upperXMask = 4;
        var right = bounds.X + bounds.SizeX;
        var top = bounds.Y + bounds.SizeY;
        var back = bounds.Z + bounds.SizeZ;
        var first = matrix.Transform(new Point4D(bounds.X, bounds.Y, bounds.Z, 1));
        var minX = first.X / first.W;
        var minY = first.Y / first.W;
        var minZ = first.Z / first.W;
        double sizeX = 0;
        double sizeY = 0;
        double sizeZ = 0;
        for (var index = 1; index < CornerCount; index++)
        {
            var x = (index & upperXMask) == 0 ? bounds.X : right;
            var y = (index & UpperYMask) == 0 ? bounds.Y : top;
            var z = (index & 1) == 0 ? bounds.Z : back;
            var point = matrix.Transform(new Point4D(x, y, z, 1));
            IncludeCoordinate(point.X / point.W, ref minX, ref sizeX);
            IncludeCoordinate(point.Y / point.W, ref minY, ref sizeY);
            IncludeCoordinate(point.Z / point.W, ref minZ, ref sizeZ);
        }

        return new(minX, minY, minZ, sizeX, sizeY, sizeZ);
    }

    /// <summary>Expands an interval while retaining the bounds when a later coordinate is NaN.</summary>
    /// <param name="coordinate">The projected coordinate.</param>
    /// <param name="minimum">The current minimum coordinate.</param>
    /// <param name="size">The distance from the minimum to the current maximum.</param>
    private static void IncludeCoordinate(double coordinate, ref double minimum, ref double size)
    {
        if (coordinate < minimum)
        {
            size += minimum - coordinate;
            minimum = coordinate;
        }
        else if (coordinate > minimum + size)
        {
            size = coordinate - minimum;
        }
    }
}
