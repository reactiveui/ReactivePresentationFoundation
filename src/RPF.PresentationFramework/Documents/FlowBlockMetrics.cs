// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Reads the box model of flow elements and resolves its automatic values as the PTS host of WPF does (MbpInfo).</summary>
internal static class FlowBlockMetrics
{
    /// <summary>The ratio of the line height of an element to its font size, the same ratio the line layout uses.</summary>
    internal const double LineHeightRatio = 1.4;

    /// <summary>The share of the line height a figure or floater gets as its default margin and padding.</summary>
    private const double AnchoredShare = 0.5;

    /// <summary>Gets the effective line height of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The explicit line height, or the line height of the font when the element has none.</returns>
    internal static double GetLineHeight(TextElement element)
    {
        var value = element switch
        {
            ListItem item => item.LineHeight,
            TableCell cell => cell.LineHeight,
            _ => Block.GetLineHeight(element),
        };
        return double.IsNaN(value) || value <= 0 ? element.FontSize * LineHeightRatio : value;
    }

    /// <summary>Gets the resolved margin of an element, with automatic sides replaced by their defaults.</summary>
    /// <param name="element">The element.</param>
    /// <param name="lineHeight">The line height of the element.</param>
    /// <returns>The margin.</returns>
    internal static Thickness GetMargin(TextElement element, double lineHeight)
    {
        var margin = element switch
        {
            Block block => block.Margin,
            AnchoredBlock anchored => anchored.Margin,
            ListItem item => item.Margin,
            _ => default,
        };
        return HasAuto(margin) ? ResolveAuto(margin, GetDefaultMargin(element, lineHeight)) : margin;
    }

    /// <summary>Gets the border thickness of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The border thickness.</returns>
    internal static Thickness GetBorder(TextElement element) => element switch
    {
        Block block => block.BorderThickness,
        AnchoredBlock anchored => anchored.BorderThickness,
        ListItem item => item.BorderThickness,
        TableCell cell => cell.BorderThickness,
        _ => default,
    };

    /// <summary>Gets the border brush of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush, or null.</returns>
    internal static Brush? GetBorderBrush(TextElement element) => element switch
    {
        Block block => block.BorderBrush,
        AnchoredBlock anchored => anchored.BorderBrush,
        ListItem item => item.BorderBrush,
        TableCell cell => cell.BorderBrush,
        _ => null,
    };

    /// <summary>Gets the resolved padding of an element, with automatic sides replaced by their defaults.</summary>
    /// <param name="element">The element.</param>
    /// <param name="lineHeight">The line height of the element.</param>
    /// <returns>The padding.</returns>
    internal static Thickness GetPadding(TextElement element, double lineHeight)
    {
        var padding = element switch
        {
            Block block => block.Padding,
            AnchoredBlock anchored => anchored.Padding,
            ListItem item => item.Padding,
            TableCell cell => cell.Padding,
            _ => default,
        };
        return HasAuto(padding) ? ResolveAuto(padding, GetDefaultPadding(element, lineHeight)) : padding;
    }

    /// <summary>Gets the flow direction of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The flow direction.</returns>
    internal static FlowDirection GetFlowDirection(TextElement element)
    {
        for (var current = element; current is not null; current = current.Parent as TextElement)
        {
            if (GetLocalFlowDirection(current) is { } direction)
            {
                return direction;
            }
        }

        return FlowDirection.LeftToRight;
    }

    /// <summary>Gets the text alignment of a paragraph: its own, or that of the nearest list item, table cell or block around it that has one.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The alignment.</returns>
    internal static TextAlignment GetTextAlignment(Paragraph paragraph)
    {
        for (TextElement? current = paragraph; current is not null; current = current.Parent as TextElement)
        {
            if (GetLocalTextAlignment(current) is { } alignment)
            {
                return alignment;
            }
        }

        return paragraph.TextAlignment;
    }

    /// <summary>Exchanges the left and the right side of a thickness.</summary>
    /// <param name="value">The thickness.</param>
    /// <returns>The mirrored thickness.</returns>
    internal static Thickness Mirror(Thickness value) => new(value.Right, value.Top, value.Left, value.Bottom);

    /// <summary>Reads the flow direction an element has set on itself.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The flow direction, or null when the element has none of its own.</returns>
    private static FlowDirection? GetLocalFlowDirection(TextElement element) => element switch
    {
        FlowDocument document when document.HasLocalValue(FlowDocument.FlowDirectionProperty) => document.FlowDirection,
        ListItem item when item.HasLocalValue(ListItem.FlowDirectionProperty) => item.FlowDirection,
        TableCell cell when cell.HasLocalValue(TableCell.FlowDirectionProperty) => cell.FlowDirection,
        Block block when block.HasLocalValue(Block.FlowDirectionProperty) => block.FlowDirection,
        _ => null,
    };

    /// <summary>Reads the text alignment an element has set on itself.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text alignment, or null when the element has none of its own.</returns>
    private static TextAlignment? GetLocalTextAlignment(TextElement element) => element switch
    {
        ListItem item when item.HasLocalValue(ListItem.TextAlignmentProperty) => item.TextAlignment,
        TableCell cell when cell.HasLocalValue(TableCell.TextAlignmentProperty) => cell.TextAlignment,
        Block block when block.HasLocalValue(Block.TextAlignmentProperty) => block.TextAlignment,
        _ => null,
    };

    /// <summary>Checks whether a thickness has an automatic side.</summary>
    /// <param name="value">The thickness.</param>
    /// <returns>Whether a side is NaN.</returns>
    private static bool HasAuto(Thickness value) =>
        double.IsNaN(value.Left) || double.IsNaN(value.Top) || double.IsNaN(value.Right) || double.IsNaN(value.Bottom);

    /// <summary>Replaces the automatic sides of a thickness.</summary>
    /// <param name="value">The thickness.</param>
    /// <param name="fallback">The values for the automatic sides.</param>
    /// <returns>The resolved thickness.</returns>
    private static Thickness ResolveAuto(Thickness value, Thickness fallback) => new(
        double.IsNaN(value.Left) ? fallback.Left : value.Left,
        double.IsNaN(value.Top) ? fallback.Top : value.Top,
        double.IsNaN(value.Right) ? fallback.Right : value.Right,
        double.IsNaN(value.Bottom) ? fallback.Bottom : value.Bottom);

    /// <summary>Gets the default margin of an element (MbpInfo.ResolveAutoMargin).</summary>
    /// <param name="element">The element.</param>
    /// <param name="lineHeight">The line height.</param>
    /// <returns>The default margin.</returns>
    private static Thickness GetDefaultMargin(TextElement element, double lineHeight) => element switch
    {
        Paragraph { Parent: ListItem or TableCell or AnchoredBlock } => default,
        Paragraph or Table or List => new(0, lineHeight, 0, lineHeight),
        Figure or Floater => new(lineHeight * AnchoredShare),
        _ => default,
    };

    /// <summary>Gets the default padding of an element (MbpInfo.ResolveAutoPadding).</summary>
    /// <param name="element">The element.</param>
    /// <param name="lineHeight">The line height.</param>
    /// <returns>The default padding.</returns>
    private static Thickness GetDefaultPadding(TextElement element, double lineHeight) => element switch
    {
        Figure or Floater => new(lineHeight * AnchoredShare),
        List list => new(FlowListMarkers.GetDefaultIndent(list, lineHeight), 0, 0, 0),
        _ => default,
    };
}
