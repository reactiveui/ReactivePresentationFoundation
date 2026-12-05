// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FigureParagraph.cs.
namespace System.Windows.Documents;

/// <summary>Finds where the figures of a paginated document sit vertically, and which column they move to when they do not fit.</summary>
internal static class FlowFigurePlacement
{
    /// <summary>The tolerance for coordinates that were computed from shares.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The divisor that centers a figure in its reference.</summary>
    private const double Halves = 2;

    /// <summary>Computes the positions of the figures that sit below their anchor line after one pass of the layout.</summary>
    /// <param name="figures">The figures with the place the layout gave them.</param>
    /// <param name="slabs">The columns the document was cut into.</param>
    /// <param name="page">The page the columns sit on.</param>
    /// <returns>The positions, or null when every figure stays at its anchor line.</returns>
    internal static FlowFigureHints? ComputeHints(List<FlowFigureInfo> figures, List<FlowSlab> slabs, in FlowPageContext page)
    {
        FlowFigureHints? hints = null;
        for (var index = 0; index < figures.Count; index++)
        {
            var figure = figures[index];
            var band = FindBand(slabs, figure.AnchorTop);
            if (band < 0)
            {
                continue;
            }

            var top = GetTop(figure, slabs, band, page);
            if (top <= figure.AnchorTop + Tolerance)
            {
                continue;
            }

            hints ??= new();
            hints.Set(figure.AnchorOffset, top);
        }

        return hints;
    }

    /// <summary>Gets the top of a figure that is aligned in the reference of its vertical anchor: the page or the content area of the column.</summary>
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
    /// <param name="band">The column that holds the anchor of the figure.</param>
    /// <param name="page">The page.</param>
    /// <returns>The top of the margin box of the figure, never above its anchor line.</returns>
    private static double GetTop(in FlowFigureInfo figure, List<FlowSlab> slabs, int band, in FlowPageContext page)
    {
        var bandTop = slabs[band].Top;
        var top = Math.Max(figure.AnchorTop, GetAlignedTop(figure, bandTop, page));
        var fits = top + figure.Height <= GetLimit(figure.VerticalAnchor, bandTop, page) + Tolerance;
        if (fits || !figure.CanDelay || figure.Height > page.ContentHeight + Tolerance)
        {
            return top;
        }

        var next = band + 1 < slabs.Count ? slabs[band + 1].Top : Math.Min(slabs[band].Bottom, bandTop + page.ContentHeight);
        return Math.Max(figure.AnchorTop, GetAlignedTop(figure, next, page));
    }

    /// <summary>Finds the column that holds a coordinate.</summary>
    /// <param name="slabs">The columns.</param>
    /// <param name="y">The coordinate.</param>
    /// <returns>The index of the column, or -1.</returns>
    private static int FindBand(List<FlowSlab> slabs, double y)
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
}
