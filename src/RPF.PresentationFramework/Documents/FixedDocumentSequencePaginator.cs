// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Composes synchronous pagination and notifications from inline fixed documents.</summary>
/// <param name="owner">The sequence that owns this paginator.</param>
internal sealed class FixedDocumentSequencePaginator(FixedDocumentSequence owner) : DynamicDocumentPaginator, IServiceProvider
{
    /// <summary>The default US Letter width in device independent units.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The default US Letter height in device independent units.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>Tracks outstanding callers by their operation identifiers.</summary>
    private readonly Dictionary<object, PageRequest> _requests = [];

    /// <summary>Tracks sequence pages with an outstanding child request.</summary>
    private readonly HashSet<int> _pendingPages = [];

    /// <inheritdoc/>
    public override bool IsPageCountValid => GetPageCountValidity();

    /// <inheritdoc/>
    public override int PageCount => CountPages();

    /// <inheritdoc/>
    public override Size PageSize { get; set; } = new(DefaultPageWidth, DefaultPageHeight);

    /// <inheritdoc/>
    public override IDocumentPaginatorSource Source => owner;

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType) => ((IServiceProvider)owner).GetService(serviceType);

    /// <inheritdoc/>
    public override DocumentPage GetPage(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        foreach (var reference in owner.References)
        {
            if (GetPaginator(reference) is not { } paginator)
            {
                continue;
            }

            if (pageNumber < paginator.PageCount)
            {
                var page = paginator.GetPage(pageNumber);
                return new SequencePage(owner, paginator, page);
            }

            if (!paginator.IsPageCountValid)
            {
                break;
            }

            pageNumber -= paginator.PageCount;
        }

        return DocumentPage.Missing;
    }

    /// <inheritdoc/>
    public override ContentPosition GetObjectPosition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        foreach (var reference in owner.References)
        {
            if (GetPaginator(reference) is not { } paginator)
            {
                continue;
            }

            var position = paginator.GetObjectPosition(value);
            if (!ReferenceEquals(position, ContentPosition.Missing))
            {
                return new FixedDocumentSequencePaginationPosition(reference, position);
            }
        }

        return ContentPosition.Missing;
    }

    /// <inheritdoc/>
    public override int GetPageNumber(ContentPosition contentPosition)
    {
        ArgumentNullException.ThrowIfNull(contentPosition);
        if (contentPosition is not FixedDocumentSequencePaginationPosition position)
        {
            throw new ArgumentException("The content position is not a fixed-document sequence pagination position.");
        }

        // WPF retains a missing reference for inline page positions and fails here when it is resolved.
        var child = GetPaginator(position.Reference!)!;
        var childPage = child.GetPageNumber(position.ChildPosition);
        return GetGlobalPageNumber(child, childPage, out var total) ?? total;
    }

    /// <inheritdoc/>
    public override ContentPosition GetPagePosition(DocumentPage page) => page is SequencePage sequencePage
        ? sequencePage.ContentPosition!
        : ContentPosition.Missing;

    /// <inheritdoc/>
    public override void GetPageAsync(int pageNumber, object userState)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentNullException.ThrowIfNull(userState);
        var request = new PageRequest(pageNumber, userState);
        _requests[userState] = request;
        _ = owner.Dispatcher.BeginInvoke(Threading.DispatcherPriority.Background, new Action(() => StartRequest(request)));
    }

    /// <inheritdoc/>
    public override void CancelAsync(object userState)
    {
        ArgumentNullException.ThrowIfNull(userState);
        if (!_requests.TryGetValue(userState, out var request))
        {
            return;
        }

        request.Cancelled = true;
        request.Paginator?.CancelAsync(request);
    }

    /// <summary>Publishes the appended document's page range.</summary>
    /// <param name="reference">The appended reference.</param>
    [SuppressMessage("Design", "SST2409", Justification = "WPF FixedDocumentSequence throws ApplicationException when a document reference contains no document.")]
    [SuppressMessage("Usage", "CA2201", Justification = "WPF FixedDocumentSequence throws ApplicationException when a document reference contains no document.")]
    internal void ReferenceAppended(DocumentReference reference)
    {
        var count = PageCount;
        var paginator = GetPaginator(reference) ?? throw new ApplicationException("The document reference does not contain a fixed document.");
        var addedPages = paginator.PageCount;
        if (addedPages <= 0)
        {
            return;
        }

        var start = count - addedPages;
        OnPaginationProgress(new(start, addedPages));
        OnPagesChanged(new(start, addedPages));
    }

    /// <summary>Translates a global page number into a child paginator and a child page number.</summary>
    /// <param name="pageNumber">The global page number.</param>
    /// <param name="childPaginator">Receives the child paginator that holds the page.</param>
    /// <param name="childPageNumber">Receives the page number within the child.</param>
    /// <returns>Whether the page falls inside a child whose predecessors are fully paginated.</returns>
    internal bool TranslatePageNumber(int pageNumber, out DynamicDocumentPaginator? childPaginator, out int childPageNumber)
    {
        childPaginator = null;
        childPageNumber = 0;
        foreach (var reference in owner.References)
        {
            childPaginator = GetPaginator(reference);
            if (childPaginator is null)
            {
                continue;
            }

            childPageNumber = pageNumber;
            if (childPaginator.PageCount > childPageNumber)
            {
                return true;
            }

            if (!childPaginator.IsPageCountValid)
            {
                break;
            }

            pageNumber -= childPaginator.PageCount;
        }

        return false;
    }

    /// <summary>Loads the reference and preserves WPF's repeated inline-document event subscriptions.</summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The child paginator, or null.</returns>
    internal DynamicDocumentPaginator? GetPaginator(DocumentReference reference)
    {
        if (reference.CurrentlyLoadedDoc is { } loaded)
        {
            return loaded.DocumentPaginator as DynamicDocumentPaginator;
        }

        var paginator = reference.GetDocument(false)?.DocumentPaginator as DynamicDocumentPaginator;
        if (paginator is not null)
        {
            paginator.PaginationProgress += OnChildProgress;
            paginator.PaginationCompleted += OnChildCompleted;
            paginator.PagesChanged += OnChildPagesChanged;
        }

        return paginator;
    }

    /// <summary>Publishes the sequence initialization boundary when children are complete.</summary>
    internal void SequenceInitialized()
    {
        if (!IsPageCountValid)
        {
            return;
        }

        OnPaginationCompleted(EventArgs.Empty);
    }

    /// <summary>Determines whether initialization and child pagination are complete.</summary>
    /// <returns>Whether the sequence page count is final.</returns>
    private bool GetPageCountValidity()
    {
            if (!owner.IsInitialized)
            {
                return false;
            }

            foreach (var reference in owner.References)
            {
                if (GetPaginator(reference)?.IsPageCountValid != true)
                {
                    return false;
                }
            }

            return true;
    }

    /// <summary>Counts pages through the first child whose pagination is incomplete.</summary>
    /// <returns>The currently known page count.</returns>
    private int CountPages()
    {
            var count = 0;
            foreach (var reference in owner.References)
            {
                if (GetPaginator(reference) is not { } paginator)
                {
                    continue;
                }

                count += paginator.PageCount;
                if (!paginator.IsPageCountValid)
                {
                    break;
                }
            }

            return count;
    }

    /// <summary>Finds a child page's global page number.</summary>
    /// <param name="child">The child paginator.</param>
    /// <param name="page">The child page index.</param>
    /// <param name="total">The accumulated page count when the child is absent.</param>
    /// <returns>The global page index, or null for a detached child.</returns>
    private int? GetGlobalPageNumber(object? child, int page, out int total)
    {
        total = 0;
        foreach (var reference in owner.References)
        {
            if (GetPaginator(reference) is not { } paginator)
            {
                continue;
            }

            if (ReferenceEquals(paginator, child))
            {
                return total + page;
            }

            total += paginator.PageCount;
        }

        return null;
    }

    /// <summary>Translates child pagination progress to sequence coordinates.</summary>
    /// <param name="sender">The child paginator.</param>
    /// <param name="e">The child progress.</param>
    private void OnChildProgress(object? sender, PaginationProgressEventArgs e)
    {
        if (GetGlobalPageNumber(sender, e.Start, out _) is not { } start)
        {
            return;
        }

        OnPaginationProgress(new(start, e.Count));
    }

    /// <summary>Translates child page changes to sequence coordinates.</summary>
    /// <param name="sender">The child paginator.</param>
    /// <param name="e">The changed range.</param>
    private void OnChildPagesChanged(object? sender, PagesChangedEventArgs e) =>
        OnPagesChanged(GetGlobalPageNumber(sender, e.Start, out _) is { } start ? new(start, e.Count) : new(PageCount, int.MaxValue));

    /// <summary>Publishes completion when the sequence and all children are initialized.</summary>
    /// <param name="sender">The child paginator.</param>
    /// <param name="e">The completion data.</param>
    private void OnChildCompleted(object? sender, EventArgs e)
    {
        SequenceInitialized();
        if (!IsPageCountValid)
        {
            return;
        }

        owner.NavigateAfterPagination();
    }

    /// <summary>Translates and dispatches an outstanding page request.</summary>
    /// <param name="request">The request.</param>
    private void StartRequest(PageRequest request)
    {
        if (request.Cancelled)
        {
            CompleteUntranslatedRequest(request);
            return;
        }

        var page = request.PageNumber;
        foreach (var reference in owner.References)
        {
            if (GetPaginator(reference) is not { } paginator)
            {
                continue;
            }

            if (page < paginator.PageCount)
            {
                request.Paginator = paginator;
                if (request.Cancelled)
                {
                    break;
                }

                if (_pendingPages.Add(request.PageNumber))
                {
                    paginator.GetPageCompleted += OnChildPageCompleted;
                    paginator.GetPageAsync(page, request);
                }

                return;
            }

            if (!paginator.IsPageCountValid)
            {
                break;
            }

            page -= paginator.PageCount;
        }

        CompleteUntranslatedRequest(request);
    }

    /// <summary>Completes a request that was cancelled or could not be translated.</summary>
    /// <param name="request">The request.</param>
    private void CompleteUntranslatedRequest(PageRequest request)
    {
        OnGetPageCompleted(new(DocumentPage.Missing, request.PageNumber, null, true, request.UserState));
        _ = _requests.Remove(request.UserState);
    }

    /// <summary>Completes every caller sharing a sequence page request.</summary>
    /// <param name="sender">The child paginator.</param>
    /// <param name="e">The child result.</param>
    private void OnChildPageCompleted(object sender, GetPageCompletedEventArgs e)
    {
        var completed = (PageRequest)e.UserState!;
        _ = _pendingPages.Remove(completed.PageNumber);
        var page = DocumentPage.Missing;
        var pageNumber = completed.PageNumber;
        if (!e.Cancelled && e.Error is null && !ReferenceEquals(e.DocumentPage, DocumentPage.Missing))
        {
            page = new SequencePage(owner, completed.Paginator!, e.DocumentPage);
            pageNumber = GetGlobalPageNumber(sender, e.PageNumber, out var total) ?? total;
        }

        if (e.Cancelled)
        {
            return;
        }

        NotifyPageRequests(completed, page, pageNumber, e.Error);
    }

    /// <summary>Notifies matching callers before removing their dictionary entries.</summary>
    /// <param name="completed">The completed child request.</param>
    /// <param name="page">The sequence page.</param>
    /// <param name="pageNumber">The translated page number.</param>
    /// <param name="error">The child error.</param>
    private void NotifyPageRequests(PageRequest completed, DocumentPage page, int pageNumber, Exception? error)
    {
        var notified = new List<object>();
        try
        {
            foreach (var pair in _requests)
            {
                var request = pair.Value;
                if (request.PageNumber == completed.PageNumber)
                {
                    notified.Add(pair.Key);
                    OnGetPageCompleted(new(page, pageNumber, error, request.Cancelled, request.UserState));
                }
            }
        }
        finally
        {
            foreach (var state in notified)
            {
                _ = _requests.Remove(state);
            }
        }
    }

    /// <summary>Stores one caller's sequence page request.</summary>
    /// <param name="pageNumber">The global page number.</param>
    /// <param name="userState">The caller state.</param>
    private sealed class PageRequest(int pageNumber, object userState)
    {
        /// <summary>Gets the requested sequence page.</summary>
        internal int PageNumber { get; } = pageNumber;

        /// <summary>Gets the caller state.</summary>
        internal object UserState { get; } = userState;

        /// <summary>Gets or sets the translated child paginator.</summary>
        internal DynamicDocumentPaginator? Paginator { get; set; }

        /// <summary>Gets or sets whether cancellation was requested.</summary>
        internal bool Cancelled { get; set; }
    }

    /// <summary>Snapshots child page geometry without transferring ownership of the child page.</summary>
    /// <param name="sequence">The sequence that created the page.</param>
    /// <param name="paginator">The paginator that created the child page.</param>
    /// <param name="page">The child page.</param>
    private sealed class SequencePage(FixedDocumentSequence sequence, DynamicDocumentPaginator paginator, DocumentPage page)
        : DocumentPage(FixedDocumentPaginator.GetRawVisual(page), page.Size, page.BleedBox, page.ContentBox), IServiceProvider
    {
        /// <inheritdoc/>
        public override Visual Visual
        {
            get
            {
                if (!IsLaidOut)
                {
                    IsLaidOut = true;
                    if (base.Visual is UIElement element)
                    {
                        element.Measure(Size);
                        element.Arrange(new(Size));
                    }
                }

                return base.Visual;
            }
        }

        /// <summary>Gets a new sequence position for the child page's text position.</summary>
        internal ContentPosition? ContentPosition => paginator.GetPagePosition(page) is FixedDocumentPaginationPosition position
            ? new FixedDocumentSequencePaginationPosition(FindReference(), position)
            : null;

        /// <summary>Gets or sets whether the wrapper's first visual-access layout has occurred.</summary>
        private bool IsLaidOut { get; set; }

        /// <inheritdoc/>
        object? IServiceProvider.GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            // WPF's recognized internal ITextView service is not available yet.
            return null;
        }

        /// <summary>Finds the currently loaded reference for the child paginator's document.</summary>
        /// <returns>The reference, or null if the document is no longer source-loaded.</returns>
        private DocumentReference? FindReference()
        {
            foreach (var candidate in sequence.References)
            {
                if (ReferenceEquals(candidate.CurrentlyLoadedDoc, paginator.Source))
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
