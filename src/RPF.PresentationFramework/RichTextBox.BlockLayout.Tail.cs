// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Takes the top level blocks at the end of an earlier layout of the same document over when the blocks laid out before them leave the state they were laid out from.</content>
public partial class RichTextBox
{
    /// <summary>Takes the blocks at the end of an earlier layout over.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The earlier layout whose last blocks can be taken over, or null when none can.</summary>
        private RichLayout? _tail;

        /// <summary>The index of a block of the earlier layout less the index of the same block in this layout, for the blocks that can be taken over.</summary>
        private int _tailOffset;

        /// <summary>The index in this layout of the first block that can be taken over.</summary>
        private int _tailStart;

        /// <summary>The index in the earlier layout of the first block from which every block is a paragraph that can be moved to another height as it is.</summary>
        private int _tailReplayFrom;

        /// <summary>The index in the earlier layout of the first block from which the user interface elements of every block still have the size that they were laid out at.</summary>
        private int _tailCurrentFrom;

        /// <summary>The earlier layout whose glyph and chunk lists this layout takes over and brings up to date in place, or null when the layout fills lists of its own.</summary>
        private RichLayout? _adopted;

        /// <summary>The earlier layout whose blocks this layout took, or null when it took none.</summary>
        private RichLayout? _reuseSource;

        /// <summary>The number of blocks at the start that this layout took from <see cref="_reuseSource"/>.</summary>
        private int _reusePrefix;

        /// <summary>The index in this layout of the first block at the end that was taken over at the same height, or -1 when none was.</summary>
        private int _reuseTailStart = -1;

        /// <summary>The index in the earlier layout of the first block at the end that was taken over at the same height.</summary>
        private int _reuseTailSource;

        /// <summary>The number of characters that the text of the blocks taken over at the end moved by.</summary>
        private int _reuseTailText;

        /// <summary>Stores whether the layout took blocks of more than one earlier layout, which no description of one of them stands in for.</summary>
        private bool _reuseMixed;

        /// <summary>Gets the number of top level blocks that the layout took from the end of an earlier layout.</summary>
        internal int TakenTailBlocks { get; private set; }

        /// <summary>Allows the layout to take the last blocks of an earlier layout of the document over, once the blocks before them leave the state that the earlier layout had there.</summary>
        /// <param name="earlier">The earlier layout, which keeps its states; the blocks that are taken over move into this layout, and the earlier layout is not used any more.</param>
        /// <param name="blocks">The number of blocks at the end of the document that the earlier layout holds as they are now.</param>
        internal void TakeTailFrom(RichLayout earlier, int blocks)
        {
            if (earlier.Checkpoints is not { } checkpoints || earlier.Root is not { } root || blocks <= 0)
            {
                return;
            }

            var count = root.Children.Count;
            var newCount = _document.Blocks.Count;
            if (checkpoints.Count != count || blocks > count || blocks > newCount)
            {
                return;
            }

            _tail = earlier;
            _tailOffset = count - newCount;
            _tailStart = newCount - blocks;
            FindTakeableTail(root.Children, count - blocks);
            _tailCurrentFrom = Math.Max(_tailCurrentFrom, FindCurrentStandInsFrom(earlier, count - blocks));
        }

        /// <summary>
        /// Lets the layout take the glyph and chunk lists of an earlier layout of the same document over instead of copying them: the blocks before the state that the
        /// layout continues from stay where they are, the blocks that are laid out again replace the earlier ones and the blocks at the end that are taken over are moved in place.
        /// </summary>
        /// <param name="earlier">The earlier layout, which no one may use once this layout continues from it.</param>
        internal void AdoptLists(RichLayout earlier) => _adopted = earlier;

        /// <summary>Gets which blocks the layout took from an earlier layout as they are, or null when it took none or took blocks of more than one layout.</summary>
        /// <returns>The blocks taken.</returns>
        internal LayoutReuse? GetReuse() => _reuseSource is { } source && !_reuseMixed ? new(source, _reusePrefix, _reuseTailStart, _reuseTailSource, _reuseTailText) : null;

        /// <summary>Checks whether the box of a top level block is a paragraph that can be moved to another height as it is.</summary>
        /// <param name="box">The box.</param>
        /// <returns>Whether the box is a paragraph that was laid out without anything that depends on its height.</returns>
        private static bool CanReplay(FlowBlockBox box) => box.Kind == FlowBlockKind.Paragraph && !double.IsNaN(box.LocalHeight) && box.Children.Count == 0;

