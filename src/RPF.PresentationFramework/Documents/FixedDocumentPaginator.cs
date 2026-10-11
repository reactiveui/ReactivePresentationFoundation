// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides synchronous layout of the document's inline fixed pages.</summary>
/// <param name="owner">The owning document.</param>
internal sealed class FixedDocumentPaginator(FixedDocument owner) : DynamicDocumentPaginator, IServiceProvider
{
    /// <summary>The default US Letter page width in device independent units.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The default US Letter page height in device independent units.</summary>
    private const double DefaultPageHeight = 1056;

    /// <summary>Tracks each caller's outstanding request.</summary>
    private readonly Dictionary<object, PageRequest> _requests = [];

    /// <summary>Tracks page-root requests shared by callers.</summary>
    private readonly HashSet<PageContent> _pendingPages = [];

    /// <inheritdoc/>
    public override bool IsPageCountValid => owner.IsInitialized;

    /// <inheritdoc/>
    public override int PageCount => owner.Pages.Count;

    /// <inheritdoc/>
    public override Size PageSize { get; set; } = new(DefaultPageWidth, DefaultPageHeight);

    /// <inheritdoc/>
    public override IDocumentPaginatorSource Source => owner;

    /// <inheritdoc/>
    [SuppressMessage("Design", "SST2409", Justification = "WPF FixedDocument wraps page-root InvalidOperationException and ApplicationException in ApplicationException.")]
    [SuppressMessage("Usage", "CA2201", Justification = "WPF FixedDocument wraps page-root InvalidOperationException and ApplicationException in ApplicationException.")]
    public override DocumentPage GetPage(int pageNumber)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        if (pageNumber >= PageCount)
        {
            return DocumentPage.Missing;
        }

        FixedPage? page;
        try
        {
            page = owner.Pages[pageNumber].GetPageRoot(false);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ApplicationException)
        {
            throw new ApplicationException($"An error occurred while retrieving page {pageNumber}.", exception);
        }

        if (page is null)
        {
            return DocumentPage.Missing;
        }

