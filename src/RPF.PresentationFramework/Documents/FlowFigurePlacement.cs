// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FigureParagraph.cs.
namespace System.Windows.Documents;

/// <summary>Finds where the figures of a paginated document sit vertically, and which column they move to when they do not fit.</summary>
internal static partial class FlowFigurePlacement
{
    /// <summary>The tolerance for coordinates that were computed from shares.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The narrowest room beside the part of a figure in a later column that text flows into; with less the text would move below the figure.</summary>
    private const double MinimumRoom = 20;

    /// <summary>The divisor that centers a figure in its reference.</summary>
    private const double Halves = 2;

    /// <summary>Computes what the next layout has to know about the figures: their tops, their columns, and the parts that reach into other columns.</summary>
    /// <param name="figures">The figures with the place the layout gave them.</param>
    /// <param name="slabs">The columns the document was cut into.</param>
    /// <param name="page">The page the columns sit on.</param>
    /// <param name="current">The hints the layout was made with, or null; an anchor line that started a column keeps doing so while it is the first line of its column.</param>
    /// <returns>The hints; they hold nothing when every figure stays at its anchor line in the first column.</returns>
    internal static FlowFigureHints ComputeHints(List<FlowFigureInfo> figures, List<FlowSlab> slabs, in FlowPageContext page, FlowFigureHints? current = null)
    {
        var hints = new FlowFigureHints();
        var columns = GetColumns(slabs, page.Columns);
        for (var index = 0; index < figures.Count; index++)
        {
            var figure = figures[index];
            var anchorBand = FindBand(slabs, figure.AnchorTop);
            if (anchorBand < 0)
            {
                continue;
            }

            var top = GetTop(figure, slabs, columns, anchorBand, page, out var band);
            var column = GetColumn(slabs, columns, band, page.Columns);
            var moved = top > figure.AnchorTop + Tolerance;
            if (moved || column != 0)
            {
                hints.Set(figure.AnchorOffset, moved ? top : double.NaN, column);
            }

            if (StartsColumn(figure, slabs, anchorBand, page, current))
            {
                hints.AddColumnStart(figure.AnchorOffset);
            }

            AddGhosts(hints, figure, slabs, columns, band, top, page);
        }

        return hints;
    }

    /// <summary>Gets the top of the margin box of a figure that is aligned in the reference of its vertical anchor: the page or the content area of the column.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="bandTop">The top of the column that holds the figure.</param>
    /// <param name="page">The page the column sits on.</param>
    /// <returns>The top of the margin box of the figure, which may lie above the column when the figure is higher than the reference.</returns>
    internal static double GetAlignedTop(in FlowFigureInfo figure, double bandTop, in FlowPageContext page)
    {
        var reference = GetReferenceTop(figure.VerticalAnchor, bandTop, page);
        var space = GetReferenceHeight(figure.VerticalAnchor, page) - figure.Height;
        var shift = figure.VerticalAnchor switch
        {
            FigureVerticalAnchor.PageCenter or FigureVerticalAnchor.ContentCenter => space / Halves,
            FigureVerticalAnchor.PageBottom or FigureVerticalAnchor.ContentBottom => space,
            _ => 0,
        };
        return Math.Max(bandTop, reference + shift);
    }

    /// <summary>Gets the bottom of the area a figure has to fit to stay in the column it is anchored in.</summary>
    /// <param name="anchor">The vertical anchor.</param>
    /// <param name="bandTop">The top of the column.</param>
    /// <param name="page">The page the column sits on.</param>
    /// <returns>The bottom of the page or of the content area.</returns>
    internal static double GetLimit(FigureVerticalAnchor anchor, double bandTop, in FlowPageContext page) =>
        GetReferenceTop(anchor, bandTop, page) + GetReferenceHeight(anchor, page);