        /// <summary>Shifts the text, lines and nested boxes of a box that moves to another place in the text.</summary>
        /// <param name="box">The box.</param>
        /// <param name="text">The number of characters that the text of the box moves by.</param>
        /// <param name="lines">The number of lines that the lines of the box move by.</param>
        private static void ShiftTailBox(FlowBlockBox box, int text, int lines)
        {
            if (box.TextStart != 0 || box.TextEnd != 0)
            {
                box.TextStart += text;
                box.TextEnd += text;
            }

            if (box.AnchorOffset != 0)
            {
                box.AnchorOffset += text;
            }

            if (box.FloaterContent != 0)
            {
                box.FloaterContent += text;
            }

            if (box.LineCount > 0 && box.FirstLine < AnchoredLineBase)
            {
                box.FirstLine += lines;
            }

            for (var index = 0; index < box.Children.Count; index++)
            {
                ShiftTailBox(box.Children[index], text, lines);
            }
        }

        /// <summary>Finds the blocks at the end whose elements still have their size, and among them the paragraphs at the end that can be moved to another height.</summary>
        /// <param name="boxes">The boxes of the top level blocks of the earlier layout.</param>
        /// <param name="first">The index of the first block that can be taken over.</param>
        private void FindTakeableTail(List<FlowBlockBox> boxes, int first)
        {
            _tailReplayFrom = boxes.Count;
            _tailCurrentFrom = boxes.Count;
            var replayable = true;
            for (var index = boxes.Count - 1; index >= first && boxes[index].AreChildrenCurrent(); index--)
            {
                _tailCurrentFrom = index;
                replayable = replayable && CanReplay(boxes[index]);
                _tailReplayFrom = replayable ? index : _tailReplayFrom;
            }
        }

        /// <summary>Takes the remaining blocks over when the state before the next block is the one that the earlier layout had before the same block, or differs only in its height.</summary>
        /// <returns>Whether the blocks were taken over, which completes the layout of the blocks.</returns>
        private bool TryTakeTail()
        {
            if (_tail is not { } earlier || !TryFindTailState(earlier, out var from, out var text))
            {
                return false;
            }

            var state = earlier.Checkpoints![from];
            var exact = MatchesTailState(state);
            if (!exact && (from < _tailReplayFrom || !MatchesStateAtOtherHeight(state)))
            {
                return false;
            }

            TakeTail(earlier, from, text, exact);
            _tail = null;
            return true;
        }

        /// <summary>Finds the state of the earlier layout before the block that is next, when the block can be taken over from it.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="from">Receives the index of the block in the earlier layout.</param>
        /// <param name="text">Receives the number of characters that the text of the block moved by.</param>
        /// <returns>Whether the block is one of the blocks at the end that can be taken over, and its state can be continued from.</returns>
        private bool TryFindTailState(RichLayout earlier, out int from, out int text)
        {
            text = 0;
            from = _nextBlock + _tailOffset;
            var checkpoints = earlier.Checkpoints!;
            return _nextBlock >= _tailStart && from >= _tailCurrentFrom && from < checkpoints.Count && CanContinueAt(checkpoints[from], from, out text);
        }

        /// <summary>Checks whether a state of the earlier layout belongs to the block that is next and can be continued from at the place in the text that this layout reached.</summary>
        /// <param name="state">The state before the block in the earlier layout.</param>
        /// <param name="from">The index of the block in the earlier layout.</param>
        /// <param name="text">Receives the number of characters that the text of the block moved by.</param>
        /// <returns>Whether the state can be continued from.</returns>
        private bool CanContinueAt(FlowLayoutCheckpoint state, int from, out int text)
        {
            text = NextOffset() - state.TextOffset;

            // A box at the start of the text has no offsets that tell it from a box without text, so it cannot be moved in the text.
            return state.Block == from && state.IsUsable && _pendingMarker is null && _frames.Count == 0 && (text == 0 || state.TextOffset != 0);
        }

        /// <summary>Checks whether this layout is in the state that the earlier layout had before a block, apart from the place in the text and the lines before it.</summary>
        /// <param name="state">The state of the earlier layout.</param>
        /// <returns>Whether the blocks from the state on are laid out as they were.</returns>
        private bool MatchesTailState(FlowLayoutCheckpoint state) =>
            _atTop == state.AtTop && _anchoredLine == state.AnchoredLine && _floaterOrdinal == state.FloaterOrdinal && MatchesHeights(state) && MatchesExclusions(state.Exclusions);

