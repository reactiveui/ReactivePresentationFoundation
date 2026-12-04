// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/DoubleUtil.cs.
using System.Windows;

namespace MS.Internal.Ink;

/// <summary>Compares doubles the way the WPF ink engine does, with a tolerance that scales with the values.</summary>
internal static class DoubleUtil
{
    /// <summary>The smallest value that, added to one, gives a number different from one.</summary>
    internal const double DblEpsilon = 2.2204460492503131e-016;

    /// <summary>The base tolerance that is added to the magnitudes of the compared values.</summary>
    private const double ToleranceBase = 10.0;

    /// <summary>Determines whether two numbers are close to each other.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the numbers differ by no more than the tolerance.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        if (IsExactlyEqual(value1, value2))
        {
            return true;
        }

        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + ToleranceBase) * DblEpsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Determines whether two points are close to each other.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    /// <returns>Whether both coordinates are close.</returns>
    internal static bool AreClose(Point point1, Point point2) => AreClose(point1.X, point2.X) && AreClose(point1.Y, point2.Y);

    /// <summary>Determines whether two vectors are close to each other.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>Whether both components are close.</returns>
    internal static bool AreClose(Vector vector1, Vector vector2) => AreClose(vector1.X, vector2.X) && AreClose(vector1.Y, vector2.Y);

    /// <summary>Determines whether two numbers are exactly the same.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the numbers are equal.</returns>
    internal static bool IsExactlyEqual(double value1, double value2) => value1.CompareTo(value2) == 0;

    /// <summary>Determines whether the first number is less than the second and not close to it.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the first number is clearly less.</returns>
    internal static bool LessThan(double value1, double value2) => value1 < value2 && !AreClose(value1, value2);

    /// <summary>Determines whether the first number is greater than the second and not close to it.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the first number is clearly greater.</returns>
    internal static bool GreaterThan(double value1, double value2) => value1 > value2 && !AreClose(value1, value2);

    /// <summary>Determines whether the first number is less than or close to the second.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the first number is less or close.</returns>
    internal static bool LessThanOrClose(double value1, double value2) => value1 < value2 || AreClose(value1, value2);

    /// <summary>Determines whether the first number is greater than or close to the second.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the first number is greater or close.</returns>
    internal static bool GreaterThanOrClose(double value1, double value2) => value1 > value2 || AreClose(value1, value2);

    /// <summary>Determines whether a number is close to one.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number is close to one.</returns>
    internal static bool IsOne(double value) => Math.Abs(value - 1.0) < ToleranceBase * DblEpsilon;

    /// <summary>Determines whether a number is close to zero.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number is close to zero.</returns>
    internal static bool IsZero(double value) => Math.Abs(value) < ToleranceBase * DblEpsilon;

    /// <summary>Determines whether a number lies from zero to one, with the tolerance.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number is within the unit interval.</returns>
    internal static bool IsBetweenZeroAndOne(double value) => GreaterThanOrClose(value, 0) && LessThanOrClose(value, 1);
}
