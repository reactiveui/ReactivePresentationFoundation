// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Threading;

namespace System.Windows.Documents;

/// <content>Asynchronous requests run on the dispatcher of the caller at background priority, so a viewer keeps its page until the new one is ready.</content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>The length of a slice of the pagination that an asynchronous request runs before it lets the dispatcher run other work, in milliseconds.</summary>
    private const int SliceMilliseconds = 20;

    /// <summary>Stores the requests that did not run yet.</summary>
    private readonly List<PendingRequest> _pending = [];

    /// <summary>The kinds of asynchronous requests.</summary>
    private enum RequestKind
    {
        /// <summary>A request for a page.</summary>
        Page,

        /// <summary>A request to compute the page count.</summary>
        PageCount,

        /// <summary>A request for the page number of a content position.</summary>
        PageNumber,
    }

    /// <summary>Gets or sets the length of a slice of the pagination that an asynchronous request runs before it lets the dispatcher run other work.</summary>
    internal TimeSpan SliceBudget { get; set; } = TimeSpan.FromMilliseconds(SliceMilliseconds);

    /// <summary>Gets the number of slices that asynchronous requests ran, which the tests of the slicing read.</summary>
    internal int SliceCount { get; private set; }

    /// <inheritdoc/>
    public override void GetPageAsync(int pageNumber, object userState)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pageNumber);
        Post(new(userState, RequestKind.Page, pageNumber, null), static (self, request) => self.CompletePage(request));
    }

    /// <inheritdoc/>
    public override void ComputePageCountAsync(object userState) =>
        Post(new(userState, RequestKind.PageCount, 0, null), static (self, request) => self.CompletePageCount(request));

    /// <inheritdoc/>
    public override void GetPageNumberAsync(ContentPosition contentPosition, object userState)
    {
        ArgumentNullException.ThrowIfNull(contentPosition);
        Post(new(userState, RequestKind.PageNumber, 0, contentPosition), static (self, request) => self.CompletePageNumber(request));
    }

    /// <inheritdoc/>
    public override void CancelAsync(object userState)
    {
        for (var index = _pending.Count - 1; index >= 0; index--)
        {
            var request = _pending[index];
            if (!ReferenceEquals(request.UserState, userState))
            {
                continue;
            }

            _pending.RemoveAt(index);
            Complete(request, true);
        }
    }

    /// <summary>Queues a request on the dispatcher of the calling thread.</summary>
    /// <param name="request">The request.</param>
    /// <param name="run">The work, which completes the request.</param>
    private void Post(PendingRequest request, Action<FlowDocumentPaginator, PendingRequest> run)
    {
        _pending.Add(request);
        Queue(request, run);
    }

    /// <summary>Queues the next slice of work for a request at background priority.</summary>
    /// <param name="request">The request.</param>
    /// <param name="run">The work, which completes the request.</param>
    private void Queue(PendingRequest request, Action<FlowDocumentPaginator, PendingRequest> run) =>
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => RunRequest(request, run), DispatcherPriority.Background);

    /// <summary>Runs a queued request when its turn has come, unless it was canceled; the pagination runs in slices and the request waits for the next turn until it is done.</summary>
    /// <param name="request">The request.</param>
    /// <param name="run">The work.</param>
    private void RunRequest(PendingRequest request, Action<FlowDocumentPaginator, PendingRequest> run)
    {
        if (!_pending.Remove(request))
        {
            return;
        }

        SliceCount++;
        if (!PaginateSlice(Stopwatch.GetTimestamp() + GetSliceTicks()))
        {
            _pending.Add(request);
            Queue(request, run);
            return;
        }

        run(this, request);
    }

    /// <summary>Gets the length of a slice of work in timestamp ticks.</summary>
    /// <returns>The number of ticks.</returns>
    private long GetSliceTicks() => (long)(SliceBudget.TotalSeconds * Stopwatch.Frequency);

    /// <summary>Raises the completion of a request that was canceled.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancelled">Whether the request was canceled.</param>
    private void Complete(PendingRequest request, bool cancelled)
    {
        if (request.Kind == RequestKind.Page)
        {
            OnGetPageCompleted(new(DocumentPage.Missing, request.PageNumber, null, cancelled, request.UserState));
            return;
        }

        if (request.Kind == RequestKind.PageCount)
        {
            OnComputePageCountCompleted(new(null, cancelled, request.UserState));
            return;
        }

        OnGetPageNumberCompleted(new(request.Position!, 0, null, cancelled, request.UserState));
    }

    /// <summary>Builds the requested page and raises the completion of the request.</summary>
    /// <param name="request">The request.</param>
    private void CompletePage(PendingRequest request)
    {
        Paginate();
        var page = request.PageNumber < _pages.Count ? BuildPage(request.PageNumber) : DocumentPage.Missing;
        OnGetPageCompleted(new(page, request.PageNumber, null, false, request.UserState));
    }

    /// <summary>Computes the page count and raises the completion of the request.</summary>
    /// <param name="request">The request.</param>
    private void CompletePageCount(PendingRequest request)
    {
        Paginate();
        OnComputePageCountCompleted(new(null, false, request.UserState));
    }

    /// <summary>Finds the page of a content position and raises the completion of the request.</summary>
    /// <param name="request">The request.</param>
    private void CompletePageNumber(PendingRequest request) =>
        OnGetPageNumberCompleted(new(request.Position!, GetPageNumber(request.Position!), null, false, request.UserState));

    /// <summary>A request that waits for its turn on the dispatcher.</summary>
    /// <param name="UserState">The operation identifier.</param>
    /// <param name="Kind">The kind of the request.</param>
    /// <param name="PageNumber">The zero based page number of a page request.</param>
    /// <param name="Position">The content position of a page number request.</param>
    private sealed record PendingRequest(object? UserState, RequestKind Kind, int PageNumber, ContentPosition? Position);
}
