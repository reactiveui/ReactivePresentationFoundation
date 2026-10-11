// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Keeps the state of the block layout before each top level block, and continues a layout from it with the blocks of an earlier layout of the same content.</content>
public partial class RichTextBox
{
    /// <summary>Stores the number of top level blocks that block layouts laid out on the current thread, which the tests of incremental pagination read.</summary>
    [ThreadStatic]
    private static long _laidOutBlockCount;

    /// <summary>Stores the number of top level blocks that block layouts took from an earlier layout on the current thread, which the tests of incremental pagination read.</summary>
    [ThreadStatic]
    private static long _reusedBlockCount;

    /// <summary>Gets the number of top level blocks that block layouts laid out on the current thread.</summary>
    internal static long LaidOutBlockCount => _laidOutBlockCount;

    /// <summary>Gets the number of top level blocks that block layouts took from an earlier layout on the current thread.</summary>
    internal static long ReusedBlockCount => _reusedBlockCount;

    /// <summary>Lays out the top level blocks and can continue from the state before one of them.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The states before the top level blocks laid out so far, or null when none are kept.</summary>
        private List<FlowLayoutCheckpoint>? _checkpoints;

        /// <summary>Starts to keep the state before every top level block.</summary>
        internal void KeepCheckpoints() => _checkpoints ??= [];

        /// <summary>Continues the layout of an earlier layout of the same content: takes its blocks before a state, with the elements of this layout, and its state.</summary>
        /// <param name="earlier">The earlier layout, which keeps its states.</param>
        /// <param name="blocks">The number of top level blocks to take; the state before the block with that index is the state to continue from.</param>
        /// <param name="pairs">The element of this layout for each element of the earlier layout, which the blocks to take are paired by.</param>
        /// <returns>Whether the blocks were taken; false when an element has no counterpart, and then this builder must not be used.</returns>
        internal bool ContinueFrom(RichLayout earlier, int blocks, Dictionary<DependencyObject, DependencyObject> pairs)
        {
            if (earlier.Checkpoints is not { } checkpoints || earlier.Root is not { } root || !CanTake(checkpoints, root, blocks))
            {
                return false;
            }

            var state = checkpoints[blocks];
            if (!TakeGlyphs(earlier.Glyphs, state.GlyphCount, pairs) || !TakeChunks(earlier.Chunks, state.ChunkCount, pairs) || !TakeBoxes(root, blocks, pairs))
            {
                return false;
            }

            TakeStandIns(earlier, state.GlyphCount);
            RecordPrefix(earlier, blocks);
            RestoreState(checkpoints, blocks);
            return true;
        }

        /// <summary>Continues the layout of the same document that was built before: takes its blocks, glyphs, chunks and state before a block as they are.</summary>
        /// <param name="earlier">The earlier layout of the same document, which keeps its states.</param>
        /// <param name="blocks">The number of top level blocks to take; the state before the block with that index is the state to continue from.</param>
        /// <returns>Whether the blocks were taken; false when the earlier layout cannot be continued from, and then this builder must not be used.</returns>
        internal bool ContinueFromOwn(RichLayout earlier, int blocks)
        {
            if (earlier.Checkpoints is not { } checkpoints || earlier.Root is not { } root || !CanTake(checkpoints, root, blocks))
            {
                return false;
            }

            var state = checkpoints[blocks];
            if (earlier.Glyphs.Count < state.GlyphCount || earlier.Chunks.Count < state.ChunkCount)
            {
                return false;
            }

            if (ReferenceEquals(_adopted, earlier))
            {
                // The lists of the earlier layout become the lists of this one: the glyphs and chunks before the state stay where they are.
                _glyphBase = state.GlyphCount;
                _chunkBase = state.ChunkCount;
            }
            else
            {
                _glyphs.AddRange(CollectionsMarshal.AsSpan(earlier.Glyphs)[..state.GlyphCount]);
                _chunks.AddRange(CollectionsMarshal.AsSpan(earlier.Chunks)[..state.ChunkCount]);
            }

            TakeStandIns(earlier, state.GlyphCount);
            for (var index = 0; index < blocks; index++)
            {
                _root.Children.Add(root.Children[index]);
            }

            RecordPrefix(earlier, blocks);
            RestoreState(checkpoints, blocks);
            return true;
        }

        /// <summary>Checks that the state before a block of an earlier layout can be continued from.</summary>
        /// <param name="checkpoints">The states of the earlier layout.</param>
        /// <param name="root">The root box of the earlier layout.</param>
        /// <param name="blocks">The number of blocks to take.</param>
        /// <returns>Whether the earlier layout has the blocks and a usable state after them that belongs to the next block.</returns>
        private static bool CanTake(List<FlowLayoutCheckpoint> checkpoints, FlowBlockBox root, int blocks) =>
            blocks > 0 && blocks < checkpoints.Count && root.Children.Count >= blocks && checkpoints[blocks] is { IsUsable: true } state && state.Block == blocks;

