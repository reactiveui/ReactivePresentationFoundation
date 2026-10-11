// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out a window of the top level blocks of a document whose other blocks were laid out before, for the blocks that an edit replaced.</content>
public partial class RichTextBox
{
    /// <summary>Lays out a window of the top level blocks, from the state that a layout of the blocks in front of it left.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The index after the last top level block of the window, or a negative number when the builder lays out the blocks up to the last one.</summary>
        private int _windowEnd = -1;

        /// <summary>The number of glyphs that the layout before the window holds, which the checkpoints of the window count from.</summary>
        private int _glyphBase;

        /// <summary>The number of chunks that the layout before the window holds, which the checkpoints of the window count from.</summary>
        private int _chunkBase;

        /// <summary>The number of segments in front of the segments of the window.</summary>
        private int _segmentBase;

        /// <summary>Whether the layout takes blocks of a layout that another layout may still share.</summary>
        private bool _continued;

        /// <summary>Initializes a new instance of the <see cref="FlowBlockLayoutBuilder"/> class that lays out a window of the blocks of the document.</summary>
        /// <param name="document">The document.</param>
        /// <param name="width">The available width.</param>
        /// <param name="measurer">The captured measuring service.</param>
        /// <param name="isCurrent">The publication authority check.</param>
        /// <param name="pixelsPerDip">The device scale of the host.</param>
        /// <param name="segments">The segments of the blocks of the window and of the block after it, with their offsets in the whole document.</param>
        private FlowBlockLayoutBuilder(FlowDocument document, double width, ITextMeasurer? measurer, Func<bool> isCurrent, double pixelsPerDip, List<FlowDocument.DocumentSegment> segments)
        {
            _pixelsPerDip = pixelsPerDip;
            _document = document;
            _width = width;
            _measurer = measurer;
            _isCurrent = isCurrent;
            _page = FlowPageContext.ForColumn(document, width);
            _generation = document.LayoutGeneration;
            _segments = segments;
            _symbols = document.GetSymbolSnapshot();
            _endHeight = document.FontSize * FlowBlockMetrics.LineHeightRatio;
            _checkpoints = [];
        }

        /// <summary>Gets the glyphs of the window.</summary>
        internal List<RichGlyph> WindowGlyphs => _glyphs;

        /// <summary>Gets the chunks of the window.</summary>
        internal List<RichChunk> WindowChunks => _chunks;

        /// <summary>Gets the boxes of the top level blocks of the window.</summary>
        internal List<FlowBlockBox> WindowBoxes => _root.Children;

        /// <summary>Gets the states before the blocks of the window.</summary>
        internal List<FlowLayoutCheckpoint> WindowCheckpoints => _checkpoints!;

        /// <summary>Gets the number of segments that the window took, counted from the first segment of the window.</summary>
        internal int WindowSegments => _segmentBase + _segmentIndex;

        /// <summary>Gets the width of the widest content up to the end of the window.</summary>
        internal double ExtentWidth => Math.Max(_extentBase, _extentWidth);

        /// <summary>Gets the width of the widest content of the last top level block of the window, or of the block in front of the window when it holds none.</summary>
        internal double LastBlockExtent => _previousBlockExtent;

        /// <summary>Gets the end of the text and the height of the line at it, after the last block of the document was laid out.</summary>
        internal (Point End, double EndHeight) TextEnd => (_end, _endHeight);

        /// <summary>Gets the document.</summary>
        internal FlowDocument Document => _document;

        /// <summary>Gets the measuring service.</summary>
        internal ITextMeasurer? Measurer => _measurer;

        /// <summary>Gets the number of symbols of the snapshot that the window was laid out with.</summary>
        internal int SymbolCount => _symbols.SymbolCount;

        /// <summary>Gets the height of the content once the window holds the last blocks of the document.</summary>
        internal double ContentBottom => Math.Max(_blockBottom, _anchoredBottom);

        /// <summary>Gets the bottom of the top level blocks laid out so far.</summary>
        internal double WindowBottom => _blockBottom;

        /// <summary>Gets the bottom margin of the last top level block of the window, which the next block collapses with its top margin.</summary>
        internal double WindowPending => _blockPending;

        /// <summary>Gets the bottom of the lowest floater or figure so far.</summary>
        internal double WindowAnchoredBottom => _anchoredBottom;

        /// <summary>Gets the identity of the next visual line.</summary>
        internal int WindowLineOrdinal => _lineOrdinal;

