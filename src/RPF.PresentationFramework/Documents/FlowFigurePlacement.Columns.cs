// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FigureParagraph.cs.
namespace System.Windows.Documents;

/// <content>Finds what a figure that is wider than its column does to the other columns of its page: PTS keeps a figure as an obstacle of the whole page.</content>
internal static partial class FlowFigurePlacement
{
    /// <summary>Gets the index in its page of each column: a page holds as many columns as it has, and a forced page break ends a page early.</summary>
    /// <param name="slabs">The columns of the document.</param>
    /// <param name="count">The number of columns of a page.</param>
    /// <returns>The zero based index of each column in its page.</returns>
    internal static int[] GetColumns(List<FlowSlab> slabs, int count)
    {
        var result = new int[slabs.Count];
        var inPage = 0;
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = inPage;
            inPage++;
            if (inPage >= count || slabs[index].EndedBy == FlowBreakKind.Page)
            {
                inPage = 0;
            }
        }

        return result;
    }

    /// <summary>Gets the index in its page of a column, also for the column after the last one.</summary>
    /// <param name="slabs">The columns of the document.</param>
    /// <param name="columns">The index in its page of each column.</param>
    /// <param name="band">The index of the column, which may be one past the last.</param>
    /// <param name="count">The number of columns of a page.</param>
    /// <returns>The zero based index of the column in its page.</returns>
    private static int GetColumn(List<FlowSlab> slabs, int[] columns, int band, int count)
    {
        if (band < columns.Length)
        {
            return columns[band];
        }

        if (columns.Length == 0)
        {
            return 0;
        }

        var last = columns.Length - 1;
        return columns[last] + 1 >= count || slabs[last].EndedBy == FlowBreakKind.Page ? 0 : columns[last] + 1;
    }

    /// <summary>Checks whether a figure can be wider than its column: only the figures that are anchored to the page or the content area.</summary>
    /// <param name="anchor">The horizontal anchor.</param>
    /// <returns>Whether the anchor refers to more than the column.</returns>
    private static bool ReachesPastColumn(FigureHorizontalAnchor anchor) => FlowFigureMetrics.IsHorizontalPageAnchor(anchor) || FlowFigureMetrics.IsHorizontalContentAnchor(anchor);

    /// <summary>Gets the left edge of the margin box of a figure relative to the first column of its page.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="page">The page.</param>
    /// <returns>The left edge.</returns>
    private static double GetPageLeft(in FlowFigureInfo figure, in FlowPageContext page) => figure.Area.Left + (figure.Column * (page.ColumnWidth + page.Gap));

    /// <summary>Checks whether a figure covers part of a column of its page.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="column">The zero based index of the column in its page.</param>
    /// <param name="page">The page.</param>
    /// <returns>Whether the margin box of the figure shares more than the tolerance of width with the column.</returns>
    private static bool Covers(in FlowFigureInfo figure, int column, in FlowPageContext page)
    {
        var left = GetPageLeft(figure, page);
        var right = left + (figure.Area.Right - figure.Area.Left);
        var columnLeft = column * (page.ColumnWidth + page.Gap);
        return Math.Min(right, columnLeft + page.ColumnWidth) - Math.Max(left, columnLeft) > Tolerance;
    }

    /// <summary>Gets the lowest top that a figure may have so that it does not overlap the text of the earlier columns of its page that it reaches into.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="slabs">The columns.</param>
    /// <param name="columns">The index in its page of each column.</param>
    /// <param name="band">The index of the column that holds the figure, which may be one past the last.</param>
    /// <param name="bandTop">The top of that column.</param>
    /// <param name="page">The page.</param>
    /// <returns>The coordinate below which the figure has to start, or negative infinity when it reaches into no earlier column.</returns>
    private static double GetReachOfEarlierColumns(in FlowFigureInfo figure, List<FlowSlab> slabs, int[] columns, int band, double bandTop, in FlowPageContext page)
    {
        var reach = double.NegativeInfinity;
        var column = GetColumn(slabs, columns, band, page.Columns);
        if (!ReachesPastColumn(figure.HorizontalAnchor))
        {
            return reach;
        }

        for (var earlier = 0; earlier < column; earlier++)
        {
            var other = band - (column - earlier);
            if (other < 0 || other >= slabs.Count || columns[other] != earlier || !Covers(figure, earlier, page))
            {
                continue;
            }

            reach = Math.Max(reach, bandTop + slabs[other].Height);
        }

        return reach;
    }

    /// <summary>Gets the width that is left for text beside the part of a figure that lies in a column.</summary>
    /// <param name="wrap">The sides of the figure that text flows around.</param>
    /// <param name="left">The left edge of the figure relative to the left edge of the column.</param>
    /// <param name="right">The right edge of the figure relative to the left edge of the column.</param>
    /// <param name="columnWidth">The width of the column.</param>
    /// <returns>The width of the widest side that text may flow on, which is zero for no wrapping.</returns>
    private static double GetRoomBeside(WrapDirection wrap, double left, double right, double columnWidth)
    {
        var leftRoom = wrap is WrapDirection.Left or WrapDirection.Both ? Math.Max(0, left) : 0;
        var rightRoom = wrap is WrapDirection.Right or WrapDirection.Both ? Math.Max(0, columnWidth - right) : 0;
        return Math.Max(leftRoom, rightRoom);
    }

    /// <summary>Adds the parts of a figure that reach into the later columns of its page: the text of those columns has to leave the same room at the same height.</summary>
    /// <param name="hints">Receives the parts.</param>
    /// <param name="figure">The figure.</param>
    /// <param name="slabs">The columns.</param>
    /// <param name="columns">The index in its page of each column.</param>
    /// <param name="band">The index of the column that holds the figure.</param>
    /// <param name="top">The top of the margin box of the figure without its vertical offset.</param>
    /// <param name="page">The page.</param>
    private static void AddGhosts(FlowFigureHints hints, in FlowFigureInfo figure, List<FlowSlab> slabs, int[] columns, int band, double top, in FlowPageContext page)
    {
        if (band >= slabs.Count || !ReachesPastColumn(figure.HorizontalAnchor))
        {
            return;
        }

        var column = columns[band];
        var distance = top + figure.OffsetY - slabs[band].Top;
        var left = GetPageLeft(figure, page);
        var right = left + (figure.Area.Right - figure.Area.Left);
        for (var later = column + 1; later < page.Columns; later++)
        {
            var other = band + (later - column);
            if (other >= slabs.Count || columns[other] != later)
            {
                return;
            }

            var columnLeft = later * (page.ColumnWidth + page.Gap);
            if (!Covers(figure, later, page))
            {
                continue;
            }

            // A part with less than the room that text needs beside it keeps text away altogether: the text of the column starts below it.
            var wrap = GetRoomBeside(figure.Area.Wrap, left - columnLeft, right - columnLeft, page.ColumnWidth) < MinimumRoom ? WrapDirection.None : figure.Area.Wrap;
            var ghostTop = slabs[other].Top + distance;
            hints.AddGhost(new(ghostTop, ghostTop + figure.Height, left - columnLeft, right - columnLeft, wrap, figure.Area.Side, true, slabs[other].Top));
        }
    }
}
