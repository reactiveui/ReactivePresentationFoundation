// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Media;

namespace System.Windows.Xps.Serialization;

/// <summary>Creates the glyph runs the serializer writes for the text of text commands.</summary>
internal static class XpsTextRuns
{
    /// <summary>The bidirectional level of a right-to-left run.</summary>
    private const int RightToLeftLevel = 1;

    /// <summary>Creates the glyph run of a shaped run. A right-to-left run lists its glyphs in reading order from its right edge, as a glyph run does.</summary>
    /// <param name="face">The face of the run.</param>
    /// <param name="run">The shaped run, whose glyphs are in order from left to right.</param>
    /// <param name="text">The characters of the run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="origin">The origin of the baseline: the left end of a left-to-right run and the right end of a right-to-left run.</param>
    /// <returns>The glyph run.</returns>
    internal static GlyphRun Create(GlyphTypeface face, ShapedTextRun run, string text, double fontSize, Point origin)
    {
        var count = run.GlyphIndices.Count;
        var glyphs = new ushort[count];
        var advances = new double[count];
        var starts = new int[count];
        Point[]? offsets = null;
        for (var index = 0; index < count; index++)
        {
            var source = run.IsRightToLeft ? count - 1 - index : index;
            glyphs[index] = run.GlyphIndices[source];
            advances[index] = run.Advances[source];
            starts[index] = run.Clusters[source];
            if (run.VerticalOffsets is { } raised && raised[source] != 0)
            {
                offsets ??= new Point[count];
                offsets[index] = new(0, raised[source]);
            }
        }

        var map = ClusterMap(starts, text.Length);
        return new(
            face,
            run.IsRightToLeft ? RightToLeftLevel : 0,
            false,
            fontSize,
            1F,
            glyphs,
            origin,
            advances,
            offsets!,
            Characters(text, count, map)!,
            null!,
            map!,
            null!,
            null!);
    }

    /// <summary>Creates the glyph run of text with the glyph and advance the font gives each character, without shaping.</summary>
    /// <param name="face">The face of the text.</param>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="rightToLeft">Whether the text is right to left.</param>
    /// <param name="origin">The top left of the text.</param>
    /// <param name="baseline">The distance from the top of the text to its baseline.</param>
    /// <returns>The glyph run.</returns>
    internal static GlyphRun CreateUnshaped(GlyphTypeface face, string text, double fontSize, bool rightToLeft, Point origin, double baseline)
    {
        var characterMap = face.CharacterToGlyphMap;
        var widths = face.AdvanceWidths;
        List<ushort> glyphs = [];
        List<double> advances = [];
        List<int> starts = [];
        var width = 0.0;
        var position = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var glyph = characterMap.TryGetValue(rune.Value, out var index) ? index : (ushort)0;
            var advance = widths.TryGetValue(glyph, out var em) ? em * fontSize : 0;
            glyphs.Add(glyph);
            advances.Add(advance);
            starts.Add(position);
            width += advance;
            position += rune.Utf16SequenceLength;
        }

        // A right-to-left run lists its glyphs in reading order from its right edge.
        var map = ClusterMap([.. starts], text.Length);
        var start = new Point(rightToLeft ? origin.X + width : origin.X, origin.Y + baseline);
        return new(
            face,
            rightToLeft ? RightToLeftLevel : 0,
            false,
            fontSize,
            1F,
            glyphs,
            start,
            advances,
            null!,
            Characters(text, glyphs.Count, map)!,
            null!,
            map!,
            null!,
            null!);
    }

    /// <summary>Gets the characters of a glyph run, which need a cluster map unless there is a glyph for each of them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="glyphs">The number of glyphs.</param>
    /// <param name="map">The cluster map, or null.</param>
    /// <returns>The characters, or null when no map says which glyph shows which of them.</returns>
    private static char[]? Characters(string text, int glyphs, ushort[]? map) => map is null && glyphs != text.Length ? null : text.ToCharArray();

    /// <summary>Determines whether cluster positions are inside the text and never go back.</summary>
    /// <param name="starts">The cluster positions.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>Whether they follow the text.</returns>
    private static bool IsOrdered(int[] starts, int length)
    {
        for (var glyph = 0; glyph < starts.Length; glyph++)
        {
            if (starts[glyph] < 0 || starts[glyph] >= length || (glyph > 0 && starts[glyph] < starts[glyph - 1]))
            {
                return false;
            }
        }

        return starts.Length != 0;
    }

    /// <summary>Determines whether each glyph is the glyph of the character at its own position.</summary>
    /// <param name="starts">The cluster positions.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>Whether glyphs and characters correspond one to one.</returns>
    private static bool IsIdentity(int[] starts, int length)
    {
        for (var glyph = 0; glyph < starts.Length; glyph++)
        {
            if (starts[glyph] != glyph)
            {
                return false;
            }
        }

        return starts.Length == length;
    }

    /// <summary>Creates the map from each character to the first glyph of its cluster.</summary>
    /// <param name="starts">The position of the first character of the cluster of each glyph, in the order of the glyphs.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The map, or null when each glyph is the glyph of the character at its own position, or the clusters do not follow the text.</returns>
    private static ushort[]? ClusterMap(int[] starts, int length)
    {
        if (!IsOrdered(starts, length) || IsIdentity(starts, length))
        {
            return null;
        }

        var map = new ushort[length];
        var current = 0;
        var first = 0;
        for (var character = 0; character < length; character++)
        {
            while (current + 1 < starts.Length && starts[current + 1] <= character)
            {
                current++;
                first = starts[current] == starts[current - 1] ? first : current;
            }

            map[character] = (ushort)first;
        }

        return map;
    }
}
