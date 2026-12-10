// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FigureHelper.cs.
namespace System.Windows.Documents;

/// <summary>Resolves the lengths and anchors of figures against the page they sit on.</summary>
internal static class FlowFigureMetrics
{
    /// <summary>The number of anchors of one reference: left, center and right, or top, center and bottom.</summary>
    private const int AnchorsPerReference = 3;

    /// <summary>The alignment value of the center anchors.</summary>
    private const int CenterAnchor = 1;

    /// <summary>The difference below which a number of columns counts as a whole number.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>Checks whether a horizontal anchor is relative to the page.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>Whether the anchor is a page anchor.</returns>
    internal static bool IsHorizontalPageAnchor(FigureHorizontalAnchor anchor) => anchor is FigureHorizontalAnchor.PageLeft or FigureHorizontalAnchor.PageCenter or FigureHorizontalAnchor.PageRight;

    /// <summary>Checks whether a horizontal anchor is relative to the content area.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>Whether the anchor is a content anchor.</returns>
    internal static bool IsHorizontalContentAnchor(FigureHorizontalAnchor anchor) =>
        anchor is FigureHorizontalAnchor.ContentLeft or FigureHorizontalAnchor.ContentCenter or FigureHorizontalAnchor.ContentRight;

    /// <summary>Gets how a horizontal anchor aligns the figure inside its reference.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <returns>Left, center or right.</returns>
    internal static HorizontalAlignment GetAlignment(FigureHorizontalAnchor anchor) => ((int)anchor % AnchorsPerReference) switch
    {
        0 => HorizontalAlignment.Left,
        CenterAnchor => HorizontalAlignment.Center,
        _ => HorizontalAlignment.Right,
    };

    /// <summary>Gets the left edge and the width of the area that a horizontal anchor refers to.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="page">The page.</param>
    /// <param name="column">The zero based index of the column of the page that the figure sits in.</param>
    /// <param name="left">Receives the left edge relative to the left edge of the column the figure sits in; the page and the content area start at the first column of the page.</param>
    /// <param name="width">Receives the width.</param>
    internal static void GetReference(FigureHorizontalAnchor anchor, in FlowPageContext page, int column, out double left, out double width)
    {
        var contentLeft = -column * (page.ColumnWidth + page.Gap);
        var columnLeft = IsHorizontalContentAnchor(anchor) ? contentLeft : 0;
        left = IsHorizontalPageAnchor(anchor) ? contentLeft - page.Margin.Left : columnLeft;
        width = GetReferenceWidth(anchor, page);
    }

    /// <summary>Calculates the width of a figure: a pixel width, or a share of the page, the content area or the columns (FigureHelper.CalculateFigureWidth).</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="page">The page.</param>
    /// <param name="isAuto">Receives whether the width is automatic, which shrinks the figure to its content.</param>
    /// <returns>The width in pixels, without margin.</returns>
    internal static double GetWidth(Figure figure, in FlowPageContext page, out bool isAuto)
    {
        var length = figure.Width;
        isAuto = length.IsAuto;
        var anchor = figure.HorizontalAnchor;
        if (length.IsPage || (length.IsAuto && IsHorizontalPageAnchor(anchor)))
        {
            return page.PageWidth * length.Value;
        }

        if (length.IsAbsolute)
        {
            return length.Value;
        }

        var isContent = length.IsContent || (length.IsAuto && IsHorizontalContentAnchor(anchor));
        return isContent ? page.ContentWidth * length.Value : GetColumnSpan(length.Value, page);
    }

    /// <summary>Calculates the height of a figure (FigureHelper.CalculateFigureHeight).</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="page">The page.</param>
    /// <returns>The height in pixels including border and padding but not margin, or NaN when it is automatic and follows the content.</returns>
    internal static double GetHeight(Figure figure, in FlowPageContext page)
    {
        var length = figure.Height;
        if (length.IsAuto)
        {
            return double.NaN;
        }

        var value = length.Value;
        if (length.IsPage)
        {
            value = page.PageHeight * length.Value;
        }
        else if (length.IsContent)
        {
            value = page.ContentHeight * length.Value;
        }
        else if (length.IsColumn)
        {
            value = GetColumnSpan(Math.Min(length.Value, page.Columns), page);
        }

        var limit = figure.VerticalAnchor is FigureVerticalAnchor.PageTop or FigureVerticalAnchor.PageCenter or FigureVerticalAnchor.PageBottom ? page.PageHeight : page.ContentHeight;
        return Math.Max(1, Math.Min(value, limit));
    }

    /// <summary>Limits the width of a figure so that it and its margins fit the area its anchor refers to (FigureParagraph.LimitTotalWidthFromAnchor).</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="width">The width.</param>
    /// <param name="marginWidth">The width of the left and right margin together.</param>
    /// <param name="page">The page.</param>
    /// <returns>The limited width.</returns>
    internal static double LimitWidth(Figure figure, double width, double marginWidth, in FlowPageContext page)
    {
        var maximum = GetReferenceWidth(figure.HorizontalAnchor, page);
        return width + marginWidth > maximum ? Math.Max(1, maximum - marginWidth) : width;
    }

    /// <summary>Limits the height of a figure so that it and its margins fit the area its anchor refers to (FigureParagraph.LimitTotalHeightFromAnchor).</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="height">The height.</param>
    /// <param name="marginHeight">The height of the top and bottom margin together.</param>
    /// <param name="page">The page.</param>
    /// <returns>The limited height.</returns>
    internal static double LimitHeight(Figure figure, double height, double marginHeight, in FlowPageContext page)
    {
        var maximum = figure.VerticalAnchor is FigureVerticalAnchor.PageTop or FigureVerticalAnchor.PageCenter or FigureVerticalAnchor.PageBottom ? page.PageHeight : page.ContentHeight;
        return height + marginHeight > maximum ? Math.Max(1, maximum - marginHeight) : height;
    }

    /// <summary>Gets the width of the area that a horizontal anchor refers to.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="page">The page.</param>
    /// <returns>The width of the page, of the content area or of a column.</returns>
    private static double GetReferenceWidth(FigureHorizontalAnchor anchor, in FlowPageContext page)
    {
        if (IsHorizontalPageAnchor(anchor))
        {
            return page.PageWidth;
        }

        return IsHorizontalContentAnchor(anchor) ? page.ContentWidth : page.ColumnWidth;
    }

    /// <summary>Calculates the width of a number of columns including the gaps between them, without letting two whole columns span two gaps.</summary>
    /// <param name="columns">The number of columns.</param>
    /// <param name="page">The page.</param>
    /// <returns>The width.</returns>
    private static double GetColumnSpan(double columns, in FlowPageContext page)
    {
        var gapsSpanned = (int)columns;
        if (Math.Abs(gapsSpanned - columns) < Tolerance && gapsSpanned > 0)
        {
            gapsSpanned--;
        }

        return (page.ColumnWidth * columns) + (page.Gap * gapsSpanned);
    }
}
