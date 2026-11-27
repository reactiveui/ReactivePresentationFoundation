// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/SinglePageViewer.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Keeps the content that is on the page visible while the page size or the zoom changes and the document is paginated again.</content>
public partial class FlowDocumentPageViewer
{
    /// <summary>Identifies the request for the page number of the content position, so that a newer request replaces an older one.</summary>
    private readonly object _bringIntoViewToken = new();

    /// <summary>Stores the position of the top of the master page, which is kept while pages are computed again.</summary>
    private ContentPosition? _contentPosition;

    /// <summary>Stores the paginator whose page number completions the viewer listens to.</summary>
    private DynamicDocumentPaginator? _trackedPaginator;

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentPageViewer"/> class.</summary>
    public FlowDocumentPageViewer() => LayoutUpdated += HandleLayoutUpdated;

    /// <summary>Gets the position in the document of the content that is on the master page, or null when it is not known yet.</summary>
    internal ContentPosition? ContentPosition => _contentPosition;

    /// <inheritdoc/>
    protected override void OnPreviousPageCommand()
    {
        if (CanGoToPreviousPage)
        {
            _contentPosition = null;
        }

        base.OnPreviousPageCommand();
    }

    /// <inheritdoc/>
    protected override void OnNextPageCommand()
    {
        if (CanGoToNextPage)
        {
            _contentPosition = null;
        }

        base.OnNextPageCommand();
    }

    /// <inheritdoc/>
    protected override void OnFirstPageCommand()
    {
        _contentPosition = null;
        base.OnFirstPageCommand();
    }

    /// <inheritdoc/>
    protected override void OnLastPageCommand()
    {
        _contentPosition = null;
        base.OnLastPageCommand();
    }

    /// <inheritdoc/>
    protected override void OnGoToPageCommand(int pageNumber)
    {
        if (!CanGoToPage(pageNumber) || MasterPageNumber == pageNumber)
        {
            return;
        }

        _contentPosition = null;
        base.OnGoToPageCommand(pageNumber);
    }

    /// <summary>Forgets the content position and listens to the paginator of the new document.</summary>
    private void ResetContentPosition()
    {
        _contentPosition = null;
        _trackedPaginator?.GetPageNumberCompleted -= HandleGetPageNumberCompleted;
        _trackedPaginator = Document?.DocumentPaginator as DynamicDocumentPaginator;
        _trackedPaginator?.GetPageNumberCompleted += HandleGetPageNumberCompleted;
    }

    /// <summary>Records the position of the top of the master page, or brings the recorded position back into view after the pages were computed again.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The event data.</param>
    private void HandleLayoutUpdated(object? sender, EventArgs e)
    {
        if (Document is not { DocumentPaginator: DynamicDocumentPaginator paginator })
        {
            return;
        }

        if (_contentPosition is { } position)
        {
            RequestPageOfPosition(paginator, position);
            return;
        }

        if (GetMasterPageView() is not { } master || master.DocumentPage == DocumentPage.Missing)
        {
            return;
        }

        var current = paginator.GetPagePosition(master.DocumentPage);
        _contentPosition = current == ContentPosition.Missing ? null : current;
    }

    /// <summary>Asks the paginator in the background for the page that holds a position; the viewer goes to that page when the answer arrives.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="position">The position.</param>
    private void RequestPageOfPosition(DynamicDocumentPaginator paginator, ContentPosition position)
    {
        if (position is TextPointer pointer && Document is FlowDocument flowDocument && !ReferenceEquals(pointer.Document, flowDocument))
        {
            return;
        }

        paginator.CancelAsync(_bringIntoViewToken);
        paginator.GetPageNumberAsync(position, _bringIntoViewToken);
    }

    /// <summary>Goes to the page that holds the content position once the paginator found it.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The completion data.</param>
    private void HandleGetPageNumberCompleted(object sender, GetPageNumberCompletedEventArgs e)
    {
        if (!ReferenceEquals(sender, Document?.DocumentPaginator) || e.Cancelled || e.Error is not null || !ReferenceEquals(e.UserState, _bringIntoViewToken))
        {
            return;
        }

        var position = _contentPosition;
        OnGoToPageCommand(e.PageNumber + 1);
        _contentPosition = position ?? _contentPosition;
    }
}
