// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/PtsHelper.cs.
namespace System.Windows.Documents;

/// <summary>The columns of a page: how many there are, how wide they are and how far apart.</summary>
/// <param name="Count">The number of columns.</param>
/// <param name="ColumnWidth">The width of each column.</param>
/// <param name="Gap">The space between two columns.</param>
/// <param name="FreeSpace">The width of the page that the columns and gaps leave over.</param>
internal readonly record struct FlowColumnLayout(int Count, double ColumnWidth, double Gap, double FreeSpace)
{
    /// <summary>The width of a column in multiples of the font size when the document sets none (PtsHelper.CalculateColumnCount).</summary>
    private const double AutoColumnWidthInFontSizes = 20;

    /// <summary>The number of columns that the layout engine restricts a page to (PTS.Restrictions.tscColumnRestriction).</summary>
    private const int MaximumColumns = 1000;

    /// <summary>Computes the columns of a page of a document (PtsHelper.CalculateColumnCount and GetColumnMetrics).</summary>
    /// <param name="document">The document.</param>
    /// <param name="pageWidth">The width of the content area of the page.</param>
    /// <returns>The columns before free space is distributed.</returns>
    internal static FlowColumnLayout Compute(FlowDocument document, double pageWidth)
    {
        var gap = double.IsNaN(document.ColumnGap) ? document.GetLineHeightValue() : document.ColumnGap;
        var nominal = double.IsNaN(document.ColumnWidth) ? AutoColumnWidthInFontSizes * document.FontSize : document.ColumnWidth;
        var ratio = (pageWidth + gap) / (nominal + gap);
        var count = double.IsFinite(ratio) ? (int)Math.Min(ratio, MaximumColumns) : 1;
        count = Math.Max(1, Math.Min(MaximumColumns - 1, count));
        var width = Math.Max(1, Math.Min(nominal, pageWidth));
        var free = Math.Max(0, pageWidth - (count * width) - ((count - 1) * gap));
        return new(count, width, gap, free);
    }

    /// <summary>Computes the columns that fill a page, with the free space given to the columns when their width is flexible.</summary>
    /// <param name="document">The document.</param>
    /// <param name="pageWidth">The width of the content area of the page.</param>
    /// <returns>The columns.</returns>
    internal static FlowColumnLayout Resolve(FlowDocument document, double pageWidth)
    {
        var columns = Compute(document, pageWidth);
        if (!document.IsColumnWidthFlexible)
        {
            return columns;
        }

        var width = Math.Max(1, Math.Min(columns.ColumnWidth + (columns.FreeSpace / columns.Count), pageWidth));
        return columns with { ColumnWidth = width };
    }

    /// <summary>Gets the free width that a document with columns of a fixed width takes off the right of its pages (PtsHelper.CalculatePageMarginAdjustment).</summary>
    /// <param name="document">The document.</param>
    /// <param name="pageWidth">The width of the content area of the page.</param>
    /// <returns>The width to add to the right margin of the page.</returns>
    internal static double GetMarginAdjustment(FlowDocument document, double pageWidth) => document.IsColumnWidthFlexible ? 0 : Compute(document, pageWidth).FreeSpace;

    /// <summary>Gets the left edge of a column relative to the content area of the page.</summary>
    /// <param name="column">The index of the column.</param>
    /// <returns>The left edge.</returns>
    internal double GetLeft(int column) => column * (ColumnWidth + Gap);
}
