// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Measures and shapes runs with their shaping options when the registered backend supports them.</summary>
internal static class TextRunServices
{
    /// <summary>Measures a run.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="options">The direction, language, features and metrics mode.</param>
    /// <returns>The size.</returns>
    internal static Size Measure(string text, double fontSize, Typeface typeface, in TextShapingOptions options)
    {
        if (!options.IsDefault && TextServices.Measurer is ITextRunShaper shaper)
        {
            return shaper.Measure(text, fontSize, typeface, options);
        }

        var size = TextServices.MeasureFormatted(text, fontSize, typeface);
        return options.DisplayPixelsPerDip > 0 && text.Length > 0
            ? new(DisplayMetrics.RoundAdvances(TextServices.ShapeFormatted(text, fontSize, typeface), options.DisplayPixelsPerDip), size.Height)
            : size;
    }

    /// <summary>Shapes a run; a backend without direction support that shaped a right-to-left run from left to right gets its clusters mirrored.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The clusters.</returns>
    internal static IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, in TextShapingOptions options)
    {
        if (!options.IsDefault && TextServices.Measurer is ITextRunShaper shaper)
        {
            return shaper.Shape(text, fontSize, typeface, options);
        }

        var clusters = TextServices.ShapeFormatted(text, fontSize, typeface);
        if (options.DisplayPixelsPerDip > 0)
        {
            clusters = DisplayMetrics.RoundClusters(clusters, options.DisplayPixelsPerDip);
        }

        return options.IsRightToLeft == true && !HasRightToLeftCluster(clusters) ? Mirror(clusters) : clusters;
    }

    /// <summary>Gets whether a backend already shaped some clusters from right to left.</summary>
    /// <param name="clusters">The clusters.</param>
    /// <returns>Whether any cluster is right to left.</returns>
    private static bool HasRightToLeftCluster(IReadOnlyList<TextCluster> clusters)
    {
        foreach (var cluster in clusters)
        {
            if (cluster.IsRightToLeft)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Mirrors left-to-right clusters into a right-to-left run of the same width.</summary>
    /// <param name="clusters">The clusters in logical order.</param>
    /// <returns>The mirrored clusters.</returns>
    private static List<TextCluster> Mirror(IReadOnlyList<TextCluster> clusters)
    {
        var width = 0.0;
        foreach (var cluster in clusters)
        {
            width = Math.Max(width, cluster.X + cluster.Width);
        }

        var mirrored = new List<TextCluster>(clusters.Count);
        foreach (var cluster in clusters)
        {
            mirrored.Add(cluster with { X = width - cluster.X - cluster.Width, IsRightToLeft = true });
        }

        return mirrored;
    }
}
