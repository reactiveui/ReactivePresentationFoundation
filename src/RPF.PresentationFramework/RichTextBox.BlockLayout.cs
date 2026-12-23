// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out the block tree of the document: boxes with margin collapsing around the line layout of the paragraphs.</content>
public partial class RichTextBox
{
    /// <summary>Lays the blocks of a document out one below the other and each paragraph with the line layout.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The page width a document gets when it is measured without a width limit and sets no page width (FlowDocumentFormatter._defaultWidth).</summary>
        private const double DefaultFormatWidth = 500;

        /// <summary>The first visual line identity of the content of floaters and figures, which keeps it apart from the lines of paragraphs.</summary>
        private const int AnchoredLineBase = 16_000_000;

        /// <summary>The document.</summary>
        private readonly FlowDocument _document;

        /// <summary>The width available to the blocks.</summary>
        private readonly double _width;

        /// <summary>The measuring service the layout is made with.</summary>
        private readonly ITextMeasurer? _measurer;

        /// <summary>Checks whether the source of the layout is still current.</summary>
        private readonly Func<bool> _isCurrent;

        /// <summary>The generation of the document the layout is made for.</summary>
        private readonly long _generation;

        /// <summary>The device scale of the host, which is the scale of the runs that are measured in display mode.</summary>
        private readonly double _pixelsPerDip;

        /// <summary>The text segments of the document in order.</summary>
        private readonly List<FlowDocument.DocumentSegment> _segments;

        /// <summary>The immutable symbol positions shared by all paragraphs in the layout pass.</summary>
        private readonly TextSymbolSnapshot _symbols;

        /// <summary>The page that the columns of the document sit on.</summary>
        private readonly FlowPageContext _page;

        /// <summary>The box of the document, which receives the boxes of the top level blocks.</summary>
        private readonly FlowBlockBox _root = new(FlowBlockKind.Document, null);

        /// <summary>The glyphs of all paragraphs, or of the paragraphs after the first <see cref="_glyphBase"/> glyphs while the layout brings the lists of an earlier layout up to date.</summary>
        private List<RichGlyph> _glyphs = [];

        /// <summary>The drawn text of all paragraphs and markers, or of those after the first <see cref="_chunkBase"/> chunks while the layout brings earlier lists up to date.</summary>
        private List<RichChunk> _chunks = [];

        /// <summary>The index of the next top level block to lay out.</summary>
        private int _nextBlock;

        /// <summary>The bottom of the top level blocks laid out so far.</summary>
        private double _blockBottom;

        /// <summary>The bottom margin of the last top level block laid out, which has not been added yet.</summary>
        private double _blockPending;

        /// <summary>The index of the first segment that no block has taken yet.</summary>
        private int _segmentIndex;

        /// <summary>The identity of the next visual line.</summary>
        private int _lineOrdinal;

        /// <summary>The width of the widest content of the current top level block, which the layout of the block widens.</summary>
        private double _extentWidth;

        /// <summary>The width of the widest content of the top level blocks before the current one.</summary>
        private double _extentBase;

        /// <summary>The width of the widest content of the top level block before the current one.</summary>
        private double _previousBlockExtent;

        /// <summary>Whether a top level block was started whose width has not been folded into the width of the document.</summary>
        private bool _blockOpen;

        /// <summary>The end of the text of the document.</summary>
        private Point _end;

        /// <summary>The line height at the end of the text.</summary>
        private double _endHeight;

        /// <summary>Whether the source of the layout changed while it was made.</summary>
        private bool _cancelled;

        /// <summary>Whether no block has taken its place yet.</summary>
        private bool _atTop = true;

        /// <summary>The areas of floaters and figures that text flows around, in document coordinates.</summary>
        private List<FlowExclusion> _exclusions = [];

        /// <summary>The identity of the next visual line of the content of a floater or figure.</summary>
        private int _anchoredLine = AnchoredLineBase;

