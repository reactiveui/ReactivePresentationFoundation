// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/DoubleUtil.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Compares doubles with the relative tolerance WPF's scrolling and track code uses.</summary>
internal static class ScrollDoubleUtil
{
    /// <summary>The smallest value such that 1.0 + epsilon differs from 1.0.</summary>
    private const double Epsilon = 2.2204460492503131e-016;

    /// <summary>The constant added to the magnitudes, so that values near zero are compared with an absolute tolerance.</summary>
    private const double MagnitudeOffset = 10.0;

    /// <summary>Tells whether two doubles are within a tolerance proportional to their magnitudes.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the values are close.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        // Infinities are only close to themselves, which the tolerance check below cannot tell.
        if (double.IsInfinity(value1) || double.IsInfinity(value2))
        {
            return double.IsPositiveInfinity(value1) == double.IsPositiveInfinity(value2) && double.IsNegativeInfinity(value1) == double.IsNegativeInfinity(value2);
        }

        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + MagnitudeOffset) * Epsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Tells whether two sizes are close in both dimensions.</summary>
    /// <param name="size1">The first size.</param>
    /// <param name="size2">The second size.</param>
    /// <returns>Whether the sizes are close.</returns>
    internal static bool AreClose(Size size1, Size size2) => AreClose(size1.Width, size2.Width) && AreClose(size1.Height, size2.Height);

    /// <summary>Tells whether two vectors are close in both components.</summary>
    /// <param name="vector1">The first vector.</param>
    /// <param name="vector2">The second vector.</param>
    /// <returns>Whether the vectors are close.</returns>
    internal static bool AreClose(Vector vector1, Vector vector2) => AreClose(vector1.X, vector2.X) && AreClose(vector1.Y, vector2.Y);

    /// <summary>Tells whether the first value is less than the second and not close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is clearly less.</returns>
    internal static bool LessThan(double value1, double value2) => value1 < value2 && !AreClose(value1, value2);

    /// <summary>Tells whether the first value is greater than the second and not close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is clearly greater.</returns>
    internal static bool GreaterThan(double value1, double value2) => value1 > value2 && !AreClose(value1, value2);

    /// <summary>Tells whether the first value is less than the second or close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is less or close.</returns>
    internal static bool LessThanOrClose(double value1, double value2) => value1 < value2 || AreClose(value1, value2);

    /// <summary>Tells whether the first value is greater than the second or close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is greater or close.</returns>
    internal static bool GreaterThanOrClose(double value1, double value2) => value1 > value2 || AreClose(value1, value2);

    /// <summary>Tells whether a value is close to zero.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is close to zero.</returns>
    internal static bool IsZero(double value) => Math.Abs(value) < MagnitudeOffset * Epsilon;

    /// <summary>Tells whether a value is greater than zero and not close to it.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is clearly positive.</returns>
    internal static bool GreaterThanZero(double value) => value >= MagnitudeOffset * Epsilon;

    /// <summary>Tells whether a value is a finite number, as WPF's shape validation does.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is neither NaN nor infinite.</returns>
    internal static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
