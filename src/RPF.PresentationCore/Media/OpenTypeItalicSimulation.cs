// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Applies the native italic shear in font design units.</summary>
internal static class OpenTypeItalicSimulation
{
    /// <summary>The horizontal displacement per design unit above the baseline.</summary>
    private const double Shear = 87D / 256;

    /// <summary>The period of native signed-word coordinate wrapping.</summary>
    private const int WordPeriod = 65_536;

    /// <summary>Gets the unrounded horizontal displacement used for design metrics.</summary>
    /// <param name="y">The design coordinate above the baseline.</param>
    /// <returns>The horizontal displacement in design units.</returns>
    internal static double GetOffset(double y) => y * Shear;

    /// <summary>Rounds the outline displacement to the scaler precision and wraps the resulting coordinate.</summary>
    /// <param name="x">The horizontal coordinate before simulation.</param>
    /// <param name="y">The design coordinate above the baseline.</param>
    /// <param name="fractionScale">The number of fixed-point steps per design unit.</param>
    /// <returns>The simulated horizontal coordinate.</returns>
    internal static double GetOutlineX(double x, double y, int fractionScale)
    {
        var displaced = x + (Math.Round(GetOffset(y) * fractionScale, MidpointRounding.AwayFromZero) / fractionScale);
        return displaced switch
        {
            >= short.MaxValue + 1 => displaced - WordPeriod,
            < short.MinValue => displaced + WordPeriod,
            _ => displaced,
        };
    }
}
