// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/IDocumentScrollInfo.cs.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace MS.Internal.Documents;

/// <summary>
/// The main scrolling region of a document viewer: it lays the pages of a paginator out in rows, scrolls them and scales them, and tells the viewer what changed.
/// The text view is the multi page text view of the pages in view; WPF's viewer owns it for its text editor, RPF's grid owns it because RPF's viewer has no text editor.
/// </summary>
internal interface IDocumentScrollInfo : IScrollInfo
{
    /// <summary>Gets or sets the paginator whose pages the region shows.</summary>
    DynamicDocumentPaginator? Content { get; set; }

    /// <summary>Gets the number of pages that the region knows.</summary>
    int PageCount { get; }

    /// <summary>Gets the zero-based number of the first page that is in view.</summary>
    int FirstVisiblePageNumber { get; }

    /// <summary>Gets the scale of the pages, where one is the natural size.</summary>
    double Scale { get; }

    /// <summary>Gets the number of pages on a row.</summary>
    int MaxPagesAcross { get; }

    /// <summary>Gets or sets the space below each page.</summary>
    double VerticalPageSpacing { get; set; }

    /// <summary>Gets or sets the space beside each page.</summary>
    double HorizontalPageSpacing { get; set; }

    /// <summary>Gets or sets a value indicating whether the pages show a border and a shadow.</summary>
    bool ShowPageBorders { get; set; }

    /// <summary>Gets or sets a value indicating whether the last view mode is applied again when the size of the region changes.</summary>
    bool LockViewModes { get; set; }

    /// <summary>Gets the text view of the pages in view, or null when the content has no text container.</summary>
    ITextView? TextView { get; }

    /// <summary>Gets the text container of the content, or null when it has none.</summary>
    ITextContainer? TextContainer { get; }

    /// <summary>Gets the views of the pages that are in view.</summary>
    ReadOnlyCollection<DocumentPageView>? PageViews { get; }

    /// <summary>Gets or sets the viewer that hosts the region.</summary>
    DocumentViewer? DocumentViewerOwner { get; set; }

    /// <summary>Scrolls a page to the top of the region.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    void MakePageVisible(int pageNumber);

    /// <summary>Scrolls the selection of the viewer into view; nothing happens when nothing is selected.</summary>
    void MakeSelectionVisible();

    /// <summary>Brings an object of the content into view.</summary>
    /// <param name="o">The object.</param>
    /// <param name="r">The part of the object to show, or empty for all of it.</param>
    /// <param name="pageNumber">The zero-based number of the page that holds the object.</param>
    /// <returns>The rectangle that was asked for.</returns>
    Rect MakeVisible(object o, Rect r, int pageNumber);

    /// <summary>Scrolls the row below the first visible row to the top.</summary>
    void ScrollToNextRow();

    /// <summary>Scrolls the row above the first visible row to the top.</summary>
    void ScrollToPreviousRow();

    /// <summary>Scrolls to the top of the content.</summary>
    void ScrollToHome();

    /// <summary>Scrolls to the end of the content.</summary>
    void ScrollToEnd();

    /// <summary>Sets the scale of the pages.</summary>
    /// <param name="scale">The scale, where one is the natural size.</param>
    void SetScale(double scale);

    /// <summary>Lays the pages out with a number of pages on a row, without changing the scale.</summary>
    /// <param name="columns">The number of pages on a row.</param>
    void SetColumns(int columns);

    /// <summary>Lays the pages out with a number of pages on a row, scaled so that a row fits the region.</summary>
    /// <param name="columns">The number of pages on a row.</param>
    void FitColumns(int columns);

    /// <summary>Scales the pages so that a row is as wide as the region.</summary>
    void FitToPageWidth();

    /// <summary>Scales the pages so that a row is as tall as the region.</summary>
    void FitToPageHeight();

    /// <summary>Scales and arranges the pages so that all of them are in view.</summary>
    void ViewThumbnails();
}
