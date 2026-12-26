// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Describes the laid out document to the paginator.</content>
public partial class RichTextBox
{
    /// <summary>Stores the number of units that descriptions of laid out documents created on the current thread, which the tests of incremental pagination read.</summary>
    [ThreadStatic]
    private static long _describedUnitCount;

    /// <summary>Gets the number of units that descriptions of laid out documents created on the current thread.</summary>
    internal static long DescribedUnitCount => _describedUnitCount;

    /// <summary>Gets or sets the page the document is laid out for, which decides what the lengths and anchors of figures refer to; null lays the document out in one column.</summary>
    internal FlowPageContext? PageContext { get; set; }

    /// <summary>Describes the laid out document as the units that a page break may separate.</summary>
    /// <param name="width">The width the document is laid out at.</param>
    /// <param name="earlier">
    /// The description of an earlier layout of this text box whose units can stand in for the units of the blocks that the layout took from it, or null to describe every block.
    /// A description that is used is taken over: its lists and units become those of the result and it must not be used again.
    /// </param>
    /// <returns>The units, the ranges a break must not fall into and the height of the document.</returns>
    internal FlowPaginationModel BuildPaginationModel(double width, FlowPaginationModel? earlier = null)
    {
        var layout = BuildLayout(width);
        if (earlier is { IsTakenOver: false } kept)
        {
            if (ReferenceEquals(kept.Layout, layout))
            {
                // The layout is the one that the description was made of: only the changes that a plan made to its units are undone.
                kept.Restore();
                return kept;
            }

            if (TryDescribeFrom(layout, kept) is { } updated)
            {
                return updated;
            }
        }

        return Describe(layout);
    }

    /// <summary>Widens the extents of the lines of some glyphs so that they cover the glyphs.</summary>
    /// <param name="glyphs">The glyphs of the layout.</param>
    /// <param name="start">The index of the first glyph.</param>
    /// <param name="end">The index after the last glyph.</param>
    /// <param name="lines">The extents of the lines by identity.</param>
    /// <returns>Whether a glyph is of an embedded user interface element that is not a stand-in.</returns>
    private static bool AddToLines(List<RichGlyph> glyphs, int start, int end, Dictionary<int, PaginationLine> lines)
    {
        var embedded = false;
        for (var index = start; index < end; index++)
        {
            var glyph = glyphs[index];
            AddToLine(lines, glyph);
            embedded |= glyph.Element is InlineUIContainer { Child: not null and not FlowMeasureProxy };
        }

        return embedded;
    }

    /// <summary>Gives the units of a description the values that the description made, which a plan of it may change later.</summary>
    /// <param name="units">The units.</param>
    /// <param name="start">The index of the first unit.</param>
    /// <param name="end">The index after the last unit.</param>
    private static void SealUnits(List<FlowPaginationUnit> units, int start, int end)
    {
        for (var index = start; index < end; index++)
        {
            units[index].Seal();
        }
    }

    /// <summary>Copies the starts of the first blocks of an earlier description into the starts of a new one.</summary>
    /// <param name="earlier">The starts of the earlier description.</param>
    /// <param name="starts">The starts of the new description.</param>
    /// <param name="count">The number of blocks.</param>
    private static void CopyStarts(BlockStarts earlier, BlockStarts starts, int count)
    {
        Array.Copy(earlier.Units, starts.Units, count);
        Array.Copy(earlier.Obstacles, starts.Obstacles, count);
        Array.Copy(earlier.Figures, starts.Figures, count);
    }

    /// <summary>Copies the starts of the last blocks of an earlier description and the numbers of items into a new one, moved by the change of the numbers of items before them.</summary>
    /// <param name="earlier">The starts of the earlier description.</param>
    /// <param name="from">The index in the earlier description of the first block to copy.</param>
    /// <param name="starts">The starts of the new description.</param>
    /// <param name="to">The index in the new description of the first block.</param>
    /// <param name="delta">The change of the numbers of items before the blocks.</param>
    private static void ShiftStarts(BlockStarts earlier, int from, BlockStarts starts, int to, BlockCounts delta)
    {
        for (var index = 0; from + index < earlier.Units.Length; index++)
        {
            starts.Units[to + index] = earlier.Units[from + index] + delta.Units;
            starts.Obstacles[to + index] = earlier.Obstacles[from + index] + delta.Obstacles;
            starts.Figures[to + index] = earlier.Figures[from + index] + delta.Figures;
        }
    }

