// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media;

namespace System.Windows.Media.TextFormatting;

/// <summary>Shapes text with the registered renderer, which supplies real glyphs, clusters and font fallback.</summary>
internal sealed class ProviderRunShaper : IRunShaper
{
    /// <summary>The shared instance.</summary>
    internal static readonly ProviderRunShaper Instance = new();

    /// <inheritdoc/>
    public bool TryShape(string text, TextRunProperties properties, bool rightToLeft, in LineUnits units, List<ShapedRunData> output)
    {
        TextShapingOptions options = new(rightToLeft, RunFeatures.Compile(properties.TypographyProperties)) { Language = RunLanguage.Of(properties) };
        if (TextServices.Measurer is not ITextGlyphProvider provider
            || provider.ShapeGlyphs(text, properties.FontRenderingEmSize, properties.Typeface, options) is not { } shaped
            || !CoversText(shaped, text.Length))
        {
            return false;
        }

        var first = output.Count;
        foreach (var run in shaped.Runs)
        {
            if (run.GlyphIndices.Count == 0 || !TryConvert(run, units, out var data))
            {
                output.RemoveRange(first, output.Count - first);
                return false;
            }

            output.Add(data);
        }

        return true;
    }

    /// <summary>Determines whether the runs are contiguous and cover the whole text.</summary>
    /// <param name="shaped">The shaped text.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>Whether the runs tile the text.</returns>
    private static bool CoversText(ShapedText shaped, int length)
    {
        var position = 0;
        foreach (var run in shaped.Runs)
        {
            if (run.Start != position || run.Length <= 0 || run.Clusters.Count != run.GlyphIndices.Count || run.Advances.Count != run.GlyphIndices.Count)
            {
                return false;
            }

            position += run.Length;
        }

        return position == length && shaped.Runs.Count > 0;
    }

    /// <summary>Converts a shaped run to logical order with ideal advances.</summary>
    /// <param name="run">The shaped run, whose glyphs are in order from left to right.</param>
    /// <param name="units">The unit conversion.</param>
    /// <param name="data">Receives the converted run.</param>
    /// <returns>Whether the run could be converted.</returns>
    private static bool TryConvert(ShapedTextRun run, in LineUnits units, out ShapedRunData data)
    {
        var count = run.GlyphIndices.Count;
        var glyphs = new ushort[count];
        var advances = new double[count];
        var starts = new List<int>(count);
        var widths = new List<int>(count);
        var clusters = new int[count];
        var previous = -1;
        for (var index = 0; index < count; index++)
        {
            var source = run.IsRightToLeft ? count - 1 - index : index;
            var start = run.Clusters[source];
            if (start < previous || start >= run.Length)
            {
                data = null!;
                return false;
            }

            var ideal = units.ToIdealAdvance(run.Advances[source]);
            if (start != previous)
            {
                starts.Add(start);
                widths.Add(0);
                previous = start;
            }

            widths[^1] += ideal;
            glyphs[index] = run.GlyphIndices[source];
            advances[index] = ideal / LineUnits.IdealPerDip;
            clusters[index] = starts.Count - 1;
        }

        if (starts[0] != 0)
        {
            starts[0] = 0;
        }

        _ = TextFaceResolver.TryResolve(run.FontFile, run.FamilyName, run.Weight, run.Style, run.Simulations, run.FaceIndex, out var face);
        data = new(face, run.Length, run.IsRightToLeft, [.. starts], [.. widths], face is null ? null : new GlyphData(glyphs, advances, clusters));
        return true;
    }
}
