// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Converts between device-independent units and the ideal resolution the line formatter measures in.</summary>
/// <param name="Mode">The metric mode.</param>
/// <param name="PixelsPerDip">The display scale.</param>
internal readonly record struct LineUnits(TextFormattingMode Mode, double PixelsPerDip)
{
    /// <summary>The number of ideal units per device-independent unit.</summary>
    internal const double IdealPerDip = 300;

    /// <summary>Converts a distance to ideal units, never turning a positive distance into zero.</summary>
    /// <param name="dip">The distance in device-independent units.</param>
    /// <returns>The distance in ideal units.</returns>
    internal static int ToIdeal(double dip)
    {
        var value = (int)Math.Round(dip * IdealPerDip);
        return dip > 0 ? Math.Max(value, 1) : value;
    }

    /// <summary>Converts a distance to ideal units, rounding down.</summary>
    /// <param name="dip">The distance in device-independent units.</param>
    /// <returns>The distance in ideal units.</returns>
    internal static int ToIdealFloor(double dip)
    {
        var value = (int)Math.Floor(dip * IdealPerDip);
        return dip > 0 ? Math.Max(value, 1) : value;
    }

    /// <summary>Gets the advance of a glyph or cluster in ideal units, rounded to whole device pixels in Display mode.</summary>
    /// <param name="dip">The advance in device-independent units.</param>
    /// <returns>The advance in ideal units.</returns>
    internal int ToIdealAdvance(double dip) =>
        Mode == TextFormattingMode.Display ? (int)Math.Round(Math.Round(dip * PixelsPerDip) / PixelsPerDip * IdealPerDip) : (int)Math.Round(dip * IdealPerDip);

    /// <summary>Converts an ideal distance to the real distance a line reports.</summary>
    /// <param name="ideal">The distance in ideal units.</param>
    /// <returns>The distance in device-independent units.</returns>
    internal double ToReal(int ideal)
    {
        var value = ideal / IdealPerDip;
        if (Mode == TextFormattingMode.Display)
        {
            value = Math.Round(value * PixelsPerDip) / PixelsPerDip;
        }

        return ideal > 0 ? Math.Max(value, 1 / IdealPerDip) : value;
    }
}