    /// <summary>Gets where the units, obstacles and figures of each block of a description start, when the description can stand in for the blocks that a later layout took from its layout.</summary>
    /// <param name="model">The description.</param>
    /// <returns>The starts, or null when a block hands a break on to the block after it, the text holds embedded user interface elements, or the description has no starts.</returns>
    private static BlockStarts? GetStarts(FlowPaginationModel model) =>
        !model.CarriesBreaks && !model.HasEmbeddedElements && model.BlockUnitStarts is { } units && model.BlockObstacleStarts is { } obstacles && model.BlockFigureStarts is { } figures
            ? new BlockStarts(units, obstacles, figures)
            : null;

    /// <summary>Gets the index of the first glyph of a top level block of a layout.</summary>
    /// <param name="layout">The layout, with a state before each top level block.</param>
    /// <param name="block">The index of the block, or the number of blocks for the end of the glyphs.</param>
    /// <returns>The index of the glyph.</returns>
    private static int GetGlyphStart(RichLayout layout, int block) => block < layout.Checkpoints!.Count ? layout.Checkpoints[block].GlyphCount : layout.Glyphs.Count;

    /// <summary>Gives back the values that a plan changed in the units of an earlier description that the new description takes as they are.</summary>
    /// <param name="units">The units of the earlier description.</param>
    /// <param name="end">The index after the last unit that is taken.</param>
    private static void RestoreUnits(List<FlowPaginationUnit> units, int end)
    {
        for (var index = 0; index < end; index++)
        {
            units[index].Restore();
        }
    }

    /// <summary>Moves the units of an earlier description that a later layout took over at the same height to their place in the text and among the units.</summary>
    /// <param name="units">The units of the earlier description.</param>
    /// <param name="start">The index of the first unit that was taken over.</param>
    /// <param name="text">The number of characters that the text of the units moved by.</param>
    /// <param name="delta">The number of units that the index of the units moved by.</param>
    private static void ShiftTailUnits(List<FlowPaginationUnit> units, int start, int text, int delta)
    {
        for (var index = start; index < units.Count; index++)
        {
            var unit = units[index];
            unit.Restore();
            unit.Shift(unit.TextStart != 0 || unit.TextEnd != 0 ? text : 0, delta);
        }
    }

    /// <summary>Moves the floaters and figures of an earlier description that a later layout took over at the same height to their place in the text and among the blocks.</summary>
    /// <param name="obstacles">The obstacles of the earlier description.</param>
    /// <param name="start">The index of the first obstacle that was taken over.</param>
    /// <param name="text">The number of characters that the text of the obstacles moved by.</param>
    /// <param name="blocks">The number of top level blocks that the index of the block of the obstacles moved by.</param>
    private static void ShiftTailObstacles(List<FlowObstacle> obstacles, int start, int text, int blocks)
    {
        double[]? shiftedTall = null;
        for (var index = start; index < obstacles.Count; index++)
        {
            var obstacle = obstacles[index];
            if (text != 0)
            {
                shiftedTall = ShiftObstacleLines(in obstacle, text, shiftedTall);
            }

            var moves = obstacle.TextStart != 0 || obstacle.TextEnd != 0;
            obstacles[index] = obstacle with
            {
                TextStart = moves ? obstacle.TextStart + text : obstacle.TextStart,
                TextEnd = moves ? obstacle.TextEnd + text : obstacle.TextEnd,
                Content = obstacle.Content != 0 ? obstacle.Content + text : 0,
                Block = obstacle.Floater >= 0 ? obstacle.Block + blocks : obstacle.Block,
            };
        }
    }

    /// <summary>Moves the text offsets of the lines of a floater that a later layout took over at the same height.</summary>
    /// <param name="obstacle">The obstacle of the floater or of a piece of it.</param>
    /// <param name="text">The number of characters that the text moved by.</param>
    /// <param name="shiftedTall">The lines of the whole floater that the obstacle before was a piece of, which were moved already, or null.</param>
    /// <returns>The lines of the whole floater that the obstacle is a piece of, or null.</returns>
    private static double[]? ShiftObstacleLines(in FlowObstacle obstacle, int text, double[]? shiftedTall)
    {
        if (obstacle.Lines is { } lines)
        {
            FlowPaginationUnit.ShiftLines(lines, 0, lines.Length, text);
        }

        // The pieces of one floater share the lines of the whole floater, which are moved once.
        if (obstacle.Tall is { } tall && !ReferenceEquals(tall, shiftedTall))
        {
            FlowPaginationUnit.ShiftLines(tall, 0, tall.Length, text);
        }

        return obstacle.Tall;
    }