        /// <summary>The bottom of the lowest floater or figure.</summary>
        private double _anchoredBottom;

        /// <summary>Initializes a new instance of the <see cref="FlowBlockLayoutBuilder"/> class.</summary>
        /// <param name="document">The document.</param>
        /// <param name="width">The available width.</param>
        /// <param name="measurer">The captured measuring service.</param>
        /// <param name="isCurrent">The publication authority check.</param>
        /// <param name="page">The page the document is laid out for, or null for a document that is not shown in pages.</param>
        /// <param name="pixelsPerDip">The device scale of the host, which is the scale of the runs that are measured in display mode.</param>
        internal FlowBlockLayoutBuilder(FlowDocument document, double width, ITextMeasurer? measurer, Func<bool> isCurrent, FlowPageContext? page = null, double pixelsPerDip = 0)
        {
            _pixelsPerDip = pixelsPerDip;
            _document = document;
            _width = width;
            _measurer = measurer;
            _isCurrent = isCurrent;
            _page = page ?? FlowPageContext.ForColumn(document, width);
            if (_page.Hints?.Ghosts is { } ghosts)
            {
                _exclusions.AddRange(ghosts);
            }

            _generation = document.LayoutGeneration;
            _segments = document.GetSegments();
            _symbols = document.GetSymbolSnapshot();
            _endHeight = document.FontSize * FlowBlockMetrics.LineHeightRatio;
        }

        /// <summary>Lays the document out.</summary>
        /// <returns>The layout, or null when its source changed meanwhile.</returns>
        internal RichLayout? Build()
        {
            _ = LayoutBlocksUntil(long.MaxValue);
            return Finish();
        }

        /// <summary>Lays the top level blocks of the document out one after the other until a time has passed, so that a long document can be laid out in slices.</summary>
        /// <param name="deadline">The timestamp after which no further block is started.</param>
        /// <returns>Whether blocks remain to be laid out.</returns>
        internal bool LayoutBlocksUntil(long deadline)
        {
            var limit = _windowEnd >= 0 ? _windowEnd : _document.Blocks.Count;
            while (!_cancelled)
            {
                if ((_frames.Count == 0 && StartNextBlock(limit, deadline)) || RunFrames(0, deadline, ref _blockBottom, ref _blockPending))
                {
                    break;
                }
            }

            return (_frames.Count > 0 || _nextBlock < limit) && !_cancelled;
        }

        /// <summary>Completes the layout of a document whose blocks were all laid out.</summary>
        /// <returns>The layout, or null when its source changed meanwhile.</returns>
        internal RichLayout? Finish()
        {
            if (_cancelled || !_isCurrent())
            {
                return null;
            }

            SpliceAdoptedLists();
            ScanStandIns();
            FoldExtent();
            var extent = Math.Max(_extentBase, _extentWidth);
            var y = Math.Max(_blockBottom, _anchoredBottom);
            _root.Bounds = new(0, 0, extent, y);
            return new(_glyphs, _chunks, _end, _endHeight, extent, _document, _generation, _measurer)
            {
                LastBlockExtent = _previousBlockExtent,
                Root = _root,
                Checkpoints = _checkpoints,
                ContentHeight = Math.Max(y, _end.Y + _endHeight),
                IsOwned = !_continued && _windowEnd < 0,
                SymbolCount = _symbols.SymbolCount,
                StandIns = _standIns,
            };
        }

        /// <summary>Creates the box of an element with its resolved box model in physical sides.</summary>
        /// <param name="element">The element.</param>
        /// <param name="kind">What the box shows.</param>
        /// <returns>The box.</returns>
        private static FlowBlockBox CreateBox(TextElement element, FlowBlockKind kind)
        {
            var lineHeight = FlowBlockMetrics.GetLineHeight(element);
            var margin = FlowBlockMetrics.GetMargin(element, lineHeight);
            var border = FlowBlockMetrics.GetBorder(element);
            var padding = FlowBlockMetrics.GetPadding(element, lineHeight);
            return new(kind, element)
            {
                Margin = IsParentRightToLeft(element) ? FlowBlockMetrics.Mirror(margin) : margin,
                Border = IsRightToLeft(element) ? FlowBlockMetrics.Mirror(border) : border,
                Padding = IsRightToLeft(element) ? FlowBlockMetrics.Mirror(padding) : padding,
                Background = element.Background,
                BorderBrush = FlowBlockMetrics.GetBorderBrush(element),
            };
        }

