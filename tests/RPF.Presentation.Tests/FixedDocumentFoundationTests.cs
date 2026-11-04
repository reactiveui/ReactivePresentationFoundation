// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies synchronous inline fixed-document pagination and ownership.</summary>
public sealed class FixedDocumentFoundationTests
{
    /// <summary>Verifies dispatcher completion and preservation of caller state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsynchronousPaginationPublishesPageAndCallerState()
    {
        const double pageWidth = 200;
        const double pageHeight = 300;
        var document = new FixedDocument();
        document.BeginInit();
        var page = new FixedPage { Width = pageWidth, Height = pageHeight };
        _ = document.Pages.Add(new PageContent { Child = page });
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        document.DocumentPaginator.GetPageCompleted += (_, e) => completion.SetResult(e);
        document.DocumentPaginator.GetPageAsync(0, state);
        await Assert.That(completion.Task.IsCompleted).IsFalse();
        var result = await completion.Task;
        await Assert.That(result.DocumentPage.Visual).IsSameReferenceAs(page);
        await Assert.That(result.DocumentPage.Size).IsEqualTo(new(pageWidth, pageHeight));
        await Assert.That(result.PageNumber).IsEqualTo(0);
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
    }

    /// <summary>Verifies cancellation of a queued request still publishes completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellingQueuedPageRequestPublishesCancelledCompletion()
    {
        var document = new FixedDocument();
        document.BeginInit();
        _ = document.Pages.Add(new PageContent { Child = new() });
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        document.DocumentPaginator.GetPageCompleted += (_, e) => completion.SetResult(e);
        document.DocumentPaginator.GetPageAsync(0, state);
        document.DocumentPaginator.CancelAsync(state);
        var result = await completion.Task;
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        await Assert.That(() => result.DocumentPage).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies callers requesting the same page each receive their own state and result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedPageRequestsPreserveCallerStates()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var page = new FixedPage();
        _ = document.Pages.Add(new PageContent { Child = page });
        var firstState = new object();
        var secondState = new object();
        var firstCompletion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondCompletion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        document.DocumentPaginator.GetPageCompleted += (_, e) =>
        {
            if (ReferenceEquals(e.UserState, firstState))
            {
                firstCompletion.SetResult(e);
            }
            else if (ReferenceEquals(e.UserState, secondState))
            {
                secondCompletion.SetResult(e);
            }
        };
        document.DocumentPaginator.GetPageAsync(0, firstState);
        document.DocumentPaginator.GetPageAsync(0, secondState);
        var first = await firstCompletion.Task;
        var second = await secondCompletion.Task;
        await Assert.That(first.Cancelled).IsFalse();
        await Assert.That(first.UserState).IsSameReferenceAs(firstState);
        await Assert.That(first.DocumentPage.Visual).IsSameReferenceAs(page);
        await Assert.That(second.Cancelled).IsFalse();
        await Assert.That(second.UserState).IsSameReferenceAs(secondState);
        await Assert.That(second.DocumentPage.Visual).IsSameReferenceAs(page);
    }

