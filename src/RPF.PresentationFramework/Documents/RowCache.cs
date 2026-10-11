// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/RowCache.cs.
using System.Windows;

namespace MS.Internal.Documents;

/// <summary>
/// Computes and caches the layout of the pages of a whole document in rows. The grid asks it which rows are in view and how large the document is; it follows the
/// <see cref="PageCache"/>, so a row changes when the size of a page becomes known.
/// </summary>
internal sealed class RowCache
{
    /// <summary>The number of digits to which offsets are rounded when a row is looked up, so that scaling does not leave rows that are in view by a hundredth of a pixel.</summary>
    private const int FindOffsetPrecision = 2;

    /// <summary>The fraction of a pixel of overlap that a row needs to count as in view.</summary>
    private const double VisibleDelta = 0.5;

    /// <summary>The distance in pixels above which a row ends before an offset in a way that cannot be lost by the rounding of the look up.</summary>
    private const double SkipMargin = 1.0;

    /// <summary>The number of rows the cache has room for at first.</summary>
    private const int DefaultRowCacheSize = 32;

    /// <summary>The message of the error of a change of a layout that does not exist.</summary>
    private const string NoLayoutMessage = "The row cache cannot change a layout that does not exist.";

    /// <summary>The rows of the layout, in order.</summary>
    private readonly List<RowInfo> _rowCache = [with(capacity: DefaultRowCacheSize)];

    /// <summary>The page cache that gives the page sizes.</summary>
    private PageCache? _pageCache;

    /// <summary>The page that the last requested layout is built around.</summary>
    private int _layoutPivotPage;

    /// <summary>The number of columns of the row of the pivot page in the last requested layout.</summary>
    private int _layoutColumns;

    /// <summary>The index of the row of the pivot page.</summary>
    private int _pivotRowIndex;

    /// <summary>Whether a layout was asked for before there were pages to lay out.</summary>
    private bool _isLayoutRequested;

    /// <summary>Whether a layout has been computed.</summary>
    private bool _isLayoutCompleted;

    /// <summary>Whether the rows reflect a layout that was asked for.</summary>
    private bool _hasValidLayout;

    /// <summary>Raised when the rows changed for any reason.</summary>
    internal event EventHandler<RowCacheChangedEventArgs>? RowCacheChanged;

    /// <summary>Raised when a new row layout has been computed.</summary>
    internal event EventHandler<RowLayoutCompletedEventArgs>? RowLayoutCompleted;

    /// <summary>Gets or sets the page cache that gives the page sizes; setting it clears the rows.</summary>
    internal PageCache? PageCache
    {
        get => _pageCache;
        set
        {
            _rowCache.Clear();
            _isLayoutCompleted = false;
            _isLayoutRequested = false;
            if (_pageCache is not null)
            {
                _pageCache.PageCacheChanged -= OnPageCacheChanged;
                _pageCache.PaginationCompleted -= OnPaginationCompleted;
            }

            _pageCache = value;
            if (_pageCache is not null)
            {
                _pageCache.PageCacheChanged += OnPageCacheChanged;
                _pageCache.PaginationCompleted += OnPaginationCompleted;
            }
        }
    }

    /// <summary>Gets the number of rows of the layout.</summary>
    internal int RowCount => _rowCache.Count;

    /// <summary>Gets or sets the space below each page; a change lays the rows out again.</summary>
    internal double VerticalPageSpacing
    {
        get;
        set
        {
            value = Math.Max(value, 0);
            if (LayoutTransformMath.AreClose(value, VerticalPageSpacing))
            {
                return;
            }

            field = value;
            RecalcLayoutForScaleOrSpacing();
        }
    }

    /// <summary>Gets or sets the space beside each page; a change lays the rows out again.</summary>
    internal double HorizontalPageSpacing
    {
        get;
        set
        {
            value = Math.Max(value, 0);
            if (LayoutTransformMath.AreClose(value, HorizontalPageSpacing))
            {
                return;
            }

            field = value;
            RecalcLayoutForScaleOrSpacing();
        }
    }

    /// <summary>Gets or sets the scale of the layout; a change lays the rows out again.</summary>
    internal double Scale
    {
        get;
        set
        {
            if (LayoutTransformMath.AreClose(Scale, value))
            {
                return;
            }

            field = value;
            RecalcLayoutForScaleOrSpacing();
        }
    } = 1.0;

