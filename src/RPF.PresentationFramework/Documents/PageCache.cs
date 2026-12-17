// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;

namespace MS.Internal.Documents;

/// <summary>
/// Remembers the size of every page of a document. A page whose size is not known has the size of the first page that was loaded, or a letter size before that,
/// and is dirty until it is loaded. Changes of the paginator are taken in at normal priority, as WPF does.
/// </summary>
internal sealed class PageCache
{
    /// <summary>The number of pages the cache has room for at first.</summary>
    private const int DefaultCacheSize = 64;

    /// <summary>The number of changes that a notification usually holds.</summary>
    private const int UsualChangeCount = 2;

    /// <summary>The size of a page before the size of a loaded page is known: a letter page at 96 dots per inch.</summary>
    private static readonly Size InitialDefaultPageSize = new(816, 1056);

    /// <summary>The entry of each page.</summary>
    private readonly List<PageCacheEntry> _cache = [with(capacity: DefaultCacheSize)];

    /// <summary>Tells which pages that were delivered were destroyed before the cache looked at them.</summary>
    private readonly PageDestroyedWatcher _pageDestroyedWatcher = new();

    /// <summary>The paginator that the cache follows.</summary>
    private DynamicDocumentPaginator? _documentPaginator;

    /// <summary>Whether the paginator did background pagination before the cache turned it on.</summary>
    private bool _originalIsBackgroundPaginationEnabled;

    /// <summary>Whether the pages differ in size.</summary>
    private bool _dynamicPageSizes;

    /// <summary>Whether the content flows from right to left.</summary>
    private bool _isContentRightToLeft;

    /// <summary>Whether the paginator finished.</summary>
    private bool _isPaginationCompleted;

    /// <summary>Whether the size of a loaded page is the default page size.</summary>
    private bool _isDefaultSizeKnown;

    /// <summary>The size of a page whose size is not known.</summary>
    private Size _defaultPageSize = InitialDefaultPageSize;

    /// <summary>The size of the page that was loaded last.</summary>
    private Size _lastPageSize;

    /// <summary>Raised when pagination made progress.</summary>
    internal event EventHandler<PaginationProgressEventArgs>? PaginationProgress;

    /// <summary>Raised when pagination is complete.</summary>
    internal event EventHandler? PaginationCompleted;

    /// <summary>Raised when pages of the document changed.</summary>
    internal event EventHandler<PagesChangedEventArgs>? PagesChanged;

    /// <summary>Raised when a page was produced.</summary>
    internal event EventHandler<GetPageCompletedEventArgs>? GetPageCompleted;

    /// <summary>Raised when the cache changed.</summary>
    internal event EventHandler<PageCacheChangedEventArgs>? PageCacheChanged;

    /// <summary>Gets or sets the paginator that the cache follows; setting it clears the cache and starts pagination in the background.</summary>
    internal DynamicDocumentPaginator? Content
    {
        get => _documentPaginator;
        set
        {
            if (ReferenceEquals(_documentPaginator, value))
            {
                return;
            }

            _dynamicPageSizes = false;
            _defaultPageSize = InitialDefaultPageSize;
            _isDefaultSizeKnown = false;
            _isPaginationCompleted = false;
            Detach(_documentPaginator);
            _documentPaginator = value;
            ClearCache();
            Attach(value);
        }
    }

    /// <summary>Gets the number of pages in the cache.</summary>
    internal int PageCount => _cache.Count;

    /// <summary>Gets whether the pages of the document differ in size.</summary>
    internal bool DynamicPageSizes => _dynamicPageSizes;

    /// <summary>Gets whether the content flows from right to left.</summary>
    internal bool IsContentRightToLeft => _isContentRightToLeft;

    /// <summary>Gets whether the paginator finished.</summary>
    internal bool IsPaginationCompleted => _isPaginationCompleted;

    /// <summary>Gets the size of a page.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The size of the page, or an empty size for a page that does not exist.</returns>
    internal Size GetPageSize(int pageNumber) => (uint)pageNumber < (uint)_cache.Count ? _cache[pageNumber].PageSize : new(0, 0);

