// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Describes the laid out document to the paginator.</content>
public partial class RichTextBox
{
    /// <summary>Gets or sets the page the document is laid out for, which decides what the lengths and anchors of figures refer to; null lays the document out in one column.</summary>
    internal FlowPageContext? PageContext { get; set; }

    /// <summary>Describes the laid out document as the units that a page break may separate.</summary>
    /// <param name="width">The width the document is laid out at.</param>
    /// <returns>The units, the ranges a break must not fall into and the height of the document.</returns>
    internal FlowPaginationModel BuildPaginationModel(double width)
    {
        var layout = BuildLayout(width);
        var lines = new Dictionary<int, PaginationLine>();
        var embedded = false;
        foreach (var glyph in layout.Glyphs)
        {
            AddToLine(lines, glyph);
            embedded |= glyph.Element is InlineUIContainer { Child: not null and not FlowMeasureProxy };
        }

        var units = new List<FlowPaginationUnit>();
        var obstacles = new List<FlowObstacle>();
        var figures = new List<FlowFigureInfo>();
        int[]? blockStarts = null;
        if (layout.Root is { } root)
        {
            blockStarts = new PaginationCollector(lines, units, obstacles, figures).CollectDocument(root);
        }

        return new(units, obstacles, layout.Height, figures) { HasEmbeddedElements = embedded, BlockUnitStarts = blockStarts };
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

    /// <summary>The vertical extent and the text of one visual line.</summary>
    /// <param name="Top">The top of the line.</param>
    /// <param name="Bottom">The bottom of the line.</param>
    /// <param name="Start">The first UTF-16 offset of the line.</param>
    /// <param name="End">The UTF-16 offset after the line.</param>
    private readonly record struct PaginationLine(double Top, double Bottom, int Start, int End);

    /// <summary>Walks the box tree of a laid out document and records the units that pagination moves.</summary>
    /// <param name="lines">The extents of the visual lines by identity.</param>
    /// <param name="units">Receives the units in vertical order.</param>
    /// <param name="obstacles">Receives the vertical ranges of floaters and figures, as pairs of top and bottom.</param>
    /// <param name="figures">Receives the figures with the place the layout gave them.</param>
    private sealed class PaginationCollector(Dictionary<int, PaginationLine> lines, List<FlowPaginationUnit> units, List<FlowObstacle> obstacles, List<FlowFigureInfo> figures)
    {
        /// <summary>The break that the next unit starts with.</summary>
        private FlowBreakKind _pending;

        /// <summary>The index of the top level block that is being recorded.</summary>
        private int _block;

        /// <summary>Records the units of the boxes of the top level blocks of the document, and where the units of each block start.</summary>
        /// <param name="root">The box of the document.</param>
        /// <returns>The index of the first unit of each top level block followed by the number of units.</returns>
        internal int[] CollectDocument(FlowBlockBox root)
        {
            var starts = new int[root.Children.Count + 1];
            for (var index = 0; index < root.Children.Count; index++)
            {
                starts[index] = units.Count;
                _block = index;
                Collect(root.Children[index]);
            }

            starts[root.Children.Count] = units.Count;
            return starts;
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
            var unit = new FlowPaginationUnit(box.Bounds.Y, box.Bounds.Bottom, textStart, textEnd) { BlockFirst = units.Count, BreakBefore = TakeBreak() };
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
            var first = units.Count;
            var count = Math.Max(1, box.LineCount);
            for (var line = 0; line < count; line++)
            {
                units.Add(CreateLineUnit(box, line, count, first));
            }

            AddObstacles(box);
        }

        /// <summary>Creates the unit of one line of a paragraph.</summary>
        /// <param name="box">The paragraph box.</param>
        /// <param name="line">The index of the line in the paragraph.</param>
        /// <param name="count">The number of lines of the paragraph.</param>
        /// <param name="first">The index of the unit of the first line.</param>
        /// <returns>The unit.</returns>
        private FlowPaginationUnit CreateLineUnit(FlowBlockBox box, int line, int count, int first)
        {
            var extent = lines.TryGetValue(box.FirstLine + line, out var found) ? found : new(box.Bounds.Y, box.Bounds.Bottom, box.TextStart, box.TextEnd);
            var top = line == 0 ? box.Bounds.Y : extent.Top;
            var bottom = line == count - 1 ? box.Bounds.Bottom : extent.Bottom;
            var unit = new FlowPaginationUnit(top, bottom, extent.Start, extent.End)
            {
                BlockFirst = first,
                BlockCount = count,
                BreakBefore = line == 0 ? TakeBreak() : FlowBreakKind.None,
            };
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
        private void AddFigure(FlowBlockBox box)
        {
            if (box.Kind != FlowBlockKind.Figure || box.Source is not Figure figure)
            {
                return;
            }

            figures.Add(new(box.AnchorOffset, box.AnchorTop, box.AnchorArea, figure.CanDelayPlacement, figure.VerticalAnchor, figure.HorizontalAnchor, figure.VerticalOffset, box.AnchorColumn));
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
                    AddFigure(child);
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
