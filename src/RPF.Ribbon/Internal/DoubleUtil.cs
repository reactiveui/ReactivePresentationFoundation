// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/MS/Internal/Generated/DoubleUtil.cs.
namespace MS.Internal;

/// <summary>Compares double values the way WPF layout does: values that differ by rounding noise count as equal.</summary>
internal static class DoubleUtil
{
    /// <summary>The smallest value that changes 1.0 when it is added to it.</summary>
    private const double Epsilon = 2.2204460492503131e-016;

    /// <summary>The slack added to the magnitude of the compared values.</summary>
    private const double Slack = 10.0;

    /// <summary>Determines whether two values are equal or differ by rounding noise only.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the values are close. Two infinities of the same sign are close; nothing is close to NaN.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        // Equal values, infinities included, are close; the subtraction below would turn two infinities into NaN.
        if (value1 <= value2 && value1 >= value2)
        {
            return true;
        }

        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + Slack) * Epsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Determines whether a value is less than another and not close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is clearly less.</returns>
    internal static bool LessThan(double value1, double value2) => value1 < value2 && !AreClose(value1, value2);

    /// <summary>Determines whether a value is greater than another and not close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is clearly greater.</returns>
    internal static bool GreaterThan(double value1, double value2) => value1 > value2 && !AreClose(value1, value2);

    /// <summary>Determines whether a value is less than another or close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is less or close.</returns>
    internal static bool LessThanOrClose(double value1, double value2) => value1 < value2 || AreClose(value1, value2);

    /// <summary>Determines whether a value is greater than another or close to it.</summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns>Whether the first value is greater or close.</returns>
    internal static bool GreaterThanOrClose(double value1, double value2) => value1 > value2 || AreClose(value1, value2);
}