    /// <summary>Gets whether the size of a page is only a guess.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>Whether the page is dirty; a page that does not exist is.</returns>
    internal bool IsPageDirty(int pageNumber) => (uint)pageNumber >= (uint)_cache.Count || _cache[pageNumber].Dirty;

    /// <summary>
    /// Takes in the size of a page that a page view loaded. A page view of this platform loads a fixed page when it is measured, without the paginator
    /// raising <c>GetPageCompleted</c>, so the view that loaded the page tells the cache. A page that the paginator delivered too is taken in once.
    /// </summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <param name="pageSize">The size of the page.</param>
    internal void OnPageLoaded(int pageNumber, Size pageSize)
    {
        if (pageSize.IsEmpty || pageNumber < 0)
        {
            return;
        }

        ApplyLoadedPage(pageNumber, pageSize);
    }

    /// <summary>Checks the arguments of a range of pages.</summary>
    /// <param name="start">The first page.</param>
    /// <param name="count">The number of pages.</param>
    private static void ValidatePaginationArgs(int start, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
    }

    /// <summary>Stops following a paginator and gives back its background pagination setting.</summary>
    /// <param name="paginator">The paginator, or null.</param>
    private void Detach(DynamicDocumentPaginator? paginator)
    {
        if (paginator is null)
        {
            return;
        }

        paginator.PagesChanged -= OnPagesChanged;
        paginator.GetPageCompleted -= OnGetPageCompleted;
        paginator.PaginationProgress -= OnPaginationProgress;
        paginator.PaginationCompleted -= OnPaginationCompleted;
        paginator.IsBackgroundPaginationEnabled = _originalIsBackgroundPaginationEnabled;
    }

    /// <summary>Starts to follow a paginator: gives it the default page size, turns on its background pagination and takes in the pages it has.</summary>
    /// <param name="paginator">The paginator, or null.</param>
    private void Attach(DynamicDocumentPaginator? paginator)
    {
        if (paginator is null)
        {
            return;
        }

        paginator.PagesChanged += OnPagesChanged;
        paginator.GetPageCompleted += OnGetPageCompleted;
        paginator.PaginationProgress += OnPaginationProgress;
        paginator.PaginationCompleted += OnPaginationCompleted;
        paginator.PageSize = _defaultPageSize;
        _originalIsBackgroundPaginationEnabled = paginator.IsBackgroundPaginationEnabled;
        paginator.IsBackgroundPaginationEnabled = true;
        _isContentRightToLeft = paginator.Source is DependencyObject source && (FlowDirection)source.GetValue(FrameworkElement.FlowDirectionProperty)! != FlowDirection.LeftToRight;

        // Pages that exist already are not announced again by the paginator. WPF takes them in at Normal priority; they are taken in at once here,
        // so that a viewer that gets a document inside a callback of the dispatcher lays its first pages out in the same pass.
        if (paginator.PageCount > 0)
        {
            ApplyPaginationProgress(new(0, paginator.PageCount));
        }

        if (paginator.IsPageCountValid)
        {
            ApplyPaginationCompleted(EventArgs.Empty);
        }
    }

    /// <summary>Starts to take in pagination progress.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="args">The progress.</param>
    private void OnPaginationProgress(object sender, PaginationProgressEventArgs args) =>
        _ = DocumentGridDispatch.Run(Dispatcher.CurrentDispatcher, DispatcherPriority.Normal, () => ApplyPaginationProgress(args));

