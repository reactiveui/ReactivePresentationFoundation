// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>The virtualisation of the document grid: only the pages of the rows in view have a grid page with a page view.</summary>
internal sealed partial class DocumentGrid
{
    /// <summary>The pages in view while the visual tree is put in order, which the grid reuses.</summary>
    private readonly List<DocumentGridPage> _visiblePages = [with(capacity: UsualVisiblePages)];

    /// <summary>Creates the grid pages for the rows in view and removes the ones that left the view. Pages that stay in view keep their page view and what it loaded.</summary>
    /// <param name="offset">The vertical offset.</param>
    /// <param name="constraint">The size of the grid.</param>
    private void RecalculateVisualPages(double offset, Size constraint)
    {
        var newFirstVisibleRow = 0;
        var newVisibleRowCount = 0;
        if (_rowCache.RowCount != 0)
        {
            _rowCache.GetVisibleRowIndices(offset, offset + constraint.Height, out newFirstVisibleRow, out newVisibleRowCount);
        }

        if (newVisibleRowCount == 0)
        {
            ResetWithoutRows();
            return;
        }

        var firstPage = -1;
        var lastPage = -1;
        if (_childrenCollection.Count > FirstPageVisualIndex)
        {
            firstPage = (_childrenCollection[FirstPageVisualIndex] as DocumentGridPage)?.PageNumber ?? -1;
            lastPage = (_childrenCollection[_childrenCollection.Count - 1] as DocumentGridPage)?.PageNumber ?? -1;
        }

        var firstRow = _rowCache.GetRow(newFirstVisibleRow);
        var lastRow = _rowCache.GetRow(newFirstVisibleRow + newVisibleRowCount - 1);
        _firstVisiblePageNumber = firstRow.FirstPage;
        _lastVisiblePageNumber = lastRow.FirstPage + lastRow.PageCount - 1;
        _firstVisibleRow = newFirstVisibleRow;
        _visibleRowCount = newVisibleRowCount;
        if (_firstVisiblePageNumber == firstPage && _lastVisiblePageNumber == lastPage)
        {
            return;
        }

        CollectVisiblePages(firstPage, lastPage);
        ResetVisualTree(true);
        UpdateVisualTree();
    }

    /// <summary>Forgets all pages because no row is in view.</summary>
    private void ResetWithoutRows()
    {
        ResetVisualTree(false);
        ResetPageViewCollection();
        _firstVisibleRow = 0;
        _visibleRowCount = 0;
        _firstVisiblePageNumber = 0;
        _lastVisiblePageNumber = 0;
    }

    /// <summary>Gathers the grid pages of the rows in view: the existing ones and new ones for the pages that were not in view.</summary>
    /// <param name="firstPage">The first page that has a grid page.</param>
    /// <param name="lastPage">The last page that has a grid page.</param>
    private void CollectVisiblePages(int firstPage, int lastPage)
    {
        _visiblePages.Clear();
        for (var i = _firstVisibleRow; i < _firstVisibleRow + _visibleRowCount; i++)
        {
            var currentRow = _rowCache.GetRow(i);
            for (var j = currentRow.FirstPage; j < currentRow.FirstPage + currentRow.PageCount; j++)
            {
                if (j < firstPage || j > lastPage || _childrenCollection.Count <= FirstPageVisualIndex)
                {
                    DocumentGridPage page = new() { ShowPageBorders = _showPageBorders, PageNumber = j };
                    page.PageLoaded += OnPageLoaded;
                    _visiblePages.Add(page);
                }
                else
                {
                    _visiblePages.Add((DocumentGridPage)_childrenCollection[FirstPageVisualIndex + j - Math.Max(0, firstPage)]);
                }
            }
        }
    }

    /// <summary>Puts the grid pages that are in view into the visual children, in order, and tells the viewer about the page views.</summary>
    private void UpdateVisualTree()
    {
        var documentPageViews = new DocumentPageView[_visiblePages.Count];
        var state = VisualTreeModificationState.BeforeExisting;
        var childIndex = FirstPageVisualIndex;
        for (var i = 0; i < _visiblePages.Count; i++)
        {
            var current = _visiblePages[i];
            childIndex = PlaceVisual(current, childIndex, ref state);
            documentPageViews[i] = current.DocumentPageView;
        }

        _visiblePages.Clear();
        _pageViews = new(documentPageViews);
        UpdateTextViewPages();
        InvalidatePageViews();
        InvalidateDocumentScrollInfo();
    }

