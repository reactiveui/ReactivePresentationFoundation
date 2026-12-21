// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out the floaters and figures that are anchored in paragraphs.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the floaters and figures.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>Checks whether a range of segments holds the anchor of a floater or figure.</summary>
        /// <param name="from">The index of the first segment.</param>
        /// <param name="to">The index after the last segment.</param>
        /// <returns>Whether an anchor is in the range.</returns>
        private bool HasAnchors(int from, int to)
        {
            for (var index = from; index < to; index++)
            {
                if (_segments[index].Element is AnchoredBlock)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets the areas of floaters and figures that the lines of a paragraph flow around, relative to its content.</summary>
        /// <param name="contentX">The left edge of the content of the paragraph.</param>
        /// <param name="contentY">The top of the content of the paragraph.</param>
        /// <returns>The areas, or null when there are none.</returns>
        private FlowExclusion[]? GetExclusions(double contentX, double contentY)
        {
            for (var index = _exclusions.Count - 1; index >= 0; index--)
            {
                if (_exclusions[index].Bottom <= contentY)
                {
                    _exclusions.RemoveAt(index);
                }
            }

            if (_exclusions.Count == 0)
            {
                return null;
            }

            var result = new FlowExclusion[_exclusions.Count];
            for (var index = 0; index < result.Length; index++)
            {
                result[index] = _exclusions[index].Offset(-contentX, -contentY);
            }

            return result;
        }

        /// <summary>Moves a position below the floaters and figures a block clears.</summary>
        /// <param name="clear">The sides the block clears.</param>
        /// <param name="y">The position.</param>
        /// <returns>The position, moved below the lowest area on the cleared sides when it was above it.</returns>
        private double ClearFloaters(WrapDirection clear, double y)
        {
            if (clear == WrapDirection.None)
            {
                return y;
            }

            var result = y;
            foreach (var exclusion in _exclusions)
            {
                if (exclusion.IsCleared(clear) && exclusion.Bottom > result && !(exclusion.IsGhost && exclusion.Top > y))
                {
                    result = exclusion.Bottom;
                }
            }

            return result;
        }

        /// <summary>Adds the glyphs of the floaters and figures whose anchors come before a text offset.</summary>
        /// <param name="batches">The batches in the order of their anchors, or null.</param>
        /// <param name="next">The index of the first batch that was not added.</param>
        /// <param name="start">The text offset of the next glyph of the paragraph.</param>
        /// <returns>The index of the first batch that is still waiting for its place.</returns>
        private int AppendBatches(List<GlyphBatch>? batches, int next, int start)
        {
            var index = next;
            while (batches is not null && index < batches.Count && start >= batches[index].Start)
            {
                _glyphs.AddRange(batches[index].Glyphs);
                index++;
            }

            return index;
        }

        /// <summary>Gets the top of the margin box of a floater or figure before its vertical offset: the line of its anchor, or the place the paginator found for a figure.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <param name="markerIndex">The index of the segment of the anchor.</param>
        /// <param name="anchorTop">The top of the line that holds the anchor.</param>
        /// <returns>The top.</returns>
        private double GetAnchoredTop(AnchoredBlock block, int markerIndex, double anchorTop) =>
            block is Figure && _page.Hints is { } hints && hints.TryGetTop(_segments[markerIndex].Start, out var hinted) ? Math.Max(anchorTop, hinted) : anchorTop;

        /// <summary>Lays out a floater or figure: its size and place, its content and the area text flows around.</summary>
        /// <param name="context">The paragraph the block is anchored in.</param>
        /// <param name="block">The floater or figure.</param>
        /// <param name="markerIndex">The index of the segment of the anchor.</param>
        /// <param name="localTop">The top of the block relative to the content of the paragraph.</param>
        /// <param name="exclusions">Receives the areas of the block relative to the content of the paragraph.</param>
        /// <returns>The index of the first segment after the content of the block.</returns>
        private int PlaceAnchored(ParagraphAnchors context, AnchoredBlock block, int markerIndex, double localTop, List<FlowExclusion> exclusions)
        {
            var ordinal = TakeFloaterOrdinal(block);
            var box = CreateBox(block, block is Figure ? FlowBlockKind.Figure : FlowBlockKind.Floater);
            var margin = box.Margin;
            var border = box.Border;
            var padding = box.Padding;
            var marginWidth = margin.Left + margin.Right;
            var insetWidth = border.Left + border.Right + padding.Left + padding.Right;
            var column = GetAnchoredColumn(block, markerIndex);
            var placement = FlowAnchorPlacement.Resolve(block, _page, context.ContentX, context.ContentWidth, margin, insetWidth, column);
            var anchorTop = context.ContentY + localTop;
            var top = GetAnchoredTop(block, markerIndex, anchorTop) + placement.OffsetY;
            var width = double.IsNaN(placement.ContentWidth) ? MeasureAnchoredWidth(block, placement.MaxContentWidth, markerIndex) : placement.ContentWidth;
            var total = width + insetWidth + marginWidth;
            var left = placement.GetLeft(total);
            var boxLeft = left + margin.Left;
            var boxTop = top + margin.Top;
            var glyphStart = _glyphs.Count;
            var chunkStart = _chunks.Count;
            var next = LayoutAnchoredContent(block, box, boxLeft + border.Left + padding.Left, boxTop + border.Top + padding.Top, width, markerIndex, out var contentBottom);
            var height = double.IsNaN(placement.Height) ? Math.Min(contentBottom + padding.Bottom + border.Bottom - boxTop, placement.MaxHeight) : placement.Height;
            box.Bounds = new(boxLeft, boxTop, width + insetWidth, height);
            box.AnchorOffset = _segments[markerIndex].Start;
            box.AnchorTop = anchorTop;
            var split = TrySplitFloater(context, box, in placement, ordinal, new(glyphStart, chunkStart, contentBottom), exclusions);
            MoveGlyphs(context, glyphStart, markerIndex);
            if (split)
            {
                return next;
            }

            context.ParagraphBox.Children.Add(box);
            var bottom = boxTop + height + margin.Bottom;
            _anchoredBottom = Math.Max(_anchoredBottom, bottom);
            var area = new FlowExclusion(top, bottom, left, left + total, placement.Wrap, placement.Alignment, BothSides: block is Floater && placement.Alignment == HorizontalAlignment.Center);
            _exclusions.Add(area);
            box.AnchorArea = area;
            box.AnchorColumn = column;
            exclusions.Add(area.Offset(-context.ContentX, -context.ContentY));
            return next;
        }

        /// <summary>Gets the column of its page that the paginator found for a figure.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <param name="markerIndex">The index of the segment of the anchor.</param>
        /// <returns>The zero based index of the column; the first column for a floater.</returns>
        private int GetAnchoredColumn(AnchoredBlock block, int markerIndex) =>
            block is Figure && _page.Hints is { } hints ? hints.GetColumn(_segments[markerIndex].Start) : 0;

        /// <summary>Takes the ordinal of the next floater in document order.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <returns>The ordinal of a floater, or -1 for a figure.</returns>
        private int TakeFloaterOrdinal(AnchoredBlock block)
        {
            if (block is not Floater)
            {
                return -1;
            }

            var ordinal = _floaterOrdinal;
            _floaterOrdinal++;
            return ordinal;
        }

        /// <summary>Gives a floater its ordinal and, when the paginator cut it, splits it into one box for each column.</summary>
        /// <param name="context">The paragraph the floater is anchored in.</param>
        /// <param name="box">The box of the floater with all its content in one piece.</param>
        /// <param name="placement">How the floater is sized and where it sits.</param>
        /// <param name="ordinal">The ordinal of the floater, or -1 for a figure.</param>
        /// <param name="content">Where the content of the floater is in the glyphs and chunks and how far it reaches.</param>
        /// <param name="exclusions">Receives the areas of the pieces relative to the content of the paragraph.</param>
        /// <returns>Whether the floater was split and its pieces were added to the paragraph.</returns>
        private bool TrySplitFloater(ParagraphAnchors context, FlowBlockBox box, in FlowAnchorPlacement placement, int ordinal, in LaidOutContent content, List<FlowExclusion> exclusions)
        {
            if (ordinal < 0 || !double.IsNaN(placement.Height) || !CanBeCut(box))
            {
                return false;
            }

            box.FloaterOrdinal = ordinal;
            box.FloaterContent = box.TextStart;
            if (_page.Hints is not { } hints)
            {
                return false;
            }

            var firstBreak = hints.FindBreaks(ordinal);
            return firstBreak >= 0 && TryPlacePieces(context, box, in placement, in content, hints, firstBreak, exclusions);
        }

        /// <summary>Takes the glyphs of the content of a floater out of the document order of the glyphs, so that they can be added where the anchor is.</summary>
        /// <param name="context">The paragraph the block is anchored in.</param>
        /// <param name="glyphStart">The number of glyphs before the content of the block.</param>
        /// <param name="markerIndex">The index of the segment of the anchor.</param>
        private void MoveGlyphs(ParagraphAnchors context, int glyphStart, int markerIndex)
        {
            var count = _glyphs.Count - glyphStart;
            context.Batches.Add(new(_segments[markerIndex].Start, _glyphs.GetRange(glyphStart, count)));
            _glyphs.RemoveRange(glyphStart, count);
        }

        /// <summary>Measures how wide the content of a floater or figure is when it follows its content: it is laid out once in the room it has, and the width it used is kept.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <param name="maximum">The widest the content may be.</param>
        /// <param name="markerIndex">The index of the segment of the anchor.</param>
        /// <returns>The width of the content.</returns>
        private double MeasureAnchoredWidth(AnchoredBlock block, double maximum, int markerIndex)
        {
            var glyphs = _glyphs.Count;
            var chunks = _chunks.Count;
            var extent = _extentWidth;
            var end = _end;
            var endHeight = _endHeight;
            var bottom = _anchoredBottom;
            var ordinal = _floaterOrdinal;
            _extentWidth = 0;
            _ = LayoutAnchoredContent(block, new(FlowBlockKind.Floater, block), 0, 0, maximum, markerIndex, out _);
            var natural = _extentWidth;
            _glyphs.RemoveRange(glyphs, _glyphs.Count - glyphs);
            _chunks.RemoveRange(chunks, _chunks.Count - chunks);
            _extentWidth = extent;
            _end = end;
            _endHeight = endHeight;
            _anchoredBottom = bottom;
            _floaterOrdinal = ordinal;
            return Math.Max(1, Math.Min(maximum, natural));
        }

        /// <summary>Lays out the blocks of a floater or figure inside its content area; they flow around nothing but themselves.</summary>
        /// <param name="block">The floater or figure.</param>
        /// <param name="box">The box that receives the boxes of the blocks.</param>
        /// <param name="x">The left edge of the content area.</param>
        /// <param name="y">The top of the content area.</param>
        /// <param name="width">The width of the content area.</param>
        /// <param name="markerIndex">The index of the segment of the anchor, which is followed by the segments of the blocks.</param>
        /// <param name="bottom">Receives the bottom of the content.</param>
        /// <returns>The index of the first segment after the blocks.</returns>
        private int LayoutAnchoredContent(AnchoredBlock block, FlowBlockBox box, double x, double y, double width, int markerIndex, out double bottom)
        {
            var segmentIndex = _segmentIndex;
            var lineOrdinal = _lineOrdinal;
            var exclusions = _exclusions;
            var marker = _pendingMarker;
            var atTop = _atTop;
            _segmentIndex = markerIndex + 1;
            _lineOrdinal = _anchoredLine;
            _exclusions = [];
            _pendingMarker = null;
            _atTop = true;
            box.TextStart = NextOffset();
            var cursor = y;
            var pending = 0.0;
            LayoutBlocks(block.Blocks, box, x, width, ref cursor, ref pending);
            box.TextEnd = NextOffset();
            var next = _segmentIndex;
            _anchoredLine = _lineOrdinal;
            _segmentIndex = segmentIndex;
            _lineOrdinal = lineOrdinal;
            _exclusions = exclusions;
            _pendingMarker = marker;
            _atTop = atTop;
            bottom = cursor;
            return next;
        }

        /// <summary>Where the content of a floater was laid out.</summary>
        /// <param name="GlyphStart">The index of the first glyph of the content.</param>
        /// <param name="ChunkStart">The index of the first drawn text chunk of the content.</param>
        /// <param name="Bottom">The bottom of the content in one piece.</param>
        private readonly record struct LaidOutContent(int GlyphStart, int ChunkStart, double Bottom);

        /// <summary>The floaters and figures anchored in one paragraph.</summary>
        /// <param name="owner">The layout the paragraph is part of.</param>
        /// <param name="paragraphBox">The box of the paragraph.</param>
        /// <param name="contentX">The left edge of the content of the paragraph.</param>
        /// <param name="contentY">The top of the content of the paragraph.</param>
        /// <param name="contentWidth">The width of the content of the paragraph.</param>
        private sealed class ParagraphAnchors(FlowBlockLayoutBuilder owner, FlowBlockBox paragraphBox, double contentX, double contentY, double contentWidth) : IAnchorHost
        {
            /// <summary>Gets the glyphs of the blocks in the order of their anchors.</summary>
            internal List<GlyphBatch> Batches { get; } = [];

            /// <summary>Gets the box of the paragraph, which receives the boxes of the blocks.</summary>
            internal FlowBlockBox ParagraphBox { get; } = paragraphBox;

            /// <summary>Gets the left edge of the content of the paragraph.</summary>
            internal double ContentX { get; } = contentX;

            /// <summary>Gets the top of the content of the paragraph.</summary>
            internal double ContentY { get; } = contentY;

            /// <summary>Gets the width of the content of the paragraph.</summary>
            internal double ContentWidth { get; } = contentWidth;

            /// <inheritdoc/>
            int IAnchorHost.Place(AnchoredBlock block, int segmentIndex, double top, List<FlowExclusion> exclusions) =>
                owner.PlaceAnchored(this, block, segmentIndex, top, exclusions);
        }

        /// <summary>The glyphs of one floater or figure and where in the text of its paragraph they belong.</summary>
        /// <param name="Start">The text offset of the anchor.</param>
        /// <param name="Glyphs">The glyphs of the content of the block.</param>
        private sealed record GlyphBatch(int Start, List<RichGlyph> Glyphs);
    }
}