    /// <summary>Moves the figures of an earlier description that a later layout took over at the same height to their place in the text.</summary>
    /// <param name="figures">The figures of the earlier description.</param>
    /// <param name="start">The index of the first figure that was taken over.</param>
    /// <param name="text">The number of characters that the text of the figures moved by.</param>
    private static void ShiftTailFigures(List<FlowFigureInfo> figures, int start, int text)
    {
        for (var index = start; text != 0 && index < figures.Count; index++)
        {
            var figure = figures[index];
            if (figure.AnchorOffset != 0)
            {
                figures[index] = figure with { AnchorOffset = figure.AnchorOffset + text };
            }
        }
    }

    /// <summary>Describes every block of a laid out document.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>The description.</returns>
    private static FlowPaginationModel Describe(RichLayout layout)
    {
        var lines = new Dictionary<int, PaginationLine>();
        var embedded = AddToLines(layout.Glyphs, 0, layout.Glyphs.Count, lines);
        var units = new List<FlowPaginationUnit>();
        var obstacles = new List<FlowObstacle>();
        var figures = new List<FlowFigureInfo>();
        if (layout.Root is not { } root)
        {
            return new(units, obstacles, layout.Height, figures) { HasEmbeddedElements = embedded, Layout = layout };
        }

        var count = root.Children.Count;
        var starts = new BlockStarts(new int[count + 1], new int[count + 1], new int[count + 1]);
        var collector = new PaginationCollector(lines, units, obstacles, figures, default);
        collector.CollectBlocks(root, 0, count, starts);
        SealUnits(units, 0, units.Count);
        return new(units, obstacles, layout.Height, figures)
        {
            HasEmbeddedElements = embedded,
            BlockUnitStarts = starts.Units,
            BlockObstacleStarts = starts.Obstacles,
            BlockFigureStarts = starts.Figures,
            CarriesBreaks = collector.CarriesBreaks,
            Layout = layout,
        };
    }

    /// <summary>Widens the extent of the line of a glyph so that it covers the glyph.</summary>
    /// <param name="lines">The extents of the lines by identity.</param>
    /// <param name="glyph">The glyph.</param>
    private static void AddToLine(Dictionary<int, PaginationLine> lines, RichGlyph glyph)
    {
        var end = glyph.Start + glyph.Length;
        lines[glyph.LineOrdinal] = lines.TryGetValue(glyph.LineOrdinal, out var line)
            ? new(Math.Min(line.Top, glyph.Y), Math.Max(line.Bottom, glyph.Y + glyph.Height), Math.Min(line.Start, glyph.Start), Math.Max(line.End, end))
            : new(glyph.Y, glyph.Y + glyph.Height, glyph.Start, end);
    }