    /// <summary>Verifies an asynchronously requested cached page retains its caller state and visual.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CachedPageAsyncRequestPublishesCompletion()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var page = new FixedPage();
        _ = document.Pages.Add(new PageContent { Child = page });
        _ = document.DocumentPaginator.GetPage(0);
        var state = new object();
        var completion = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        document.DocumentPaginator.GetPageCompleted += (_, e) => completion.SetResult(e);
        document.DocumentPaginator.GetPageAsync(0, state);
        var result = await completion.Task;
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        await Assert.That(result.DocumentPage.Visual).IsSameReferenceAs(page);
    }

    /// <summary>Verifies immediate missing-page completion and asynchronous argument validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAsyncPageCompletesImmediatelyAndValidatesArguments()
    {
        var document = new FixedDocument();
        var state = new object();
        GetPageCompletedEventArgs? result = null;
        document.DocumentPaginator.GetPageCompleted += (_, e) => result = e;
        document.DocumentPaginator.GetPageAsync(0, state);
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.DocumentPage).IsSameReferenceAs(DocumentPage.Missing);
        await Assert.That(result.UserState).IsSameReferenceAs(state);
        await Assert.That(() => document.DocumentPaginator.GetPageAsync(-1, state)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => document.DocumentPaginator.GetPageAsync(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => document.DocumentPaginator.CancelAsync(null!)).Throws<ArgumentNullException>();
        document.DocumentPaginator.CancelAsync(new());
    }

    /// <summary>Verifies stable objects, fallback size, and missing-page validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyDocumentExposesStablePaginatorAndCollection()
    {
        const double defaultPageWidth = 816;
        const double defaultPageHeight = 1056;
        var document = new FixedDocument();
        var paginator = document.DocumentPaginator;
        await Assert.That(document.Pages).IsSameReferenceAs(document.Pages);
        await Assert.That(paginator).IsSameReferenceAs(document.DocumentPaginator);
        await Assert.That(paginator.Source).IsSameReferenceAs(document);
        await Assert.That(paginator.PageSize).IsEqualTo(new(defaultPageWidth, defaultPageHeight));
        await Assert.That(paginator.PageCount).IsEqualTo(0);
        await Assert.That(paginator.IsPageCountValid).IsFalse();
        await Assert.That(paginator.GetPage(0)).IsSameReferenceAs(DocumentPage.Missing);
        await Assert.That(() => paginator.GetPage(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(document.Focusable).IsTrue();
    }

    /// <summary>Verifies collection order and single logical ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionAppendsLogicalChildrenAndRejectsOtherOwners()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var content = new PageContent { Child = new() };
        await Assert.That(document.Pages.Add(content)).IsEqualTo(0);
        await Assert.That(content.Parent).IsSameReferenceAs(document);
        await Assert.That(document.Pages[0]).IsSameReferenceAs(content);
        var children = LogicalTreeHelper.GetChildren(document).GetEnumerator();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(content);
        await Assert.That(children.MoveNext()).IsFalse();
        var other = new FixedDocument();
        await Assert.That(() => other.Pages.Add(content)).Throws<InvalidOperationException>();
        await Assert.That(other.Pages.Count).IsEqualTo(0);
        await Assert.That(() => document.Pages.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => document.Pages[-1]).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => document.Pages[1]).Throws<ArgumentOutOfRangeException>();
        using var enumerator = document.Pages.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(content);
        var appended = new PageContent();
        await Assert.That(document.Pages.Add(appended)).IsEqualTo(1);
        await Assert.That(document.Pages[1]).IsSameReferenceAs(appended);
        await Assert.That(appended.Parent).IsSameReferenceAs(document);
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies duplicate page contents retain insertion order through nongeneric enumeration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionAllowsDuplicateContentAndEnumeratesInOrder()
    {
        const int duplicateIndex = 2;
        const int expectedCount = 3;
        var document = new FixedDocument();
        document.BeginInit();
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        var notifications = new List<string>();
        paginator.PaginationProgress += (_, e) => notifications.Add($"progress:{e.Start}:{e.Count}");
        paginator.PagesChanged += (_, e) => notifications.Add($"changed:{e.Start}:{e.Count}");
        var first = new PageContent();
        var second = new PageContent();
        await Assert.That(document.Pages.Add(first)).IsEqualTo(0);
        await Assert.That(document.Pages.Add(second)).IsEqualTo(1);
        await Assert.That(document.Pages.Add(first)).IsEqualTo(duplicateIndex);
        await Assert.That(document.Pages.Count).IsEqualTo(expectedCount);
        await Assert.That(first.Parent).IsSameReferenceAs(document);
        await Assert.That(string.Join(",", notifications)).IsEqualTo("progress:0:1,progress:1:1,progress:2:1");
        var enumerator = ((System.Collections.IEnumerable)document.Pages).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(first);
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(second);
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(first);
        await Assert.That(enumerator.MoveNext()).IsFalse();
    }

    /// <summary>Verifies append progress, initialized changes, and completion ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PaginationNotificationsFollowInitializationBoundary()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        var notifications = new List<string>();
        paginator.PaginationProgress += (_, e) => notifications.Add($"progress:{e.Start}:{e.Count}");
        paginator.PagesChanged += (_, e) => notifications.Add($"changed:{e.Start}:{e.Count}");
        paginator.PaginationCompleted += (_, _) => notifications.Add("completed");
        _ = document.Pages.Add(new());
        await Assert.That(string.Join(",", notifications)).IsEqualTo("progress:0:1");
        document.EndInit();
        await Assert.That(paginator.IsPageCountValid).IsTrue();
        _ = document.Pages.Add(new());
        await Assert.That(string.Join(",", notifications)).IsEqualTo("progress:0:1,completed,progress:1:1,changed:1:1");
    }

    /// <summary>Verifies fixed dimensions, default resolution, and independent page wrappers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SynchronousPaginationResolvesSizeAndPreservesFixedGeometry()
    {
        const double pageWidth = 200;
        const double initialWidth = 400;
        const double initialHeight = 500;
        const double replacementWidth = 600;
        const double replacementHeight = 700;
        const double bleedX = 1;
        const double bleedY = 2;
        const double bleedWidth = 3;
        const double bleedHeight = 4;
        const double contentX = 5;
        const double contentY = 6;
        const double contentWidth = 7;
        const double contentHeight = 8;
        var document = new FixedDocument();
        document.BeginInit();
        var page = new FixedPage { Width = pageWidth, BleedBox = new(bleedX, bleedY, bleedWidth, bleedHeight), ContentBox = new(contentX, contentY, contentWidth, contentHeight) };
        _ = document.Pages.Add(new PageContent { Child = page });
        document.DocumentPaginator.PageSize = new(initialWidth, initialHeight);
        var first = document.DocumentPaginator.GetPage(0);
        await Assert.That(first.Visual).IsSameReferenceAs(page);
        await Assert.That(first.Size).IsEqualTo(new(pageWidth, initialHeight));
        await Assert.That(first.BleedBox).IsEqualTo(new(first.Size));
        await Assert.That(first.ContentBox).IsEqualTo(new(first.Size));
        await Assert.That(page.Height).IsEqualTo(initialHeight);
        await Assert.That(page.RenderSize).IsEqualTo(first.Size);
        document.DocumentPaginator.PageSize = new(replacementWidth, replacementHeight);
        var second = document.DocumentPaginator.GetPage(0);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Size).IsEqualTo(first.Size);
        _ = document.Pages.Add(new());
        await Assert.That(document.DocumentPaginator.GetPage(1)).IsSameReferenceAs(DocumentPage.Missing);
    }

    /// <summary>Verifies deferred markup pages and invalid markup arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupWaitsForPendingPageInitialization()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var content = new PageContent();
        content.BeginInit();
        ((IAddChild)document).AddChild(content);
        await Assert.That(content.Parent).IsSameReferenceAs(document);
        await Assert.That(document.Pages.Count).IsEqualTo(0);
        var next = new PageContent();
        next.BeginInit();
        await Assert.That(() => ((IAddChild)document).AddChild(next)).Throws<InvalidOperationException>();
        content.EndInit();
        await Assert.That(document.Pages.Count).IsEqualTo(1);
        await Assert.That(document.Pages[0]).IsSameReferenceAs(content);
        await Assert.That(() => ((IAddChild)document).AddChild(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ((IAddChild)document).AddChild(new())).Throws<ArgumentException>();
        ((IAddChild)document).AddText(" \t\r\n");
        await Assert.That(() => ((IAddChild)document).AddText("page")).Throws<ArgumentException>();
    }

    /// <summary>Verifies initialized markup content is added immediately and its page language is adopted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializedMarkupPageIsAddedAndSuppliesDocumentLanguage()
    {
        var document = new FixedDocument();
        document.BeginInit();
        var language = XmlLanguage.GetLanguage("fr-FR");
        var page = new FixedPage { Language = language };
        var content = new PageContent { Child = page };
        content.BeginInit();
        content.EndInit();
        ((IAddChild)document).AddChild(content);
        await Assert.That(document.Pages.Count).IsEqualTo(1);
        await Assert.That(document.Pages[0]).IsSameReferenceAs(content);
        await Assert.That(content.Parent).IsSameReferenceAs(document);
        document.EndInit();
        await Assert.That(document.Language).IsEqualTo(language);
    }

    /// <summary>Verifies document property storage and position argument validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertiesAndPositionValidationPreserveContracts()
    {
        var document = new FixedDocument();
        var ticket = new object();
        document.PrintTicket = ticket;
        await Assert.That(document.PrintTicket).IsSameReferenceAs(ticket);
        var uri = new Uri("https://example.test/document/");
        ((IUriContext)document).BaseUri = uri;
        await Assert.That(((IUriContext)document).BaseUri).IsEqualTo(uri);
        await Assert.That(() => ((IServiceProvider)document).GetService(null!)).Throws<ArgumentNullException>();
        await Assert.That(((IServiceProvider)document).GetService(typeof(string))).IsNull();
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        await Assert.That(paginator.GetObjectPosition(new FixedPage())).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(paginator.GetObjectPosition(document)).IsSameReferenceAs(ContentPosition.Missing);
        await Assert.That(() => paginator.GetObjectPosition(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => paginator.GetObjectPosition(new())).Throws<ArgumentException>();
        await Assert.That(() => paginator.GetPageNumber(ContentPosition.Missing)).Throws<ArgumentException>();
        await Assert.That(() => paginator.GetPageNumber(null!)).Throws<ArgumentNullException>();
        await Assert.That(paginator.GetPagePosition(DocumentPage.Missing)).IsSameReferenceAs(ContentPosition.Missing);
    }
}