        /// <summary>Takes the state before a top level block as the state of this builder.</summary>
        /// <param name="checkpoints">The states of the earlier layout.</param>
        /// <param name="blocks">The number of blocks taken, which is the index of the state.</param>
        private void RestoreState(List<FlowLayoutCheckpoint> checkpoints, int blocks)
        {
            var state = checkpoints[blocks];
            _checkpoints = checkpoints.GetRange(0, blocks);
            _nextBlock = blocks;
            _blockBottom = state.BlockBottom;
            _blockPending = state.BlockPending;
            _segmentIndex = state.SegmentIndex;
            _lineOrdinal = state.LineOrdinal;
            _extentBase = state.ExtentWidth;
            _extentWidth = 0;
            _previousBlockExtent = state.PreviousBlockExtent;
            _end = state.End;
            _endHeight = state.EndHeight;
            _atTop = state.AtTop;
            _exclusions.Clear();
            _exclusions.AddRange(state.Exclusions);
            _anchoredLine = state.AnchoredLine;
            _anchoredBottom = state.AnchoredBottom;
            _floaterOrdinal = state.FloaterOrdinal;
            _reusedBlockCount += blocks;
            _continued = true;
        }

        /// <summary>Takes the state before the next top level block when states are kept.</summary>
        private void CaptureCheckpoint()
        {
            if (_checkpoints is not { } checkpoints)
            {
                return;
            }

            checkpoints.Add(new()
            {
                Block = _nextBlock,
                TextOffset = NextOffset(),
                IsUsable = _pendingMarker is null,
                BlockBottom = _blockBottom,
                BlockPending = _blockPending,
                SegmentIndex = _segmentBase + _segmentIndex,
                LineOrdinal = _lineOrdinal,
                ExtentWidth = _extentBase,
                PreviousBlockExtent = _previousBlockExtent,
                End = _end,
                EndHeight = _endHeight,
                AtTop = _atTop,
                Exclusions = _exclusions.Count == 0 ? [] : _exclusions.ToArray(),
                AnchoredLine = _anchoredLine,
                AnchoredBottom = _anchoredBottom,
                GlyphCount = _glyphBase + _glyphs.Count,
                ChunkCount = _chunkBase + _chunks.Count,
                FloaterOrdinal = _floaterOrdinal,
            });
        }

        /// <summary>Takes the boxes of the first top level blocks of an earlier layout, with the elements of this layout.</summary>
        /// <param name="root">The root box of the earlier layout.</param>
        /// <param name="count">The number of blocks to take.</param>
        /// <param name="pairs">The element of this layout for each element of the earlier layout.</param>
        /// <returns>Whether every box has an element in this layout.</returns>
        private bool TakeBoxes(FlowBlockBox root, int count, Dictionary<DependencyObject, DependencyObject> pairs)
        {
            for (var index = 0; index < count; index++)
            {
                if (root.Children[index].CloneFor(pairs) is not { } box)
                {
                    return false;
                }

                _root.Children.Add(box);
            }

            return true;
        }

        /// <summary>Takes the first glyphs of an earlier layout, with the elements of this layout.</summary>
        /// <param name="glyphs">The glyphs of the earlier layout.</param>
        /// <param name="count">The number of glyphs to take.</param>
        /// <param name="pairs">The element of this layout for each element of the earlier layout.</param>
        /// <returns>Whether every glyph has an element in this layout.</returns>
        private bool TakeGlyphs(List<RichGlyph> glyphs, int count, Dictionary<DependencyObject, DependencyObject> pairs)
        {
            if (glyphs.Count < count)
            {
                return false;
            }

            _glyphs.Capacity = Math.Max(_glyphs.Capacity, count);
            for (var index = 0; index < count; index++)
            {
                var glyph = glyphs[index];
                if (!pairs.TryGetValue(glyph.Element, out var element) || element is not TextElement mapped)
                {
                    return false;
                }

                if (glyph.Element is InlineUIContainer { Child: FlowMeasureProxy before } && mapped is InlineUIContainer { Child: FlowMeasureProxy after })
                {
                    after.TakeLineMeasure(before);
                }

                _glyphs.Add(glyph with { Element = mapped });
            }

            return true;
        }

        /// <summary>Takes the first chunks of an earlier layout, with the elements of this layout.</summary>
        /// <param name="chunks">The chunks of the earlier layout.</param>
        /// <param name="count">The number of chunks to take.</param>
        /// <param name="pairs">The element of this layout for each element of the earlier layout.</param>
        /// <returns>Whether every chunk has an element in this layout.</returns>
        private bool TakeChunks(List<RichChunk> chunks, int count, Dictionary<DependencyObject, DependencyObject> pairs)
        {
            if (chunks.Count < count)
            {
                return false;
            }

            _chunks.Capacity = Math.Max(_chunks.Capacity, count);
            for (var index = 0; index < count; index++)
            {
                var chunk = chunks[index];
                if (!pairs.TryGetValue(chunk.Element, out var element) || element is not TextElement mapped)
                {
                    return false;
                }

                _chunks.Add(chunk with { Element = mapped });
            }

            return true;
        }
    }
}
