// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Media;
using System.Xml;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// Describes a glyph run the way a glyphs element does: the text, and for each glyph what differs from what the font gives for the
/// text. An entry reads <c>index,advance,uOffset,vOffset</c>, with advances and offsets in hundredths of the font size; a cluster of
/// several characters or glyphs starts with <c>(characters:glyphs)</c>.
/// </summary>
internal static class XpsGlyphsMarkup
{
    /// <summary>The number of units an advance or an offset of one font size has.</summary>
    private const double EmMultiplier = 100;

    /// <summary>The separator of the entries of the glyphs.</summary>
    private const char EntrySeparator = ';';

    /// <summary>The separator of the parts of an entry.</summary>
    private const char PartSeparator = ',';

    /// <summary>Computes the text and the glyph entries of a run.</summary>
    /// <param name="run">The glyph run.</param>
    /// <returns>The text, in which characters that markup cannot hold are replaced by spaces, and the entries.</returns>
    internal static (string Characters, string Indices) Create(GlyphRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var characters = Filter(run.Characters);
        var entries = new StringBuilder();
        var clusters = run.ClusterMap;
        if (characters.Length != 0 && clusters is { Count: > 0 })
        {
            AppendClusters(entries, run, characters, clusters);
        }
        else
        {
            for (var glyph = 0; glyph < run.GlyphIndices.Count; glyph++)
            {
                AppendGlyph(entries, run, glyph, glyph < characters.Length ? characters[glyph] : -1);
            }
        }

        // Entries that say nothing at the end can be left out.
        var length = entries.Length;
        while (length > 0 && entries[length - 1] == EntrySeparator)
        {
            length--;
        }

        return (characters, entries.ToString(0, length));
    }

    /// <summary>Copies the text of a run, replacing the characters that markup cannot hold.</summary>
    /// <param name="characters">The characters of the run, or null.</param>
    /// <returns>The text.</returns>
    private static string Filter(IList<char>? characters)
    {
        if (characters is null or { Count: 0 })
        {
            return string.Empty;
        }

        return string.Create(characters.Count, characters, static (text, source) =>
        {
            for (var index = 0; index < text.Length; index++)
            {
                var character = source[index];
                text[index] = XmlConvert.IsXmlChar(character) || char.IsSurrogate(character) ? character : ' ';
            }
        });
    }

    /// <summary>Appends the entries of a run whose characters and glyphs are grouped in clusters.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="run">The glyph run.</param>
    /// <param name="characters">The text of the run.</param>
    /// <param name="clusters">For each character the position of the first glyph of its cluster.</param>
    private static void AppendClusters(StringBuilder entries, GlyphRun run, string characters, IList<ushort> clusters)
    {
        var count = Math.Min(characters.Length, clusters.Count);
        var start = 0;
        while (start < count)
        {
            var firstGlyph = clusters[start];
            var end = start + 1;
            while (end < count && clusters[end] == firstGlyph)
            {
                end++;
            }

            var glyphEnd = end < count ? clusters[end] : run.GlyphIndices.Count;
            var characterCount = end - start;
            var glyphCount = Math.Max(glyphEnd - firstGlyph, 1);
            if (characterCount == 1 && glyphCount == 1)
            {
                AppendGlyph(entries, run, firstGlyph, characters[start]);
            }
            else
            {
                AppendCluster(entries, run, firstGlyph, characterCount, glyphCount);
            }

            start = end;
        }
    }

    /// <summary>Appends the entries of a cluster of several characters or glyphs, whose glyphs are always named.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="run">The glyph run.</param>
    /// <param name="firstGlyph">The position of the first glyph of the cluster.</param>
    /// <param name="characterCount">The number of characters of the cluster.</param>
    /// <param name="glyphCount">The number of glyphs of the cluster.</param>
    private static void AppendCluster(StringBuilder entries, GlyphRun run, int firstGlyph, int characterCount, int glyphCount)
    {
        _ = entries.Append('(').Append(characterCount.ToString(CultureInfo.InvariantCulture));
        if (glyphCount != 1)
        {
            _ = entries.Append(':').Append(glyphCount.ToString(CultureInfo.InvariantCulture));
        }

        _ = entries.Append(')');
        for (var glyph = firstGlyph; glyph < firstGlyph + glyphCount && glyph < run.GlyphIndices.Count; glyph++)
        {
            AppendGlyph(entries, run, glyph, -1);
        }
    }

    /// <summary>Appends the entry of one glyph.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="run">The glyph run.</param>
    /// <param name="glyph">The position of the glyph in the run.</param>
    /// <param name="character">The character the glyph stands for, or -1 when the glyph must be named.</param>
    private static void AppendGlyph(StringBuilder entries, GlyphRun run, int glyph, int character)
    {
        var typeface = run.GlyphTypeface;
        var index = run.GlyphIndices[glyph];
        var toUnits = EmMultiplier / run.FontRenderingEmSize;
        if (character < 0 || !typeface.CharacterToGlyphMap.TryGetValue(character, out var mapped) || mapped != index)
        {
            _ = entries.Append(index.ToString(CultureInfo.InvariantCulture));
        }

        var fontAdvances = run.IsSideways ? typeface.AdvanceHeights : typeface.AdvanceWidths;
        var advance = (int)Math.Round(run.AdvanceWidths[glyph] * toUnits);
        var hasFontAdvance = fontAdvances.TryGetValue(index, out var em) && (int)Math.Round(em * EmMultiplier) == advance;
        var offset = run.GlyphOffsets is { Count: > 0 } offsets ? offsets[glyph] : default;
        AppendParts(entries, [hasFontAdvance ? 0 : advance, (int)Math.Round(offset.X * toUnits), (int)Math.Round(offset.Y * toUnits)], !hasFontAdvance);
        _ = entries.Append(EntrySeparator);
    }

    /// <summary>Appends the advance and the offsets of an entry, as far as they are needed.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="parts">The advance, the horizontal offset and the vertical offset. An offset of zero is the default.</param>
    /// <param name="hasAdvance">Whether the advance differs from the advance of the font, so it is written even when it is zero.</param>
    private static void AppendParts(StringBuilder entries, ReadOnlySpan<int> parts, bool hasAdvance)
    {
        var count = parts.Length;
        while (count > 0 && parts[count - 1] == 0 && !(count == 1 && hasAdvance))
        {
            count--;
        }

        // A part that keeps its default stays empty, but its separator is needed when a later part follows.
        for (var part = 0; part < count; part++)
        {
            _ = entries.Append(PartSeparator);
            if (parts[part] != 0 || (part == 0 && hasAdvance))
            {
                _ = entries.Append(parts[part].ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}
