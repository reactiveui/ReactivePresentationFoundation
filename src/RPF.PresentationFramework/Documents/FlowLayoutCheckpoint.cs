// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// The state of the block layout of a document before one of its top level blocks is laid out. A layout that continues from the state lays the
/// remaining blocks out exactly as the layout that took it, so the blocks before it need not be laid out again.
/// </summary>
internal sealed class FlowLayoutCheckpoint
{
    /// <summary>Gets or sets the index of the top level block that the layout lays out next.</summary>
    internal required int Block { get; set; }

    /// <summary>Gets a value indicating whether a layout can continue from this state; a list marker that waits for its line makes the state depend on the block before it.</summary>
    internal required bool IsUsable { get; init; }

    /// <summary>Gets or sets the bottom of the top level blocks laid out so far.</summary>
    internal required double BlockBottom { get; set; }

    /// <summary>Gets the bottom margin of the last top level block, which has not been added yet.</summary>
    internal required double BlockPending { get; init; }

    /// <summary>Gets or sets the index of the first segment that no block has taken yet.</summary>
    internal required int SegmentIndex { get; set; }

    /// <summary>Gets or sets the text offset of the first segment that no block has taken yet.</summary>
    internal required int TextOffset { get; set; }

    /// <summary>Gets or sets the identity of the next visual line.</summary>
    internal required int LineOrdinal { get; set; }

    /// <summary>Gets or sets the width of the widest content of the top level block in front of the state, which is zero in front of the first block.</summary>
    internal required double PreviousBlockExtent { get; set; }

    /// <summary>Gets or sets the width of the widest content so far.</summary>
    internal required double ExtentWidth { get; set; }

    /// <summary>Gets the end of the text of the document so far.</summary>
    internal required Point End { get; init; }

    /// <summary>Gets the line height at the end of the text so far.</summary>
    internal required double EndHeight { get; init; }

    /// <summary>Gets a value indicating whether no block has taken its place yet.</summary>
    internal required bool AtTop { get; init; }

    /// <summary>Gets the areas of floaters that the following text flows around.</summary>
    internal required FlowExclusion[] Exclusions { get; init; }

    /// <summary>Gets the identity of the next visual line of the content of a floater or figure.</summary>
    internal required int AnchoredLine { get; init; }

    /// <summary>Gets the bottom of the lowest floater or figure so far.</summary>
    internal required double AnchoredBottom { get; init; }

    /// <summary>Gets or sets the number of glyphs laid out before the block.</summary>
    internal required int GlyphCount { get; set; }

    /// <summary>Gets or sets the number of drawn text chunks laid out before the block.</summary>
    internal required int ChunkCount { get; set; }

    /// <summary>Gets the ordinal of the next floater in document order.</summary>
    internal required int FloaterOrdinal { get; init; }
}
