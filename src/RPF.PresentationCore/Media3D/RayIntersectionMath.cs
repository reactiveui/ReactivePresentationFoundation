// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Provides elementary double-precision slab and triangle intersection mathematics.</summary>
internal static class RayIntersectionMath
{
    /// <summary>The scale-relative threshold for a parallel or degenerate triangle.</summary>
    private const double DeterminantTolerance = 1e-14;

    /// <summary>The tolerance for barycentric coordinates at triangle boundaries.</summary>
    private const double BarycentricTolerance = 1e-12;

    /// <summary>Tests whether a forward ray intersects mesh-local bounds.</summary>
    /// <param name="origin">The ray origin.</param>
    /// <param name="direction">The unnormalized ray direction.</param>
    /// <param name="bounds">The bounds to test.</param>
    /// <returns>Whether all three slab intervals overlap.</returns>
    internal static bool Bounds(Point3D origin, Vector3D direction, Rect3D bounds)
    {
        var minimum = 0.0;
        var maximum = double.PositiveInfinity;
        return Slab(origin.X, direction.X, bounds.X, bounds.X + bounds.SizeX, ref minimum, ref maximum) &&
            Slab(origin.Y, direction.Y, bounds.Y, bounds.Y + bounds.SizeY, ref minimum, ref maximum) &&
            Slab(origin.Z, direction.Z, bounds.Z, bounds.Z + bounds.SizeZ, ref minimum, ref maximum);
    }

    /// <summary>Computes a forward ray's barycentric intersection with a triangle.</summary>
    /// <param name="origin">The ray origin.</param>
    /// <param name="direction">The unnormalized ray direction.</param>
    /// <param name="a">The first triangle vertex.</param>
    /// <param name="b">The second triangle vertex.</param>
    /// <param name="c">The third triangle vertex.</param>
    /// <param name="intersection">The intersection parameter, weights, and orientation.</param>
    /// <returns>Whether the ray intersects the triangle.</returns>
    internal static bool Triangle(Point3D origin, Vector3D direction, Point3D a, Point3D b, Point3D c, out Intersection intersection)
    {
        intersection = default;
        var edge1 = b - a;
        var edge2 = c - a;
        var perpendicular = Vector3D.CrossProduct(direction, edge2);
        var determinant = Vector3D.DotProduct(edge1, perpendicular);
        var scale = edge1.Length * edge2.Length * direction.Length;
        if (!double.IsFinite(determinant) || !double.IsFinite(scale) || Math.Abs(determinant) <= scale * DeterminantTolerance)
        {
            return false;
        }

        var inverse = 1 / determinant;
        var offset = origin - a;
        var u = Vector3D.DotProduct(offset, perpendicular) * inverse;
        var cross = Vector3D.CrossProduct(offset, edge1);
        var v = Vector3D.DotProduct(direction, cross) * inverse;
        var distance = Vector3D.DotProduct(edge2, cross) * inverse;
        intersection = new(distance, u, v, determinant > 0);
        return double.IsFinite(distance) && double.IsFinite(u) && double.IsFinite(v) && distance >= 0 &&
            u >= -BarycentricTolerance && v >= -BarycentricTolerance && u + v <= 1 + BarycentricTolerance;
    }

    /// <summary>Clips the ray interval against a single axis-aligned slab.</summary>
    /// <param name="origin">The origin component.</param>
    /// <param name="direction">The direction component.</param>
    /// <param name="start">The slab's lower boundary.</param>
    /// <param name="end">The slab's upper boundary.</param>
    /// <param name="minimum">The interval's lower parameter.</param>
    /// <param name="maximum">The interval's upper parameter.</param>
    /// <returns>Whether the remaining interval is nonempty.</returns>
    private static bool Slab(double origin, double direction, double start, double end, ref double minimum, ref double maximum)
    {
        if (direction == 0)
        {
            return origin >= start && origin <= end;
        }

        var a = (start - origin) / direction;
        var b = (end - origin) / direction;
        if (a > b)
        {
            (a, b) = (b, a);
        }

        minimum = Math.Max(minimum, a);
        maximum = Math.Min(maximum, b);
        return maximum >= minimum;
    }

    /// <summary>Stores the parameter, barycentric weights, and facing of a triangle intersection.</summary>
    /// <param name="Distance">The parameter along the supplied ray direction.</param>
    /// <param name="U">The second vertex's weight.</param>
    /// <param name="V">The third vertex's weight.</param>
    /// <param name="Front">Whether the ray intersects the triangle's front face.</param>
    internal readonly record struct Intersection(double Distance, double U, double V, bool Front);
}
