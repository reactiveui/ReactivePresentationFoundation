// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Probes WPF sequence pagination behavior.</summary>
public sealed class SequenceOracleTests
{
    /// <summary>Records pagination when a reference callback appends a child page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReferenceAppendReentersChildPagination()
    {
        const int progressCount = 4;
        const int changeCount = 10;
        const int appendedPage = 2;
        const int finalPageCount = 3;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        AddReference(sequence, CreateDocument());
        var child = CreateDocument();
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var progress = new List<(int Start, int Count, int PageCount)>();
        var changes = new List<(int Start, int Count, int PageCount)>();
        var appended = false;
        paginator.PaginationProgress += (_, e) =>
        {
            progress.Add((e.Start, e.Count, paginator.PageCount));
            if (appended)
            {
                return;
            }

            appended = true;
            _ = child.Pages.Add(new PageContent { Child = new() });
        };
        paginator.PagesChanged += (_, e) => changes.Add((e.Start, e.Count, paginator.PageCount));
        AddReference(sequence, child);
        await Assert.That((progress.Count, changes.Count)).IsEqualTo((progressCount, changeCount));
        await Assert.That(progress[0]).IsEqualTo((1, 1, appendedPage));
        for (var index = 1; index < progress.Count; index++)
        {
            await Assert.That(progress[index]).IsEqualTo((appendedPage, 1, finalPageCount));
        }

        for (var index = 0; index < changes.Count - 1; index++)
        {
            await Assert.That(changes[index]).IsEqualTo((appendedPage, 1, finalPageCount));
        }

        await Assert.That(changes[^1]).IsEqualTo((1, 1, finalPageCount));
    }

    /// <summary>Records the shared notification test's event ranges.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedNotificationRanges()
    {
        const int expectedProgressCount = 4;
        const int expectedChangeCount = 8;
        const int expectedStart = 3;
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        var first = CreateDocument();
        _ = first.Pages.Add(new PageContent { Child = new() });
        AddReference(sequence, first);
        var second = CreateDocument();
        AddReference(sequence, second);
        sequence.EndInit();
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var progress = new List<(int Start, int Count)>();
        var changes = new List<(int Start, int Count)>();
        paginator.PaginationProgress += (_, e) => progress.Add((e.Start, e.Count));
        paginator.PagesChanged += (_, e) => changes.Add((e.Start, e.Count));
        _ = second.Pages.Add(new PageContent { Child = new() });
        await Assert.That((progress.Count, changes.Count)).IsEqualTo((expectedProgressCount, expectedChangeCount));
        await Assert.That(progress.TrueForAll(static value => value == (expectedStart, 1))).IsTrue();
        await Assert.That(changes.TrueForAll(static value => value == (expectedStart, 1))).IsTrue();
    }

    /// <summary>Records notifications after repeated paginator queries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedPaginatorAccessAndNotifications()
    {
        const int firstProgressCount = 5;
        const int firstChangeCount = 10;
        const int totalProgressCount = 28;
        const int totalChangeCount = 56;
        var document = CreateDocument();
        var sequence = CreateSequence(document);
        var paginator = (DynamicDocumentPaginator)sequence.DocumentPaginator;
        var progress = new List<(int, int)>();
        var changes = new List<(int, int)>();
        paginator.PaginationProgress += (_, e) => progress.Add((e.Start, e.Count));
        paginator.PagesChanged += (_, e) => changes.Add((e.Start, e.Count));
        _ = document.Pages.Add(new PageContent { Child = new() });
        var first = (progress.Count, changes.Count);
        _ = sequence.DocumentPaginator;
        _ = sequence.DocumentPaginator;
        _ = paginator.PageCount;
        _ = paginator.IsPageCountValid;
        _ = paginator.GetPage(0);
        _ = document.Pages.Add(new PageContent { Child = new() });
        await Assert.That((first, progress.Count, changes.Count)).IsEqualTo(((firstProgressCount, firstChangeCount), totalProgressCount, totalChangeCount));
    }

    /// <summary>Records reentrant cancellation after a child completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelFromChildCompletion()
    {
        const int timeoutSeconds = 10;
        var document = CreateDocument();
        var state = new object();
        FixedDocumentSequence? sequence = null;
        document.DocumentPaginator.GetPageCompleted += (_, _) => sequence!.DocumentPaginator.CancelAsync(state);
        sequence = CreateSequence(document);
        var done = new TaskCompletionSource<GetPageCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        sequence.DocumentPaginator.GetPageCompleted += (_, e) => done.TrySetResult(e);
        sequence.DocumentPaginator.GetPageAsync(0, state);
        var result = await done.Task.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        await Assert.That((result.Cancelled, result.Error is null)).IsEqualTo((true, true));
    }

    /// <summary>Records whether a callback can reuse an operation state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReuseStateInsideCompletion()
    {
        var sequence = CreateSequence(CreateDocument());
        var state = new object();
        var completions = new List<bool>();
        sequence.DocumentPaginator.GetPageCompleted += (_, e) =>
        {
            completions.Add(e.Cancelled);
            if (completions.Count != 1)
            {
                return;
            }

            sequence.DocumentPaginator.GetPageAsync(0, state);
        };
        sequence.DocumentPaginator.GetPageAsync(0, state);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await Assert.That(completions.Count).IsEqualTo(1);
    }

    /// <summary>Creates an initialized inline document.</summary>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument()
    {
        var document = new FixedDocument();
        document.BeginInit();
        _ = document.Pages.Add(new PageContent { Child = new() });
        document.EndInit();
        return document;
    }

    /// <summary>Creates an initialized sequence.</summary>
    /// <param name="document">The inline document.</param>
    /// <returns>The sequence.</returns>
    private static FixedDocumentSequence CreateSequence(FixedDocument document)
    {
        var sequence = new FixedDocumentSequence();
        sequence.BeginInit();
        AddReference(sequence, document);
        sequence.EndInit();
        return sequence;
    }

    /// <summary>Adds an inline document to a sequence.</summary>
    /// <param name="sequence">The target sequence.</param>
    /// <param name="document">The document.</param>
    private static void AddReference(FixedDocumentSequence sequence, FixedDocument document)
    {
        var reference = new DocumentReference();
        reference.BeginInit();
        reference.SetDocument(document);
        reference.EndInit();
        sequence.References.Add(reference);
    }
}
