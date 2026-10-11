// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Places the progress bar and the overlay icon on the square dock tile.</summary>
internal static class MacDockGeometry
{
    /// <summary>The distance of the bar from the edges of the tile, relative to the tile size.</summary>
    private const double MarginRatio = 0.08;

    /// <summary>The height of the bar, relative to the tile size.</summary>
    private const double BarHeightRatio = 0.12;

    /// <summary>The side of the overlay icon, relative to the tile size.</summary>
    private const double OverlayRatio = 0.4;

    /// <summary>The space between the bar and the overlay icon, relative to the margin.</summary>
    private const double OverlayGapRatio = 0.5;

    /// <summary>The number of margins that a side of the tile loses to the bar: one on each end.</summary>
    private const double MarginsPerSide = 2;

    /// <summary>Gets the track of the progress bar: along the bottom of the tile, inside the margin.</summary>
    /// <param name="size">The side of the tile.</param>
    /// <returns>The track.</returns>
    internal static MacDockRect Track(double size) =>
        new(size * MarginRatio, size * MarginRatio, size * (1 - (MarginsPerSide * MarginRatio)), size * BarHeightRatio);

    /// <summary>Gets the filled part of a track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="fraction">The completed fraction, which is limited to 0 to 1.</param>
    /// <returns>The part that starts at the left edge of the track and is as wide as the fraction.</returns>
    internal static MacDockRect Fill(in MacDockRect track, double fraction) =>
        track with { Width = track.Width * Math.Clamp(double.IsNaN(fraction) ? 0 : fraction, 0, 1) };

    /// <summary>Gets the place of the overlay icon: the bottom right of the tile, above the track of the bar.</summary>
    /// <param name="size">The side of the tile.</param>
    /// <returns>The square the icon is drawn into.</returns>
    internal static MacDockRect Overlay(double size)
    {
        var side = size * OverlayRatio;
        var track = Track(size);
        return new(size - (size * MarginRatio) - side, track.Top + (size * MarginRatio * OverlayGapRatio), side, side);
    }
}
