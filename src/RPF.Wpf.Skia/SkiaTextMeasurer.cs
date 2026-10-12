// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia text measurer behavior.</summary>
public sealed class SkiaTextMeasurer : ITextShaper
{
    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public Size Measure(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var font = new SKFont(SkiaFontProvider.Resolve(typeface), (float)fontSize);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        return new(shaper.Shape(text, font).Width, font.Spacing);
    }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public Size Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var font = new SKFont(SkiaFontProvider.Default, (float)fontSize);
        return new(font.MeasureText(text), font.Spacing);
    }

    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var font = new SKFont(SkiaFontProvider.Resolve(typeface), (float)fontSize);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf8(text);
        buffer.GuessSegmentProperties();
        var result = shaper.Shape(buffer, font);
        var offsets = GetUtf8Offsets(text);
        var positions = new SortedDictionary<int, ClusterBounds>();
        var rightToLeft = buffer.Direction == HarfBuzzSharp.Direction.RightToLeft;
        for (var index = 0; index < result.Clusters.Length; index++)
        {
            var start = offsets[(int)result.Clusters[index]];
            var x = result.Points[index].X;
            var end = index + 1 < result.Points.Length ? result.Points[index + 1].X : result.Width;
            if (positions.TryGetValue(start, out var bounds))
            {
                positions[start] = new(Math.Min(bounds.Start, x), Math.Max(bounds.End, end));
            }
            else
            {
                positions.Add(start, new(x, end));
            }
        }

        var logical = new List<KeyValuePair<int, ClusterBounds>>(positions);
        var clusters = new List<TextCluster>(logical.Count);
        for (var index = 0; index < logical.Count; index++)
        {
            var entry = logical[index];
            var end = index + 1 < logical.Count ? logical[index + 1].Key : text.Length;
            clusters.Add(new(entry.Key, end - entry.Key, entry.Value.Start, Math.Max(0, entry.Value.End - entry.Value.Start), rightToLeft));
        }

        return clusters;
    }

    /// <summary>Maps UTF-8 byte offsets to UTF-16 character offsets.</summary>
    /// <param name = "text">The source text.</param>
    /// <returns>The offset map.</returns>
    private static Dictionary<int, int> GetUtf8Offsets(string text)
    {
        var offsets = new Dictionary<int, int>();
        var bytes = 0;
        var characters = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            offsets.Add(bytes, characters);
            bytes += rune.Utf8SequenceLength;
            characters += rune.Utf16SequenceLength;
        }

        offsets.Add(bytes, characters);
        return offsets;
    }

    /// <summary>Validates a font size representable by Skia.</summary>
    /// <param name="fontSize">The requested font size.</param>
    private static void ValidateFontSize(double fontSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        if (double.IsFinite(fontSize) && fontSize <= float.MaxValue)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(fontSize));
    }

    /// <summary>Stores a cluster's visual advance bounds.</summary>
    /// <param name = "Start">The visual start.</param>
    /// <param name = "End">The visual end.</param>
    private readonly record struct ClusterBounds(double Start, double End);
}
