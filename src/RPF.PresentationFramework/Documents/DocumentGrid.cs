// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>
/// The content of the scroll viewer of a document viewer. It lays the pages of the document out in rows, as a continuous grid, and scrolls and scales them. Only the pages of the
/// rows that are in view have page views. The sizes of the pages come from the <see cref="PageCache"/> and the rows from the <see cref="RowCache"/>.
/// The text view of the pages in view (<see cref="MultiPageTextView"/>) brings the selection and the caret into view and keeps the selection in the middle of a zoom.
/// </summary>
internal sealed partial class DocumentGrid : FrameworkElement, IDocumentScrollInfo
{
    /// <summary>The index of the background among the visual children.</summary>
    private const int BackgroundVisualIndex = 0;

    /// <summary>The index of the first page among the visual children.</summary>
    private const int FirstPageVisualIndex = 1;

    /// <summary>The distance of a line step.</summary>
    private const double LineScrollAmount = 16.0;

    /// <summary>The size that a dimension without a limit gets.</summary>
    private const double DefaultConstraintSize = 250.0;

    /// <summary>The number of times that the measure takes in pages that were loaded while the pages were measured.</summary>
    private const int MaximumMeasurePasses = 8;

    /// <summary>The number that no page has, which says that no page is waited for.</summary>
    private const int NoPage = -1;

    /// <summary>The number of pages that a pass of pages in view usually has.</summary>
    private const int UsualVisiblePages = 8;

    /// <summary>The half of a distance.</summary>
    private const double Half = 2.0;

    /// <summary>The size that a dimension without a limit gets.</summary>
    private static readonly Size DefaultConstraint = new(DefaultConstraintSize, DefaultConstraintSize);

    /// <summary>The sizes of the pages.</summary>
    private readonly PageCache _pageCache = new();

    /// <summary>The rows of the layout.</summary>
    private readonly RowCache _rowCache = new();

    /// <summary>The pages that were loaded while the grid was measured and are not yet taken into the page cache.</summary>
    private readonly List<LoadedPage> _loadedPages = [with(capacity: UsualVisiblePages)];

    /// <summary>The visual children: the background and the grid pages in view.</summary>
    private VisualCollection _childrenCollection = null!;

    /// <summary>The views of the pages in view.</summary>
    private ReadOnlyCollection<DocumentPageView>? _pageViews;

    /// <summary>The viewer that hosts the grid.</summary>
    private DocumentViewer? _documentViewerOwner;

    /// <summary>The scroll viewer that scrolls the grid.</summary>
    private ScrollViewer? _scrollOwner;

    /// <summary>The scrolled distance from the left.</summary>
    private double _horizontalOffset;

    /// <summary>The scrolled distance from the top.</summary>
    private double _verticalOffset;

    /// <summary>The height of the visible region.</summary>
    private double _viewportHeight;

    /// <summary>The width of the visible region.</summary>
    private double _viewportWidth;

    /// <summary>The index of the first row in view.</summary>
    private int _firstVisibleRow;

    /// <summary>The number of rows in view.</summary>
    private int _visibleRowCount;

    /// <summary>The number of the first page in view.</summary>
    private int _firstVisiblePageNumber;

    /// <summary>The number of the last page in view.</summary>
    private int _lastVisiblePageNumber;

    /// <summary>The number of pages on a row, as the viewer asked for.</summary>
    private int _maxPagesAcross = 1;

    /// <summary>The size that the grid was last arranged to.</summary>
    private Size _previousConstraint;

    /// <summary>The way the pages are laid out.</summary>
    private DocumentLayout _documentLayout = new(1, ViewMode.SetColumns);

    /// <summary>The number of layouts that were queued and did not run yet.</summary>
    private int _documentLayoutsPending;

    /// <summary>The row that the layout was built around while its pages were not loaded, which is laid out again when they are.</summary>
    private RowInfo? _savedPivotRow;

    /// <summary>The width of the extent when the rows changed last.</summary>
    private double _lastRowChangeExtentWidth;

