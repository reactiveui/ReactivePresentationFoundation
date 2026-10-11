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

    /// <summary>Makes a copy in which one cluster is wider.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <param name="extra">The additional advance in ideal units.</param>
    /// <returns>The widened copy.</returns>
    internal ShapedRunData Widen(int cluster, int extra)
    {
        var widths = (int[])_clusterWidths.Clone();
        widths[cluster] += extra;
        GlyphData? widened = null;
        if (Glyphs is not null && GlyphAdvances is not null && GlyphClusters is not null)
        {
            var advances = (double[])GlyphAdvances.Clone();
            var glyph = Array.LastIndexOf(GlyphClusters, cluster);
            if (glyph >= 0)
            {
                advances[glyph] += extra / LineUnits.IdealPerDip;
            }

            widened = new(Glyphs, advances, GlyphClusters);
        }

        return new(Face, Length, IsRightToLeft, _clusterStarts, widths, widened);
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
}
