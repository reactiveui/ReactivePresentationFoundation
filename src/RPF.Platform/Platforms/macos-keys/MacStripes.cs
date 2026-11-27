// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>The moving stripes that fill the bar of an indeterminate progress. Each stripe is a slanted band that leans 45 degrees to the right.</summary>
internal static class MacStripes
{
    /// <summary>The seconds between two frames of the animation.</summary>
    internal const double FrameInterval = 0.05;

    /// <summary>The distance between the left edges of two stripes, relative to the height of the bar.</summary>
    private const double PeriodRatio = 2;

    /// <summary>The number of stripe periods that pass in one second.</summary>
    private const double CyclesPerSecond = 1;

    /// <summary>The number of bar heights that the slant of a stripe needs on the left and on the right of the bar.</summary>
    private const double SlantsAcrossBar = 2;

    /// <summary>The number of periods that the first and the last stripe lie outside the bar, so that none is missing at either end.</summary>
    private const double PeriodsOutside = 2;

    /// <summary>Gets the distance between the left edges of two stripes.</summary>
    /// <param name="barHeight">The height of the bar.</param>
    /// <returns>The period in the units of the bar.</returns>
    internal static double Period(double barHeight) => barHeight * PeriodRatio;

    /// <summary>Gets how far the stripes have moved.</summary>
    /// <param name="seconds">The seconds since the animation started.</param>
    /// <param name="period">The distance between two stripes.</param>
    /// <returns>The offset from 0 up to the period; a period that is not positive gives 0.</returns>
    internal static double Phase(double seconds, double period) => period > 0 ? seconds * CyclesPerSecond * period % period : 0;

    /// <summary>Gets the left edge of the first stripe that touches a bar.</summary>
    /// <param name="track">The bar.</param>
    /// <param name="phase">The offset from <see cref="Phase"/>.</param>
    /// <returns>An edge left of the bar by one bar height and one period, so the slanted stripes that end inside the bar are drawn too.</returns>
    internal static double First(in MacDockRect track, double phase) => track.X - track.Height + phase - Period(track.Height);

    /// <summary>Counts the stripes that touch a bar.</summary>
    /// <param name="track">The bar.</param>
    /// <returns>The number of stripes from <see cref="First"/> up to the right edge of the bar.</returns>
    internal static int Count(in MacDockRect track)
    {
        var period = Period(track.Height);
        return period > 0 ? (int)Math.Ceiling((track.Width + (SlantsAcrossBar * track.Height) + (PeriodsOutside * period)) / period) : 0;
    }
}