        /// <summary>Gets the kind of box of an element.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The kind.</returns>
        private static FlowBlockKind ResolveKind(TextElement element) => element switch
        {
            Paragraph => FlowBlockKind.Paragraph,
            List => FlowBlockKind.List,
            ListItem => FlowBlockKind.ListItem,
            Table => FlowBlockKind.Table,
            _ => FlowBlockKind.Section,
        };

        /// <summary>Checks whether content flows from right to left.</summary>
        /// <param name="element">The element.</param>
        /// <returns>Whether the flow direction is right to left.</returns>
        private static bool IsRightToLeft(TextElement element) => FlowBlockMetrics.GetFlowDirection(element) == FlowDirection.RightToLeft;

        /// <summary>Checks whether the content that holds an element flows from right to left, which decides on which side its margin is.</summary>
        /// <param name="element">The element.</param>
        /// <returns>Whether the flow direction of the parent is right to left.</returns>
        private static bool IsParentRightToLeft(TextElement element) => element.Parent is TextElement parent && IsRightToLeft(parent);

        /// <summary>Adds the width of the top level block that was laid out last to the width of the document.</summary>
        private void FoldExtent()
        {
            if (!_blockOpen)
            {
                return;
            }

            _blockOpen = false;
            _previousBlockExtent = _extentWidth;
            _extentBase = Math.Max(_extentBase, _extentWidth);
            _extentWidth = 0;
        }

        /// <summary>Starts the layout of the next top level block, or takes the remaining blocks over from an earlier layout.</summary>
        /// <param name="limit">The index of the block at which the layout stops.</param>
        /// <param name="deadline">The timestamp after which no further block is started.</param>
        /// <returns>Whether the layout stops: no block is left before the limit, or the block was laid out and the time is up.</returns>
        private bool StartNextBlock(int limit, long deadline)
        {
            FoldExtent();
            if (_nextBlock >= limit || TryTakeTail())
            {
                return true;
            }

            CaptureCheckpoint();
            var block = _document.Blocks[_nextBlock];
            _nextBlock++;
            _laidOutBlockCount++;
            _blockOpen = true;
            StartTopLevelBlock(block);
            return _frames.Count == 0 && Stopwatch.GetTimestamp() >= deadline;
        }

        /// <summary>Takes the margin that waits for the next block, except at the top of the document, where the space is suppressed (fSuppressTopSpace).</summary>
        /// <param name="pending">The pending margin.</param>
        /// <returns>The space to leave above the next block.</returns>
        private double TakePending(double pending)
        {
            var space = _atTop ? 0 : pending;
            _atTop = false;
            return space;
        }

        /// <summary>Lays out blocks one below the other.</summary>
        /// <param name="blocks">The blocks.</param>
        /// <param name="parent">The box that receives the boxes of the blocks.</param>
        /// <param name="x">The left edge of the area of the blocks.</param>
        /// <param name="width">The width of the area of the blocks.</param>
        /// <param name="y">The bottom of the content so far, which receives the bottom of the laid out blocks.</param>
        /// <param name="pending">The bottom margin that has not been added yet, which collapses with the top margin of the next block.</param>
        private void LayoutBlocks(IEnumerable<Block> blocks, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            foreach (var block in blocks)
            {
                if (_cancelled)
                {
                    return;
                }

                LayoutBlock(block, parent, x, width, ref y, ref pending);
            }
        }