    /// <summary>Puts one grid page into the visual children, reusing the children that are already there in the same order.</summary>
    /// <param name="page">The grid page.</param>
    /// <param name="childIndex">The index in the visual children where the page belongs.</param>
    /// <param name="state">The progress through the existing children.</param>
    /// <returns>The index where the next page belongs.</returns>
    private int PlaceVisual(DocumentGridPage page, int childIndex, ref VisualTreeModificationState state)
    {
        var existing = childIndex < _childrenCollection.Count && ReferenceEquals(_childrenCollection[childIndex], page);
        if (state == VisualTreeModificationState.BeforeExisting)
        {
            if (existing)
            {
                state = VisualTreeModificationState.DuringExisting;
            }
            else
            {
                _childrenCollection.Insert(childIndex, page);
            }
        }
        else if (state == VisualTreeModificationState.DuringExisting && !existing)
        {
            state = VisualTreeModificationState.AfterExisting;
            _ = _childrenCollection.Add(page);
        }
        else if (state == VisualTreeModificationState.AfterExisting)
        {
            _ = _childrenCollection.Add(page);
        }

        return childIndex + 1;
    }

    /// <summary>Removes the grid pages that are not in view, or all of them, and makes sure that the background exists.</summary>
    /// <param name="pruneOnly">Whether pages that are in view stay.</param>
    private void ResetVisualTree(bool pruneOnly)
    {
        for (var i = _childrenCollection.Count - 1; i >= FirstPageVisualIndex; i--)
        {
            if (_childrenCollection[i] is DocumentGridPage dp
                && (!pruneOnly || _rowCache.RowCount == 0 || dp.PageNumber < _firstVisiblePageNumber || dp.PageNumber > _lastVisiblePageNumber))
            {
                _childrenCollection.Remove(dp);
                dp.PageLoaded -= OnPageLoaded;
                ((IDisposable)dp).Dispose();
            }
        }

        if (_documentGridBackground is null)
        {
            _documentGridBackground = new() { Background = Brushes.Transparent };
            _ = _childrenCollection.Add(_documentGridBackground);
        }
    }

    /// <summary>Takes in the size of a page that a page view loaded, and lets a request to bring something of the page into view proceed.</summary>
    /// <param name="sender">The grid page.</param>
    /// <param name="args">The event data.</param>
    private void OnPageLoaded(object? sender, EventArgs args)
    {
        if (sender is not DocumentGridPage page)
        {
            return;
        }

        var size = page.DocumentPageView.DocumentPage.Size;
        if (_measureNesting > 0)
        {
            // The rows change when the page cache takes the size in, which the pass that measures the pages can not follow: it takes the sizes in when the pages are measured.
            _loadedPages.Add(new(page.PageNumber, size));
        }
        else
        {
            _pageCache.OnPageLoaded(page.PageNumber, size);
        }

        if (_makeVisiblePageNeeded == page.PageNumber)
        {
            _makeVisiblePageNeeded = NoPage;
            if (_makeVisibleDispatcher is not null)
            {
                _makeVisibleDispatcher.Priority = System.Windows.Threading.DispatcherPriority.Background;
            }
        }
    }

    /// <summary>Takes the sizes of the pages that were loaded while the pages were measured into the page cache.</summary>
    /// <returns>Whether pages were taken in, so that the rows can have changed.</returns>
    private bool ApplyLoadedPages()
    {
        if (_loadedPages.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < _loadedPages.Count; i++)
        {
            _pageCache.OnPageLoaded(_loadedPages[i].PageNumber, _loadedPages[i].Size);
        }

        _loadedPages.Clear();
        return true;
    }

    /// <summary>Gets whether a page has been loaded by its view.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>Whether the page is in view and loaded.</returns>
    private bool IsPageLoaded(int pageNumber) => GetDocumentGridPageForPageNumber(pageNumber)?.IsPageLoaded ?? false;

    /// <summary>Gets whether every page in view has been loaded.</summary>
    /// <returns>Whether no grid page is waiting for its page.</returns>
    private bool IsViewLoaded()
    {
        for (var i = FirstPageVisualIndex; i < _childrenCollection.Count; i++)
        {
            if (_childrenCollection[i] is DocumentGridPage { IsPageLoaded: false })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the grid page of a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The grid page, or null when the page is not in view.</returns>
    private DocumentGridPage? GetDocumentGridPageForPageNumber(int pageNumber)
    {
        for (var i = FirstPageVisualIndex; i < _childrenCollection.Count; i++)
        {
            if (_childrenCollection[i] is DocumentGridPage dp && dp.PageNumber == pageNumber)
            {
                return dp;
            }
        }

        return null;
    }
}