    /// <summary>Takes in a range of pages that the paginator paginated.</summary>
    /// <param name="args">The progress.</param>
    private void ApplyPaginationProgress(PaginationProgressEventArgs args)
    {
        ValidatePaginationArgs(args.Start, args.Count);
        if (_isPaginationCompleted)
        {
            if (args.Start == 0)
            {
                _isDefaultSizeKnown = false;
                _dynamicPageSizes = false;
            }

            _isPaginationCompleted = false;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(args.Start + args.Count, nameof(args));
        List<PageCacheChange> changes = [with(capacity: UsualChangeCount)];
        if (args.Count > 0)
        {
            if (args.Start >= _cache.Count)
            {
                changes.Add(AddRange(args.Start, args.Count));
            }
            else if (args.Start + args.Count < _cache.Count)
            {
                changes.Add(DirtyRange(args.Start, args.Count));
            }
            else
            {
                // Some of the pages are known and some are new.
                changes.Add(DirtyRange(args.Start, _cache.Count - args.Start));
                changes.Add(AddRange(_cache.Count, args.Count - (_cache.Count - args.Start) + 1));
            }
        }

        // The document can have fewer pages than the cache.
        var pageCount = _documentPaginator?.PageCount ?? 0;
        if (pageCount < _cache.Count)
        {
            changes.Add(new(pageCount, _cache.Count - pageCount, PageCacheChangeType.Remove));
            _cache.RemoveRange(pageCount, _cache.Count - pageCount);
        }

        FirePageCacheChangedEvent(changes);
        PaginationProgress?.Invoke(this, args);
    }

    /// <summary>Starts to take in the end of pagination.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="args">The event data.</param>
    private void OnPaginationCompleted(object? sender, EventArgs args) =>
        _ = DocumentGridDispatch.Run(Dispatcher.CurrentDispatcher, DispatcherPriority.Normal, () => ApplyPaginationCompleted(args));

    /// <summary>Takes in the end of pagination.</summary>
    /// <param name="args">The event data.</param>
    private void ApplyPaginationCompleted(EventArgs args)
    {
        _isPaginationCompleted = true;
        PaginationCompleted?.Invoke(this, args);
    }

    /// <summary>Starts to take in changed pages.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="args">The changed range.</param>
    private void OnPagesChanged(object sender, PagesChangedEventArgs args) =>
        _ = DocumentGridDispatch.Run(Dispatcher.CurrentDispatcher, DispatcherPriority.Normal, () => ApplyPagesChanged(args));

    /// <summary>Takes in changed pages: their sizes are guesses again.</summary>
    /// <param name="args">The changed range.</param>
    private void ApplyPagesChanged(PagesChangedEventArgs args)
    {
        ValidatePaginationArgs(args.Start, args.Count);

        // The range can be larger than the document.
        var adjustedCount = args.Count;
        if (args.Start + args.Count >= _cache.Count || args.Start + args.Count < 0)
        {
            adjustedCount = _cache.Count - args.Start;
        }

        if (adjustedCount > 0)
        {
            FirePageCacheChangedEvent([DirtyRange(args.Start, adjustedCount)]);
        }

        PagesChanged?.Invoke(this, args);
    }

    /// <summary>Starts to take in a page that the paginator produced.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="args">The page.</param>
    private void OnGetPageCompleted(object sender, GetPageCompletedEventArgs args)
    {
        if (args.Cancelled || args.Error is not null || args.DocumentPage == DocumentPage.Missing)
        {
            return;
        }

        _pageDestroyedWatcher.AddPage(args.DocumentPage);
        _ = DocumentGridDispatch.Run(Dispatcher.CurrentDispatcher, DispatcherPriority.Normal, () => ApplyGetPageCompleted(args));
    }

    /// <summary>Takes in a page that the paginator produced, unless it was destroyed in the meantime.</summary>
    /// <param name="args">The page.</param>
    private void ApplyGetPageCompleted(GetPageCompletedEventArgs args)
    {
        var page = args.DocumentPage;
        var pageDestroyed = _pageDestroyedWatcher.IsDestroyed(page);
        _pageDestroyedWatcher.RemovePage(page);
        if (pageDestroyed)
        {
            return;
        }

        if (page.Size.IsEmpty)
        {
            throw new ArgumentOutOfRangeException(nameof(args));
        }

        ApplyLoadedPage(args.PageNumber, page.Size);
        GetPageCompleted?.Invoke(this, args);
    }

    /// <summary>Takes in the size of a page that was produced.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <param name="pageSize">The size of the page.</param>
    private void ApplyLoadedPage(int pageNumber, Size pageSize)
    {
        PageCacheEntry newEntry = new(pageSize, false);
        List<PageCacheChange> changes = [with(capacity: UsualChangeCount)];
        if (pageNumber > _cache.Count - 1)
        {
            changes.Add(AddRange(pageNumber, 1));
        }

        if (UpdateEntry(pageNumber, newEntry) is { } change)
        {
            changes.Add(change);
        }

        // A page of another size than the last loaded page makes the sizes of the pages differ.
        if (_isDefaultSizeKnown && newEntry.PageSize != _lastPageSize)
        {
            _dynamicPageSizes = true;
        }

        _lastPageSize = newEntry.PageSize;
        if (!_isDefaultSizeKnown)
        {
            // The first loaded page gives the size of the pages that are not loaded.
            _defaultPageSize = newEntry.PageSize;
            _isDefaultSizeKnown = true;
            SetDefaultPageSize(true);
        }

        FirePageCacheChangedEvent(changes);
    }

    /// <summary>Gives the pages whose size is not known the default size.</summary>
    /// <param name="dirtyOnly">Whether pages that are not dirty keep their size.</param>
    private void SetDefaultPageSize(bool dirtyOnly)
    {
        List<PageCacheChange> changes = [with(capacity: PageCount)];
        PageCacheEntry newEntry = new(_defaultPageSize, true);
        for (var i = 0; i < _cache.Count; i++)
        {
            if ((_cache[i].Dirty || !dirtyOnly) && UpdateEntry(i, newEntry) is { } change)
            {
                changes.Add(change);
            }
        }

        FirePageCacheChangedEvent(changes);
    }

    /// <summary>Raises <see cref="PageCacheChanged"/> when something changed.</summary>
    /// <param name="changes">The changes.</param>
    private void FirePageCacheChangedEvent(List<PageCacheChange> changes)
    {
        if (changes.Count > 0)
        {
            PageCacheChanged?.Invoke(this, new(changes));
        }
    }

    /// <summary>Adds pages that have the default size.</summary>
    /// <param name="start">The first new page.</param>
    /// <param name="count">The number of new pages.</param>
    /// <returns>The change.</returns>
    private PageCacheChange AddRange(int start, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        // Pages are never skipped: a start past the end starts at the end.
        if (start >= _cache.Count)
        {
            count += start - _cache.Count;
            start = _cache.Count;
        }

        PageCacheEntry newEntry = new(_defaultPageSize, true);
        for (var i = start; i < start + count; i++)
        {
            _cache.Add(newEntry);
        }

        return new(start, count, PageCacheChangeType.Add);
    }

    /// <summary>Replaces an entry.</summary>
    /// <param name="index">The page number.</param>
    /// <param name="newEntry">The new entry.</param>
    /// <returns>The change, or null when the entry did not change.</returns>
    private PageCacheChange? UpdateEntry(int index, PageCacheEntry newEntry)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _cache.Count);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (newEntry.PageSize == _cache[index].PageSize && newEntry.Dirty == _cache[index].Dirty)
        {
            return null;
        }

        _cache[index] = newEntry;
        return new(index, 1, PageCacheChangeType.Update);
    }

    /// <summary>Gives pages the default size and marks them as dirty.</summary>
    /// <param name="start">The first page.</param>
    /// <param name="count">The number of pages.</param>
    /// <returns>The change.</returns>
    private PageCacheChange DirtyRange(int start, int count)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(start, _cache.Count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _cache.Count - start);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        PageCacheEntry newEntry = new(_defaultPageSize, true);
        for (var i = start; i < start + count; i++)
        {
            _cache[i] = newEntry;
        }

        return new(start, count, PageCacheChangeType.Update);
    }

    /// <summary>Removes all pages.</summary>
    private void ClearCache()
    {
        if (_cache.Count == 0)
        {
            return;
        }

        PageCacheChange change = new(0, _cache.Count, PageCacheChangeType.Remove);
        _cache.Clear();
        FirePageCacheChangedEvent([change]);
    }
}
