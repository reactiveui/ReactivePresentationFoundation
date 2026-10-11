// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the paginator base behaviour, the asynchronous completion events, and the dynamic paginator's page lookups.</summary>
[NotInParallel]
public sealed class DocumentPaginatorTests
{
    /// <summary>The number of pages reported by the fixed paginator.</summary>
    private const int PageTotal = 3;

    /// <summary>The page requested by the asynchronous page checks.</summary>
    private const int RequestedPage = 2;

    /// <summary>The first page of the changed range used by the change checks.</summary>
    private const int ChangedStart = 1;

    /// <summary>The number of changed pages used by the change checks.</summary>
    private const int ChangedCount = 2;

    /// <summary>The page number reported by the dynamic paginator.</summary>
    private const int DynamicPageNumber = 4;

    /// <summary>The page width used by the size checks.</summary>
    private const double PageWidth = 8;

    /// <summary>The page height used by the size checks.</summary>
    private const double PageHeight = 10;

    /// <summary>Verifies that the page-count completion event carries the operation identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComputePageCountAsyncRaisesCompletionWithUserState()
    {
        var paginator = new FixedPaginator();
        var state = new object();
        var completions = new List<AsyncCompletedEventArgs>();
        AsyncCompletedEventHandler onCompleted = (_, e) => completions.Add(e);
        paginator.ComputePageCountCompleted += onCompleted;
        try
        {
            paginator.ComputePageCountAsync(state);
        }
        finally
        {
            paginator.ComputePageCountCompleted -= onCompleted;
        }

        await Assert.That(paginator.ComputeCount).IsEqualTo(1);
        await Assert.That(completions.Count).IsEqualTo(1);
        await Assert.That(completions[0].UserState).IsSameReferenceAs(state);
        await Assert.That(completions[0].Cancelled).IsFalse();
    }

    /// <summary>Verifies that the page-request completion event carries the page, its number and the operation identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetPageAsyncRaisesCompletionWithThePageAndNumber()
    {
        var paginator = new FixedPaginator();
        var state = new object();
        var completions = new List<GetPageCompletedEventArgs>();
        GetPageCompletedEventHandler onCompleted = (_, e) => completions.Add(e);
        paginator.GetPageCompleted += onCompleted;
        try
        {
            paginator.GetPageAsync(RequestedPage, state);
        }
        finally
        {
            paginator.GetPageCompleted -= onCompleted;
        }

        await Assert.That(completions.Count).IsEqualTo(1);
        await Assert.That(completions[0].PageNumber).IsEqualTo(RequestedPage);
        await Assert.That(completions[0].DocumentPage).IsNotNull();
        await Assert.That(completions[0].UserState).IsSameReferenceAs(state);
    }

    /// <summary>Verifies that a page change raised by a derived paginator reaches the subscribers with its range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagesChangedReachesSubscribersWithTheChangedRange()
    {
        var paginator = new FixedPaginator();
        var changes = new List<PagesChangedEventArgs>();
        PagesChangedEventHandler onChanged = (_, e) => changes.Add(e);
        paginator.PagesChanged += onChanged;
        try
        {
            paginator.RaisePagesChanged(ChangedStart, ChangedCount);
        }
        finally
        {
            paginator.PagesChanged -= onChanged;
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(ChangedStart);
        await Assert.That(changes[0].Count).IsEqualTo(ChangedCount);
    }

    /// <summary>Verifies that the paginator exposes its source and reports its page count and size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaginatorExposesItsCountSizeAndSource()
    {
        var paginator = new FixedPaginator();
        await Assert.That(paginator.PageCount).IsEqualTo(PageTotal);
        await Assert.That(paginator.IsPageCountValid).IsTrue();
        await Assert.That(paginator.Source).IsSameReferenceAs(paginator);
        await Assert.That(paginator.DocumentPaginator).IsSameReferenceAs(paginator);

        var size = new Size(PageWidth, PageHeight);
        paginator.PageSize = size;
        await Assert.That(paginator.PageSize).IsEqualTo(size);
    }

    /// <summary>Verifies that the dynamic paginator stores its background flag and raises the page-number completion event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicPaginatorStoresBackgroundFlagAndRaisesPageNumberCompletion()
    {
        var paginator = new DynamicPaginator();
        await Assert.That(paginator.IsBackgroundPaginationEnabled).IsFalse();
        paginator.IsBackgroundPaginationEnabled = true;
        await Assert.That(paginator.IsBackgroundPaginationEnabled).IsTrue();

        var completions = new List<GetPageNumberCompletedEventArgs>();
        GetPageNumberCompletedEventHandler onCompleted = (_, e) => completions.Add(e);
        paginator.GetPageNumberCompleted += onCompleted;
        try
        {
            paginator.GetPageNumberAsync(ContentPosition.Missing);
        }
        finally
        {
            paginator.GetPageNumberCompleted -= onCompleted;
        }

        await Assert.That(completions.Count).IsEqualTo(1);
        await Assert.That(completions[0].PageNumber).IsEqualTo(DynamicPageNumber);
        await Assert.That(completions[0].ContentPosition).IsSameReferenceAs(ContentPosition.Missing);
    }

    /// <summary>A paginator that reports a fixed number of pages and counts the page-count work it is asked to do.</summary>
    private sealed class FixedPaginator : DocumentPaginator, IDocumentPaginatorSource
    {
        /// <summary>Gets the number of times the page count was computed.</summary>
        public int ComputeCount { get; private set; }

        /// <inheritdoc />
        public override bool IsPageCountValid => true;

        /// <inheritdoc />
        public override int PageCount => PageTotal;

        /// <inheritdoc />
        public override Size PageSize { get; set; }

        /// <inheritdoc />
        public override IDocumentPaginatorSource Source => this;

        /// <inheritdoc />
        public DocumentPaginator DocumentPaginator => this;

        /// <inheritdoc />
        public override void ComputePageCount() => ComputeCount++;

        /// <inheritdoc />
        public override DocumentPage GetPage(int pageNumber) => new(new Border());

        /// <summary>Raises the pages-changed event for a range of pages.</summary>
        /// <param name="start">The first changed page.</param>
        /// <param name="count">The number of changed pages.</param>
        public void RaisePagesChanged(int start, int count) => OnPagesChanged(new(start, count));
    }

    /// <summary>A dynamic paginator that maps every content position to a fixed page.</summary>
    private sealed class DynamicPaginator : DynamicDocumentPaginator, IDocumentPaginatorSource
    {
        /// <inheritdoc />
        public override bool IsPageCountValid => false;

        /// <inheritdoc />
        public override int PageCount => 0;

        /// <inheritdoc />
        public override Size PageSize { get; set; }

        /// <inheritdoc />
        public override IDocumentPaginatorSource Source => this;

        /// <inheritdoc />
        public DocumentPaginator DocumentPaginator => this;

        /// <inheritdoc />
        public override ContentPosition GetObjectPosition(object value) => ContentPosition.Missing;

        /// <inheritdoc />
        public override int GetPageNumber(ContentPosition contentPosition) => DynamicPageNumber;

        /// <inheritdoc />
        public override ContentPosition GetPagePosition(DocumentPage page) => ContentPosition.Missing;

        /// <inheritdoc />
        public override DocumentPage GetPage(int pageNumber) => new(new Border());
    }
}
