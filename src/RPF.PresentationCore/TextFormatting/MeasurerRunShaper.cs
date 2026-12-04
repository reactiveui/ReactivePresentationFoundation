// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media;

namespace System.Windows.Media.TextFormatting;

/// <summary>Measures text with the registered measurer when no glyphs are available; the clusters have widths but the run has no glyphs.</summary>
internal sealed class MeasurerRunShaper : IRunShaper
{
    /// <summary>The shared instance.</summary>
    internal static readonly MeasurerRunShaper Instance = new();

    /// <inheritdoc/>
    public bool TryShape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output)
    {
        var features = RunFeatures.Compile(properties.TypographyProperties);
        TextShapingOptions options = new(rightToLeft ? true : null, features) { Language = RunLanguage.Of(properties) };
        var clusters = TextRunServices.Shape(text, properties.FontRenderingEmSize, properties.Typeface, options);
        var starts = new int[clusters.Count];
        var widths = new int[clusters.Count];
        var position = 0;
        for (var index = 0; index < clusters.Count; index++)
        {
            starts[index] = position;
            widths[index] = units.ToIdealAdvance(clusters[index].Width);
            position += clusters[index].Length;
        }

        if (position != text.Length || starts.Length == 0)
        {
            return false;
        }

        output.Add(new(null, text.Length, rightToLeft, starts, widths, null));
        return true;
    }
}
