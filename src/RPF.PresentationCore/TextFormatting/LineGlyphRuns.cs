// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Creates the glyph runs of shaped line segments.</summary>
internal static class LineGlyphRuns
{
    /// <summary>Creates the glyph run of a text segment.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="pixelsPerDip">The display scale.</param>
    /// <param name="baselineOrigin">The baseline origin: the left end of a left-to-right run and the right end of a right-to-left run.</param>
    /// <returns>The glyph run, or null when the segment has no glyphs.</returns>
    internal static GlyphRun? Create(LineSegment segment, double pixelsPerDip, Point baselineOrigin)
    {
        if (segment.Shaped is not { Face: { } face, Glyphs: { Length: > 0 } glyphs, GlyphAdvances: { } advances } shaped || segment.Properties is null)
        {
            return null;
        }

        var map = CreateClusterMap(segment, shaped);
        return new(
            face,
            segment.Level,
            false,
            segment.Properties.FontRenderingEmSize,
            (float)pixelsPerDip,
            glyphs,
            baselineOrigin,
            advances,
            null!,
            segment.Text.ToCharArray(),
            null!,
            map!,
            null!,
            null!);
    }

    /// <summary>Determines whether a segment shows one glyph per character, in order, none of them the missing glyph, as Typeface.CheckFastPathNominalGlyphs does.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>Whether every character shows its own glyph.</returns>
    internal static bool HasNominalGlyphs(LineSegment segment)
    {
        if (segment.Shaped is not { Glyphs: { Length: > 0 } glyphs, GlyphClusters: { } clusters } shaped || glyphs.Length != segment.Text.Length || clusters.Length != glyphs.Length)
        {
            return false;
        }

        for (var index = 0; index < glyphs.Length; index++)
        {
            if (glyphs[index] == 0)
            {
                return false;
            }
        }

        return IsIdentity(shaped, clusters);
    }

    /// <summary>Creates the map from characters to glyphs, or null when each character has its own glyph in order.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="shaped">The shaped clusters.</param>
    /// <returns>The map.</returns>
    private static ushort[]? CreateClusterMap(LineSegment segment, ShapedRunData shaped)
    {
        var clusters = shaped.GlyphClusters!;
        if (clusters.Length == segment.Text.Length && IsIdentity(shaped, clusters))
        {
            return null;
        }

        var firstGlyph = new int[shaped.ClusterCount];
        for (var glyph = clusters.Length - 1; glyph >= 0; glyph--)
        {
            firstGlyph[clusters[glyph]] = glyph;
        }

        var map = new ushort[segment.Text.Length];
        for (var character = 0; character < map.Length; character++)
        {
            map[character] = (ushort)firstGlyph[shaped.FindCluster(character)];
        }

        return map;
    }

    /// <summary>Determines whether each glyph shows the character at its own position.</summary>
    /// <param name="shaped">The shaped clusters.</param>
    /// <param name="clusters">The cluster of each glyph.</param>
    /// <returns>Whether glyphs and characters correspond one to one.</returns>
    private static bool IsIdentity(ShapedRunData shaped, int[] clusters)
    {
        for (var glyph = 0; glyph < clusters.Length; glyph++)
        {
            if (shaped.GetClusterStart(clusters[glyph]) != glyph)
            {
                return false;
            }
        }

        return true;
    }
}
