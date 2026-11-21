// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>One cluster of a formatted line with its place in the source and on the line.</summary>
/// <param name="Index">The text source index of its first character.</param>
/// <param name="Length">The number of text source positions.</param>
/// <param name="Left">The physical left edge in ideal units.</param>
/// <param name="Right">The physical right edge in ideal units.</param>
/// <param name="Level">The embedding level.</param>
/// <param name="Segment">The index of the segment that holds the cluster.</param>
/// <param name="IsNavigable">Whether the caret can stop at the cluster; hidden runs, modifiers and newlines are not navigable.</param>
internal readonly record struct CaretEntry(int Index, int Length, int Left, int Right, byte Level, int Segment, bool IsNavigable)
{
    /// <summary>Gets the position of the cluster in logical reading order: its left edge in left-to-right text and its right edge otherwise.</summary>
    internal int LeadingEdge => Bidi.IsRightToLeft(Level) ? Right : Left;

    /// <summary>Gets the position where the cluster ends in logical reading order.</summary>
    internal int TrailingEdge => Bidi.IsRightToLeft(Level) ? Left : Right;
}