        /// <summary>Creates a builder for the top level blocks that an edit replaced, which starts from the state that the layout in front of them left.</summary>
        /// <param name="document">The document.</param>
        /// <param name="width">The available width.</param>
        /// <param name="measurer">The captured measuring service.</param>
        /// <param name="isCurrent">The publication authority check.</param>
        /// <param name="pixelsPerDip">The device scale of the host.</param>
        /// <param name="checkpoints">The states of the layout from before the edit.</param>
        /// <param name="edit">The blocks that the edit replaced.</param>
        /// <returns>The builder, or null when the state in front of the blocks cannot be continued from.</returns>
        internal static FlowBlockLayoutBuilder? CreateWindow(
            FlowDocument document,
            double width,
            ITextMeasurer? measurer,
            Func<bool> isCurrent,
            double pixelsPerDip,
            List<FlowLayoutCheckpoint> checkpoints,
            in FlowDocument.BlockEdit edit)
        {
            var first = checkpoints[edit.Start];
            if (!first.IsUsable || first.Block != edit.Start)
            {
                return null;
            }

            var blocks = document.Blocks.Count;
            var end = edit.Start + edit.NewSpan;
            var segments = document.GetSegments(edit.Start, edit.NewSpan + (end < blocks ? 1 : 0), first.TextOffset);
            var builder = new FlowBlockLayoutBuilder(document, width, measurer, isCurrent, pixelsPerDip, segments);
            builder.StartWindow(first, end);
            return builder;
        }

        /// <summary>Gets the text offset of the first segment behind the window.</summary>
        /// <returns>The offset.</returns>
        internal int WindowEndOffset() => NextOffset();

        /// <summary>Lays out the blocks of the window.</summary>
        /// <returns>Whether the layout is still current.</returns>
        internal bool LayoutWindow()
        {
            _ = LayoutBlocksUntil(long.MaxValue);
            return !_cancelled && _isCurrent();
        }

        /// <summary>Checks whether the state after the window is the state that the layout from before the edit had in front of the block after the window.</summary>
        /// <param name="state">The state from before the edit.</param>
        /// <returns>Whether the blocks after the window are laid out the way they were.</returns>
        internal bool MatchesState(FlowLayoutCheckpoint state) =>
            state.IsUsable && _pendingMarker is null && _frames.Count == 0 && _atTop == state.AtTop && _lineOrdinal == state.LineOrdinal && _anchoredLine == state.AnchoredLine
            && _floaterOrdinal == state.FloaterOrdinal && MatchesHeights(state) && MatchesExclusions(state.Exclusions);

        /// <summary>
        /// Checks whether the blocks after the window can be put at another height and number their lines from another number, because the state after the window
        /// equals the state that the layout from before the edit had in front of them in everything else: nothing flows around, nothing waits, and the bottom margin is the same.
        /// </summary>
        /// <param name="state">The state from before the edit.</param>
        /// <returns>Whether the blocks after the window are laid out the way they were except for their height and the numbers of their lines.</returns>
        internal bool MatchesStateAtOtherHeight(FlowLayoutCheckpoint state) =>
            state.IsUsable && _pendingMarker is null && _frames.Count == 0 && !_atTop && !state.AtTop && _exclusions.Count == 0 && state.Exclusions.Length == 0
            && _anchoredLine == state.AnchoredLine && _floaterOrdinal == state.FloaterOrdinal && MatchesMargins(state);

        /// <summary>Checks whether the bottom margin and the bottom of the floaters are the ones of a state.</summary>
        /// <param name="state">The state.</param>
        /// <returns>Whether the bits of the heights are equal.</returns>
        private bool MatchesMargins(FlowLayoutCheckpoint state) =>
            BitConverter.DoubleToInt64Bits(_blockPending) == BitConverter.DoubleToInt64Bits(state.BlockPending)
            && BitConverter.DoubleToInt64Bits(_anchoredBottom) == BitConverter.DoubleToInt64Bits(state.AnchoredBottom);

        /// <summary>Checks whether the heights that the following blocks start from are the ones of a state.</summary>
        /// <param name="state">The state.</param>
        /// <returns>Whether the bits of the heights are equal.</returns>
        private bool MatchesHeights(FlowLayoutCheckpoint state) =>
            BitConverter.DoubleToInt64Bits(_blockBottom) == BitConverter.DoubleToInt64Bits(state.BlockBottom)
            && BitConverter.DoubleToInt64Bits(_blockPending) == BitConverter.DoubleToInt64Bits(state.BlockPending)
            && BitConverter.DoubleToInt64Bits(_anchoredBottom) == BitConverter.DoubleToInt64Bits(state.AnchoredBottom);

        /// <summary>Checks whether the areas that text flows around are the ones of a state.</summary>
        /// <param name="exclusions">The areas of the state.</param>
        /// <returns>Whether the areas are equal.</returns>
        private bool MatchesExclusions(FlowExclusion[] exclusions)
        {
            if (exclusions.Length != _exclusions.Count)
            {
                return false;
            }

            for (var index = 0; index < exclusions.Length; index++)
            {
                if (!exclusions[index].Equals(_exclusions[index]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Takes the state in front of the window as the state of this builder.</summary>
        /// <param name="state">The state in front of the first block of the window.</param>
        /// <param name="end">The index after the last block of the window.</param>
        private void StartWindow(FlowLayoutCheckpoint state, int end)
        {
            _glyphBase = state.GlyphCount;
            _chunkBase = state.ChunkCount;
            _segmentBase = state.SegmentIndex;
            _windowEnd = end;
            _nextBlock = state.Block;
            _blockBottom = state.BlockBottom;
            _blockPending = state.BlockPending;
            _segmentIndex = 0;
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
        }
    }
}