    /// <summary>
    /// Describes the blocks of a layout between the blocks at the start and at the end that it took from the layout of an earlier description,
    /// and takes the units of the others from that description.
    /// </summary>
    /// <param name="layout">The layout, with a root box and a state before each top level block.</param>
    /// <param name="earlier">The earlier description, which the result takes over.</param>
    /// <param name="earlierStarts">Where the units, obstacles and figures of each block of the earlier description start.</param>
    /// <param name="range">The blocks that were taken.</param>
    /// <returns>The description, or null when a break that the described blocks hand on would fall on the first unit of the blocks at the end.</returns>
    private static FlowPaginationModel? DescribeBetween(RichLayout layout, FlowPaginationModel earlier, BlockStarts earlierStarts, BlockRange range)
    {
        var count = layout.Root!.Children.Count;
        var glyphs = layout.Glyphs;
        var lines = new Dictionary<int, PaginationLine>();
        var embedded = AddToLines(glyphs, GetGlyphStart(layout, range.Prefix), GetGlyphStart(layout, range.TailStart), lines);
        var starts = new BlockStarts(new int[count + 1], new int[count + 1], new int[count + 1]);
        var bases = earlierStarts.At(range.Prefix);
        var middle = new FlowPaginationModel([], [], layout.Height, []);
        var collector = new PaginationCollector(lines, middle.Units, middle.Obstacles, middle.Figures, bases);
        collector.CollectBlocks(layout.Root, range.Prefix, range.TailStart, starts);
        if (collector.HasPendingBreak && range.TailStart < count)
        {
            // The first unit of the blocks at the end would take the break that the blocks before them hand on.
            return null;
        }

        SealUnits(middle.Units, 0, middle.Units.Count);
        var tailStarts = earlierStarts.At(range.TailSource);
        CopyStarts(earlierStarts, starts, range.Prefix);
        ShiftStarts(earlierStarts, range.TailSource, starts, range.TailStart, starts.At(range.TailStart).Less(tailStarts));
        RestoreUnits(earlier.Units, bases.Units);
        ShiftTailUnits(earlier.Units, tailStarts.Units, range.TailText, starts.Units[range.TailStart] - tailStarts.Units);
        ShiftTailObstacles(earlier.Obstacles, tailStarts.Obstacles, range.TailText, range.TailStart - range.TailSource);
        ShiftTailFigures(earlier.Figures, tailStarts.Figures, range.TailText);
        ReplaceRange(earlier.Units, bases.Units, tailStarts.Units - bases.Units, middle.Units);
        ReplaceRange(earlier.Obstacles, bases.Obstacles, tailStarts.Obstacles - bases.Obstacles, middle.Obstacles);
        ReplaceRange(earlier.Figures, bases.Figures, tailStarts.Figures - bases.Figures, middle.Figures);
        earlier.TakeOver();
        return new(earlier.Units, earlier.Obstacles, layout.Height, earlier.Figures)
        {
            HasEmbeddedElements = embedded,
            BlockUnitStarts = starts.Units,
            BlockObstacleStarts = starts.Obstacles,
            BlockFigureStarts = starts.Figures,
            CarriesBreaks = collector.CarriesBreaks,
            Layout = layout,
        };
    }

    /// <summary>
    /// Describes a laid out document that took blocks from the layout of an earlier description: the units, floaters and figures of the blocks before the first one
    /// that was laid out again are those of the earlier description, those of the blocks at the end that were taken over at the same height are moved in the text,
    /// and only the blocks between them are described.
    /// </summary>
    /// <param name="layout">The layout.</param>
    /// <param name="earlier">The description of the layout that the layout took blocks from, which the result takes over.</param>
    /// <returns>The description, or null when the layout took no block of the layout of the description or the description cannot stand in for them.</returns>
    private FlowPaginationModel? TryDescribeFrom(RichLayout layout, FlowPaginationModel earlier)
    {
        if (GetReuseOf(layout, earlier) is not { } reuse || GetStarts(earlier) is not { } earlierStarts || layout.Root is not { } root || layout.Checkpoints is not { } checkpoints)
        {
            return null;
        }

        var count = root.Children.Count;
        var earlierCount = earlierStarts.Units.Length - 1;
        var tail = reuse.Tail(count, earlierCount);
        var range = new BlockRange(reuse.Prefix, tail.Start, tail.Source, tail.Text);
        return checkpoints.Count == count && range.Prefix <= range.TailStart && range.Prefix <= range.TailSource && count - range.TailStart == earlierCount - range.TailSource
            ? DescribeBetween(layout, earlier, earlierStarts, range)
            : null;
    }

    /// <summary>Gets which blocks the layout of this text box took from the layout of an earlier description.</summary>
    /// <param name="layout">The layout that is described.</param>
    /// <param name="earlier">The earlier description.</param>
    /// <returns>The blocks taken, or null when the layout is not the one this text box completed last or it took no block of the layout of the description.</returns>
    private LayoutReuse? GetReuseOf(RichLayout layout, FlowPaginationModel earlier) =>
        _continuableLayout is { Reuse: { } reuse } kept && ReferenceEquals(kept.Layout, layout) && ReferenceEquals(reuse.Source, earlier.Layout) ? reuse : null;

    /// <summary>The vertical extent and the text of one visual line.</summary>
    /// <param name="Top">The top of the line.</param>
    /// <param name="Bottom">The bottom of the line.</param>
    /// <param name="Start">The first UTF-16 offset of the line.</param>
    /// <param name="End">The UTF-16 offset after the line.</param>
    private readonly record struct PaginationLine(double Top, double Bottom, int Start, int End);