        var size = ResolveSize(page);
        var result = new FixedDocumentPage(owner, pageNumber, page, size);
        page.Measure(size);
        page.Arrange(new(size));
        return result;
    }

    /// <inheritdoc/>
    public override ContentPosition GetObjectPosition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not DependencyObject element)
        {
            throw new ArgumentException("FixedDocument expects a DependencyObject.");
        }

        if (ReferenceEquals(element, owner) && PageCount > 0)
        {
            return new FixedDocumentPaginationPosition(owner, 0);
        }

        while (element is not null)
        {
            if (element is FixedPage page)
            {
                for (var index = 0; index < owner.Pages.Count; index++)
                {
                    if (owner.Pages[index].IsOwnerOf(page))
                    {
                        return new FixedDocumentPaginationPosition(owner, index);
                    }
                }
            }

            element = LogicalTreeHelper.GetParent(element);
        }

        return ContentPosition.Missing;
    }

    /// <inheritdoc/>
    public override int GetPageNumber(ContentPosition contentPosition)
    {
        ArgumentNullException.ThrowIfNull(contentPosition);
        if (contentPosition is FixedDocumentPaginationPosition position)
        {
            return position.PageNumber;
        }

        // A position of the text of the document is a content position in WPF; its page is the page of the text container.
        return contentPosition is FixedTextPointer pointer && ReferenceEquals(((ITextPointer)pointer).TextContainer, owner.FixedContainer)
            ? owner.FixedContainer.GetPageNumber(pointer)
            : throw new ArgumentException("The content position is not a fixed-document pagination position.");
    }

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType) => ((IServiceProvider)owner).GetService(serviceType);

    /// <inheritdoc/>
    public override ContentPosition GetPagePosition(DocumentPage page) => page is FixedDocumentPage fixedPage
        ? fixedPage.Position
        : ContentPosition.Missing;

    /// <inheritdoc/>
    public override void GetPageAsync(int pageNumber, object userState)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        ArgumentNullException.ThrowIfNull(userState);
        if (pageNumber >= PageCount)
        {
            OnGetPageCompleted(new(DocumentPage.Missing, pageNumber, null, false, userState));
            return;
        }

        var request = new PageRequest(owner.Pages[pageNumber], pageNumber, userState);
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
        request.Content.GetPageRootAsyncCancel();
    }

    /// <summary>Gets the raw fixed page without triggering deferred visual-access layout.</summary>
    /// <param name="page">The child document page.</param>
    /// <returns>The page visual.</returns>
    internal static Visual GetRawVisual(DocumentPage page) => page is FixedDocumentPage fixedPage ? fixedPage.RawPage : page.Visual;

    /// <summary>Publishes progress, followed by a change notification for initialized documents.</summary>
    /// <param name="index">The appended page index.</param>
    internal void PageAppended(int index)
    {
        OnPaginationProgress(new(index, 1));
        if (!IsPageCountValid)
        {
            return;
        }

        OnPagesChanged(new(index, 1));
    }

    /// <summary>Publishes the document initialization boundary.</summary>
    /// <param name="e">The initialization data.</param>
    internal void DocumentInitialized(EventArgs e) => OnPaginationCompleted(e);

    /// <summary>Lays a page out at its size, as WPF's text builder does before it reads the text of a page, whose glyph positions come from the layout.</summary>
    /// <param name="page">The page.</param>
    internal void LayOutPage(FixedPage page)
    {
        var size = ResolveSize(page);
        page.Measure(size);
        page.Arrange(new(size));
    }

    /// <summary>Resolves unspecified dimensions using the paginator's physical defaults.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The physical page size.</returns>
    private Size ResolveSize(FixedPage page)
    {
        if (double.IsNaN(page.Width))
        {
            page.Width = PageSize.Width;
        }

        if (double.IsNaN(page.Height))
        {
            page.Height = PageSize.Height;
        }

        return new(page.Width, page.Height);
    }

    /// <summary>Begins one coalesced page-root request on the document dispatcher.</summary>
    /// <param name="request">The queued caller request.</param>
    private void StartRequest(PageRequest request)
    {
        if (!_pendingPages.Add(request.Content))
        {
            return;
        }

        request.Content.GetPageRootCompleted += OnPageRootCompleted;
        request.Content.GetPageRootAsync(false);
        if (!request.Cancelled)
        {
            return;
        }

        request.Content.GetPageRootAsyncCancel();
    }

    /// <summary>Publishes the result to every outstanding caller for the completed page.</summary>
    /// <param name="sender">The page content.</param>
    /// <param name="e">The page-root completion data.</param>
    private void OnPageRootCompleted(object sender, GetPageRootCompletedEventArgs e)
    {
        var content = (PageContent)sender;
        content.GetPageRootCompleted -= OnPageRootCompleted;
        _ = _pendingPages.Remove(content);
        var completed = new List<object>();
        try
        {
            foreach (var pair in _requests)
            {
                var request = pair.Value;
                if (!ReferenceEquals(request.Content, content))
                {
                    continue;
                }

                completed.Add(pair.Key);
                var result = DocumentPage.Missing;
                if (!request.Cancelled && !e.Cancelled && e.Error is null && e.Result is { } page)
                {
                    result = new FixedDocumentPage(owner, request.PageNumber, page, ResolveSize(page));
                }

                OnGetPageCompleted(new(result, request.PageNumber, e.Error, request.Cancelled, request.UserState));
            }
        }
        finally
        {
            foreach (var state in completed)
            {
                _ = _requests.Remove(state);
            }
        }
    }

    /// <summary>Stores one asynchronous request and its cancellation state.</summary>
    /// <param name="content">The page content.</param>
    /// <param name="pageNumber">The requested page number.</param>
    /// <param name="userState">The caller's identifier.</param>
    private sealed class PageRequest(PageContent content, int pageNumber, object userState)
    {
        /// <summary>Gets the page content.</summary>
        internal PageContent Content { get; } = content;

        /// <summary>Gets the requested page number.</summary>
        internal int PageNumber { get; } = pageNumber;

        /// <summary>Gets the caller's identifier.</summary>
        internal object UserState { get; } = userState;

        /// <summary>Gets or sets whether cancellation was requested.</summary>
        internal bool Cancelled { get; set; }
    }

    /// <summary>Retains fixed-page geometry while deferring the first visual-access layout.</summary>
    /// <param name="document">The originating document.</param>
    /// <param name="pageNumber">The originating page index.</param>
    /// <param name="page">The fixed page.</param>
    /// <param name="size">The resolved physical size.</param>
    private sealed class FixedDocumentPage(FixedDocument document, int pageNumber, FixedPage page, Size size) : DocumentPage(page, size, new Rect(size), new Rect(size)), IServiceProvider
    {
        /// <summary>Tracks whether the visual getter has forced layout.</summary>
        private bool _laidOut;

        /// <inheritdoc/>
        public override Visual Visual
        {
            get
            {
                EnsureLayout();
                return base.Visual;
            }
        }

        /// <summary>Gets the raw fixed page without forcing layout.</summary>
        internal FixedPage RawPage { get; } = page;

        /// <summary>Gets a fresh opaque page boundary in the originating document.</summary>
        internal ContentPosition Position => new FixedDocumentPaginationPosition(document, pageNumber);

        /// <inheritdoc/>
        object? IServiceProvider.GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);
            return serviceType == typeof(ITextView) ? document.FixedContainer.GetTextView(pageNumber) : null;
        }

        /// <summary>Forces layout on the first visual access.</summary>
        private void EnsureLayout()
        {
            if (_laidOut)
            {
                return;
            }

            _laidOut = true;
            if (base.Visual is not UIElement element)
            {
                return;
            }

            element.Measure(Size);
            element.Arrange(new(Size));
        }
    }
}