        /// <summary>Lays out one block.</summary>
        /// <param name="block">The block.</param>
        /// <param name="parent">The box that receives the box of the block.</param>
        /// <param name="x">The left edge of the area of the block.</param>
        /// <param name="width">The width of the area of the block.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void LayoutBlock(Block block, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            if (block is Paragraph paragraph)
            {
                LayoutParagraph(paragraph, parent, x, width, ref y, ref pending);
                return;
            }

            if (block is Table table)
            {
                LayoutTable(table, parent, x, width, ref y, ref pending);
                return;
            }

            if (block is BlockUIContainer container)
            {
                LayoutUIContainer(container, parent, x, width, ref y, ref pending);
                return;
            }

            LayoutContainer(block, parent, x, width, ref y, ref pending);
        }

        /// <summary>Lays out a block that holds a user interface element.</summary>
        /// <param name="container">The block.</param>
        /// <param name="parent">The box that receives the box of the block.</param>
        /// <param name="x">The left edge of the area of the block.</param>
        /// <param name="width">The width of the area of the block.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void LayoutUIContainer(BlockUIContainer container, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            var box = CreateBox(container, FlowBlockKind.UIContainer);
            box.Child = container.Child;
            var margin = box.Margin;
            var inset = box.Border.Left + box.Padding.Left + box.Border.Right + box.Padding.Right;
            var left = x + margin.Left;
            var boxWidth = Math.Max(0, width - margin.Left - margin.Right);
            pending = Math.Max(pending, margin.Top);
            y += TakePending(pending);
            pending = 0;
            var top = y;
            var size = default(Size);
            if (container.Child is { } child)
            {
                box.ChildAvailableWidth = Math.Max(0, boxWidth - inset);
                var available = new Size(box.ChildAvailableWidth, double.PositiveInfinity);

                // The stand-in of a copy that is laid out again measures its element again, which its own measurement would not.
                if (child is FlowMeasureProxy standIn)
                {
                    size = standIn.MeasureTarget(available);
                }
                else
                {
                    child.Measure(available);
                    size = child.DesiredSize;
                }

                box.ChildSize = size;
            }

            var outerWidth = double.IsFinite(boxWidth) ? boxWidth : size.Width + inset;
            y += box.Border.Top + box.Padding.Top + size.Height + box.Padding.Bottom + box.Border.Bottom;
            FlushMarker(left, top, y - top);
            box.Bounds = new(left, top, outerWidth, y - top);
            pending = margin.Bottom;
            _extentWidth = Math.Max(_extentWidth, left + inset + size.Width);
            box.TextStart = NextOffset();
            box.TextEnd = box.TextStart;
            AddEmbeddedPosition(container, box, new(left + box.Border.Left + box.Padding.Left, top + box.Border.Top + box.Padding.Top, size.Width, size.Height));
            parent.Children.Add(box);
        }

        /// <summary>Takes the segment of the embedded object position of a block container and adds the glyph that gives the position its place.</summary>
        /// <param name="container">The block container.</param>
        /// <param name="box">The box of the container.</param>
        /// <param name="area">The area of the element.</param>
        private void AddEmbeddedPosition(BlockUIContainer container, FlowBlockBox box, Rect area)
        {
            if (_segmentIndex >= _segments.Count || !ReferenceEquals(_segments[_segmentIndex].Element, container))
            {
                return;
            }

            var segment = _segments[_segmentIndex];
            _segmentIndex++;
            box.TextEnd = segment.Start + segment.Text.Length;
            _glyphs.Add(new(segment.Start, segment.Text.Length, GlyphTextKind.Text, area.X, area.Y, area.Width, area.Height, container, _lineOrdinal, false));
            box.FirstLine = _lineOrdinal;
            box.LineCount = 1;
            _lineOrdinal++;
            if (_segmentIndex == _segments.Count)
            {
                _end = new(area.Right, area.Y);
                _endHeight = area.Height;
            }
        }
    }
}
