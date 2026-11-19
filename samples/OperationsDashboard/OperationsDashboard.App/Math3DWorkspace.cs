// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.Media3D;

namespace OperationsDashboard.App;

/// <summary>Evaluates the retained 3D mathematics examples without requiring a native 3D engine.</summary>
internal static class Math3DWorkspace
{
    /// <summary>The first fixture coefficient.</summary>
    private const double Two = 2;

    /// <summary>The second fixture coefficient.</summary>
    private const double Three = 3;

    /// <summary>The third fixture coefficient.</summary>
    private const double Four = 4;

    /// <summary>The fourth fixture coefficient.</summary>
    private const double Five = 5;

    /// <summary>The fifth fixture coefficient.</summary>
    private const double Six = 6;

    /// <summary>The sixth fixture coefficient.</summary>
    private const double Seven = 7;

    /// <summary>The depth of the perspective projection fixture.</summary>
    private const double Eight = 8;

    /// <summary>The interpolation midpoint.</summary>
    private const double Half = 0.5;

    /// <summary>A coordinate where adding one rounds back to the same double.</summary>
    private const double LargeCoordinate = 1e16;

    /// <summary>A subnormal divisor whose reciprocal overflows.</summary>
    private const double SubnormalDivisor = 1e-320;

    /// <summary>The difference between the near-parallel fixture coordinates.</summary>
    private const double NearParallelOffset = 4.440892098500626e-16;

    /// <summary>Parses invariant point text using the 3D type converter with a French culture.</summary>
    /// <param name="text">The point text to convert.</param>
    /// <returns>The converted point.</returns>
    internal static Point3D ParsePoint(string text) =>
        (Point3D)new Point3DConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), text)!;

    /// <summary>Formats a point using French decimal and list separators.</summary>
    /// <param name="point">The point to format.</param>
    /// <returns>The formatted point.</returns>
    internal static string FormatPointFrench(Point3D point) => point.ToString(CultureInfo.GetCultureInfo("fr-FR"));

    /// <summary>Checks a point against the unit cube's inclusive bounds.</summary>
    /// <param name="x">The point's horizontal coordinate.</param>
    /// <returns>Whether the point is inside or on the cube.</returns>
    internal static bool BoundsContain(double x) => new Rect3D(0, 0, 0, 1, 1, 1).Contains(new Point3D(x, Half, Half));

    /// <summary>Checks whether a finite unit cube contains empty bounds.</summary>
    /// <returns>The result reported by the runtime.</returns>
    internal static bool BoundsContainEmpty() => new Rect3D(0, 0, 0, 1, 1, 1).Contains(Rect3D.Empty);

    /// <summary>Checks whether empty bounds contain empty bounds.</summary>
    /// <returns>The result reported by the runtime.</returns>
    internal static bool EmptyContainsEmpty() => Rect3D.Empty.Contains(Rect3D.Empty);

    /// <summary>Checks the positive-infinity edge of unbounded X extent.</summary>
    /// <returns>Whether the infinite edge belongs to the bounds.</returns>
    internal static bool UnboundedContainsInfinity() =>
        new Rect3D(0, 0, 0, double.PositiveInfinity, 1, 1).Contains(new Point3D(double.PositiveInfinity, Half, Half));

    /// <summary>Shows the extent computed when small bounds are united at a large coordinate.</summary>
    /// <returns>The resulting X extent.</returns>
    internal static double LargeCoordinateUnionWidth()
    {
        var bounds = new Rect3D(LargeCoordinate, 0, 0, 1, 1, 1);
        bounds.Union(bounds);
        return bounds.SizeX;
    }

    /// <summary>Unites empty bounds with a point at positive infinity.</summary>
    /// <returns>Whether the resulting X extent is NaN.</returns>
    internal static bool InfinitePointUnionHasNaNWidth()
    {
        var bounds = Rect3D.Empty;
        bounds.Union(new Point3D(double.PositiveInfinity, 0, 0));
        return double.IsNaN(bounds.SizeX);
    }

    /// <summary>Intersects touching zero-width bounds whose endpoints differ only in zero's sign.</summary>
    /// <returns>Whether the intersection retains a negative-zero X extent.</returns>
    internal static bool IntersectionHasNegativeZeroWidth()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var first = new Rect3D(0, 0, 0, negativeZero, 1, 1);
        var second = new Rect3D(negativeZero, 0, 0, negativeZero, 1, 1);
        first.Intersect(second);
        return first.SizeX == 0 && double.IsNegative(first.SizeX);
    }

    /// <summary>Divides a vector by a subnormal value whose reciprocal overflows.</summary>
    /// <returns>Whether the resulting X component is positive infinity.</returns>
    internal static bool SubnormalVectorDivisionOverflows() =>
        double.IsPositiveInfinity((new Vector3D(SubnormalDivisor, 0, 0) / SubnormalDivisor).X);

    /// <summary>Computes the small angle between two nearly parallel vectors.</summary>
    /// <returns>The angle in degrees.</returns>
    internal static double NearParallelAngle() => Vector3D.AngleBetween(new(1, 1, 0), new(1, 1 + NearParallelOffset, 0));

    /// <summary>Calculates centered transforms, array transforms, interpolation and a projective inverse.</summary>
    /// <param name="angle">The rotation angle in degrees.</param>
    /// <returns>The actual calculated values.</returns>
    internal static Math3DResult Calculate(double angle)
    {
        var center = new Point3D(Two, Three, Four);
        var centered = Matrix3D.Identity;
        centered.ScaleAt(new(Two, Three, Four), center);
        centered.RotateAt(new(new Vector3D(0, 0, 1), angle), center);
        var point = centered.Transform(new Point3D(Three, Three, Four));
        var vector = centered.Transform(new Vector3D(1, 0, 0));
        var batch = new[] { new Point3D(1, Two, Three), new Point3D(-1, -Two, -Three) };
        var scale = Matrix3D.Identity;
        scale.Scale(new(Two, Three, Four));
        scale.Transform(batch);
        var halfway = Quaternion.Slerp(Quaternion.Identity, new(new Vector3D(0, 0, 1), angle), Half);
        var projective = new Matrix3D(Two, 1, 0, 0, 0, Three, 0, 0, 0, 0, Four, 1, Five, Six, Seven, Two);
        var projected = projective.Transform(new Point4D(1, Two, Three, 1));
        var hasInverse = projective.HasInverse;
        projective.Invert();
        var restored = projective.Transform(projected);
        var perspective = Matrix3D.Identity;
        perspective.M34 = 1;
        perspective.M44 = 0;
        var perspectivePoint = perspective.Transform(new Point3D(Two, Four, Eight));
        var homogeneousPoint = perspective.Transform(new Point4D(Two, Four, Eight, 1));
        return new(center, point, vector, batch, halfway, projected, restored, hasInverse, perspectivePoint, homogeneousPoint);
    }
}
