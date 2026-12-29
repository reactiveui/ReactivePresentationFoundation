// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The shaped clusters of one piece of text in one face, in logical order, with advances in ideal units.</summary>
internal sealed class ShapedRunData
{
    /// <summary>The first character of each cluster, relative to the start of the run.</summary>
    private readonly int[] _clusterStarts;

    /// <summary>The advance of each cluster in ideal units.</summary>
    private readonly int[] _clusterWidths;

    /// <summary>Initializes a new instance of the <see cref="ShapedRunData"/> class.</summary>
    /// <param name="face">The face that owns the glyphs, or null when the run has no glyphs.</param>
    /// <param name="length">The number of characters of the run.</param>
    /// <param name="rightToLeft">Whether the run is right to left.</param>
    /// <param name="clusterStarts">The first character of each cluster, ascending.</param>
    /// <param name="clusterWidths">The advance of each cluster.</param>
    /// <param name="glyphData">The glyphs in logical order, or null.</param>
    internal ShapedRunData(GlyphTypeface? face, int length, bool rightToLeft, int[] clusterStarts, int[] clusterWidths, GlyphData? glyphData)
    {
        Face = face;
        Length = length;
        IsRightToLeft = rightToLeft;
        _clusterStarts = clusterStarts;
        _clusterWidths = clusterWidths;
        Glyphs = glyphData?.Glyphs;
        GlyphAdvances = glyphData?.Advances;
        GlyphClusters = glyphData?.Clusters;
    }

    /// <summary>Gets the face that owns the glyphs, or null when the run has no glyphs.</summary>
    internal GlyphTypeface? Face { get; }

    /// <summary>Gets the number of characters of the run.</summary>
    internal int Length { get; }

    /// <summary>Gets a value indicating whether the run is right to left.</summary>
    internal bool IsRightToLeft { get; }

    /// <summary>Gets the glyph indices in logical order, or null.</summary>
    internal ushort[]? Glyphs { get; }

    /// <summary>Gets the glyph advances in device-independent units in logical order, or null.</summary>
    internal double[]? GlyphAdvances { get; }

    /// <summary>Gets the cluster index of each glyph, or null.</summary>
    internal int[]? GlyphClusters { get; }

    /// <summary>Gets the number of clusters.</summary>
    internal int ClusterCount => _clusterStarts.Length;

    /// <summary>Gets the first character of a cluster.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The character offset relative to the run.</returns>
    internal int GetClusterStart(int cluster) => cluster >= _clusterStarts.Length ? Length : _clusterStarts[cluster];

    /// <summary>Gets the advance of a cluster.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The advance in ideal units.</returns>
    internal int GetClusterWidth(int cluster) => _clusterWidths[cluster];

    /// <summary>Applies the nominal face's horizontal pairs before the fallback shaper publishes the run.</summary>
    /// <param name="cache">The face metrics.</param>
    /// <param name="size">The rendering em size.</param>
    /// <param name="units">The formatting units.</param>
    internal void ApplyKerning(FaceAdvanceCache cache, double size, in LineUnits units)
    {
        var pairs = cache.Kerning;
        if (!pairs.HasPairs || Glyphs is not { } glyphs || GlyphAdvances is not { } advances || GlyphClusters is not { } clusters)
        {
            return;
        }

        var em = Face!.FontData.Metrics.UnitsPerEm;
        for (var i = 1; i < glyphs.Length; i++)
        {
            if (advances[i - 1] == 0 || advances[i] == 0)
            {
                continue;
            }

            var adjustment = pairs.GetAdjustment(glyphs[i - 1], glyphs[i]);
            if (adjustment != 0)
            {
                var width = units.ToIdealAdvance(Math.Max(0, cache.GetAdvance(glyphs[i - 1]) + ((double)adjustment / em)) * size);
                _clusterWidths[clusters[i - 1]] += width - (int)Math.Round(advances[i - 1] * LineUnits.IdealPerDip);
                advances[i - 1] = width / LineUnits.IdealPerDip;
            }
        }
    }

    /// <summary>Gets the index of the cluster that contains a character.</summary>
    /// <param name="character">The character offset relative to the run.</param>
    /// <returns>The cluster index.</returns>
    internal int FindCluster(int character)
    {
        var index = Array.BinarySearch(_clusterStarts, character);
        return index >= 0 ? index : Math.Max(0, ~index - 1);
    }

    /// <summary>Gets the total advance of the run.</summary>
    /// <returns>The advance in ideal units.</returns>
    internal int GetTotalWidth()
    {
        var total = 0;
        foreach (var width in _clusterWidths)
        {
            total += width;
        }

        return total;
    }

