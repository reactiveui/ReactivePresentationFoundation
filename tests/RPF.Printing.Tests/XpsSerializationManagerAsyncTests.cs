// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the serialization manager that writes its pages as background work of the dispatcher.</summary>
public sealed class XpsSerializationManagerAsyncTests
{
    /// <summary>The size of the test pages and of the square they hold.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the test document and of the batch.</summary>
    private const int TwoPages = 2;

    /// <summary>The page counts of a package with one two-page document.</summary>
    private static readonly int[] TwoPagesInOneDocument = [TwoPages];

    /// <summary>Verifies saving only queues the work: the pages are written and the completion reported once the dispatcher runs.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SavingReturnsBeforeThePagesAreWritten()
    {
        var run = Run(false, static manager => manager.SaveAsXaml(CreateDocument(TwoPages)));

        await Assert.That(run.PagesBeforeDispatch).IsEqualTo(0);
        await Assert.That(run.CompletedBeforeDispatch).IsEqualTo(0);
        await Assert.That(run.Pages).IsEqualTo(TwoPages);
        await Assert.That(run.Completed.Count).IsEqualTo(1);
        await Assert.That(run.Completed[0].Cancelled).IsFalse();
        await Assert.That(run.Completed[0].Error).IsNull();
        await Assert.That(run.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies a commit writes the saved visuals of a batch before it returns, and the completion follows on the dispatcher.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommitWritesTheBatchBeforeItReturns()
    {
        var run = Run(true, static manager =>
        {
            manager.Commit();
            manager.SaveAsXaml(CreateVisual());
            manager.SaveAsXaml(CreateVisual());
            manager.Commit();
        });

        await Assert.That(run.PagesBeforeDispatch).IsEqualTo(TwoPages);
        await Assert.That(run.CompletedBeforeDispatch).IsEqualTo(0);
        await Assert.That(run.Completed.Count).IsEqualTo(1);
        await Assert.That(run.Completed[0].Error).IsNull();
        await Assert.That(run.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies canceling stops the queued work and reports a canceled completion.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelStopsTheQueuedWork()
    {
        var run = Run(false, static manager =>
        {
            manager.SaveAsXaml(CreateDocument(TwoPages));
            manager.CancelAsync();
        });

        await Assert.That(run.Pages).IsEqualTo(0);
        await Assert.That(run.Completed.Count).IsEqualTo(1);
        await Assert.That(run.Completed[0].Cancelled).IsTrue();
        await Assert.That(run.Completed[0].Error).IsNull();
    }

    /// <summary>Verifies the work of a page is split into pieces: canceling while the first piece of a page runs leaves the page unfinished.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelInsideAPageStopsBeforeThePageEnds()
    {
        var run = Run(false, static manager =>
        {
            manager.XpsSerializationPrintTicketRequired += (_, e) =>
            {
                if (e.PrintTicketLevel != PrintTicketLevel.FixedPagePrintTicket)
                {
                    return;
                }

                manager.CancelAsync();
            };
            manager.SaveAsXaml(CreateDocument(TwoPages));
        });

        await Assert.That(run.Pages).IsEqualTo(0);
        await Assert.That(run.Completed.Count).IsEqualTo(1);
        await Assert.That(run.Completed[0].Cancelled).IsTrue();
    }

    /// <summary>Verifies a page with several children is written in pieces and that the pieces give the same package as writing it at once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PagePiecesGiveTheSamePackage()
    {
        var run = Run(false, static manager => manager.SaveAsXaml(CreateDocument(TwoPages)));
        await using var direct = new MemoryStream();
        XpsSavedPackage.Save(direct, CreateDocument(TwoPages));

        await Assert.That(run.Completed[0].Error).IsNull();
        await Assert.That(run.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(XpsSavedPackage.ReadPageCounts(direct)).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies a failure of the background work is reported by the completion event, and an unsupported object is refused at once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FailureIsReportedByTheCompletionEvent()
    {
        var run = Run(false, static manager => manager.SaveAsXaml(new FixedDocument()));
        var refused = Run(false, static manager =>
        {
            try
            {
                manager.SaveAsXaml("text");
            }
            catch (XpsSerializationException)
            {
                manager.CancelAsync();
            }
        });

        await Assert.That(run.Completed.Count).IsEqualTo(1);
        await Assert.That(run.Completed[0].Cancelled).IsFalse();
        await Assert.That(run.Completed[0].Error).IsTypeOf<XpsSerializationException>();
        await Assert.That(refused.Completed.Count).IsEqualTo(1);
        await Assert.That(refused.Completed[0].Cancelled).IsTrue();
    }

    /// <summary>Creates a document whose pages each hold one square.</summary>
    /// <param name="pageCount">The number of pages.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int pageCount)
    {
        var document = new FixedDocument();
        for (var index = 0; index < pageCount; index++)
        {
            var page = new FixedPage { Width = Size, Height = Size };
            _ = page.Children.Add(new Rectangle { Width = Size, Height = Size, Fill = Brushes.Red });
            _ = document.Pages.Add(new() { Child = page });
        }

        return document;
    }

    /// <summary>Creates a visual that draws one square.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual()
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Blue, null, new(0, 0, Size, Size));
        return visual;
    }

    /// <summary>Uses a background manager on the dispatcher of the calling thread and records what happens before and after the dispatcher runs.</summary>
    /// <param name="batchMode">Whether the manager works in batch mode.</param>
    /// <param name="use">Saves objects with the manager.</param>
    /// <returns>What was written and reported.</returns>
    private static AsyncRun Run(bool batchMode, Action<XpsSerializationManagerAsync> use)
    {
        using var stream = new MemoryStream();
        var completed = new List<XpsSerializationCompletedEventArgs>();
        var pages = 0;
        int pagesBeforeDispatch;
        int completedBeforeDispatch;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            using var manager = new XpsSerializationManagerAsync(new XpsPackagingPolicy(document), batchMode);
            manager.XpsSerializationCompleted += (_, e) => completed.Add(e);
            manager.XpsSerializationProgressChanged += (_, e) => pages += e.WritingLevel == XpsWritingProgressChangeLevel.FixedPageWritingProgress ? 1 : 0;
            use(manager);
            pagesBeforeDispatch = pages;
            completedBeforeDispatch = completed.Count;
            RunDispatcher();
        }

        var failed = completed.Count == 0 || completed[0].Cancelled || completed[0].Error is not null;
        return new(pagesBeforeDispatch, completedBeforeDispatch, pages, completed, failed ? [] : XpsSavedPackage.ReadPageCounts(stream));
    }

    /// <summary>Lets the dispatcher of the calling thread run until its background work is done.</summary>
    private static void RunDispatcher()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(ExitFrame), frame);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object? ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }

    /// <summary>Describes what a background manager wrote and reported.</summary>
    /// <param name="PagesBeforeDispatch">The pages written before the dispatcher ran.</param>
    /// <param name="CompletedBeforeDispatch">The completions reported before the dispatcher ran.</param>
    /// <param name="Pages">The pages written in the end.</param>
    /// <param name="Completed">The completions reported in the end.</param>
    /// <param name="PageCounts">The page counts of the documents of the package; empty when the work did not finish.</param>
    private sealed record AsyncRun(int PagesBeforeDispatch, int CompletedBeforeDispatch, int Pages, List<XpsSerializationCompletedEventArgs> Completed, List<int> PageCounts);
}