    /// <summary>The index of the first unit, obstacle and figure of each top level block of a description, each followed by the number of items.</summary>
    /// <param name="Units">The starts of the units.</param>
    /// <param name="Obstacles">The starts of the obstacles.</param>
    /// <param name="Figures">The starts of the figures.</param>
    private readonly record struct BlockStarts(int[] Units, int[] Obstacles, int[] Figures)
    {
        /// <summary>Gets the index of the first unit, obstacle and figure of a block.</summary>
        /// <param name="block">The index of the block, or the number of blocks for the numbers of items.</param>
        /// <returns>The indices.</returns>
        internal BlockCounts At(int block) => new(Units[block], Obstacles[block], Figures[block]);
    }

    /// <summary>The numbers of units, obstacles and figures of a description before a block.</summary>
    /// <param name="Units">The number of units.</param>
    /// <param name="Obstacles">The number of obstacles.</param>
    /// <param name="Figures">The number of figures.</param>
    private readonly record struct BlockCounts(int Units, int Obstacles, int Figures)
    {
        /// <summary>Gets how many more units, obstacles and figures these numbers count than others.</summary>
        /// <param name="other">The other numbers.</param>
        /// <returns>The differences.</returns>
        internal BlockCounts Less(BlockCounts other) => new(Units - other.Units, Obstacles - other.Obstacles, Figures - other.Figures);
    }

    /// <summary>The top level blocks that a layout took from the layout of an earlier description.</summary>
    /// <param name="Prefix">The number of blocks at the start that were taken.</param>
    /// <param name="TailStart">The index in the layout of the first block at the end that was taken over at the height it had, or the number of blocks when none was.</param>
    /// <param name="TailSource">The index in the earlier layout of the first block at the end that was taken over, or the number of its blocks when none was.</param>
    /// <param name="TailText">The number of characters that the text of the blocks at the end moved by.</param>
    private readonly record struct BlockRange(int Prefix, int TailStart, int TailSource, int TailText);

    /// <summary>Walks the box tree of a laid out document and records the units that pagination moves.</summary>
    /// <param name="lines">The extents of the visual lines by identity.</param>
    /// <param name="units">Receives the units in vertical order.</param>
    /// <param name="obstacles">Receives the vertical ranges of floaters and figures, as pairs of top and bottom.</param>
    /// <param name="figures">Receives the figures with the place the layout gave them.</param>
    /// <param name="bases">The number of units, obstacles and figures of the description before the first block that is recorded.</param>
    private sealed class PaginationCollector(Dictionary<int, PaginationLine> lines, List<FlowPaginationUnit> units, List<FlowObstacle> obstacles, List<FlowFigureInfo> figures, BlockCounts bases)
    {
        /// <summary>The break that the next unit starts with.</summary>
        private FlowBreakKind _pending;

        /// <summary>The index of the top level block that is being recorded.</summary>
        private int _block;

        /// <summary>Gets a value indicating whether a recorded block started while a break of the blocks before it waited for a unit.</summary>
        internal bool CarriesBreaks { get; private set; }

        /// <summary>Gets a value indicating whether a break waits for a unit after the last recorded block.</summary>
        internal bool HasPendingBreak => _pending != FlowBreakKind.None;

        /// <summary>Records the units of the boxes of some top level blocks of the document, and where the units, obstacles and figures of each block start.</summary>
        /// <param name="root">The box of the document.</param>
        /// <param name="first">The index of the first block to record.</param>
        /// <param name="end">The index after the last block to record.</param>
        /// <param name="starts">Receives the index in the description of the first unit, obstacle and figure of each recorded block and of the block after them.</param>
        internal void CollectBlocks(FlowBlockBox root, int first, int end, BlockStarts starts)
        {
            for (var index = first; index < end; index++)
            {
                CarriesBreaks |= _pending != FlowBreakKind.None;
                MarkStart(starts, index);
                _block = index;
                Collect(root.Children[index]);
            }

            MarkStart(starts, end);
        }

        /// <summary>Gets what the element of a box forces before it.</summary>
        /// <param name="box">The box.</param>
        /// <returns>The break.</returns>
        private static FlowBreakKind GetBreak(FlowBlockBox box)
        {
            if (box.Source is not Block block)
            {
                return FlowBreakKind.None;
            }

            if (block.BreakPageBefore)
            {
                return FlowBreakKind.Page;
            }

            return block.BreakColumnBefore ? FlowBreakKind.Column : FlowBreakKind.None;
        }

