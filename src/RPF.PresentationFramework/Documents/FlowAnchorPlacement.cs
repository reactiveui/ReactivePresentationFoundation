// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/FloaterParagraph.cs.
namespace System.Windows.Documents;

/// <summary>How a floater or figure is sized and where it sits relative to the column it is anchored in.</summary>
/// <param name="ContentWidth">The width of the content area, or NaN when it follows the content.</param>
/// <param name="MaxContentWidth">The widest the content area may be.</param>
/// <param name="Height">The height of the border box, or NaN when it follows the content.</param>
/// <param name="Alignment">Where the block sits in its reference area.</param>
/// <param name="Wrap">The sides that text flows around.</param>
/// <param name="ReferenceLeft">The left edge of the reference area in document coordinates.</param>
/// <param name="ReferenceWidth">The width of the reference area.</param>
/// <param name="OffsetX">The horizontal offset.</param>
/// <param name="OffsetY">The vertical offset.</param>
/// <param name="MaxHeight">The tallest the border box may be when <paramref name="Height"/> is NaN: the area its anchor refers to on a page, or infinity when the document has no pages.</param>
internal readonly record struct FlowAnchorPlacement(
    double ContentWidth,
    double MaxContentWidth,
    double Height,
    HorizontalAlignment Alignment,
    WrapDirection Wrap,
    double ReferenceLeft,
    double ReferenceWidth,
    double OffsetX,
    double OffsetY,
    double MaxHeight = double.PositiveInfinity)
{
    /// <summary>The divisor that centers a block in its reference area.</summary>
    private const double Halves = 2;

    /// <summary>Resolves the size and position of a floater or figure.</summary>
    /// <param name="block">The floater or figure.</param>
    /// <param name="page">The page the block sits on.</param>
    /// <param name="contentX">The left edge of the content of the paragraph the block is anchored in.</param>
    /// <param name="contentWidth">The width of the content of that paragraph.</param>
    /// <param name="margin">The margin of the block.</param>
    /// <param name="insetWidth">The width of border and padding on the left and right together.</param>
    /// <param name="column">The zero based index of the column of the page that the block sits in; it only matters to figures.</param>
    /// <returns>The placement.</returns>
    internal static FlowAnchorPlacement Resolve(
        AnchoredBlock block,
        in FlowPageContext page,
        double contentX,
        double contentWidth,
        Thickness margin,
        double insetWidth,
        int column)
    {
        var marginWidth = margin.Left + margin.Right;
        var placement = block is Figure figure
            ? ResolveFigure(figure, page, column, marginWidth, insetWidth, margin.Top + margin.Bottom)
            : ResolveFloater((Floater)block, contentX, contentWidth, marginWidth, insetWidth);
        return double.IsFinite(placement.ReferenceWidth) ? placement : placement with { Alignment = HorizontalAlignment.Left };
    }

    /// <summary>Gets the left edge of the margin box of the block.</summary>
    /// <param name="totalWidth">The width of the margin box.</param>
    /// <returns>The left edge in document coordinates.</returns>
    internal double GetLeft(double totalWidth)
    {
        var shift = Alignment switch
        {
            HorizontalAlignment.Center => (ReferenceWidth - totalWidth) / Halves,
            HorizontalAlignment.Right => ReferenceWidth - totalWidth,
            _ => 0,
        };
        return ReferenceLeft + shift + OffsetX;
    }

    /// <summary>Resolves a floater: it sits in the content of its paragraph, as wide as it says or as its content needs, and text flows around it on both sides.</summary>
    /// <param name="floater">The floater.</param>
    /// <param name="contentX">The left edge of the content of the paragraph.</param>
    /// <param name="contentWidth">The width of the content of the paragraph.</param>
    /// <param name="marginWidth">The width of the margins.</param>
    /// <param name="insetWidth">The width of border and padding.</param>
    /// <returns>The placement.</returns>
    private static FlowAnchorPlacement ResolveFloater(Floater floater, double contentX, double contentWidth, double marginWidth, double insetWidth)
    {
        var available = Math.Max(1, contentWidth - marginWidth - insetWidth);
        var content = GetFloaterContentWidth(floater, contentWidth, available, marginWidth, insetWidth);
        return new(content, available, double.NaN, floater.HorizontalAlignment, WrapDirection.Both, contentX, contentWidth, 0, 0);
    }

    /// <summary>Gets the width of the content area of a floater.</summary>
    /// <param name="floater">The floater.</param>
    /// <param name="contentWidth">The width of the content of the paragraph.</param>
    /// <param name="available">The widest content area that fits next to the margins, border and padding.</param>
    /// <param name="marginWidth">The width of the margins.</param>
    /// <param name="insetWidth">The width of border and padding.</param>
    /// <returns>The width, or NaN when the floater follows its content.</returns>
    private static double GetFloaterContentWidth(Floater floater, double contentWidth, double available, double marginWidth, double insetWidth)
    {
        if (floater.HorizontalAlignment == HorizontalAlignment.Stretch)
        {
            return available;
        }

        if (double.IsNaN(floater.Width))
        {
            return double.NaN;
        }

        return floater.Width + marginWidth <= contentWidth ? Math.Max(1, floater.Width - insetWidth) : available;
    }

    /// <summary>Resolves a figure: its width and height come from its lengths, and its position from its anchors and offsets.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="page">The page.</param>
    /// <param name="column">The zero based index of the column of the page that the figure sits in.</param>
    /// <param name="marginWidth">The width of the margins.</param>
    /// <param name="insetWidth">The width of border and padding.</param>
    /// <param name="marginHeight">The height of the margins.</param>
    /// <returns>The placement.</returns>
    private static FlowAnchorPlacement ResolveFigure(Figure figure, in FlowPageContext page, int column, double marginWidth, double insetWidth, double marginHeight)
    {
        var specified = FlowFigureMetrics.GetWidth(figure, page, out var isAuto);
        var limited = FlowFigureMetrics.LimitWidth(figure, specified, marginWidth, page);
        var maximum = Math.Max(1, limited - insetWidth);
        var height = FlowFigureMetrics.GetHeight(figure, page);
        if (!double.IsNaN(height))
        {
            height = FlowFigureMetrics.LimitHeight(figure, height, marginHeight, page);
        }

        var follows = double.IsNaN(height);
        var tallest = follows && page.IsPaged ? FlowFigureMetrics.LimitHeight(figure, double.PositiveInfinity, marginHeight, page) : double.PositiveInfinity;

        FlowFigureMetrics.GetReference(figure.HorizontalAnchor, page, column, out var left, out var width);
        var alignment = FlowFigureMetrics.GetAlignment(figure.HorizontalAnchor);
        return new(isAuto ? double.NaN : maximum, maximum, height, alignment, figure.WrapDirection, left, width, figure.HorizontalOffset, figure.VerticalOffset, tallest);
    }
}
