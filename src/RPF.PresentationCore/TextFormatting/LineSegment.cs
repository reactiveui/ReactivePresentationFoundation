// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>One piece of a line: a stretch of shaped text, a tab, an embedded object or a zero width marker, all from a single run.</summary>
internal sealed class LineSegment
{
    /// <summary>The offsets before which a dictionary allows a break, or null when there are none; valid once <see cref="_dictionaryBreaksFound"/> is set.</summary>
    private int[]? _dictionaryBreaks;

    /// <summary>Whether the dictionary breaks of the text were looked for.</summary>
    private bool _dictionaryBreaksFound;

    /// <summary>Initializes a new instance of the <see cref="LineSegment"/> class.</summary>
    /// <param name="kind">What the segment holds.</param>
    /// <param name="run">The source run.</param>
    /// <param name="index">The text source index of the first character.</param>
    /// <param name="length">The number of text source positions.</param>
    /// <param name="properties">The effective properties, or null for a segment that has none.</param>
    internal LineSegment(LineSegmentKind kind, TextRun run, int index, int length, TextRunProperties? properties)
    {
        Kind = kind;
        Run = run;
        Index = index;
        Length = length;
        Properties = properties;
    }

    /// <summary>Gets what the segment holds.</summary>
    internal LineSegmentKind Kind { get; }

    /// <summary>Gets the source run.</summary>
    internal TextRun Run { get; }

    /// <summary>Gets the text source index of the first character.</summary>
    internal int Index { get; }

    /// <summary>Gets or sets the number of text source positions.</summary>
    internal int Length { get; set; }

    /// <summary>Gets the effective properties, or null for a segment that has none.</summary>
    internal TextRunProperties? Properties { get; }

    /// <summary>Gets the text effects that apply to a text segment, or null.</summary>
    internal IReadOnlyList<TextEffect>? Effects { get; init; }

    /// <summary>Gets or sets the position of the segment in the bidirectional text of the line.</summary>
    internal int BidiStart { get; set; }

    /// <summary>Gets or sets the characters of a text segment.</summary>
    internal string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets the shaped clusters of a text segment, or null when it is not shaped.</summary>
    internal ShapedRunData? Shaped { get; set; }

    /// <summary>Gets or sets the original shape before leading spaces were separated for indexing.</summary>
    internal ShapedRunData? UnsplitShape { get; set; }

    /// <summary>Gets or sets the embedding level of the segment.</summary>
    internal byte Level { get; set; }

    /// <summary>Gets or sets the advance of the segment in ideal units.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the distance from the start of the line content to the start of the segment in flow order, in ideal units.</summary>
    internal int Offset { get; set; }

    /// <summary>Gets or sets the metrics of an embedded object.</summary>
    internal TextEmbeddedObjectMetrics? Metrics { get; set; }

    /// <summary>Gets or sets the leader character of a tab.</summary>
    internal int TabLeader { get; set; }

    /// <summary>Gets the number of characters from each cluster to the end of its word when a hyphen may stand before it, or 0; null before the segment is analyzed.</summary>
    internal int[]? HyphenDependent { get; private set; }

    /// <summary>Gets or sets the baseline alignment shift of the segment relative to the line baseline, in ideal units; positive moves it down.</summary>
    internal int BaselineShift { get; set; }

    /// <summary>Gets the number of clusters of the segment; a segment without shaping counts as one cluster.</summary>
    internal int ClusterCount => Shaped?.ClusterCount ?? 1;

    /// <summary>Gets a value indicating whether the segment counts as visible content.</summary>
    internal bool IsContent => Kind is LineSegmentKind.Text or LineSegmentKind.Tab or LineSegmentKind.Embedded;

    /// <summary>Gets a value indicating whether the clusters of the segment run from right to left.</summary>
    internal bool IsRightToLeft => Bidi.IsRightToLeft(Level);

    /// <summary>Gets whether a dictionary of the script of the text allows a line to break before a character of a text segment (Thai, Lao, Khmer and Myanmar).</summary>
    /// <param name="offset">The index of the character relative to the segment.</param>
    /// <returns>True when the platform breaker found a word boundary there.</returns>
    internal bool HasDictionaryBreakAt(int offset)
    {
        if (!_dictionaryBreaksFound)
        {
            _dictionaryBreaks = Kind == LineSegmentKind.Text ? ComplexScriptBreaking.FindBoundaries(Text) : null;
            _dictionaryBreaksFound = true;
        }

        return _dictionaryBreaks is not null && Array.BinarySearch(_dictionaryBreaks, offset) >= 0;
    }

    /// <summary>Creates the table of hyphenation opportunities of the segment, with no opportunity marked.</summary>
    /// <returns>The table, one entry for each cluster and one more.</returns>
    internal int[] CreateHyphenTable() => HyphenDependent = new int[ClusterCount + 1];

    /// <summary>Gets the first character of a cluster relative to the segment.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The character offset.</returns>
    internal int GetClusterStart(int cluster) => Shaped?.GetClusterStart(cluster) ?? (cluster == 0 ? 0 : Length);

    /// <summary>Gets the advance of a cluster.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The advance in ideal units.</returns>
    internal int GetClusterWidth(int cluster) => Shaped is { } shaped ? shaped.GetClusterWidth(cluster) : Width;

    /// <summary>Cuts a range of whole clusters from the segment.</summary>
    /// <param name="firstCluster">The first cluster.</param>
    /// <param name="clusterCount">The number of clusters.</param>
    /// <returns>The new segment.</returns>
    internal LineSegment Slice(int firstCluster, int clusterCount)
    {
        if (Shaped is not { } shaped || (firstCluster == 0 && clusterCount == shaped.ClusterCount))
        {
            return this;
        }

        var start = shaped.GetClusterStart(firstCluster);
        var length = shaped.GetClusterStart(firstCluster + clusterCount) - start;
        var slice = new LineSegment(Kind, Run, Index + start, length, Properties)
        {
            Text = Text.Substring(start, length),
            Effects = Effects,
            Shaped = shaped.Slice(firstCluster, clusterCount),
            Level = Level,
        };
        slice.Width = slice.Shaped.GetTotalWidth();
        return slice;
    }
}
