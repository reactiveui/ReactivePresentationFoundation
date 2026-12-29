// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The properties of a document that decide the size, margin and columns of its pages.</summary>
/// <param name="Width">The page width.</param>
/// <param name="Height">The page height.</param>
/// <param name="MinWidth">The minimum page width.</param>
/// <param name="MaxWidth">The maximum page width.</param>
/// <param name="MinHeight">The minimum page height.</param>
/// <param name="MaxHeight">The maximum page height.</param>
/// <param name="Padding">The page padding.</param>
/// <param name="ColumnWidth">The column width.</param>
/// <param name="ColumnGap">The column gap.</param>
/// <param name="IsFlexible">Whether columns are flexible.</param>
/// <param name="LineHeight">The line height of the document.</param>
/// <param name="LineStacking">Whether explicit line heights are exact or minimum heights.</param>
/// <param name="FontSize">The font size of the document.</param>
/// <param name="TextOptions">The text options that the viewer of the document sets.</param>
internal readonly record struct FlowPageKey(
    double Width,
    double Height,
    double MinWidth,
    double MaxWidth,
    double MinHeight,
    double MaxHeight,
    Thickness Padding,
    double ColumnWidth,
    double ColumnGap,
    bool IsFlexible,
    double LineHeight,
    LineStackingStrategy LineStacking,
    double FontSize,
    FlowTextOptionsKey TextOptions)
{
    /// <summary>Reads the properties of a document that decide the size, margin and columns of its pages.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The properties.</returns>
    internal static FlowPageKey Read(FlowDocument document) => new(
        document.PageWidth,
        document.PageHeight,
        document.MinPageWidth,
        document.MaxPageWidth,
        document.MinPageHeight,
        document.MaxPageHeight,
        document.PagePadding,
        document.ColumnWidth,
        document.ColumnGap,
        document.IsColumnWidthFlexible,
        document.LineHeight,
        document.LineStackingStrategy,
        document.FontSize,
        FlowTextOptionsKey.Read(document));

    /// <summary>Checks whether the blocks of a document laid out for another set of page properties would be laid out the same for these, given columns of the same width.</summary>
    /// <param name="other">The other properties.</param>
    /// <returns>Whether the widths of the page, the line height, the font size and the text options are the same; the height of the page, its padding and the columns may differ.</returns>
    internal bool HasSameLayoutInputs(in FlowPageKey other) =>
        this with
        {
            Height = other.Height,
            MinHeight = other.MinHeight,
            MaxHeight = other.MaxHeight,
            Padding = other.Padding,
            ColumnWidth = other.ColumnWidth,
            ColumnGap = other.ColumnGap,
            IsFlexible = other.IsFlexible,
        } == other;
}
