// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>One cluster of a formatted line with its place in the source and on the line.</summary>
/// <param name="Index">The text source index of its first character.</param>
/// <param name="Length">The number of text source positions.</param>
/// <param name="Left">The start edge in ideal units, measured from the start edge of the paragraph in the direction of the text flow.</param>
/// <param name="Right">The end edge in ideal units, measured the same way.</param>
/// <param name="Level">The embedding level.</param>
/// <param name="Segment">The index of the segment that holds the cluster.</param>
/// <param name="IsNavigable">Whether the caret can stop at the cluster; hidden runs, modifiers and newlines are not navigable.</param>
/// <param name="Reversed">Whether the cluster reads against the direction of the text flow of the paragraph.</param>
internal readonly record struct CaretEntry(int Index, int Length, int Left, int Right, byte Level, int Segment, bool IsNavigable, bool Reversed)
{
    /// <summary>Gets the position of the cluster in logical reading order: its lower edge when it reads with the flow of the paragraph and its higher edge otherwise.</summary>
    internal int LeadingEdge => Reversed ? Right : Left;

    /// <summary>Gets the position where the cluster ends in logical reading order.</summary>
    internal int TrailingEdge => Reversed ? Left : Right;
}
