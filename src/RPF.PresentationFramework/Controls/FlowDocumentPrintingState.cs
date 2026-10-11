// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentViewerHelper.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>The state of a flow document that is changed for printing, so that it is restored when the job has ended.</summary>
internal sealed class FlowDocumentPrintingState
{
    /// <summary>Stores the paginator of the document, whose page size is changed.</summary>
    private readonly DocumentPaginator _paginator;

    /// <summary>Stores the page size before printing.</summary>
    private readonly Size _pageSize;

    /// <summary>Stores the column width before printing.</summary>
    private readonly double _columnWidth;

    /// <summary>Stores the page padding before printing.</summary>
    private Thickness _pagePadding;

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentPrintingState"/> class and keeps the metrics of the document.</summary>
    /// <param name="job">The print job.</param>
    /// <param name="document">The document.</param>
    /// <param name="isSelectionEnabled">Whether selection was enabled in the viewer before printing.</param>
    internal FlowDocumentPrintingState(DocumentPrintJob job, FlowDocument document, bool isSelectionEnabled)
    {
        Job = job;
        IsSelectionEnabled = isSelectionEnabled;
        _paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        _pageSize = _paginator.PageSize;
        _pagePadding = document.PagePadding;
        _columnWidth = document.ColumnWidth;
    }

    /// <summary>Gets the print job.</summary>
    internal DocumentPrintJob Job { get; }

    /// <summary>Gets a value indicating whether selection was enabled in the viewer before printing.</summary>
    internal bool IsSelectionEnabled { get; }

    /// <summary>Gives the document the page of the printer: its size, and a padding that keeps the text inside the area the printer can print on.</summary>
    /// <param name="document">The document.</param>
    /// <param name="useOneColumn">Whether the column width is lifted, so that the text fills the page.</param>
    internal void ApplyPrinterPage(FlowDocument document, bool useOneColumn)
    {
        var area = Job.ImageableArea;
        _paginator.PageSize = new(area.MediaSizeWidth, area.MediaSizeHeight);

        // As the paginator does, an automatic padding is no padding.
        var margin = new Thickness(
            double.IsNaN(_pagePadding.Left) ? 0 : _pagePadding.Left,
            double.IsNaN(_pagePadding.Top) ? 0 : _pagePadding.Top,
            double.IsNaN(_pagePadding.Right) ? 0 : _pagePadding.Right,
            double.IsNaN(_pagePadding.Bottom) ? 0 : _pagePadding.Bottom);
        document.PagePadding = new(
            Math.Max(area.OriginWidth, margin.Left),
            Math.Max(area.OriginHeight, margin.Top),
            Math.Max(area.MediaSizeWidth - (area.OriginWidth + area.ExtentWidth), margin.Right),
            Math.Max(area.MediaSizeHeight - (area.OriginHeight + area.ExtentHeight), margin.Bottom));
        LiftColumnWidth(document, useOneColumn, area.MediaSizeWidth);
    }

    /// <summary>Gives the document its own page again.</summary>
    /// <param name="document">The document.</param>
    /// <param name="restoreColumnWidth">Whether the column width was lifted.</param>
    internal void Restore(FlowDocument document, bool restoreColumnWidth)
    {
        document.PagePadding = _pagePadding;
        if (restoreColumnWidth)
        {
            document.ColumnWidth = _columnWidth;
        }

        _paginator.PageSize = _pageSize;
    }

    /// <summary>Lets the text of the document fill the page in one column, when that is asked for.</summary>
    /// <param name="document">The document.</param>
    /// <param name="useOneColumn">Whether the column width is lifted.</param>
    /// <param name="pageWidth">The width of the page, which a column cannot be wider than.</param>
    private static void LiftColumnWidth(FlowDocument document, bool useOneColumn, double pageWidth)
    {
        if (!useOneColumn)
        {
            return;
        }

        document.ColumnWidth = pageWidth;
    }
}