        /// <summary>Records where the units, obstacles and figures of a block start.</summary>
        /// <param name="starts">The starts of the blocks.</param>
        /// <param name="index">The index of the block.</param>
        private void MarkStart(BlockStarts starts, int index)
        {
            starts.Units[index] = bases.Units + units.Count;
            starts.Obstacles[index] = bases.Obstacles + obstacles.Count;
            starts.Figures[index] = bases.Figures + figures.Count;
        }

        /// <summary>Records the units of a box and of the boxes inside it.</summary>
        /// <param name="box">The box.</param>
        private void Collect(FlowBlockBox box)
        {
            var forced = GetBreak(box);
            if (forced > _pending)
            {
                _pending = forced;
            }

            if (box.Kind == FlowBlockKind.Paragraph)
            {
                AddParagraph(box);
                return;
            }

            if (box.Kind == FlowBlockKind.UIContainer)
            {
                AddWhole(box, null, box.TextStart, box.TextEnd);
                return;
            }

            if (box.Kind == FlowBlockKind.Row)
            {
                AddRow(box);
                return;
            }

            if (box.Kind == FlowBlockKind.Table)
            {
                CollectTable(box);
                return;
            }

            if (box.Kind == FlowBlockKind.Column)
            {
                return;
            }

            CollectChildren(box);
        }

        /// <summary>Records the units of the boxes inside a box.</summary>
        /// <param name="box">The box.</param>
        private void CollectChildren(FlowBlockBox box)
        {
            foreach (var child in box.Children)
            {
                Collect(child);
            }
        }

        /// <summary>Records the rows of a table; the first and the last row also take the top and the bottom of the table.</summary>
        /// <param name="box">The table box.</param>
        private void CollectTable(FlowBlockBox box)
        {
            var start = units.Count;
            CollectChildren(box);
            if (units.Count == start)
            {
                return;
            }

            units[start].Top = Math.Min(units[start].Top, box.Bounds.Y);
            units[^1].Bottom = Math.Max(units[^1].Bottom, box.Bounds.Bottom);
        }

        /// <summary>Takes the break that waits for the next unit.</summary>
        /// <returns>The break.</returns>
        private FlowBreakKind TakeBreak()
        {
            var taken = _pending;
            _pending = FlowBreakKind.None;
            return taken;
        }

        /// <summary>Records one unit for a box that is not split.</summary>
        /// <param name="box">The box.</param>
        /// <param name="inner">The top and bottom of the lines inside the box when it may be split inside, or null.</param>
        /// <param name="textStart">The first UTF-16 offset of the box.</param>
        /// <param name="textEnd">The UTF-16 offset after the box.</param>
        private void AddWhole(FlowBlockBox box, double[]? inner, int textStart, int textEnd)
        {
            var unit = new FlowPaginationUnit(box.Bounds.Y, box.Bounds.Bottom, textStart, textEnd) { BlockFirst = bases.Units + units.Count, BreakBefore = TakeBreak() };
            _describedUnitCount++;
            if (inner is not null)
            {
                unit.SetInnerLines(inner);
            }

            units.Add(unit);
        }

        /// <summary>Records a table row as one unit that is split only when it is taller than a column.</summary>
        /// <param name="row">The row box.</param>
        private void AddRow(FlowBlockBox row)
        {
            var inner = new List<double>();
            var start = int.MaxValue;
            var end = 0;
            foreach (var cell in row.Children)
            {
                start = Math.Min(start, cell.TextStart);
                end = Math.Max(end, cell.TextEnd);
                AddLines(cell, inner);
            }

            AddWhole(row, inner.ToArray(), start == int.MaxValue ? row.TextStart : start, end);
        }

        /// <summary>Adds the top, bottom and text range of every line of the paragraphs inside a box.</summary>
        /// <param name="box">The box.</param>
        /// <param name="inner">Receives the tops, bottoms and text ranges.</param>
        private void AddLines(FlowBlockBox box, List<double> inner)
        {
            if (box.Kind == FlowBlockKind.Paragraph)
            {
                for (var line = 0; line < box.LineCount; line++)
                {
                    if (lines.TryGetValue(box.FirstLine + line, out var extent))
                    {
                        inner.Add(extent.Top);
                        inner.Add(extent.Bottom);
                        inner.Add(extent.Start);
                        inner.Add(extent.End);
                    }
                }

                return;
            }

            foreach (var child in box.Children)
            {
                AddLines(child, inner);
            }
        }