    /// <summary>Gets the height of the layout.</summary>
    internal double ExtentHeight { get; private set; }

    /// <summary>Gets the width of the layout.</summary>
    internal double ExtentWidth { get; private set; }

    /// <summary>Gets a value indicating whether the rows reflect a layout that was asked for.</summary>
    internal bool HasValidLayout => _hasValidLayout;

    /// <summary>Gets the number of the last page in the rows, or -1 when there are no rows.</summary>
    private int LastPageInCache
    {
        get
        {
            if (_rowCache.Count == 0)
            {
                return -1;
            }

            var lastRow = _rowCache[^1];
            return lastRow.FirstPage + lastRow.PageCount - 1;
        }
    }

    /// <summary>Gets the page cache, which every layout needs.</summary>
    private PageCache RequiredPageCache => _pageCache ?? throw new InvalidOperationException("The row cache has no page cache.");

    /// <summary>Gets the row at an index.</summary>
    /// <param name="index">The index of the row.</param>
    /// <returns>The row.</returns>
    internal RowInfo GetRow(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _rowCache.Count);
        return _rowCache[index];
    }

    /// <summary>Gets whether the rows hold a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>Whether a row holds the page.</returns>
    internal bool HasPage(int pageNumber) => pageNumber >= 0 && pageNumber <= LastPageInCache;

    /// <summary>Gets the row that holds a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The row.</returns>
    internal RowInfo GetRowForPageNumber(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, LastPageInCache);
        return _rowCache[GetRowIndexForPageNumber(pageNumber)];
    }

    /// <summary>Gets the index of the row that holds a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The index of the row.</returns>
    internal int GetRowIndexForPageNumber(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageNumber, LastPageInCache);

        // The rows hold the pages in order without gaps, so the row is found by its first page.
        var low = 0;
        var high = _rowCache.Count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) >> 1);
            var row = _rowCache[middle];
            if (pageNumber < row.FirstPage)
            {
                high = middle - 1;
            }
            else if (pageNumber >= row.FirstPage + row.PageCount)
            {
                low = middle + 1;
            }
            else
            {
                return middle;
            }
        }

        // The layout cannot be trusted when a page is in no row.
        throw new InvalidOperationException("The page is not in the row layout.");
    }

    /// <summary>Gets the index of the row that is at a vertical offset.</summary>
    /// <param name="offset">The vertical offset.</param>
    /// <returns>The index of the row, or zero when there are no rows.</returns>
    internal int GetRowIndexForVerticalOffset(double offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, ExtentHeight);
        if (_rowCache.Count == 0)
        {
            return 0;
        }

        // Rounding the offsets to a hundredth of a pixel avoids the roundoff errors that scaling leaves.
        var roundedOffset = Math.Round(offset, FindOffsetPrecision);
        for (var i = FindFirstRowEndingAfter(roundedOffset - SkipMargin); i < _rowCache.Count; i++)
        {
            var rowOffset = Math.Round(_rowCache[i].VerticalOffset, FindOffsetPrecision);
            var rowHeight = Math.Round(_rowCache[i].RowSize.Height, FindOffsetPrecision);

            // A row looks as if it has no height when the page heights are so large that the rounding loses it.
            var rowHasZeroHeight = LayoutTransformMath.AreClose(rowOffset, rowOffset + rowHeight);

            // A row without height is only the row at an offset that is the offset of the row.
            if (rowHasZeroHeight && LayoutTransformMath.AreClose(roundedOffset, rowOffset))
            {
                return i;
            }

            if (roundedOffset >= rowOffset && roundedOffset < rowOffset + rowHeight)
            {
                // The bottom of the row has to be in view: when it is not, the next row is the one that is looked for, unless this is the last row.
                return WithinVisibleDelta(rowOffset + rowHeight, roundedOffset) || i == _rowCache.Count - 1 ? i : i + 1;
            }
        }

        // The offset that is the height of the document is in the last row: each row starts where the one above it ends, so none of them contains the very end.
        // Any other offset that no row contains leaves the layout inconsistent, which is not fatal: the last row is the answer.
        return _rowCache.Count - 1;
    }

    /// <summary>Gets the first row that is in view and the number of rows that follow it and are in view.</summary>
    /// <param name="startOffset">The offset of the top of the view.</param>
    /// <param name="endOffset">The offset of the bottom of the view.</param>
    /// <param name="startRowIndex">Receives the index of the first row in view.</param>
    /// <param name="rowCount">Receives the number of rows in view.</param>
    internal void GetVisibleRowIndices(double startOffset, double endOffset, out int startRowIndex, out int rowCount)
    {
        startRowIndex = 0;
        rowCount = 0;
        ArgumentOutOfRangeException.ThrowIfLessThan(endOffset, startOffset);

        // Offsets that are out of range show no rows, and neither does an empty layout.
        if (startOffset < 0 || startOffset > ExtentHeight || _rowCache.Count == 0)
        {
            return;
        }

        startRowIndex = GetRowIndexForVerticalOffset(startOffset);
        rowCount = 1;
        startOffset = Math.Round(startOffset, FindOffsetPrecision);
        endOffset = Math.Round(endOffset, FindOffsetPrecision);

        // Rows follow until the end of the document or the first row that is not in view, or is in view by a fraction of a pixel.
        for (var i = startRowIndex + 1; i < _rowCache.Count; i++)
        {
            var rowOffset = Math.Round(_rowCache[i].VerticalOffset, FindOffsetPrecision);
            if (rowOffset >= endOffset || !WithinVisibleDelta(endOffset, rowOffset))
            {
                break;
            }

            rowCount++;
        }
    }

    /// <summary>Applies the scale and the page spacing to the rows again without changing which pages are in a row.</summary>
    internal void RecalcLayoutForScaleOrSpacing()
    {
        _ = RequiredPageCache;
        ExtentWidth = 0.0;
        ExtentHeight = 0.0;
        var currentOffset = 0.0;
        for (var i = 0; i < _rowCache.Count; i++)
        {
            var currentRow = _rowCache[i];
            var pageCount = currentRow.PageCount;
            currentRow.ClearPages();
            currentRow.VerticalOffset = currentOffset;
            for (var j = currentRow.FirstPage; j < currentRow.FirstPage + pageCount; j++)
            {
                currentRow.AddPage(GetScaledPageSize(j));
            }

            ExtentWidth = Math.Max(currentRow.RowSize.Width, ExtentWidth);
            currentOffset += currentRow.RowSize.Height;
            ExtentHeight += currentRow.RowSize.Height;
        }

        RaiseRowCacheChanged([new(0, _rowCache.Count)]);
    }

    /// <summary>
    /// Lays the rows out again around a page: the row of the pivot page gets a number of columns and the pages around it follow. When there are not enough pages yet,
    /// the layout waits for them and <see cref="RowLayoutCompleted"/> is raised then.
    /// </summary>
    /// <param name="pivotPage">The page that the rows are built around.</param>
    /// <param name="columns">The number of columns of the row of the pivot page.</param>
    internal void RecalcRows(int pivotPage, int columns)
    {
        var pageCache = RequiredPageCache;
        ArgumentOutOfRangeException.ThrowIfNegative(pivotPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pivotPage, pageCache.PageCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        _layoutColumns = columns;
        _layoutPivotPage = pivotPage;
        _hasValidLayout = false;

        // Without enough pages for the first row the layout waits: the columns and the pivot page are kept for when pages arrive.
        if (pageCache.PageCount < _layoutColumns)
        {
            if (!pageCache.IsPaginationCompleted || pageCache.PageCount == 0)
            {
                _isLayoutRequested = true;
                _isLayoutCompleted = false;
                return;
            }

            // Pagination is done and there are fewer pages than columns: the row gets all pages and the first page is the pivot.
            _layoutColumns = Math.Max(1, Math.Min(_layoutColumns, pageCache.PageCount));
            _layoutPivotPage = 0;
        }

        ExtentHeight = 0.0;
        ExtentWidth = 0.0;
        _pivotRowIndex = pageCache.DynamicPageSizes
            ? RecalcRowsForDynamicPageSizes(_layoutPivotPage, _layoutColumns)
            : RecalcRowsForFixedPageSizes(_layoutPivotPage, _layoutColumns);
        _isLayoutCompleted = true;
        _isLayoutRequested = false;
        _hasValidLayout = true;

        // The pivot row index lets the listener keep the pivot row in view.
        RowLayoutCompleted?.Invoke(this, new(_pivotRowIndex));
        RaiseRowCacheChanged([new(0, _rowCache.Count)]);
    }

    /// <summary>Gets whether two offsets are visibly different: more than a fraction of a pixel apart.</summary>
    /// <param name="offset1">The first offset.</param>
    /// <param name="offset2">The second offset.</param>
    /// <returns>Whether the first offset is more than the visible delta below the second.</returns>
    private static bool WithinVisibleDelta(double offset1, double offset2) => offset1 - offset2 > VisibleDelta;

    /// <summary>Raises <see cref="RowCacheChanged"/>.</summary>
    /// <param name="changes">The changed ranges of rows.</param>
    private void RaiseRowCacheChanged(List<RowCacheChange> changes) => RowCacheChanged?.Invoke(this, new(changes));

    /// <summary>Finds the first row that ends further down than an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The index of the row, or the number of rows when every row ends above the offset.</returns>
    private int FindFirstRowEndingAfter(double offset)
    {
        var low = 0;
        var high = _rowCache.Count;
        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            var row = _rowCache[middle];
            if (row.VerticalOffset + row.RowSize.Height < offset)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>Lays the rows out for a document whose pages differ in size: as many pages as fit the width of the pivot row go on a row.</summary>
    /// <param name="pivotPage">The page that the other rows are laid out around.</param>
    /// <param name="columns">The number of columns of the row of the pivot page.</param>
    /// <returns>The index of the row of the pivot page.</returns>
    private int RecalcRowsForDynamicPageSizes(int pivotPage, int columns)
    {
        var pageCache = RequiredPageCache;
        ArgumentOutOfRangeException.ThrowIfNegative(pivotPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pivotPage, pageCache.PageCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);

        // The pivot row has to have the requested number of columns, so a pivot page near the end moves back.
        if (pivotPage + columns > pageCache.PageCount)
        {
            pivotPage = Math.Max(0, pageCache.PageCount - columns);
        }

        _rowCache.Clear();

        // The pivot row gives the width of all other rows.
        var pivotRow = CreateFixedRow(pivotPage, columns);
        var pivotRowWidth = pivotRow.RowSize.Width;

        // The rows above the pivot are built from the pivot up, so that the pages that were fitted on the pivot row are the ones that are on it.
        List<RowInfo> tempRows = [with(capacity: pivotPage / columns)];
        var currentPage = pivotPage;
        while (currentPage > 0)
        {
            var newRow = CreateDynamicRow(currentPage - 1, pivotRowWidth, false);
            currentPage = newRow.FirstPage;
            tempRows.Add(newRow);
        }

        for (var i = tempRows.Count - 1; i >= 0; i--)
        {
            AddRow(tempRows[i]);
        }

        var pivotRowIndex = _rowCache.Count;
        AddRow(pivotRow);

        // The rows below the pivot follow to the end of the document.
        currentPage = pivotPage + columns;
        while (currentPage < pageCache.PageCount)
        {
            var newRow = CreateDynamicRow(currentPage, pivotRowWidth, true);
            currentPage += newRow.PageCount;
            AddRow(newRow);
        }

        return pivotRowIndex;
    }

    /// <summary>Creates a row of as many pages as fit a width.</summary>
    /// <param name="startPage">The first page to put on the row, or the last one when the row is built backwards.</param>
    /// <param name="rowWidth">The width of the row.</param>
    /// <param name="createForward">Whether the row takes the next pages or the previous ones.</param>
    /// <returns>The row.</returns>
    private RowInfo CreateDynamicRow(int startPage, double rowWidth, bool createForward)
    {
        var pageCache = RequiredPageCache;
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startPage, pageCache.PageCount);
        RowInfo newRow = new();

        // A row has at least one page, even when it is wider than the width.
        newRow.AddPage(GetScaledPageSize(startPage));
        while (true)
        {
            Size pageSize;
            if (createForward)
            {
                pageSize = GetScaledPageSize(startPage + newRow.PageCount);
                if (startPage + newRow.PageCount >= pageCache.PageCount || newRow.RowSize.Width + pageSize.Width > rowWidth)
                {
                    break;
                }
            }
            else
            {
                pageSize = GetScaledPageSize(startPage - newRow.PageCount);
                if (startPage < newRow.PageCount || newRow.RowSize.Width + pageSize.Width > rowWidth)
                {
                    break;
                }
            }

            newRow.AddPage(pageSize);
            if (newRow.PageCount == DocumentViewerConstants.MaximumMaxPagesAcross)
            {
                break;
            }
        }

        newRow.FirstPage = createForward ? startPage : startPage - (newRow.PageCount - 1);
        return newRow;
    }

    /// <summary>Lays the rows out for a document whose pages have one size: every row has the same number of pages.</summary>
    /// <param name="startPage">The page whose row is looked for.</param>
    /// <param name="columns">The number of pages on a row.</param>
    /// <returns>The index of the row of the start page.</returns>
    private int RecalcRowsForFixedPageSizes(int startPage, int columns)
    {
        var pageCache = RequiredPageCache;
        ArgumentOutOfRangeException.ThrowIfNegative(startPage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(startPage, pageCache.PageCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        _rowCache.Clear();
        for (var i = 0; i < pageCache.PageCount; i += columns)
        {
            AddRow(CreateFixedRow(i, columns));
        }

        return GetRowIndexForPageNumber(startPage);
    }

    /// <summary>Creates a row of a number of pages.</summary>
    /// <param name="startPage">The first page on the row.</param>
    /// <param name="columns">The number of pages on the row; the row has fewer when the document ends.</param>
    /// <returns>The row.</returns>
    private RowInfo CreateFixedRow(int startPage, int columns)
    {
        var pageCache = RequiredPageCache;
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(startPage, pageCache.PageCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        RowInfo newRow = new() { FirstPage = startPage };
        for (var i = startPage; i < startPage + columns && i <= pageCache.PageCount - 1; i++)
        {
            newRow.AddPage(GetScaledPageSize(i));
        }

        return newRow;
    }

    /// <summary>Adds pages to the rows, on the last row while the width of the pivot row allows it and on new rows after that.</summary>
    /// <param name="startPage">The first page to add.</param>
    /// <param name="count">The number of pages to add.</param>
    /// <returns>The change of the rows.</returns>
    private RowCacheChange AddPageRange(int startPage, int count)
    {
        if (!_isLayoutCompleted)
        {
            throw new InvalidOperationException(NoLayoutMessage);
        }

        var currentPage = startPage;
        var lastPage = startPage + count;

        // Pages must not be skipped: a start page past the end of the layout starts at the page after the last one.
        if (startPage > LastPageInCache + 1)
        {
            currentPage = LastPageInCache + 1;
        }

        var lastRow = _rowCache[^1];
        var pageSize = GetScaledPageSize(currentPage);
        var pivotRow = GetRow(_pivotRowIndex);
        var lastRowUpdated = false;
        while (currentPage < lastPage && lastRow.RowSize.Width + pageSize.Width <= pivotRow.RowSize.Width)
        {
            lastRow.AddPage(pageSize);
            currentPage++;
            pageSize = GetScaledPageSize(currentPage);
            lastRowUpdated = true;
        }

        int startRow;
        var rowCount = 0;
        if (lastRowUpdated)
        {
            startRow = _rowCache.Count - 1;
            UpdateRow(startRow, lastRow);
        }
        else
        {
            startRow = _rowCache.Count;
        }

        while (currentPage < lastPage)
        {
            RowInfo newRow = new() { FirstPage = currentPage };
            do
            {
                pageSize = GetScaledPageSize(currentPage);
                newRow.AddPage(pageSize);
                currentPage++;
            }
            while (newRow.RowSize.Width + pageSize.Width <= pivotRow.RowSize.Width && currentPage < lastPage);

            AddRow(newRow);
            rowCount++;
        }

        return new(startRow, rowCount);
    }

    /// <summary>Adds a row at the end of the layout and grows the extent.</summary>
    /// <param name="newRow">The row.</param>
    private void AddRow(RowInfo newRow)
    {
        if (_rowCache.Count == 0)
        {
            newRow.VerticalOffset = 0.0;
            ExtentWidth = newRow.RowSize.Width;
        }
        else
        {
            // The row starts where the last row ends.
            var lastRow = _rowCache[^1];
            newRow.VerticalOffset = lastRow.VerticalOffset + lastRow.RowSize.Height;
            ExtentWidth = Math.Max(newRow.RowSize.Width, ExtentWidth);
        }

        ExtentHeight += newRow.RowSize.Height;
        _rowCache.Add(newRow);
    }

    /// <summary>Takes the sizes of pages that the page cache changed into the rows that hold them. Rows below a row that changed in height move.</summary>
    /// <param name="startPage">The first page that changed.</param>
    /// <param name="count">The number of pages that changed.</param>
    /// <returns>The change of the rows.</returns>
    private RowCacheChange UpdatePageRange(int startPage, int count)
    {
        if (!_isLayoutCompleted)
        {
            throw new InvalidOperationException(NoLayoutMessage);
        }

        var startRowIndex = GetRowIndexForPageNumber(startPage);
        var rowIndex = startRowIndex;
        var currentPage = startPage;
        while (currentPage < startPage + count && rowIndex < _rowCache.Count)
        {
            var currentRow = _rowCache[rowIndex];
            RowInfo updatedRow = new() { VerticalOffset = currentRow.VerticalOffset, FirstPage = currentRow.FirstPage };
            for (var i = currentRow.FirstPage; i < currentRow.FirstPage + currentRow.PageCount; i++)
            {
                updatedRow.AddPage(GetScaledPageSize(i));
            }

            UpdateRow(rowIndex, updatedRow);
            currentPage = updatedRow.FirstPage + updatedRow.PageCount;
            rowIndex++;
        }

        return new(startRowIndex, rowIndex - startRowIndex);
    }

    /// <summary>Replaces a row. A change of height moves the rows below it and the extent, a change of width can change the extent.</summary>
    /// <param name="index">The index of the row.</param>
    /// <param name="newRow">The new row.</param>
    private void UpdateRow(int index, RowInfo newRow)
    {
        if (!_isLayoutCompleted)
        {
            throw new InvalidOperationException(NoLayoutMessage);
        }

        if (index > _rowCache.Count)
        {
            return;
        }

        var oldRowInfo = _rowCache[index];
        _rowCache[index] = newRow;
        if (!LayoutTransformMath.AreClose(oldRowInfo.RowSize.Height, newRow.RowSize.Height))
        {
            // Every row below moves by the difference.
            var delta = newRow.RowSize.Height - oldRowInfo.RowSize.Height;
            for (var i = index + 1; i < _rowCache.Count; i++)
            {
                _rowCache[i].VerticalOffset += delta;
            }

            ExtentHeight += delta;
        }

        if (newRow.RowSize.Width > ExtentWidth)
        {
            ExtentWidth = newRow.RowSize.Width;
        }
        else if (!LayoutTransformMath.AreClose(oldRowInfo.RowSize.Width, newRow.RowSize.Width))
        {
            // The row can have been the widest one: the extent is the widest row again.
            ExtentWidth = 0;
            for (var i = 0; i < _rowCache.Count; i++)
            {
                ExtentWidth = Math.Max(_rowCache[i].RowSize.Width, ExtentWidth);
            }
        }
    }

    /// <summary>Removes the pages from a page to the end, and the rows that held only those.</summary>
    /// <param name="startPage">The first page to remove.</param>
    /// <returns>The change of the rows.</returns>
    private RowCacheChange TrimPageRange(int startPage)
    {
        var rowIndex = GetRowIndexForPageNumber(startPage);
        var oldRow = GetRow(rowIndex);

        // A row that keeps pages is built again without the removed ones.
        if (oldRow.FirstPage < startPage)
        {
            RowInfo updatedRow = new() { VerticalOffset = oldRow.VerticalOffset, FirstPage = oldRow.FirstPage };
            for (var i = oldRow.FirstPage; i < startPage; i++)
            {
                updatedRow.AddPage(GetScaledPageSize(i));
            }

            UpdateRow(rowIndex, updatedRow);
            rowIndex++;
        }

        var removeCount = _rowCache.Count - rowIndex;
        if (rowIndex < _rowCache.Count)
        {
            _rowCache.RemoveRange(rowIndex, removeCount);
        }

        // The extent ends where the last row that is left ends. WPF sets it to the offset of the row that was trimmed, which loses the height of a row that keeps pages.
        ExtentHeight = _rowCache.Count == 0 ? 0 : _rowCache[^1].VerticalOffset + _rowCache[^1].RowSize.Height;

        // The widest row can be among the removed ones.
        ExtentWidth = 0;
        for (var i = 0; i < _rowCache.Count; i++)
        {
            ExtentWidth = Math.Max(_rowCache[i].RowSize.Width, ExtentWidth);
        }

        return new(rowIndex, removeCount);
    }

    /// <summary>Gets the size of a page with the scale and the spacing applied.</summary>
    /// <param name="pageNumber">The zero-based page number; a page that does not exist has no size but the spacing.</param>
    /// <returns>The size of the page with its spacing.</returns>
    private Size GetScaledPageSize(int pageNumber)
    {
        var pageSize = RequiredPageCache.GetPageSize(pageNumber);
        if (pageSize.IsEmpty)
        {
            pageSize = new(0, 0);
        }

        pageSize.Width *= Scale;
        pageSize.Height *= Scale;
        pageSize.Width += HorizontalPageSpacing;
        pageSize.Height += VerticalPageSpacing;
        return pageSize;
    }

    /// <summary>Adds, updates or removes rows as the pages of the page cache change.</summary>
    /// <param name="sender">The page cache.</param>
    /// <param name="args">The changes.</param>
    private void OnPageCacheChanged(object? sender, PageCacheChangedEventArgs args)
    {
        if (_isLayoutCompleted)
        {
            ApplyPageCacheChanges(args);
        }
        else if (_isLayoutRequested)
        {
            // A layout was asked for when there were not enough pages: it can be built now.
            RecalcRows(_layoutPivotPage, _layoutColumns);
        }
    }

    /// <summary>Follows changes of the page cache with the rows of a layout that exists.</summary>
    /// <param name="args">The changes.</param>
    private void ApplyPageCacheChanges(PageCacheChangedEventArgs args)
    {
        var pageCache = RequiredPageCache;
        List<RowCacheChange> changes = [with(capacity: args.Changes.Count)];
        for (var i = 0; i < args.Changes.Count; i++)
        {
            var pageChange = args.Changes[i];
            if (pageChange.Type is PageCacheChangeType.Add or PageCacheChangeType.Update)
            {
                ApplyAddOrUpdate(pageChange, changes);
            }
            else if (pageChange.Type == PageCacheChangeType.Remove)
            {
                ApplyRemove(pageCache, changes);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(args));
            }
        }

        RaiseRowCacheChanged(changes);
    }

    /// <summary>Follows pages that were removed: a shorter document trims the rows that held them.</summary>
    /// <param name="pageCache">The page cache.</param>
    /// <param name="changes">Receives the changes of the rows.</param>
    private void ApplyRemove(PageCache pageCache, List<RowCacheChange> changes)
    {
        if (pageCache.PageCount - 1 < LastPageInCache)
        {
            changes.Add(TrimPageRange(pageCache.PageCount));
        }

        // With fewer pages than the requested columns left the layout starts over from the first page.
        if (_rowCache.Count <= 1 && (_rowCache.Count == 0 || _rowCache[0].PageCount < _layoutColumns))
        {
            RecalcRows(0, _layoutColumns);
        }
    }

    /// <summary>Follows a range of pages that were added or whose size changed.</summary>
    /// <param name="pageChange">The change of the pages.</param>
    /// <param name="changes">Receives the changes of the rows.</param>
    private void ApplyAddOrUpdate(PageCacheChange pageChange, List<RowCacheChange> changes)
    {
        if (pageChange.Start > LastPageInCache)
        {
            // Pages past the end of the layout add rows.
            changes.Add(AddPageRange(pageChange.Start, pageChange.Count));
        }
        else if (pageChange.Start + pageChange.Count - 1 <= LastPageInCache)
        {
            // Pages that all are in the layout change the rows they are in.
            changes.Add(UpdatePageRange(pageChange.Start, pageChange.Count));
        }
        else
        {
            // The first pages are in the layout and the others are new.
            changes.Add(UpdatePageRange(pageChange.Start, LastPageInCache - pageChange.Start));
            changes.Add(AddPageRange(LastPageInCache + 1, pageChange.Count - (LastPageInCache - pageChange.Start)));
        }
    }

    /// <summary>Builds a layout that was waiting when pagination ended, with fewer columns than were asked for if the document is too short.</summary>
    /// <param name="sender">The page cache.</param>
    /// <param name="args">The event data.</param>
    private void OnPaginationCompleted(object? sender, EventArgs args)
    {
        if (_isLayoutRequested)
        {
            RecalcRows(_layoutPivotPage, _layoutColumns);
        }
    }
}
