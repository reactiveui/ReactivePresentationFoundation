// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The page that a column of a document sits on, which decides what the lengths and anchors of figures refer to.</summary>
/// <param name="PageWidth">The width of the page.</param>
/// <param name="PageHeight">The height of the page.</param>
/// <param name="Margin">The margin of the page.</param>
/// <param name="Columns">The number of columns of the page.</param>
/// <param name="ColumnWidth">The width of a column.</param>
/// <param name="Gap">The space between two columns.</param>
internal readonly record struct FlowPageContext(double PageWidth, double PageHeight, Thickness Margin, int Columns, double ColumnWidth, double Gap)
{
    /// <summary>The height of the page of a document that is not shown in pages: the height of the default page.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>Gets the positions the paginator found for figures, or null when the page gives none.</summary>
    internal FlowFigureHints? Hints { get; init; }

    /// <summary>Gets a value indicating whether the page belongs to a paginated document, whose page height limits a figure that follows its content.</summary>
    internal bool IsPaged { get; init; }

    /// <summary>Gets the width of the content area of the page: the columns and the gaps between them.</summary>
    internal double ContentWidth => (ColumnWidth * Columns) + (Gap * (Columns - 1));

    /// <summary>Gets the height of the content area of the page.</summary>
    internal double ContentHeight => Math.Max(1, PageHeight - Margin.Top - Margin.Bottom);

    /// <summary>Creates the page of a document that is laid out in one column without pages.</summary>
    /// <param name="document">The document.</param>
    /// <param name="width">The width of the column.</param>
    /// <returns>The page.</returns>
    internal static FlowPageContext ForColumn(FlowDocument document, double width) => new(width, DefaultPageHeight, default, 1, width, document.GetLineHeightValue());
}
