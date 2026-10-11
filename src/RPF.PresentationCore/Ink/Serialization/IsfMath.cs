// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/Codec.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the arithmetic helpers of the Ink Serialized Format.</summary>
internal static class IsfMath
{
    /// <summary>The smallest relative difference of two double precision numbers.</summary>
    private const double Epsilon = 2.2204460492503131e-016;

    /// <summary>The offset that keeps the tolerance of numbers near zero from vanishing.</summary>
    private const double ToleranceOffset = 10.0;

    /// <summary>Gets the absolute value of a 32-bit integer, leaving the minimum value unchanged instead of throwing.</summary>
    /// <param name="data">The value.</param>
    /// <returns>The absolute value.</returns>
    internal static int AbsNoThrow(int data) => data < 0 ? unchecked(-data) : data;

    /// <summary>Gets the absolute value of a 64-bit integer, leaving the minimum value unchanged instead of throwing.</summary>
    /// <param name="data">The value.</param>
    /// <returns>The absolute value.</returns>
    internal static long AbsNoThrow(long data) => data < 0 ? unchecked(-data) : data;

    /// <summary>Reports whether two numbers differ by less than a few units of the last place.</summary>
    /// <param name="value1">The first number.</param>
    /// <param name="value2">The second number.</param>
    /// <returns>Whether the numbers are close.</returns>
    internal static bool AreClose(double value1, double value2)
    {
        if (BitConverter.DoubleToInt64Bits(value1) == BitConverter.DoubleToInt64Bits(value2))
        {
            return true;
        }

        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + ToleranceOffset) * Epsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Reports whether a number is closer to zero than a few units of the last place.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Whether the number is close to zero.</returns>
    internal static bool IsZero(double value) => Math.Abs(value) < ToleranceOffset * Epsilon;
}