        /// <summary>Moves the blocks of the earlier layout from a block on into this layout, at the place in the text and the height where this layout reached.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="from">The index in the earlier layout of the first block to take.</param>
        /// <param name="text">The number of characters that the text of the blocks moved by.</param>
        /// <param name="exact">Whether the blocks stay at their height; otherwise every block is a paragraph that is moved to the height that this layout reached.</param>
        private void TakeTail(RichLayout earlier, int from, int text, bool exact)
        {
            var checkpoints = earlier.Checkpoints!;
            var root = earlier.Root!;
            var boxes = root.Children;
            var state = checkpoints[from];
            var lines = _lineOrdinal - state.LineOrdinal;
            var glyphs = _glyphBase + _glyphs.Count - state.GlyphCount;
            var chunks = _chunkBase + _chunks.Count - state.ChunkCount;
            var segments = _segmentIndex - state.SegmentIndex;
            var blocks = _nextBlock - from;
            MoveTailText(earlier, state, text, lines);
            _ = _checkpoints?.EnsureCapacity(_checkpoints.Count + boxes.Count - from);
            _ = _root.Children.EnsureCapacity(_root.Children.Count + boxes.Count - from);
            var widest = _extentBase;
            for (var index = from; index < boxes.Count; index++)
            {
                var checkpoint = checkpoints[index];
                widest = index == from ? widest : Math.Max(widest, checkpoint.PreviousBlockExtent);
                checkpoint.PreviousBlockExtent = index == from ? _previousBlockExtent : checkpoint.PreviousBlockExtent;
                checkpoint.ExtentWidth = widest;
                checkpoint.Block += blocks;
                checkpoint.SegmentIndex += segments;
                checkpoint.TextOffset += text;
                checkpoint.GlyphCount += glyphs;
                checkpoint.ChunkCount += chunks;
                checkpoint.LineOrdinal += lines;
                ShiftTailBox(boxes[index], text, lines);
                _checkpoints?.Add(checkpoint);
                _root.Children.Add(boxes[index]);
            }

            _extentBase = Math.Max(widest, earlier.LastBlockExtent);
            _extentWidth = 0;
            _previousBlockExtent = earlier.LastBlockExtent;
            _blockOpen = false;
            _segmentIndex = _segments.Count;
            _endHeight = earlier.EndHeight;
            if (exact)
            {
                _blockBottom = root.Bounds.Height;
                _end = earlier.End;
                RecordTail(earlier, _nextBlock, from, text);
            }
            else
            {
                _blockBottom = ReplayTail(checkpoints, boxes, from, out var contentY);
                _end = new(earlier.End.X, contentY + boxes[^1].LocalEndY);
            }

            TakenTailBlocks = boxes.Count - from;
            _reusedBlockCount += TakenTailBlocks;
            _nextBlock = _document.Blocks.Count;
            _continued = true;
        }

        /// <summary>Moves the glyphs and text chunks of the earlier layout from a state on into this layout, at the place in the text and the line that this layout reached.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="state">The state of the earlier layout before the first block that is taken.</param>
        /// <param name="text">The number of characters that the text moved by.</param>
        /// <param name="lines">The number of lines that the lines moved by.</param>
        private void MoveTailText(RichLayout earlier, FlowLayoutCheckpoint state, int text, int lines)
        {
            var symbols = _symbols.SymbolCount - earlier.SymbolCount;
            var shift = _glyphBase + _glyphs.Count - state.GlyphCount;
            var chunkShift = _chunkBase + _chunks.Count - state.ChunkCount;
            ScanStandIns();
            if (ReferenceEquals(_adopted, earlier))
            {
                // The blocks that were laid out again take the place of the earlier ones in the lists of the earlier layout, so the blocks at the end stay where they are.
                SpliceAdoptedLists(state.GlyphCount, state.ChunkCount);
            }
            else
            {
                _ = _glyphs.EnsureCapacity(_glyphs.Count + earlier.Glyphs.Count - state.GlyphCount);
                _glyphs.AddRange(CollectionsMarshal.AsSpan(earlier.Glyphs)[state.GlyphCount..]);
                _ = _chunks.EnsureCapacity(_chunks.Count + earlier.Chunks.Count - state.ChunkCount);
                _chunks.AddRange(CollectionsMarshal.AsSpan(earlier.Chunks)[state.ChunkCount..]);
            }

            var glyphs = _glyphs;
            for (var index = state.GlyphCount + shift; index < glyphs.Count; index++)
            {
                var glyph = glyphs[index];
                glyph.ShiftText(text);
                if (glyph.LineOrdinal < AnchoredLineBase)
                {
                    glyph.ShiftLine(lines);
                }
            }

            TakeTailStandIns(earlier, state.GlyphCount, shift);
            var chunks = _chunks;
            for (var index = state.ChunkCount + chunkShift; index < chunks.Count; index++)
            {
                chunks[index].Shift(symbols, text);
            }
        }