    /// <summary>The vertical offset when the rows changed last.</summary>
    private double _lastRowChangeVerticalOffset;

    /// <summary>Whether a layout was asked for that waits for the viewport to have a size.</summary>
    private bool _isLayoutRequested;

    /// <summary>Whether a page is brought into view after the layout is complete.</summary>
    private bool _pageJumpAfterLayout;

    /// <summary>The page to bring into view after the layout is complete.</summary>
    private int _pageJumpAfterLayoutPageNumber;

    /// <summary>Whether the first layout of the rows did not complete yet.</summary>
    private bool _firstRowLayout = true;

    /// <summary>Whether the grid listens to the scroll changes of the scroll viewer.</summary>
    private bool _scrollChangedEventAttached;

    /// <summary>The background, which receives mouse input over the whole grid.</summary>
    private Border? _documentGridBackground;

    /// <summary>Whether the pages show a border.</summary>
    private bool _showPageBorders = true;

    /// <summary>The number of measure calls that are on the stack, while which page loads wait for the end of the measure.</summary>
    private int _measureNesting;

    /// <summary>Initializes a new instance of the <see cref="DocumentGrid"/> class.</summary>
    internal DocumentGrid() => Initialize();

    /// <summary>The ways to lay the pages out.</summary>
    private enum ViewMode
    {
        /// <summary>A number of pages on a row, at the scale that was set.</summary>
        SetColumns = 0,

        /// <summary>A number of pages on a row, scaled to fit the region.</summary>
        FitColumns,

        /// <summary>A page as wide as the region.</summary>
        PageWidth,

        /// <summary>A page as tall as the region.</summary>
        PageHeight,

        /// <summary>All pages in view.</summary>
        Thumbnails,

        /// <summary>A scale that was set.</summary>
        Zoom,

        /// <summary>A horizontal offset that was set while a layout was pending.</summary>
        SetHorizontalOffset,

        /// <summary>A vertical offset that was set while a layout was pending.</summary>
        SetVerticalOffset,
    }

    /// <summary>The state of the update of the visual tree while the pages that are in view are put in order.</summary>
    private enum VisualTreeModificationState
    {
        /// <summary>The pages in front of the first page that stays.</summary>
        BeforeExisting = 0,

        /// <summary>The pages that stay.</summary>
        DuringExisting,

        /// <summary>The pages after the last page that stays.</summary>
        AfterExisting,
    }

    /// <inheritdoc/>
    public DynamicDocumentPaginator? Content
    {
        get => _pageCache.Content;
        set
        {
            if (ReferenceEquals(value, _pageCache.Content))
            {
                return;
            }

            ReplaceContent(value);
        }
    }

    /// <inheritdoc/>
    public int PageCount => _pageCache.PageCount;

    /// <inheritdoc/>
    public int FirstVisiblePageNumber => _firstVisiblePageNumber;

    /// <inheritdoc/>
    public double Scale => _rowCache.Scale;

    /// <inheritdoc/>
    public int MaxPagesAcross => _maxPagesAcross;

