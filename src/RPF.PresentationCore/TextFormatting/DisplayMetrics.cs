// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Rounds advances and line metrics to whole device pixels, as <c>TextFormattingMode.Display</c> measures text.</summary>
internal static class DisplayMetrics
{
    /// <summary>Rounds a distance to whole device pixels; a positive distance never becomes zero.</summary>
    /// <param name="value">The distance in device-independent units.</param>
    /// <param name="pixelsPerDip">The device pixels per unit; zero or less leaves the distance unchanged.</param>
    /// <returns>The rounded distance.</returns>
    internal static double RoundToPixels(double value, double pixelsPerDip) =>
        pixelsPerDip <= 0 || !double.IsFinite(value) || value <= 0 ? value : Math.Max(1, Math.Round(value * pixelsPerDip)) / pixelsPerDip;

    /// <summary>Rounds an advance to whole device pixels; an advance of zero stays zero.</summary>
    /// <param name="advance">The advance in device-independent units.</param>
    /// <param name="pixelsPerDip">The device pixels per unit.</param>
    /// <returns>The rounded advance.</returns>
    internal static double RoundAdvance(double advance, double pixelsPerDip) => Math.Round(advance * pixelsPerDip) / pixelsPerDip;

    /// <summary>Sums the advances of clusters after each was rounded to whole device pixels.</summary>
    /// <param name="clusters">The clusters of a run.</param>
    /// <param name="pixelsPerDip">The device pixels per unit used for the sum.</param>
    /// <returns>The width of the run.</returns>
    internal static double RoundAdvances(IReadOnlyList<TextCluster> clusters, double pixelsPerDip)
    {
        var width = 0.0;
        for (var index = 0; index < clusters.Count; index++)
        {
            width += RoundAdvance(clusters[index].Width, pixelsPerDip);
        }

        return width;
    }

    /// <summary>Positions the clusters of a run with advances that were rounded to whole device pixels.</summary>
    /// <param name="clusters">The clusters in logical order.</param>
    /// <param name="pixelsPerDip">The device pixels per unit used to place the clusters.</param>
    /// <returns>The repositioned clusters.</returns>
    internal static List<TextCluster> RoundClusters(IReadOnlyList<TextCluster> clusters, double pixelsPerDip)
    {
        var result = new List<TextCluster>(clusters.Count);
        var width = 0.0;
        var rightToLeft = false;
        for (var index = 0; index < clusters.Count; index++)
        {
            rightToLeft |= clusters[index].IsRightToLeft;
            width += RoundAdvance(clusters[index].Width, pixelsPerDip);
        }

        var x = rightToLeft ? width : 0.0;
        for (var index = 0; index < clusters.Count; index++)
        {
            var cluster = clusters[index];
            var advance = RoundAdvance(cluster.Width, pixelsPerDip);
            if (cluster.IsRightToLeft)
            {
                x -= advance;
                result.Add(cluster with { X = x, Width = advance });
                continue;
            }

            result.Add(cluster with { X = x, Width = advance });
            x += advance;
        }

        return result;
    }
}
