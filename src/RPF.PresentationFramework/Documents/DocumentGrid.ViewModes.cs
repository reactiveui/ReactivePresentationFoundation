// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace MS.Internal.Documents;

/// <summary>The scale and the view modes of the document grid: how many pages are on a row and how they are scaled to the region.</summary>
internal sealed partial class DocumentGrid
{
    /// <summary>The pending change of the scale, which a newer change replaces.</summary>
    private DispatcherOperation? _setScaleOperation;

    /// <inheritdoc/>
    public void SetScale(double scale)
    {
        if (LayoutTransformMath.AreClose(scale, Scale))
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scale, 0.0);
        if (!double.IsFinite(scale))
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        QueueSetScale(scale);
    }

    /// <inheritdoc/>
    public void SetColumns(int columns)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        QueueUpdateDocumentLayout(new(columns, ViewMode.SetColumns));
    }

    /// <inheritdoc/>
    public void FitColumns(int columns)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        QueueUpdateDocumentLayout(new(columns, ViewMode.FitColumns));
    }

    /// <inheritdoc/>
    public void FitToPageWidth() => QueueUpdateDocumentLayout(new(1, ViewMode.PageWidth));

    /// <inheritdoc/>
    public void FitToPageHeight() => QueueUpdateDocumentLayout(new(1, ViewMode.PageHeight));

    /// <inheritdoc/>
    public void ViewThumbnails() => QueueUpdateDocumentLayout(new(1, ViewMode.Thumbnails));

    /// <summary>Queues a change of the scale, in place of the one that did not run yet.</summary>
    /// <param name="scale">The scale.</param>
    private void QueueSetScale(double scale)
    {
        if (_setScaleOperation is { Status: DispatcherOperationStatus.Pending } pending)
        {
            _ = pending.Abort();
        }

        _setScaleOperation = DocumentGridDispatch.Run(Dispatcher, DispatcherPriority.Input, () => SetScaleDelegate(scale));
    }

    /// <summary>Changes the scale.</summary>
    /// <param name="scale">The scale.</param>
    private void SetScaleDelegate(double scale)
    {
        _documentLayout.ViewMode = ViewMode.Zoom;
        UpdateLayoutScale(scale);
    }

    /// <summary>Scales the rows and keeps the position in the document: the offsets change by the factor that the extent changed by.</summary>
    /// <param name="scale">The scale.</param>
    private void UpdateLayoutScale(double scale)
    {
        if (LayoutTransformMath.AreClose(scale, Scale))
        {
            return;
        }

        var oldExtentHeight = ExtentHeight;
        var oldExtentWidth = ExtentWidth;
        _rowCache.Scale = scale;
        var verticalScale = oldExtentHeight <= 0.0 ? 1.0 : ExtentHeight / oldExtentHeight;
        var horizontalScale = oldExtentWidth <= 0.0 ? 1.0 : ExtentWidth / oldExtentWidth;
        SetVerticalOffsetInternal(_verticalOffset * verticalScale);
        SetHorizontalOffsetInternal(_horizontalOffset * horizontalScale);
        InvalidateMeasure();
        InvalidateChildMeasure();
        InvalidateDocumentScrollInfo();
    }

    /// <summary>Queues a layout request: it runs before the next input is handled.</summary>
    /// <param name="layout">The request.</param>
    private void QueueUpdateDocumentLayout(DocumentLayout layout)
    {
        _documentLayoutsPending++;
        _ = DocumentGridDispatch.Run(Dispatcher, DispatcherPriority.Input, () => RunDocumentLayout(layout));
    }

    /// <summary>Runs a layout request.</summary>
    /// <param name="layout">The request.</param>
    private void RunDocumentLayout(DocumentLayout layout)
    {
        try
        {
            UpdateDocumentLayout(layout);
        }
        finally
        {
            _documentLayoutsPending--;
        }
    }

    /// <summary>Applies a layout request: an offset is set at once, a layout of the rows waits for the viewport to have a size.</summary>
    /// <param name="layout">The request.</param>
    private void UpdateDocumentLayout(DocumentLayout layout)
    {
        if (layout.ViewMode == ViewMode.SetHorizontalOffset)
        {
            SetHorizontalOffsetInternal(layout.Offset);
            return;
        }

        if (layout.ViewMode == ViewMode.SetVerticalOffset)
        {
            SetVerticalOffsetInternal(layout.Offset);
            return;
        }

        _documentLayout = layout;
        _maxPagesAcross = _documentLayout.Columns;
        if (!IsViewportNonzero)
        {
            _isLayoutRequested = true;
            return;
        }

        if (_documentLayout.ViewMode == ViewMode.Thumbnails)
        {
            _documentLayout.Columns = CalculateThumbnailColumns();
            _maxPagesAcross = _documentLayout.Columns;
        }

        var pivotPage = GetActiveFocusPage();
        _rowCache.RecalcRows(pivotPage, _documentLayout.Columns);
        _isLayoutRequested = false;
    }

    /// <summary>Runs the layout request that waited for a viewport with a size.</summary>
    /// <returns>Whether a layout ran.</returns>
    private bool ExecutePendingLayoutRequests()
    {
        if (!_isLayoutRequested)
        {
            return false;
        }

        UpdateDocumentLayout(_documentLayout);
        return true;
    }

    /// <summary>Finds the number of columns whose layout best has the aspect ratio of the viewport.</summary>
    /// <returns>The number of columns.</returns>
    private int CalculateThumbnailColumns()
    {
        if (!IsViewportNonzero || _pageCache.PageCount == 0)
        {
            return 1;
        }

        var pageSize = _pageCache.GetPageSize(0);
        var viewportAspect = ViewportWidth / ViewportHeight;
        var maxColumns = (int)Math.Floor(ViewportWidth / ((CurrentMinimumScale * pageSize.Width) + HorizontalPageSpacing));
        maxColumns = Math.Min(maxColumns, _pageCache.PageCount);
        maxColumns = Math.Min(maxColumns, DocumentViewerConstants.MaximumMaxPagesAcross);
        var minAspectColumns = 1;
        var minAspectDiff = double.MaxValue;
        for (var columns = 1; columns <= maxColumns; columns++)
        {
            var rows = _pageCache.PageCount / columns;
            var layoutAspect = pageSize.Width * columns / (pageSize.Height * rows);
            var aspectDiff = Math.Abs(layoutAspect - viewportAspect);
            if (aspectDiff < minAspectDiff)
            {
                minAspectDiff = aspectDiff;
                minAspectColumns = columns;
            }
        }

        return minAspectColumns;
    }

    /// <summary>Measures the pages in view again.</summary>
    private void InvalidateChildMeasure()
    {
        for (var i = 0; i < _childrenCollection.Count; i++)
        {
            (_childrenCollection[i] as UIElement)?.InvalidateMeasure();
        }
    }

    /// <summary>Gets whether the sizes of all pages of a row were confirmed by loaded pages.</summary>
    /// <param name="row">The row.</param>
    /// <returns>Whether no page of the row is dirty.</returns>
    private bool RowIsClean(RowInfo row)
    {
        for (var i = row.FirstPage; i < row.FirstPage + row.PageCount; i++)
        {
            if (_pageCache.IsPageDirty(i))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Scales the pages again when the scrollbars that appeared changed the viewport, so that the row still fits.</summary>
    /// <param name="pivotRow">The row that the view mode fits.</param>
    private void EnsureFit(RowInfo pivotRow)
    {
        var neededScaleFactor = CalculateScaleFactor(pivotRow);
        var newScale = neededScaleFactor * _rowCache.Scale;
        if (newScale < CurrentMinimumScale || newScale > DocumentViewerConstants.MaximumScale)
        {
            return;
        }

        if (!LayoutTransformMath.AreClose(1.0, neededScaleFactor))
        {
            ApplyViewParameters(pivotRow);
            SetVerticalOffsetInternal(pivotRow.VerticalOffset);
        }
    }

    /// <summary>Scales the pages so that the pivot row fits the view mode.</summary>
    /// <param name="pivotRow">The row.</param>
    private void ApplyViewParameters(RowInfo pivotRow)
    {
        if (_pageCache.DynamicPageSizes)
        {
            _maxPagesAcross = pivotRow.PageCount;
        }

        var newScale = CalculateScaleFactor(pivotRow) * _rowCache.Scale;
        newScale = Math.Max(newScale, CurrentMinimumScale);
        newScale = Math.Min(newScale, DocumentViewerConstants.MaximumScale);
        UpdateLayoutScale(newScale);
    }

    /// <summary>Gets the factor by which the scale has to change so that the pivot row fits the view mode.</summary>
    /// <param name="pivotRow">The row.</param>
    /// <returns>The factor, or one when the viewport is too small or the row is empty.</returns>
    private double CalculateScaleFactor(RowInfo pivotRow)
    {
        var spacedColumns = _pageCache.DynamicPageSizes ? pivotRow.PageCount : MaxPagesAcross;
        var rowWidth = (_pageCache.DynamicPageSizes ? pivotRow.RowSize.Width : ExtentWidth) - (spacedColumns * HorizontalPageSpacing);
        var rowHeight = pivotRow.RowSize.Height - VerticalPageSpacing;
        var compensatedViewportWidth = ViewportWidth - (spacedColumns * HorizontalPageSpacing);
        var compensatedViewportHeight = ViewportHeight - VerticalPageSpacing;
        var cannotFit = rowWidth <= 0.0 || rowHeight <= 0.0 || compensatedViewportWidth <= 0.0 || compensatedViewportHeight <= 0.0;
        return cannotFit ? 1.0 : _documentLayout.ViewMode switch
        {
            ViewMode.SetColumns or ViewMode.Zoom => 1.0,
            ViewMode.FitColumns => Math.Min(compensatedViewportWidth / rowWidth, compensatedViewportHeight / rowHeight),
            ViewMode.PageWidth => compensatedViewportWidth / rowWidth,
            ViewMode.PageHeight => compensatedViewportHeight / rowHeight,
            ViewMode.Thumbnails => CalculateThumbnailScaleFactor(compensatedViewportWidth, rowWidth),
            _ => throw new InvalidOperationException("The document grid has an invalid view mode."),
        };
    }

    /// <summary>Gets the factor by which the scale has to change so that all rows fit the viewport.</summary>
    /// <param name="compensatedViewportWidth">The width of the viewport without the spacing.</param>
    /// <param name="rowWidth">The width of the pivot row without the spacing.</param>
    /// <returns>The factor, or one when the viewport is too small.</returns>
    private double CalculateThumbnailScaleFactor(double compensatedViewportWidth, double rowWidth)
    {
        var thumbnailCompensatedExtentHeight = ExtentHeight - (VerticalPageSpacing * _rowCache.RowCount);
        var thumbnailCompensatedViewportHeight = ViewportHeight - (VerticalPageSpacing * _rowCache.RowCount);
        return thumbnailCompensatedViewportHeight <= 0.0
            ? 1.0
            : Math.Min(compensatedViewportWidth / rowWidth, thumbnailCompensatedViewportHeight / thumbnailCompensatedExtentHeight);
    }

    /// <summary>Gets the number of the page that the layout is built around: the page at the top left of the grid, or else the first page in view.</summary>
    /// <returns>The zero-based page number.</returns>
    private int GetActiveFocusPage() => GetDocumentPageViewFromPoint(default)?.PageNumber ?? _firstVisiblePageNumber;

    /// <summary>Finds the page view at a point.</summary>
    /// <param name="point">The point, in the coordinates of the grid.</param>
    /// <returns>The page view, or null.</returns>
    private DocumentPageView? GetDocumentPageViewFromPoint(Point point)
    {
        DependencyObject? current = VisualTreeHelper.HitTest(this, point)?.VisualHit;
        while (current is not null)
        {
            if (current is DocumentPageView page)
            {
                return page;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <summary>Gets whether a change of rows touches the rows that are in view.</summary>
    /// <param name="change">The change.</param>
    /// <returns>Whether the grid has to be laid out again.</returns>
    private bool RowCacheChangeIsVisible(RowCacheChange change)
    {
        var firstVisibleRow = _firstVisibleRow;
        var lastVisibleRow = _firstVisibleRow + _visibleRowCount;
        var firstChangedRow = change.Start;
        var lastChangedRow = change.Start + change.Count;
        return (firstChangedRow >= firstVisibleRow && firstChangedRow <= lastVisibleRow)
            || (lastChangedRow >= firstVisibleRow && lastChangedRow <= lastVisibleRow)
            || (firstChangedRow < firstVisibleRow && lastChangedRow > lastVisibleRow);
    }

    /// <summary>Scales the pages again once the scroll viewer changed, because scrollbars that appeared can have changed the viewport.</summary>
    /// <param name="sender">The scroll viewer.</param>
    /// <param name="args">The event data.</param>
    private void OnScrollChanged(object sender, EventArgs args)
    {
        if (_scrollOwner is { } owner)
        {
            _scrollChangedEventAttached = false;
            owner.ScrollChanged -= OnScrollChanged;
        }

        if (_rowCache.HasValidLayout && _rowCache.HasPage(FirstVisiblePageNumber))
        {
            EnsureFit(_rowCache.GetRowForPageNumber(FirstVisiblePageNumber));
        }
    }

    /// <summary>Takes in changed rows: pages that were loaded can change the rows, and a layout that fits waits for it.</summary>
    /// <param name="source">The row cache.</param>
    /// <param name="args">The changed rows.</param>
    private void OnRowCacheChanged(object? source, RowCacheChangedEventArgs args)
    {
        if (_savedPivotRow is { } saved)
        {
            RefitSavedPivotRow(saved);
        }

        if (_pageCache.DynamicPageSizes && !LayoutTransformMath.AreClose(_lastRowChangeVerticalOffset, VerticalOffset) && _lastRowChangeExtentWidth < ExtentWidth)
        {
            // Rows that grew wider keep the pages where they are by moving the offset by half of the growth.
            if (_lastRowChangeExtentWidth > 0.0)
            {
                SetHorizontalOffsetInternal(HorizontalOffset + ((ExtentWidth - _lastRowChangeExtentWidth) / Half));
            }

            _lastRowChangeExtentWidth = ExtentWidth;
        }

        _lastRowChangeVerticalOffset = VerticalOffset;
        for (var i = 0; i < args.Changes.Count; i++)
        {
            if (RowCacheChangeIsVisible(args.Changes[i]))
            {
                InvalidateMeasure();
                InvalidateChildMeasure();
            }
        }

        InvalidateDocumentScrollInfo();
    }

    /// <summary>Scales the pages again when the pages of the row that the layout was built around got their real sizes.</summary>
    /// <param name="saved">The saved pivot row.</param>
    private void RefitSavedPivotRow(RowInfo saved)
    {
        if (!RowIsClean(saved))
        {
            return;
        }

        if (_documentLayout.ViewMode is ViewMode.Zoom or ViewMode.SetColumns)
        {
            _savedPivotRow = null;
            return;
        }

        if (saved.FirstPage >= _rowCache.RowCount)
        {
            return;
        }

        var newRow = _rowCache.GetRowForPageNumber(saved.FirstPage);
        if (!LayoutTransformMath.AreClose(newRow.RowSize.Width, saved.RowSize.Width) || !LayoutTransformMath.AreClose(newRow.RowSize.Height, saved.RowSize.Height))
        {
            ApplyViewParameters(newRow);
        }

        _savedPivotRow = null;
    }

    /// <summary>Applies the view mode to a layout that was built, and goes to the page that the layout was built around.</summary>
    /// <param name="source">The row cache.</param>
    /// <param name="args">The event data.</param>
    private void OnRowLayoutCompleted(object? source, RowLayoutCompletedEventArgs args)
    {
        if (args.PivotRowIndex >= _rowCache.RowCount)
        {
            throw new ArgumentOutOfRangeException(nameof(args));
        }

        var pivotRow = _rowCache.GetRow(args.PivotRowIndex);
        _savedPivotRow = !RowIsClean(pivotRow) && _documentLayout.ViewMode != ViewMode.Zoom ? pivotRow : null;
        ApplyViewParameters(pivotRow);
        if (!_firstRowLayout && !_pageJumpAfterLayout)
        {
            MakePageVisible(pivotRow.FirstPage);
        }
        else if (_pageJumpAfterLayout)
        {
            // A jump that waited for the layout.
            MakePageVisible(_pageJumpAfterLayoutPageNumber);
            _pageJumpAfterLayout = false;
        }

        _firstRowLayout = false;
        AttachScrollChanged();
    }

    /// <summary>Listens to the scroll changes of the scroll viewer: the scrollbars that appear can change the viewport, and the fit is checked again then.</summary>
    private void AttachScrollChanged()
    {
        if (!_scrollChangedEventAttached && _scrollOwner is { } owner && _documentLayout.ViewMode is not (ViewMode.Zoom or ViewMode.SetColumns))
        {
            _scrollChangedEventAttached = true;
            owner.ScrollChanged += OnScrollChanged;
        }
    }
}