    /// <summary>Widens selected clusters with at most one copy of the run storage.</summary>
    /// <param name="text">The text of this run.</param>
    /// <param name="limit">The exclusive cluster limit.</param>
    /// <param name="distribution">The remaining expansion shared across runs.</param>
    /// <param name="added">The resulting increase in this run's width.</param>
    /// <returns>The widened copy, or the original run when unchanged.</returns>
    internal ShapedRunData Widen(string text, int limit, ref LineJustification distribution, out int added)
    {
        int[]? widths = null;
        added = 0;
        for (var cluster = 0; cluster < limit && distribution.Remaining > 0; cluster++)
        {
            if (!distribution.Emergency && !LineBreakClasses.IsSpaceAt(text, _clusterStarts[cluster]))
            {
                continue;
            }

            var delta = distribution.Take();
            if (delta > 0)
            {
                widths ??= (int[])_clusterWidths.Clone();
                widths[cluster] += delta;
                added += delta;
            }
        }

        return widths is null ? this : new(Face, Length, IsRightToLeft, _clusterStarts, widths, WidenGlyphs(widths));
    }

    /// <summary>Cuts a range of whole clusters from the run.</summary>
    /// <param name="firstCluster">The first cluster of the slice.</param>
    /// <param name="clusterCount">The number of clusters of the slice.</param>
    /// <returns>The slice, whose character offsets are relative to its own start.</returns>
    internal ShapedRunData Slice(int firstCluster, int clusterCount)
    {
        if (firstCluster == 0 && clusterCount == _clusterStarts.Length)
        {
            return this;
        }

        var start = GetClusterStart(firstCluster);
        var length = GetClusterStart(firstCluster + clusterCount) - start;
        var starts = new int[clusterCount];
        var widths = new int[clusterCount];
        for (var index = 0; index < clusterCount; index++)
        {
            starts[index] = _clusterStarts[firstCluster + index] - start;
            widths[index] = _clusterWidths[firstCluster + index];
        }

        return new(Face, length, IsRightToLeft, starts, widths, SliceGlyphs(firstCluster, clusterCount));
    }

    /// <summary>Cuts the glyphs of a range of whole clusters.</summary>
    /// <param name="firstCluster">The first cluster of the slice.</param>
    /// <param name="clusterCount">The number of clusters of the slice.</param>
    /// <returns>The glyphs of the slice, or null when the run has no glyphs.</returns>
    private GlyphData? SliceGlyphs(int firstCluster, int clusterCount)
    {
        if (Glyphs is null || GlyphAdvances is null || GlyphClusters is null)
        {
            return null;
        }

        var firstGlyph = Array.IndexOf(GlyphClusters, firstCluster);
        if (firstGlyph < 0)
        {
            firstGlyph = 0;
            while (firstGlyph < GlyphClusters.Length && GlyphClusters[firstGlyph] < firstCluster)
            {
                firstGlyph++;
            }
        }

        var endGlyph = firstGlyph;
        while (endGlyph < GlyphClusters.Length && GlyphClusters[endGlyph] < firstCluster + clusterCount)
        {
            endGlyph++;
        }

        var clusters = new int[endGlyph - firstGlyph];
        for (var index = 0; index < clusters.Length; index++)
        {
            clusters[index] = GlyphClusters[firstGlyph + index] - firstCluster;
        }

        return new(Glyphs.AsSpan(firstGlyph, clusters.Length).ToArray(), GlyphAdvances.AsSpan(firstGlyph, clusters.Length).ToArray(), clusters);
    }

    /// <summary>Applies each cluster adjustment to the last glyph in that cluster.</summary>
    /// <param name="widths">The adjusted cluster advances.</param>
    /// <returns>The adjusted glyph data, or null for runs without glyphs.</returns>
    private GlyphData? WidenGlyphs(int[] widths)
    {
        GlyphData? widened = null;
        if (Glyphs is not null && GlyphAdvances is not null && GlyphClusters is not null)
        {
            var advances = (double[])GlyphAdvances.Clone();
            for (var glyph = 0; glyph < GlyphClusters.Length; glyph++)
            {
                var cluster = GlyphClusters[glyph];
                if (glyph + 1 == GlyphClusters.Length || GlyphClusters[glyph + 1] != cluster)
                {
                    advances[glyph] += (widths[cluster] - _clusterWidths[cluster]) / LineUnits.IdealPerDip;
                }
            }

            widened = new(Glyphs, advances, GlyphClusters);
        }

        return widened;
    }
}
