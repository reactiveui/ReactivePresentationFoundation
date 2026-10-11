// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditTables.cs.
namespace System.Windows.Documents;

/// <content>Finds the borders between the columns of laid out tables and sets the widths of columns after a drag.</content>
internal static partial class TextRangeEditTables
{
    /// <summary>The distance in pixels from the edge of a cell inside which the pointer grabs the border of its column.</summary>
    private const double BorderSensitivity = 1.0;

    /// <summary>The share of a width that is half of it.</summary>
    private const double Half = 0.5;

    /// <summary>Finds the border between two columns of a table at a point of a laid out document.</summary>
    /// <param name="root">The box of the document.</param>
    /// <param name="point">The point in document coordinates.</param>
    /// <param name="hit">Receives the border.</param>
    /// <returns>Whether the point is on the border between two columns, or on the right border of the last column.</returns>
    internal static bool TableBorderHitTest(FlowBlockBox root, Point point, out TableBorderHit hit)
    {
        hit = default;
        var table = FindInnermostTable(root, point);
        if (table?.Columns is not { } columns || table.Source is not Table element)
        {
            return false;
        }

        var cell = FindCell(table, point, out var isLast);
        if (cell?.Span is not { } span || !TryFindBorder(cell, span, isLast, columns, point.X, out var index, out var edge))
        {
            return false;
        }

        hit = new(element, columns, index, new(edge, table.Bounds.Top, 1, table.Bounds.Height));
        return true;
    }

    /// <summary>Gives every column of a table a fixed width, and adds the columns that the table lacks, which are the columns of cells beyond the ones that have a column element.</summary>
    /// <param name="table">The table.</param>
    /// <param name="widths">The width of each column of the grid of the table.</param>
    internal static void EnsureTableColumnsAreFixedSize(Table table, double[] widths)
    {
        while (table.Columns.Count < widths.Length)
        {
            table.Columns.Add(new());
        }

        for (var index = 0; index < widths.Length; index++)
        {
            table.Columns[index].Width = new(widths[index]);
        }
    }