        /// <summary>Records one unit for every line of a paragraph.</summary>
        /// <param name="box">The paragraph box.</param>
        private void AddParagraph(FlowBlockBox box)
        {
            var separateAnchor = AddLeadingAnchor(box);
            var first = bases.Units + units.Count;
            var count = Math.Max(1, box.LineCount);
            for (var line = 0; line < count; line++)
            {
                units.Add(CreateLineUnit(box, line, count, first, separateAnchor));
            }

            AddObstacles(box);
        }

        /// <summary>Records an anchor separately when its first word starts below it.</summary>
        /// <param name="box">The paragraph containing the anchor.</param>
        /// <returns>Whether the first line starts a separate pagination unit.</returns>
        private bool AddLeadingAnchor(FlowBlockBox box)
        {
            if (box.Children.Count == 0 || !lines.TryGetValue(box.FirstLine, out var line))
            {
                return false;
            }

            foreach (var child in box.Children)
            {
                if (child.Kind is FlowBlockKind.Figure or FlowBlockKind.Floater &&
                    child.TextEnd <= line.Start && child.MarginBounds.Bottom <= line.Top && line.Top > box.Bounds.Top)
                {
                    units.Add(new(box.Bounds.Top, line.Top, box.TextStart, line.Start)
                    {
                        BlockFirst = bases.Units + units.Count,
                        KeepWithNext = true,
                        BreakBefore = TakeBreak(),
                    });
                    _describedUnitCount++;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Creates the unit of one line of a paragraph.</summary>
        /// <param name="box">The paragraph box.</param>
        /// <param name="line">The index of the line in the paragraph.</param>
        /// <param name="count">The number of lines of the paragraph.</param>
        /// <param name="first">The index of the unit of the first line.</param>
        /// <param name="separateAnchor">Whether the leading anchor has its own unit.</param>
        /// <returns>The unit.</returns>
        private FlowPaginationUnit CreateLineUnit(FlowBlockBox box, int line, int count, int first, bool separateAnchor)
        {
            var extent = lines.TryGetValue(box.FirstLine + line, out var found) ? found : new(box.Bounds.Y, box.Bounds.Bottom, box.TextStart, box.TextEnd);
            var top = line == 0 && !separateAnchor ? box.Bounds.Y : extent.Top;
            var bottom = line == count - 1 ? box.Bounds.Bottom : extent.Bottom;
            var unit = new FlowPaginationUnit(top, bottom, extent.Start, extent.End)
            {
                BlockFirst = first,
                BlockCount = count,
                BreakBefore = line == 0 ? TakeBreak() : FlowBreakKind.None,
            };
            _describedUnitCount++;
            if (box.Source is not Paragraph paragraph)
            {
                return unit;
            }

            unit.KeepTogether = paragraph.KeepTogether;
            unit.KeepWithNext = paragraph.KeepWithNext;
            unit.MinOrphanLines = paragraph.MinOrphanLines;
            unit.MinWidowLines = paragraph.MinWidowLines;
            return unit;
        }

        /// <summary>Records a figure with the place the layout gave it.</summary>
        /// <param name="box">The box of the floater or figure.</param>
        /// <param name="paragraph">The paragraph containing the anchor.</param>
        private void AddFigure(FlowBlockBox box, FlowBlockBox paragraph)
        {
            if (box.Kind != FlowBlockKind.Figure || box.Source is not Figure figure)
            {
                return;
            }

            figures.Add(new(box.AnchorOffset, box.AnchorTop, box.AnchorArea, figure.CanDelayPlacement, figure.VerticalAnchor, figure.HorizontalAnchor, figure.VerticalOffset, box.AnchorColumn)
            {
                ClipStart = FirstClippedLine(box, box.ContentBounds.Bottom, box.TextStart) - box.AnchorOffset,
                ClipEnd = box.TextEnd - box.AnchorOffset,
                LastLineTop = lines.TryGetValue(paragraph.FirstLine + paragraph.LineCount - 1, out var last) ? last.Top : box.AnchorTop,
            });
        }

        /// <summary>Finds the first line that does not fit in the finite figure subpage.</summary>
        /// <param name="box">The figure or one of its blocks.</param>
        /// <param name="bottom">The bottom of the figure content area.</param>
        /// <param name="contentStart">The first line is always placed, even when taller than the figure.</param>
        /// <returns>The first clipped offset, or the end of the box when all lines fit.</returns>
        private int FirstClippedLine(FlowBlockBox box, double bottom, int contentStart)
        {
            if (box.Kind == FlowBlockKind.Paragraph)
            {
                for (var index = 0; index < box.LineCount; index++)
                {
                    if (lines.TryGetValue(box.FirstLine + index, out var line) && line.Bottom > bottom && line.Start > contentStart)
                    {
                        return line.Start;
                    }
                }
            }
            else
            {
                foreach (var child in box.Children)
                {
                    var start = FirstClippedLine(child, bottom, contentStart);
                    if (start < child.TextEnd)
                    {
                        return start;
                    }
                }
            }

            return box.TextEnd;
        }

        /// <summary>Collects the lines of the content of a floater.</summary>
        /// <param name="floater">The box of the floater.</param>
        /// <returns>The top, bottom and text range of every line, as groups of four.</returns>
        private double[] GetFloaterLines(FlowBlockBox floater)
        {
            var inner = new List<double>();
            AddLines(floater, inner);
            return inner.ToArray();
        }

        /// <summary>Creates the obstacle of a floater or figure.</summary>
        /// <param name="box">The box of the floater, of a piece of a floater, or of a figure.</param>
        /// <param name="bounds">The margin box.</param>
        /// <returns>The obstacle.</returns>
        private FlowObstacle CreateObstacle(FlowBlockBox box, Rect bounds) => box.Kind != FlowBlockKind.Floater
            ? new(bounds.Y, bounds.Bottom, null, box.TextStart, box.TextEnd)
            : new(bounds.Y, bounds.Bottom, GetFloaterLines(box), box.TextStart, box.TextEnd)
            {
                Floater = box.FloaterOrdinal,
                Block = _block,
                Content = box.FloaterContent,
                EdgeBottom = box.Margin.Bottom + box.Border.Bottom + box.Padding.Bottom,
                Dy = box.PieceDy,
            };

        /// <summary>Records the vertical ranges of the floaters and figures anchored in a paragraph.</summary>
        /// <param name="box">The paragraph box.</param>
        private void AddObstacles(FlowBlockBox box)
        {
            var piece = -1;
            foreach (var child in box.Children)
            {
                if (child.Kind is FlowBlockKind.Floater or FlowBlockKind.Figure)
                {
                    if (piece >= 0 && !child.IsContinuation)
                    {
                        LinkPieces(piece);
                        piece = -1;
                    }

                    var bounds = child.MarginBounds;
                    piece = piece < 0 && child.FloaterOrdinal >= 0 ? obstacles.Count : piece;
                    obstacles.Add(CreateObstacle(child, bounds));
                    AddFigure(child, box);
                }
            }

            if (piece >= 0)
            {
                LinkPieces(piece);
            }
        }

        /// <summary>Gives the pieces of one floater, which are the last obstacles from an index on, the lines of the floater as if it were laid out in one piece.</summary>
        /// <param name="first">The index of the obstacle of the first piece.</param>
        private void LinkPieces(int first)
        {
            if (first + 1 >= obstacles.Count)
            {
                return;
            }

            var last = obstacles[^1];
            var total = 0;
            for (var index = first; index < obstacles.Count; index++)
            {
                total += obstacles[index].Lines!.Length;
            }

            var tall = new double[total];
            var offset = 0;
            for (var index = first; index < obstacles.Count; index++)
            {
                var piece = obstacles[index];
                var lines = piece.Lines!;
                for (var line = 0; line < lines.Length; line += FlowObstacle.LineStride)
                {
                    tall[offset + line] = lines[line] - piece.Dy;
                    tall[offset + line + 1] = lines[line + 1] - piece.Dy;
                    tall[offset + line + FlowObstacle.LineStartOffset] = lines[line + FlowObstacle.LineStartOffset];
                    tall[offset + line + FlowObstacle.LineEndOffset] = lines[line + FlowObstacle.LineEndOffset];
                }

                obstacles[index] = piece with
                {
                    Tall = tall,
                    TallStart = offset,
                    NextTop = index + 1 < obstacles.Count ? obstacles[index + 1].Top : double.PositiveInfinity,
                    RunBottom = last.Bottom - last.Dy + piece.Dy,
                };
                offset += lines.Length;
            }
        }
    }
}