    /// <inheritdoc/>
    public double VerticalPageSpacing
    {
        get => _rowCache.VerticalPageSpacing;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _rowCache.VerticalPageSpacing = value;
        }
    }

    /// <inheritdoc/>
    public double HorizontalPageSpacing
    {
        get => _rowCache.HorizontalPageSpacing;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _rowCache.HorizontalPageSpacing = value;
        }
    }

    /// <inheritdoc/>
    public bool ShowPageBorders
    {
        get => _showPageBorders;
        set
        {
            if (_showPageBorders == value)
            {
                return;
            }

            _showPageBorders = value;
            ApplyPageBorders(value);
        }
    }

    /// <inheritdoc/>
    public bool LockViewModes { get; set; }

    /// <inheritdoc/>
    public ReadOnlyCollection<DocumentPageView>? PageViews => _pageViews;

    /// <inheritdoc/>
    public ScrollViewer ScrollOwner
    {
        get => _scrollOwner!;
        set
        {
            _scrollOwner = value;
            InvalidateDocumentScrollInfo();
        }
    }

    /// <inheritdoc/>
    public DocumentViewer? DocumentViewerOwner
    {
        get => _documentViewerOwner;
        set => _documentViewerOwner = value;
    }

    /// <summary>Gets the number of visual children: the background and the pages in view.</summary>
    protected override int VisualChildrenCount => _childrenCollection.Count;

    /// <summary>Gets a value indicating whether the viewport has a size.</summary>
    private bool IsViewportNonzero => _viewportWidth > 0.0 && _viewportHeight > 0.0;

    /// <summary>Gets the smallest scale of the current view mode.</summary>
    private double CurrentMinimumScale =>
        _documentLayout.ViewMode == ViewMode.Thumbnails ? DocumentViewerConstants.MinimumThumbnailsScale : DocumentViewerConstants.MinimumScale;

    /// <summary>Releases the pages when the grid leaves the visual tree or joins another.</summary>
    /// <param name="oldParent">The previous parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        if (VisualTreeHelper.GetParent(this) is not null)
        {
            ResetVisualTree(false);
        }
    }

    /// <summary>Gets a visual child.</summary>
    /// <param name="index">The index of the child.</param>
    /// <returns>The child.</returns>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _childrenCollection.Count);
        return _childrenCollection[index];
    }

    /// <summary>Measures the pages that are in view.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size that the grid takes.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var constraint = double.IsInfinity(availableSize.Width) || double.IsInfinity(availableSize.Height) ? DefaultConstraint : availableSize;
        _measureNesting++;
        try
        {
            for (var pass = 0; pass < MaximumMeasurePasses; pass++)
            {
                RecalculateVisualPages(VerticalOffset, constraint);
                MeasureChildren(constraint);

                // Pages that were loaded in this pass can have another size than the page cache guessed: the rows are laid out again with their sizes and the pages that are in view can change.
                if (!ApplyLoadedPages())
                {
                    break;
                }
            }
        }
        finally
        {
            _measureNesting--;
        }

        return constraint;
    }

    /// <summary>Arranges the pages that are in view in their rows.</summary>
    /// <param name="finalSize">The size that the grid gets.</param>
    /// <returns>The size that the grid takes.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        UpdateViewport(finalSize);
        if (IsViewportNonzero && ExecutePendingLayoutRequests())
        {
            _ = MeasureOverride(finalSize);
        }

        if (_previousConstraint != finalSize)
        {
            _previousConstraint = finalSize;
            InvalidateDocumentScrollInfo();
        }

        if (_childrenCollection.Count == 0)
        {
            return finalSize;
        }

        ((UIElement)_childrenCollection[BackgroundVisualIndex]).Arrange(new(default, finalSize));
        ArrangePages();
        if (AdornerLayer.GetAdornerLayer(this) is { } layer && layer.HasAdorners(this))
        {
            layer.Update(this);
        }

        return finalSize;
    }

    /// <summary>Starts to show another paginator: forgets the pages of the old one and lays the rows out again.</summary>
    /// <param name="value">The paginator, or null.</param>
    private void ReplaceContent(DynamicDocumentPaginator? value)
    {
        if (_pageCache.Content is { } old)
        {
            old.GetPageNumberCompleted -= OnGetPageNumberCompleted;
        }

        DetachScrollChanged();
        _pageCache.Content = value;
        if (value is not null)
        {
            value.GetPageNumberCompleted += OnGetPageNumberCompleted;
        }

        _loadedPages.Clear();
        CancelPendingMakeVisible();
        ResetTextView();
        ResetVisualTree(false);
        ResetPageViewCollection();
        _firstVisiblePageNumber = 0;
        _lastVisiblePageNumber = 0;
        _lastRowChangeExtentWidth = 0.0;
        _lastRowChangeVerticalOffset = 0.0;
        if (_documentLayout.ViewMode == ViewMode.Thumbnails)
        {
            _documentLayout.ViewMode = ViewMode.SetColumns;
        }

        // WPF queues this at Input priority. It is applied at once here: it waits for a viewport that has a size, and the arrange pass runs it then.
        UpdateDocumentLayout(_documentLayout);
        InvalidateMeasure();
        InvalidateDocumentScrollInfo();
    }

    /// <summary>Stops listening to the scroll changes of the scroll viewer.</summary>
    private void DetachScrollChanged()
    {
        if (_scrollOwner is { } owner)
        {
            owner.ScrollChanged -= OnScrollChanged;
        }

        _scrollChangedEventAttached = false;
    }

    /// <summary>Creates the visual children and listens to the rows.</summary>
    private void Initialize()
    {
        _childrenCollection = new(this);
        _rowCache.PageCache = _pageCache;
        _rowCache.RowCacheChanged += OnRowCacheChanged;
        _rowCache.RowLayoutCompleted += OnRowLayoutCompleted;
    }

    /// <summary>Shows or hides the borders of the pages in view.</summary>
    /// <param name="show">Whether the borders show.</param>
    private void ApplyPageBorders(bool show)
    {
        for (var i = FirstPageVisualIndex; i < _childrenCollection.Count; i++)
        {
            if (_childrenCollection[i] is DocumentGridPage page)
            {
                page.ShowPageBorders = show;
            }
        }
    }

    /// <summary>Takes in a new size of the viewport, and applies the view mode to the rows again when the view is locked.</summary>
    /// <param name="finalSize">The size that the grid gets.</param>
    private void UpdateViewport(Size finalSize)
    {
        if (LayoutTransformMath.AreClose(_viewportHeight, finalSize.Height) && LayoutTransformMath.AreClose(_viewportWidth, finalSize.Width))
        {
            return;
        }

        _viewportWidth = finalSize.Width;
        _viewportHeight = finalSize.Height;
        if (LockViewModes && IsViewLoaded() && _rowCache.HasValidLayout && _rowCache.HasPage(_firstVisiblePageNumber))
        {
            ApplyViewParameters(_rowCache.GetRowForPageNumber(_firstVisiblePageNumber));
            _ = MeasureOverride(finalSize);
        }
    }

    /// <summary>Measures the visual children.</summary>
    /// <param name="constraint">The size of the grid.</param>
    private void MeasureChildren(Size constraint)
    {
        var scale = Scale;
        for (var i = 0; i < _childrenCollection.Count; i++)
        {
            if (i == BackgroundVisualIndex)
            {
                ((Border)_childrenCollection[i]).Measure(constraint);
                continue;
            }

            var page = (DocumentGridPage)_childrenCollection[i];
            if (page.IsMeasureValid)
            {
                continue;
            }

            var pageSize = _pageCache.GetPageSize(page.PageNumber);
            pageSize = new(pageSize.Width * scale, pageSize.Height * scale);
            page.Measure(pageSize);

            // A page that was loaded by the measure can have another size than the cache guessed.
            var newPageSize = _pageCache.GetPageSize(page.PageNumber);
            newPageSize = new(newPageSize.Width * scale, newPageSize.Height * scale);
            if (!LayoutTransformMath.AreClose(newPageSize.Width, pageSize.Width) || !LayoutTransformMath.AreClose(newPageSize.Height, pageSize.Height))
            {
                page.Measure(newPageSize);
            }
        }
    }

    /// <summary>Arranges the pages of the rows that are in view.</summary>
    private void ArrangePages()
    {
        var scale = Scale;
        var visualChild = FirstPageVisualIndex;
        for (var row = _firstVisibleRow; row < _firstVisibleRow + _visibleRowCount; row++)
        {
            CalculateRowOffsets(row, out var rowLeft, out var rowTop);
            var currentRow = _rowCache.GetRow(row);
            for (var page = currentRow.FirstPage; page < currentRow.FirstPage + currentRow.PageCount; page++)
            {
                if (visualChild > _childrenCollection.Count - 1)
                {
                    throw new InvalidOperationException("The visual tree of the document grid is out of sync with its rows.");
                }

                var pageSize = _pageCache.GetPageSize(page);
                pageSize = new(pageSize.Width * scale, pageSize.Height * scale);
                var pageOffset = _pageCache.IsContentRightToLeft
                    ? new Point(Math.Max(ViewportWidth, ExtentWidth) - (rowLeft + pageSize.Width), rowTop)
                    : new Point(rowLeft, rowTop);
                ((UIElement)_childrenCollection[visualChild]).Arrange(new(pageOffset, pageSize));
                rowLeft += pageSize.Width + HorizontalPageSpacing;
                visualChild++;
            }
        }
    }

    /// <summary>Gets where a row starts: the rows are centered, and the last row of pages of one size starts at the left of the other rows.</summary>
    /// <param name="row">The index of the row.</param>
    /// <param name="left">Receives the horizontal offset of the row in the grid.</param>
    /// <param name="top">Receives the vertical offset of the row in the grid.</param>
    private void CalculateRowOffsets(int row, out double left, out double top)
    {
        var currentRow = _rowCache.GetRow(row);
        var centerWidth = Math.Max(ViewportWidth, ExtentWidth);
        var rowWidth = row == _rowCache.RowCount - 1 && !_pageCache.DynamicPageSizes ? ExtentWidth : currentRow.RowSize.Width;
        left = ((centerWidth - rowWidth) / Half) + (HorizontalPageSpacing / Half) - HorizontalOffset;
        top = ExtentHeight > ViewportHeight
            ? currentRow.VerticalOffset + (VerticalPageSpacing / Half) - VerticalOffset
            : currentRow.VerticalOffset + ((ViewportHeight - ExtentHeight) / Half) + (VerticalPageSpacing / Half);
    }

    /// <summary>Tells the scroll viewer and the viewer that the extent, the viewport, the offsets or the pages in view changed.</summary>
    private void InvalidateDocumentScrollInfo()
    {
        _scrollOwner?.InvalidateScrollInfo();
        _documentViewerOwner?.InvalidateDocumentScrollInfo();
    }

    /// <summary>Tells the viewer that the page views changed.</summary>
    private void InvalidatePageViews()
    {
        if (_documentViewerOwner is not { } owner)
        {
            return;
        }

        owner.InvalidatePageViewsInternal();
        _ = owner.ApplyTemplate();
    }

    /// <summary>Asks the viewer for new page views by forgetting the old ones.</summary>
    private void ResetPageViewCollection()
    {
        _pageViews = null;
        UpdateTextViewPages();
        InvalidatePageViews();
    }

    /// <summary>A page that a page view loaded, with its size.</summary>
    /// <param name="PageNumber">The zero-based page number.</param>
    /// <param name="Size">The size of the page.</param>
    private readonly record struct LoadedPage(int PageNumber, Size Size);

    /// <summary>The way that the pages are laid out and the request that made it.</summary>
    private sealed class DocumentLayout
    {
        /// <summary>Initializes a new instance of the <see cref="DocumentLayout"/> class for a number of columns.</summary>
        /// <param name="columns">The number of pages on a row.</param>
        /// <param name="viewMode">The way to lay the pages out.</param>
        internal DocumentLayout(int columns, ViewMode viewMode)
        {
            Columns = columns;
            ViewMode = viewMode;
        }

        /// <summary>Initializes a new instance of the <see cref="DocumentLayout"/> class for an offset.</summary>
        /// <param name="offset">The offset.</param>
        /// <param name="viewMode">The offset that is set.</param>
        internal DocumentLayout(double offset, ViewMode viewMode)
        {
            Columns = 1;
            Offset = offset;
            ViewMode = viewMode;
        }

        /// <summary>Gets or sets the way to lay the pages out.</summary>
        internal ViewMode ViewMode { get; set; }

        /// <summary>Gets or sets the number of pages on a row.</summary>
        internal int Columns { get; set; }

        /// <summary>Gets the offset that is set.</summary>
        internal double Offset { get; }
    }
}