        /// <summary>
        /// Makes the lists of the adopted earlier layout the lists of this layout: the glyphs and chunks that this layout laid out replace those of the earlier layout
        /// from the state that the layout continued from up to an index, and the rest of the earlier lists follows them.
        /// </summary>
        /// <param name="glyphEnd">The index in the earlier glyphs of the first glyph that stays, or the number of earlier glyphs to keep none.</param>
        /// <param name="chunkEnd">The index in the earlier chunks of the first chunk that stays, or the number of earlier chunks to keep none.</param>
        private void SpliceAdoptedLists(int glyphEnd, int chunkEnd)
        {
            if (_adopted is not { } earlier)
            {
                return;
            }

            ReplaceRange(earlier.Glyphs, _glyphBase, glyphEnd - _glyphBase, _glyphs);
            ReplaceRange(earlier.Chunks, _chunkBase, chunkEnd - _chunkBase, _chunks);
            _glyphs = earlier.Glyphs;
            _chunks = earlier.Chunks;
            _glyphBase = 0;
            _chunkBase = 0;
            _adopted = null;
        }

        /// <summary>
        /// Makes the lists of the adopted earlier layout the lists of this layout when no block at the end was taken over: the glyphs and chunks that this layout laid out
        /// replace every earlier one after the state that the layout continued from.
        /// </summary>
        private void SpliceAdoptedLists()
        {
            if (_adopted is { } earlier)
            {
                SpliceAdoptedLists(earlier.Glyphs.Count, earlier.Chunks.Count);
            }
        }

        /// <summary>Moves the paragraphs that were taken over below the blocks that were laid out before them, as the paragraphs would be laid out there.</summary>
        /// <param name="checkpoints">The states before the blocks, which already count the glyphs and chunks of this layout.</param>
        /// <param name="boxes">The boxes of the blocks.</param>
        /// <param name="from">The index of the first block that was taken over.</param>
        /// <param name="contentY">Receives the top of the content of the last block.</param>
        /// <returns>The bottom of the last block.</returns>
        private double ReplayTail(List<FlowLayoutCheckpoint> checkpoints, List<FlowBlockBox> boxes, int from, out double contentY)
        {
            contentY = 0;
            var y = _blockBottom;
            var pending = _blockPending;
            for (var index = from; index < boxes.Count; index++)
            {
                var box = boxes[index];
                var state = checkpoints[index];
                state.BlockBottom = y;
                pending = Math.Max(pending, box.Margin.Top);
                y += pending;
                var top = y;
                contentY = top + box.Border.Top + box.Padding.Top;
                var glyphEnd = index + 1 < checkpoints.Count ? checkpoints[index + 1].GlyphCount : _glyphs.Count;
                for (var glyph = state.GlyphCount; glyph < glyphEnd; glyph++)
                {
                    _glyphs[glyph].MoveTo(contentY);
                }

                var chunkEnd = index + 1 < checkpoints.Count ? checkpoints[index + 1].ChunkCount : _chunks.Count;
                for (var chunk = state.ChunkCount; chunk < chunkEnd; chunk++)
                {
                    _chunks[chunk].MoveTo(contentY);
                }

                y = contentY + box.LocalHeight + box.Padding.Bottom + box.Border.Bottom;
                pending = box.Margin.Bottom;
                var bounds = box.Bounds;
                box.Bounds = new(bounds.X, top, bounds.Width, y - top);
            }

            _blockPending = pending;
            return y;
        }

        /// <summary>Records the earlier layout that blocks were taken from.</summary>
        /// <param name="earlier">The earlier layout.</param>
        private void RecordSource(RichLayout earlier)
        {
            _reuseMixed |= _reuseSource is { } source && !ReferenceEquals(source, earlier);
            _reuseSource = earlier;
        }

        /// <summary>Records that the layout took the blocks at the start of an earlier layout.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="blocks">The number of blocks taken.</param>
        private void RecordPrefix(RichLayout earlier, int blocks)
        {
            RecordSource(earlier);
            _reusePrefix = blocks;
        }

        /// <summary>Records that the layout took the blocks at the end of an earlier layout over at the height they had there.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="start">The index in this layout of the first block taken over.</param>
        /// <param name="from">The index in the earlier layout of the first block taken over.</param>
        /// <param name="text">The number of characters that the text of the blocks moved by.</param>
        private void RecordTail(RichLayout earlier, int start, int from, int text)
        {
            RecordSource(earlier);
            _reuseTailStart = start;
            _reuseTailSource = from;
            _reuseTailText = text;
        }
    }
}
