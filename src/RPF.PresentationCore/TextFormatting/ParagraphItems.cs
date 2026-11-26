// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The material of one hard line of a paragraph for total-fit breaking, in the terms of Knuth and Plass: boxes (clusters of text),
/// glue (spaces) and the positions where a line may end, with a hyphen or without.
/// </summary>
internal sealed class ParagraphItems
{
    /// <summary>Holds the widths.</summary>
    private readonly List<int> _widths = [];

    /// <summary>Holds the spaces.</summary>
    private readonly List<bool> _spaces = [];

    /// <summary>Holds the offsets.</summary>
    private readonly List<int> _offsets = [];

    /// <summary>Holds the break positions.</summary>
    private readonly List<int> _breakPositions = [];

    /// <summary>Holds the hyphen widths.</summary>
    private readonly List<int> _hyphenWidths = [];

    /// <summary>Holds the offset.</summary>
    private int _offset;

    /// <summary>Gets the number of clusters.</summary>
    internal int Count => _widths.Count;

    /// <summary>Gets the number of characters of the hard line, including the line end.</summary>
    internal int TotalLength => _offset;

    /// <summary>Gets the positions (cluster indices) where a line may end, in ascending order.</summary>
    internal IReadOnlyList<int> BreakPositions => _breakPositions;

    /// <summary>Gets the width of the hyphen at each break position, or 0 when the break needs none.</summary>
    internal IReadOnlyList<int> HyphenWidths => _hyphenWidths;

    /// <summary>Gets whether the line holds a tab, whose width depends on the position it ends up at.</summary>
    internal bool HasTab { get; private set; }

    /// <summary>Gets the width of a cluster.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The width in ideal units.</returns>
    internal int GetWidth(int cluster) => _widths[cluster];

    /// <summary>Gets whether a cluster is white space.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>True for a space or tab.</returns>
    internal bool IsSpace(int cluster) => _spaces[cluster];

    /// <summary>Gets the source offset of the start of a cluster, or the length of the hard line for the position after the last cluster.</summary>
    /// <param name="cluster">The cluster index.</param>
    /// <returns>The number of characters before the cluster.</returns>
    internal int GetOffset(int cluster) => cluster >= _offsets.Count ? _offset : _offsets[cluster];

    /// <summary>Adds a cluster.</summary>
    /// <param name="width">The width.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="space">Whether it is white space.</param>
    /// <param name="breakBefore">Whether a line may end before it.</param>
    /// <param name="hyphenWidth">The width of the hyphen when a line may end before it only with a hyphen, else 0.</param>
    internal void AddCluster(int width, int length, bool space, bool breakBefore, int hyphenWidth)
    {
        if ((breakBefore || hyphenWidth > 0) && _widths.Count > 0)
        {
            _breakPositions.Add(_widths.Count);
            _hyphenWidths.Add(breakBefore ? 0 : hyphenWidth);
        }

        _widths.Add(width);
        _spaces.Add(space);
        _offsets.Add(_offset);
        _offset += length;
    }

    /// <summary>Adds characters that take no room, such as hidden text or the line end.</summary>
    /// <param name="length">The number of characters.</param>
    internal void AddLength(int length) => _offset += length;

    /// <summary>Notes that the line holds a tab.</summary>
    internal void NoteTab() => HasTab = true;
}
