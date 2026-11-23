// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies inline document composition and translated pagination notifications.</summary>
public sealed class FixedDocumentSequenceFoundationTests
{
    /// <summary>Width of the fixed pages used by the composition tests.</summary>
    private const int PageWidth = 120;

    /// <summary>Height of the fixed pages used by the composition tests.</summary>
    private const int PageHeight = 180;

    /// <summary>Maximum wait for an asynchronous pagination request.</summary>
    private const int CompletionTimeoutSeconds = 10;

    /// <summary>Verifies WPF print metadata, URI context, page-size independence and unknown services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreservesSequenceMetadataAndIndependentPageSize()
    {
        const int sequencePageWidth = 400;
        const int sequencePageHeight = 500;
        const int defaultPageWidth = 816;
        const int defaultPageHeight = 1056;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        var document = CreateDocument(1);
        sequence.References.Add(CreateReference(document));
        var ticket = new object();
        sequence.PrintTicket = ticket;
        var uri = new Uri("https://example.test/documents/");
        ((IUriContext)sequence).BaseUri = uri;
        sequence.DocumentPaginator.PageSize = new(sequencePageWidth, sequencePageHeight);
        await Assert.That(sequence.PrintTicket).IsSameReferenceAs(ticket);
        await Assert.That(sequence.Focusable).IsTrue();
        await Assert.That(((IUriContext)sequence).BaseUri).IsEqualTo(uri);
        await Assert.That(document.DocumentPaginator.PageSize).IsEqualTo(new(defaultPageWidth, defaultPageHeight));
        await Assert.That(((IServiceProvider)sequence).GetService(typeof(FixedDocument))).IsNull();
        await Assert.That(() => ((IServiceProvider)sequence).GetService(null!)).Throws<ArgumentNullException>();
        await Assert.That(((DynamicDocumentPaginator)sequence.DocumentPaginator).GetObjectPosition(new FixedPage())).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => sequence.DocumentPaginator.GetPageAsync(-1, new())).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => sequence.DocumentPaginator.GetPageAsync(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => sequence.DocumentPaginator.CancelAsync(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies page order, geometry, source identity and independent sequence page disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposesInitializedDocumentsInReferenceOrder()
    {
        const int firstDocumentPageCount = 2;
        const int totalPageCount = 3;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        var first = CreateDocument(firstDocumentPageCount);
        var second = CreateDocument(1);
        sequence.References.Add(CreateReference(first));
        sequence.References.Add(CreateReference(second));
        sequence.EndInit();
        var paginator = sequence.DocumentPaginator;
        await Assert.That(paginator).IsSameReferenceAs(sequence.DocumentPaginator);
        await Assert.That(paginator.Source).IsSameReferenceAs(sequence);
        await Assert.That(paginator.PageCount).IsEqualTo(totalPageCount);
        await Assert.That(paginator.IsPageCountValid).IsTrue();
        await Assert.That(paginator.GetPage(0).Visual).IsSameReferenceAs(first.Pages[0].Child);
        await Assert.That(paginator.GetPage(1).Visual).IsSameReferenceAs(first.Pages[1].Child);
        var page = paginator.GetPage(firstDocumentPageCount);
        await Assert.That(page.Visual).IsSameReferenceAs(second.Pages[0].Child);
        await Assert.That(page.Size).IsEqualTo(new(PageWidth, PageHeight));
        page.Dispose();
        await Assert.That(page.Visual).IsNull();
        await Assert.That(paginator.GetPage(firstDocumentPageCount).Visual).IsSameReferenceAs(second.Pages[0].Child);
        await Assert.That(paginator.GetPage(totalPageCount)).IsSameReferenceAs(DocumentPage.Missing);
        await Assert.That(() => paginator.GetPage(-1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies incomplete children block pagination of later documents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncompleteDocumentBoundsKnownPageCount()
    {
        const int completedPageCount = 2;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        var first = new FixedDocument();
        first.BeginInit();
        _ = first.Pages.Add(new PageContent { Child = new FixedPage { Width = PageWidth, Height = PageHeight } });
        sequence.References.Add(CreateReference(first));
        sequence.References.Add(CreateReference(CreateDocument(1)));
        sequence.EndInit();
        await Assert.That(sequence.DocumentPaginator.PageCount).IsEqualTo(1);
        await Assert.That(sequence.DocumentPaginator.IsPageCountValid).IsFalse();
        await Assert.That(sequence.DocumentPaginator.GetPage(1)).IsSameReferenceAs(DocumentPage.Missing);
        first.EndInit();
        await Assert.That(sequence.DocumentPaginator.PageCount).IsEqualTo(completedPageCount);
        await Assert.That(sequence.DocumentPaginator.IsPageCountValid).IsTrue();
    }

    /// <summary>Verifies child page append notifications use global sequence page indices.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TranslatesChildPaginationNotifications()
    {
        const int firstDocumentPageCount = 2;
        const int appendedPageIndex = 3;
        const int progressNotificationCount = 4;
        const int pagesChangedNotificationCount = 8;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(CreateReference(CreateDocument(firstDocumentPageCount)));
        var second = CreateDocument(1);
        sequence.References.Add(CreateReference(second));
        sequence.EndInit();
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var progress = new List<(int Start, int Count)>();
        var changes = new List<(int Start, int Count)>();
        paginator.PaginationProgress += (_, e) => progress.Add((e.Start, e.Count));
        paginator.PagesChanged += (_, e) => changes.Add((e.Start, e.Count));
        _ = second.Pages.Add(new PageContent { Child = new FixedPage { Width = PageWidth, Height = PageHeight } });
        await Assert.That(progress.Count).IsEqualTo(progressNotificationCount);
        foreach (var notification in progress)
        {
            await Assert.That(notification).IsEqualTo((appendedPageIndex, 1));
        }

        await Assert.That(changes.Count).IsEqualTo(pagesChangedNotificationCount);
        foreach (var notification in changes)
        {
            await Assert.That(notification).IsEqualTo((appendedPageIndex, 1));
        }
    }

    /// <summary>Verifies markup defers a reference until initialization completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupReferenceInitializationIsDeferred()
    {
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        var reference = new DocumentReference();
        reference.BeginInit();
        reference.SetDocument(CreateDocument(1));
        ((IAddChild)sequence).AddChild(reference);
        await Assert.That(sequence.References.Count).IsEqualTo(0);
        await Assert.That(() => ((IAddChild)sequence).AddChild(new DocumentReference())).Throws<InvalidOperationException>();
        reference.EndInit();
        await Assert.That(sequence.References.Count).IsEqualTo(1);
        await Assert.That(LogicalTreeHelper.GetParent(reference)).IsSameReferenceAs(sequence);
        await Assert.That(LogicalTreeHelper.GetParent(reference.GetDocument(false)!)).IsSameReferenceAs(sequence);
        await Assert.That(() => ((IAddChild)sequence).AddChild(new FixedPage())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)sequence).AddText("content")).Throws<ArgumentException>();
        ((IAddChild)sequence).AddText(" \t\r\n");
    }

    /// <summary>Verifies dispatcher requests compose child pages and retain caller identifiers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsyncRequestsPreserveGlobalPageAndCallerState()
    {
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(CreateReference(CreateDocument(1)));
        var second = CreateDocument(1);
        sequence.References.Add(CreateReference(second));
        sequence.EndInit();
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        sequence.DocumentPaginator.GetPageCompleted += (_, e) => completion.TrySetResult(e);
        sequence.DocumentPaginator.GetPageAsync(1, state);
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
        await Assert.That(result.PageNumber).IsEqualTo(1);
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.DocumentPage.Visual).IsSameReferenceAs(second.Pages[0].Child);
    }

    /// <summary>Verifies completion uses the total current child page count when its original child was replaced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsyncCompletionAfterChildReplacementUsesCurrentTotalPageCount()
    {
        const int replacementPageCount = 2;
        const int trailingPageCount = 1;
        var original = CreateDocument(1);
        var replacement = CreateDocument(replacementPageCount);
        var reference = CreateReference(original);
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(reference);
        sequence.References.Add(CreateReference(CreateDocument(trailingPageCount)));
        sequence.EndInit();
        original.DocumentPaginator.GetPageCompleted += (_, _) => reference.SetDocument(replacement);
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        sequence.DocumentPaginator.GetPageCompleted += (_, e) => completion.TrySetResult(e);
        sequence.DocumentPaginator.GetPageAsync(0, state);
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.PageNumber).IsEqualTo(replacementPageCount + trailingPageCount);
        await Assert.That(result.DocumentPage.Visual).IsSameReferenceAs(original.Pages[0].Child);
        await Assert.That(result.UserState).IsSameReferenceAs(state);
    }

    /// <summary>Verifies a queued request can be cancelled and an unknown page completes as cancelled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelsQueuedRequestsAndCompletesUnknownPages()
    {
        const int unknownPageIndex = 5;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(CreateReference(CreateDocument(1)));
        sequence.EndInit();
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        sequence.DocumentPaginator.GetPageCompleted += (_, e) => completion.TrySetResult(e);
        sequence.DocumentPaginator.GetPageAsync(0, state);
        sequence.DocumentPaginator.CancelAsync(state);
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        sequence.DocumentPaginator.GetPageAsync(unknownPageIndex, state);
        result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(() => result.PageNumber).Throws<InvalidOperationException>();
    }

    /// <summary>A reference that holds no document cannot join a sequence, and the sequence keeps the reference it already has.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReferenceWithoutDocumentIsRejected()
    {
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();

        await Assert.That(() => sequence.References.Add(new())).Throws<ApplicationException>();
    }

    /// <summary>Appending a reference to a sequence reports the pages it adds as a global page range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AppendedReferenceReportsItsGlobalPageRange()
    {
        const int firstPageCount = 2;
        const int appendedPageCount = 3;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        sequence.References.Add(CreateReference(CreateDocument(firstPageCount)));
        sequence.EndInit();
        PagesChangedEventArgs? changed = null;
        PaginationProgressEventArgs? progress = null;
        ((DynamicDocumentPaginator)sequence.DocumentPaginator).PagesChanged += (_, e) => changed = e;
        ((DynamicDocumentPaginator)sequence.DocumentPaginator).PaginationProgress += (_, e) => progress = e;

        sequence.References.Add(CreateReference(CreateDocument(appendedPageCount)));

        await Assert.That(changed).IsNotNull();
        await Assert.That(changed!.Start).IsEqualTo(firstPageCount);
        await Assert.That(changed.Count).IsEqualTo(appendedPageCount);
        await Assert.That(progress!.Start).IsEqualTo(firstPageCount);
        await Assert.That(progress.Count).IsEqualTo(appendedPageCount);
        await Assert.That(sequence.DocumentPaginator.PageCount).IsEqualTo(firstPageCount + appendedPageCount);
    }

    /// <summary>The print ticket is the attached property of WPF, with no value until it is set.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrintTicketIsAnAttachedPropertyWithoutDefault()
    {
        var sequence = new FixedDocumentSequence();
        var ticket = new object();

        await Assert.That(FixedDocumentSequence.PrintTicketProperty.Name).IsEqualTo(nameof(FixedDocumentSequence.PrintTicket));
        await Assert.That(FixedDocumentSequence.PrintTicketProperty.OwnerType).IsEqualTo(typeof(FixedDocumentSequence));
        await Assert.That(sequence.PrintTicket).IsNull();
        sequence.SetValue(FixedDocumentSequence.PrintTicketProperty, ticket);
        await Assert.That(sequence.PrintTicket).IsSameReferenceAs(ticket);
        sequence.ClearValue(FixedDocumentSequence.PrintTicketProperty);
        await Assert.That(sequence.PrintTicket).IsNull();
    }

    /// <summary>Creates an initialized inline document.</summary>
    /// <param name="count">The page count.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int count)
    {
        var document = new FixedDocument();
        document.BeginInit();
        for (var i = 0; i < count; i++)
        {
            _ = document.Pages.Add(new PageContent { Child = new FixedPage { Width = PageWidth, Height = PageHeight } });
        }

        document.EndInit();
        return document;
    }

    /// <summary>Creates an initialized reference to a document.</summary>
    /// <param name="document">The inline document.</param>
    /// <returns>The reference.</returns>
    private static DocumentReference CreateReference(FixedDocument document)
    {
        var reference = new DocumentReference();
        reference.BeginInit();
        reference.SetDocument(document);
        reference.EndInit();
        return reference;
    }
}