    /// <summary>Finds the table at a point that has no table inside a cell at the point: the table whose columns the pointer works on.</summary>
    /// <param name="box">The box to search in.</param>
    /// <param name="point">The point in document coordinates.</param>
    /// <returns>The box of the table, or null.</returns>
    private static FlowBlockBox? FindInnermostTable(FlowBlockBox box, Point point)
    {
        var children = box.Children;
        for (var index = 0; index < children.Count; index++)
        {
            if (FindInChild(children[index], point) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the table in a child box, which is the child itself when no table inside a cell of it holds the point.</summary>
    /// <param name="child">The child box.</param>
    /// <param name="point">The point in document coordinates.</param>
    /// <returns>The box of the table, or null.</returns>
    private static FlowBlockBox? FindInChild(FlowBlockBox child, Point point) => child.Kind switch
    {
        FlowBlockKind.Table => ContainsWithReach(child.Bounds, point) ? FindInnermostTable(child, point) ?? child : null,
        FlowBlockKind.Paragraph or FlowBlockKind.UIContainer or FlowBlockKind.Column => null,
        FlowBlockKind.Cell => ContainsClosed(child.Bounds, point) ? FindInnermostTable(child, point) : null,
        _ => point.Y >= child.Bounds.Top && point.Y <= child.Bounds.Bottom ? FindInnermostTable(child, point) : null,
    };

    /// <summary>Checks whether a point is in a rectangle or at most the sensitivity beyond its left and right edges.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point is in the rectangle.</returns>
    private static bool ContainsWithReach(Rect bounds, Point point) =>
        point.Y >= bounds.Top && point.Y <= bounds.Bottom && point.X >= bounds.Left - BorderSensitivity && point.X <= bounds.Right + BorderSensitivity;

    /// <summary>Checks whether a point is in a rectangle, edges included.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point is in the rectangle.</returns>
    private static bool ContainsClosed(Rect bounds, Point point) =>
        point.X >= bounds.Left && point.X <= bounds.Right && point.Y >= bounds.Top && point.Y <= bounds.Bottom;

    /// <summary>Finds the cell of a table that holds a point, or the cell that is closest to it.</summary>
    /// <param name="table">The box of the table.</param>
    /// <param name="point">The point in document coordinates.</param>
    /// <param name="isLast">Receives whether the cell is the last of its row.</param>
    /// <returns>The box of the cell, or null when the table has no cells.</returns>
    private static FlowBlockBox? FindCell(FlowBlockBox table, Point point, out bool isLast)
    {
        var match = new CellMatch(null, double.PositiveInfinity, false);
        var groups = table.Children;
        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            var group = groups[groupIndex];
            if (group.Kind != FlowBlockKind.RowGroup)
            {
                continue;
            }

            for (var rowIndex = 0; rowIndex < group.Children.Count; rowIndex++)
            {
                ScanRow(group.Children[rowIndex], point, ref match);
            }
        }

        isLast = match.IsLast;
        return match.Box;
    }

    /// <summary>Looks for the cell of a row that is closest to a point; a cell that spans rows is a cell of the row where it starts.</summary>
    /// <param name="row">The box of the row.</param>
    /// <param name="point">The point in document coordinates.</param>
    /// <param name="match">The closest cell so far.</param>
    private static void ScanRow(FlowBlockBox row, Point point, ref CellMatch match)
    {
        var rowReaches = point.Y >= row.Bounds.Top && point.Y <= row.Bounds.Bottom;
        var cells = row.Children;
        for (var index = 0; index < cells.Count; index++)
        {
            var cell = cells[index];
            if (!rowReaches && cell.Span is not { RowSpan: > 1 })
            {
                continue;
            }

            var distance = Distance(cell.Bounds, point);
            if (distance < match.Distance)
            {
                match = new(cell, distance, index == cells.Count - 1);
            }
        }
    }

    /// <summary>Gets the sum of the horizontal and the vertical distance of a point from a rectangle.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>The distance, which is zero for a point in the rectangle.</returns>
    private static double Distance(Rect bounds, Point point) =>
        Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), 0) + Math.Max(Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom), 0);

    /// <summary>Finds which border of a cell a point is on.</summary>
    /// <param name="cell">The box of the cell.</param>
    /// <param name="span">The place of the cell in its table.</param>
    /// <param name="isLast">Whether the cell is the last of its row.</param>
    /// <param name="columns">The columns of the table.</param>
    /// <param name="x">The horizontal position of the point.</param>
    /// <param name="index">Receives the index of the column on the leading side of the border.</param>
    /// <param name="edge">Receives the left edge of the one pixel wide mark of the border.</param>
    /// <returns>Whether the point is on a border.</returns>
    private static bool TryFindBorder(FlowBlockBox cell, FlowTableSpan span, bool isLast, FlowTableColumnInfo columns, double x, out int index, out double edge)
    {
        index = -1;
        edge = 0;
        var bounds = cell.Bounds;
        var rightToLeft = columns.RightToLeft;

        // The edge on the side of the first column, which has no border to drag when the cell is in the first column.
        if (span.Column != 0 && (rightToLeft ? x > bounds.Right - BorderSensitivity : x < bounds.Left + BorderSensitivity))
        {
            index = span.Column - 1;
            edge = rightToLeft ? bounds.Right : bounds.Left;
        }

        // The edge on the side of the last column, which the last cell of a row only has within the sensitivity beyond it.
        if (IsOnEndEdge(bounds, x, rightToLeft, isLast))
        {
            index = span.Column + span.ColumnSpan - 1;
            edge = rightToLeft ? bounds.Left : bounds.Right;
        }

        return index >= 0 && index < columns.Widths.Length;
    }

    /// <summary>Checks whether a point is on the edge of a cell that is on the side of the last column of its table.</summary>
    /// <param name="bounds">The box of the cell.</param>
    /// <param name="x">The horizontal position of the point.</param>
    /// <param name="rightToLeft">Whether the first column is at the right.</param>
    /// <param name="isLast">Whether the cell is the last of its row.</param>
    /// <returns>Whether the point is on the edge.</returns>
    private static bool IsOnEndEdge(Rect bounds, double x, bool rightToLeft, bool isLast)
    {
        var inside = rightToLeft ? x < bounds.Left + BorderSensitivity : x > bounds.Right - BorderSensitivity;
        var outside = rightToLeft ? x > bounds.Left - BorderSensitivity : x < bounds.Right + BorderSensitivity;
        return inside && (!isLast || outside);
    }

    /// <summary>A border between two columns of a laid out table, found by the pointer.</summary>
    /// <param name="Table">The table.</param>
    /// <param name="Columns">The laid out columns of the table.</param>
    /// <param name="ColumnIndex">The index of the column on the leading side of the border.</param>
    /// <param name="Mark">The one pixel wide mark of the border, as tall as the table, in document coordinates.</param>
    internal readonly record struct TableBorderHit(Table Table, FlowTableColumnInfo Columns, int ColumnIndex, Rect Mark)
    {
        /// <summary>Gets the center of the mark, which is where the border is.</summary>
        internal double Center => Mark.X + (Mark.Width * Half);

        /// <summary>Gets how far the border may move to the left: the space of the column that shrinks.</summary>
        internal double LeftLimit => Columns.RightToLeft ? RightColumnLimit : LeftColumnLimit;

        /// <summary>Gets how far the border may move to the right: the space of the column that shrinks, or the free space for the last column.</summary>
        internal double RightLimit => Columns.RightToLeft ? LeftColumnLimit : RightColumnLimit;

        /// <summary>Gets the width of the column of the border, which is the most it can shrink.</summary>
        private double LeftColumnLimit => Columns.Widths[ColumnIndex];

        /// <summary>Gets the width of the column after the border, or the free width of the table for the last column.</summary>
        private double RightColumnLimit => ColumnIndex < Columns.Widths.Length - 1 ? Columns.Widths[ColumnIndex + 1] : Columns.FreeWidth;

        /// <summary>Gets the position that a pointer position is moved to: the border may not leave the columns it separates.</summary>
        /// <param name="x">The horizontal position of the pointer in document coordinates.</param>
        /// <returns>The position of the border for the pointer.</returns>
        internal double ClampX(double x) => Math.Min(Math.Max(x, Mark.Left - LeftLimit), Mark.Right + RightLimit);

        /// <summary>Gets the change of the width of the column of the border for a pointer position, which the next column takes back.</summary>
        /// <param name="x">The horizontal position of the pointer in document coordinates.</param>
        /// <returns>The change in pixels, which is negative when the column shrinks.</returns>
        internal double GetDelta(double x)
        {
            var distance = Math.Min(Math.Max(x - Center, -LeftLimit), RightLimit);
            return Columns.RightToLeft ? -distance : distance;
        }
    }

    /// <summary>The cell of a table that is closest to a point.</summary>
    /// <param name="Box">The box of the cell.</param>
    /// <param name="Distance">The distance of the cell from the point.</param>
    /// <param name="IsLast">Whether the cell is the last of its row.</param>
    private readonly record struct CellMatch(FlowBlockBox? Box, double Distance, bool IsLast);
}
