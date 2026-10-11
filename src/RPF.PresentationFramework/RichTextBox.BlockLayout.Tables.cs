// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out tables.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the columns, rows and cells of tables.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The share of the cell spacing that sits on each side of a row.</summary>
        private const double HalfSpacingShare = 0.5;

        /// <summary>Gets the height the last row of a spanning cell needs so that the rows of the span hold the cell.</summary>
        /// <param name="cell">The cell.</param>
        /// <param name="cellBox">The box of the cell, as tall as its content needs.</param>
        /// <param name="rowHeights">The heights of the rows before the last row of the span.</param>
        /// <param name="spacing">The space between rows.</param>
        /// <param name="lastRowHeight">The height of the last row without the cell.</param>
        /// <returns>The height of the last row.</returns>
        private static double SpanShortfall(FlowGridCell cell, FlowBlockBox cellBox, double[] rowHeights, double spacing, double lastRowHeight)
        {
            var available = lastRowHeight + (spacing * (cell.RowSpan - 1));
            for (var row = cell.Row; row < cell.Row + cell.RowSpan - 1; row++)
            {
                available += rowHeights[row];
            }

            return lastRowHeight + Math.Max(0, cellBox.Bounds.Height - available);
        }

        /// <summary>Gives a cell the height of all rows it spans.</summary>
        /// <param name="cellBox">The box of the cell.</param>
        /// <param name="cell">The cell on the grid.</param>
        /// <param name="state">The rows of the table.</param>
        private static void FinishCellBox(FlowBlockBox cellBox, FlowGridCell cell, TableState state)
        {
            var last = cell.Row + cell.RowSpan - 1;
            var height = state.RowTops[last] + state.RowHeights[last] - state.RowTops[cell.Row];
            cellBox.Bounds = new(cellBox.Bounds.X, cellBox.Bounds.Y, cellBox.Bounds.Width, height);
        }

        /// <summary>Adds the boxes of the columns of a table that have a background.</summary>
        /// <param name="table">The table.</param>
        /// <param name="box">The box of the table.</param>
        /// <param name="state">The rows of the table.</param>
        private static void AddColumnBoxes(Table table, FlowBlockBox box, TableState state)
        {
            var geometry = state.Geometry;
            var half = geometry.Spacing * HalfSpacingShare;
            var contentTop = geometry.Top + state.TopInset;
            for (var column = 0; column < table.Columns.Count && column < geometry.Widths.Length; column++)
            {
                if (table.Columns[column].Background is not { } background)
                {
                    continue;
                }

                var columnBox = new FlowBlockBox(FlowBlockKind.Column, table.Columns[column]) { Background = background };
                columnBox.Bounds = new(geometry.GetColumnX(column, 1) - half, contentTop, geometry.Widths[column] + geometry.Spacing, geometry.Height);
                box.Children.Add(columnBox);
            }
        }

        /// <summary>Adds the boxes of the row groups, rows and cells of a table to its box.</summary>
        /// <param name="box">The box of the table.</param>
        /// <param name="state">The rows of the table.</param>
        private static void AddRowBoxes(FlowBlockBox box, TableState state)
        {
            var geometry = state.Geometry;
            var half = geometry.Spacing * HalfSpacingShare;
            FlowBlockBox? groupBox = null;
            var groupIndex = -1;
            for (var row = 0; row < state.Grid.Rows.Count; row++)
            {
                var info = state.Grid.Rows[row];
                if (info.GroupIndex != groupIndex)
                {
                    groupIndex = info.GroupIndex;
                    groupBox = new(FlowBlockKind.RowGroup, info.Group) { Background = info.Group.Background };
                    box.Children.Add(groupBox);
                }

                var rowBox = new FlowBlockBox(FlowBlockKind.Row, info.Element) { Background = info.Element.Background };
                rowBox.Bounds = new(geometry.RowsX, state.RowTops[row] - half, geometry.ContentWidth, state.RowHeights[row] + geometry.Spacing);
                for (var index = info.FirstCell; index < info.FirstCell + info.CellCount; index++)
                {
                    FinishCellBox(state.CellBoxes[index], state.Grid.Cells[index], state);
                    rowBox.Children.Add(state.CellBoxes[index]);
                }

                groupBox!.Bounds = groupBox.Children.Count == 0 ? rowBox.Bounds : Rect.Union(groupBox.Bounds, rowBox.Bounds);
                groupBox.Children.Add(rowBox);
            }
        }

        /// <summary>Lays out a table: column widths with the autofit algorithm of WPF, then the rows from top to bottom.</summary>
        /// <param name="table">The table.</param>
        /// <param name="parent">The box that receives the box of the table.</param>
        /// <param name="x">The left edge of the area of the table.</param>
        /// <param name="width">The width of the area of the table.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void LayoutTable(Table table, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            var box = CreateBox(table, FlowBlockKind.Table);
            var margin = box.Margin;
            var border = box.Border;
            var padding = box.Padding;
            pending = Math.Max(pending, margin.Top);
            y += TakePending(pending);
            pending = 0;
            FlushMarker(x, y);
            var grid = FlowTableGrid.Build(table);
            var spacing = Math.Max(table.CellSpacing, 0);
            var user = new GridLength[grid.ColumnCount];
            for (var index = 0; index < user.Length; index++)
            {
                user[index] = index < table.Columns.Count ? table.Columns[index].Width : GridLength.Auto;
            }

            var insets = new FlowTableInsets(spacing, margin.Left + margin.Right, border.Left + padding.Left, border.Right + padding.Right);
            var available = double.IsFinite(width) ? width : GetUnboundedWidth();
            var widths = FlowTableColumns.Calculate(user, available, in insets, out var offsets, out var tableWidth);
            var rightToLeft = IsRightToLeft(table);
            var tableLeft = rightToLeft && double.IsFinite(width) ? x + width - margin.Right - tableWidth : x + margin.Left;
            var geometry = new TableGeometry(tableLeft, y, tableWidth, spacing, rightToLeft, widths, offsets);
            var textStart = NextOffset();
            var state = new TableState(grid, geometry, border.Top + padding.Top);
            LayoutRows(state);
            y += geometry.Height + state.TopInset + padding.Bottom + border.Bottom;
            box.Bounds = new(geometry.Left, geometry.Top, tableWidth, y - geometry.Top);
            box.Columns = new(widths, Math.Max(0, available - insets.Margins - insets.Leading - insets.Trailing), spacing, rightToLeft);
            box.TextStart = textStart;
            box.TextEnd = NextOffset();
            pending = margin.Bottom;
            _extentWidth = Math.Max(_extentWidth, box.Bounds.Right);
            if (!_cancelled)
            {
                AddColumnBoxes(table, box, state);
                AddRowBoxes(box, state);
            }

            parent.Children.Add(box);
        }

        /// <summary>Lays out the rows of a table.</summary>
        /// <param name="state">The rows of the table, which receive their tops and heights.</param>
        private void LayoutRows(TableState state)
        {
            var geometry = state.Geometry;
            var rowTop = geometry.Top + state.TopInset + (geometry.Spacing * HalfSpacingShare);
            for (var row = 0; row < state.Grid.Rows.Count && !_cancelled; row++)
            {
                state.RowTops[row] = rowTop;
                state.RowHeights[row] = LayoutRow(state, row);
                rowTop += state.RowHeights[row] + geometry.Spacing;
            }

            state.RowTops[^1] = rowTop;
            geometry.Height = rowTop - geometry.Top - state.TopInset - (geometry.Spacing * HalfSpacingShare);
        }

        /// <summary>Lays out the cells that start in a row and measures the row.</summary>
        /// <param name="state">The rows of the table.</param>
        /// <param name="row">The index of the row.</param>
        /// <returns>The height of the row.</returns>
        private double LayoutRow(TableState state, int row)
        {
            var grid = state.Grid;
            var info = grid.Rows[row];
            var height = 0.0;
            for (var index = info.FirstCell; index < info.FirstCell + info.CellCount; index++)
            {
                var cell = grid.Cells[index];
                var cellBox = LayoutCell(cell, state.RowTops[row], state.Geometry);
                state.CellBoxes[index] = cellBox;
                if (cell.RowSpan == 1)
                {
                    height = Math.Max(height, cellBox.Bounds.Height);
                }
            }

            for (var index = 0; index < info.FirstCell; index++)
            {
                var cell = grid.Cells[index];
                if (cell.RowSpan > 1 && cell.Row + cell.RowSpan - 1 == row)
                {
                    height = Math.Max(height, SpanShortfall(cell, state.CellBoxes[index], state.RowHeights, state.Geometry.Spacing, height));
                }
            }

            return height;
        }

        /// <summary>Lays out the content of one cell at the top of its row.</summary>
        /// <param name="cell">The cell on the grid.</param>
        /// <param name="rowTop">The top of the first row of the cell.</param>
        /// <param name="geometry">The column geometry.</param>
        /// <returns>The box of the cell, as tall as its content needs.</returns>
        private FlowBlockBox LayoutCell(FlowGridCell cell, double rowTop, TableGeometry geometry)
        {
            var element = cell.Element;
            var box = CreateBox(element, FlowBlockKind.Cell);
            if (geometry.RightToLeft && !IsRightToLeft(element))
            {
                box.Border = FlowBlockMetrics.Mirror(box.Border);
                box.Padding = FlowBlockMetrics.Mirror(box.Padding);
            }

            box.Margin = default;
            var border = box.Border;
            var padding = box.Padding;
            var cellWidth = geometry.GetSpanWidth(cell.Column, cell.ColumnSpan);
            var cellX = geometry.GetColumnX(cell.Column, cell.ColumnSpan);
            var insetLeft = border.Left + padding.Left;
            var contentWidth = Math.Max(0, cellWidth - insetLeft - border.Right - padding.Right);
            var cellY = rowTop + border.Top + padding.Top;
            var cellPending = 0.0;
            box.TextStart = NextOffset();
            LayoutBlocks(element.Blocks, box, cellX + insetLeft, contentWidth, ref cellY, ref cellPending);
            cellY += cellPending + padding.Bottom + border.Bottom;
            box.TextEnd = NextOffset();
            box.Bounds = new(cellX, rowTop, cellWidth, cellY - rowTop);
            box.Span = new(cell.Row, cell.Column, cell.RowSpan, cell.ColumnSpan);
            _extentWidth = Math.Max(_extentWidth, cellX + cellWidth);
            return box;
        }

        /// <summary>Returns the offset in the text of the next segment that no block has taken yet.</summary>
        /// <returns>The UTF-16 offset.</returns>
        private int NextOffset()
        {
            if (_segmentIndex < _segments.Count)
            {
                return _segments[_segmentIndex].Start;
            }

            return _segments.Count == 0 ? 0 : _segments[^1].Start + _segments[^1].Text.Length;
        }

        /// <summary>Gets the width a table gets without a width limit: the page width of the document, or 500 pixels.</summary>
        /// <returns>The width.</returns>
        private double GetUnboundedWidth()
        {
            if (double.IsFinite(_document.PageWidth))
            {
                return _document.PageWidth;
            }

            return double.IsFinite(_document.MaxPageWidth) ? Math.Max(_document.MinPageWidth, _document.MaxPageWidth) : DefaultFormatWidth;
        }

        /// <summary>The rows of a table while they are laid out.</summary>
        private sealed class TableState
        {
            /// <summary>Initializes a new instance of the <see cref="TableState"/> class.</summary>
            /// <param name="grid">The cells on their grid.</param>
            /// <param name="geometry">The column geometry.</param>
            /// <param name="topInset">The border and padding above the first row.</param>
            internal TableState(FlowTableGrid grid, TableGeometry geometry, double topInset)
            {
                Grid = grid;
                Geometry = geometry;
                TopInset = topInset;
                RowTops = new double[grid.Rows.Count + 1];
                RowHeights = new double[grid.Rows.Count];
                CellBoxes = new FlowBlockBox[grid.Cells.Count];
            }

            /// <summary>Gets the cells on their grid.</summary>
            internal FlowTableGrid Grid { get; }

            /// <summary>Gets the column geometry.</summary>
            internal TableGeometry Geometry { get; }

            /// <summary>Gets the border and padding above the first row.</summary>
            internal double TopInset { get; }

            /// <summary>Gets the top of each row, and after them the bottom of the last row.</summary>
            internal double[] RowTops { get; }

            /// <summary>Gets the height of each row.</summary>
            internal double[] RowHeights { get; }

            /// <summary>Gets the box of each cell.</summary>
            internal FlowBlockBox[] CellBoxes { get; }
        }

        /// <summary>The columns of a table placed in the document.</summary>
        private sealed class TableGeometry
        {
            /// <summary>Initializes a new instance of the <see cref="TableGeometry"/> class.</summary>
            /// <param name="left">The left edge of the border box of the table.</param>
            /// <param name="top">The top of the border box of the table.</param>
            /// <param name="width">The width of the border box of the table.</param>
            /// <param name="spacing">The space between cells.</param>
            /// <param name="rightToLeft">Whether the first column is at the right.</param>
            /// <param name="widths">The column widths.</param>
            /// <param name="offsets">The offsets of the cells from the edge of the border box where the first column is.</param>
            internal TableGeometry(double left, double top, double width, double spacing, bool rightToLeft, double[] widths, double[] offsets)
            {
                Left = left;
                Top = top;
                Width = width;
                Spacing = spacing;
                RightToLeft = rightToLeft;
                Widths = widths;
                Offsets = offsets;
            }

            /// <summary>Gets the left edge of the border box of the table.</summary>
            internal double Left { get; }

            /// <summary>Gets the top of the border box of the table.</summary>
            internal double Top { get; }

            /// <summary>Gets the width of the border box of the table.</summary>
            internal double Width { get; }

            /// <summary>Gets the space between cells.</summary>
            internal double Spacing { get; }

            /// <summary>Gets a value indicating whether the first column is at the right.</summary>
            internal bool RightToLeft { get; }

            /// <summary>Gets the column widths.</summary>
            internal double[] Widths { get; }

            /// <summary>Gets the offsets of the cells.</summary>
            internal double[] Offsets { get; }

            /// <summary>Gets or sets the height of the rows with their spacing.</summary>
            internal double Height { get; set; }

            /// <summary>Gets the left edge of the area the rows cover.</summary>
            internal double RowsX
            {
                get
                {
                    if (Offsets.Length == 0)
                    {
                        return Left;
                    }

                    var start = Offsets[0] - (Spacing * HalfSpacingShare);
                    return Left + (RightToLeft ? Width - start - ContentWidth : start);
                }
            }

            /// <summary>Gets the width of the area the rows cover.</summary>
            internal double ContentWidth
            {
                get
                {
                    var total = 0.0;
                    foreach (var width in Widths)
                    {
                        total += width + Spacing;
                    }

                    return total;
                }
            }

            /// <summary>Gets the width of the columns a cell spans, with the spacing between them.</summary>
            /// <param name="column">The first column.</param>
            /// <param name="span">The number of columns.</param>
            /// <returns>The width.</returns>
            internal double GetSpanWidth(int column, int span)
            {
                var total = Spacing * (span - 1);
                for (var index = column; index < column + span; index++)
                {
                    total += Widths[index];
                }

                return total;
            }

            /// <summary>Gets the left edge of the cell that starts in a column.</summary>
            /// <param name="column">The first column of the cell.</param>
            /// <param name="span">The number of columns of the cell.</param>
            /// <returns>The left edge in document coordinates.</returns>
            internal double GetColumnX(int column, int span)
            {
                var offset = Offsets[column];
                return Left + (RightToLeft ? Width - offset - GetSpanWidth(column, span) : offset);
            }
        }
    }
}