    /// <summary>Finds the column that holds a coordinate.</summary>
    /// <param name="slabs">The columns.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>The index of the column, or -1.</returns>
    internal static int FindBand(List<FlowSlab> slabs, double y)
    {
        for (var index = 0; index < slabs.Count; index++)
        {
            if (y >= slabs[index].Top - Tolerance && y < slabs[index].Bottom - Tolerance)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Checks whether the anchor line of a figure starts its column because the figure leaves no room beside it.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="slabs">The columns.</param>
    /// <param name="anchorBand">The column that holds the anchor line.</param>
    /// <param name="page">The page.</param>
    /// <param name="current">The hints the layout was made with, or null.</param>
    /// <returns>Whether the anchor line is the first line of its column and the figure has less than the room that text needs beside it.</returns>
    private static bool StartsColumn(in FlowFigureInfo figure, List<FlowSlab> slabs, int anchorBand, in FlowPageContext page, FlowFigureHints? current) =>
        anchorBand > 0
        && Math.Abs(figure.AnchorTop - slabs[anchorBand].Top) <= Tolerance
        && (current?.HasColumnStart(figure.AnchorOffset) == true
            || GetRoomBeside(figure.Area.Wrap, figure.Area.Left, figure.Area.Right, page.ColumnWidth) < MinimumRoom);

    /// <summary>Checks whether a vertical anchor refers to the page and not to the content area.</summary>
    /// <param name="anchor">The vertical anchor.</param>
    /// <returns>Whether the anchor is a page anchor.</returns>
    private static bool IsPageAnchor(FigureVerticalAnchor anchor) => anchor is FigureVerticalAnchor.PageTop or FigureVerticalAnchor.PageCenter or FigureVerticalAnchor.PageBottom;

    /// <summary>Gets the top of the reference of a vertical anchor.</summary>
    /// <param name="anchor">The vertical anchor.</param>
    /// <param name="bandTop">The top of the column.</param>
    /// <param name="page">The page the column sits on.</param>
    /// <returns>The top of the page or of the content area.</returns>
    private static double GetReferenceTop(FigureVerticalAnchor anchor, double bandTop, in FlowPageContext page) => IsPageAnchor(anchor) ? bandTop - page.Margin.Top : bandTop;

    /// <summary>Gets the height of the reference of a vertical anchor.</summary>
    /// <param name="anchor">The vertical anchor.</param>
    /// <param name="page">The page.</param>
    /// <returns>The height of the page or of the content area.</returns>
    private static double GetReferenceHeight(FigureVerticalAnchor anchor, in FlowPageContext page) => IsPageAnchor(anchor) ? page.PageHeight : page.ContentHeight;

    /// <summary>Gets the top of a figure: aligned in its column, or in the next column when it does not fit and may be delayed.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="slabs">The columns.</param>
    /// <param name="columns">The index in its page of each column.</param>
    /// <param name="anchorBand">The column that holds the anchor of the figure.</param>
    /// <param name="page">The page.</param>
    /// <param name="band">Receives the index of the column that holds the figure, which is one past the last column when the figure starts a column of its own.</param>
    /// <returns>The top of the margin box of the figure, never above its anchor line.</returns>
    private static double GetTop(in FlowFigureInfo figure, List<FlowSlab> slabs, int[] columns, int anchorBand, in FlowPageContext page, out int band)
    {
        band = anchorBand;
        var bandTop = slabs[anchorBand].Top;
        var top = Math.Max(figure.AnchorTop, GetAlignedTop(figure, bandTop, page));
        top = Math.Max(top, GetReachOfEarlierColumns(figure, slabs, columns, anchorBand, bandTop, page));
        var fits = top + figure.Height <= GetLimit(figure.VerticalAnchor, bandTop, page) + Tolerance;
        if (fits || !figure.CanDelay || figure.Height > page.ContentHeight + Tolerance)
        {
            return top;
        }

        band = anchorBand + 1;
        var next = band < slabs.Count ? slabs[band].Top : Math.Min(slabs[anchorBand].Bottom, bandTop + page.ContentHeight);
        top = Math.Max(figure.AnchorTop, GetAlignedTop(figure, next, page));
        return Math.Max(top, GetReachOfEarlierColumns(figure, slabs, columns, band, next, page));
    }
}
