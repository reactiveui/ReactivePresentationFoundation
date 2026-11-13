// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the document writer and the visuals collator that write into an XPS document.</summary>
public sealed class XpsDocumentWriterTests
{
    /// <summary>The size of the test pages and of the square they hold.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the test document and of the batch.</summary>
    private const int TwoPages = 2;

    /// <summary>The copy count of the print ticket of a sequence.</summary>
    private const int SequenceCopies = 2;

    /// <summary>The copy count of the print ticket of a document.</summary>
    private const int DocumentCopies = 3;

    /// <summary>The copy count of the print ticket of a page.</summary>
    private const int PageCopies = 4;

    /// <summary>The page counts of a package with one two-page document.</summary>
    private static readonly int[] TwoPagesInOneDocument = [TwoPages];

    /// <summary>The progress a document of two pages reports: each part with its position among the parts of its level.</summary>
    private static readonly (WritingProgressChangeLevel Level, int Number)[] DocumentProgress =
    [
        (WritingProgressChangeLevel.FixedPageWritingProgress, 1),
        (WritingProgressChangeLevel.FixedPageWritingProgress, TwoPages),
        (WritingProgressChangeLevel.FixedDocumentWritingProgress, 1),
        (WritingProgressChangeLevel.FixedDocumentSequenceWritingProgress, 1),
    ];

    /// <summary>The print tickets a document writer asks for when the caller supplied the one of the document.</summary>
    private static readonly (PrintTicketLevel Level, int Sequence)[] RequestsAroundADocumentTicket =
    [
        (PrintTicketLevel.FixedDocumentSequencePrintTicket, 1),
        (PrintTicketLevel.FixedPagePrintTicket, 1),
        (PrintTicketLevel.FixedPagePrintTicket, TwoPages),
    ];

    /// <summary>Verifies a writer writes one object, reports each part with its position, and then accepts nothing more.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterWritesOneObject()
    {
        var progress = new List<(WritingProgressChangeLevel Level, int Number)>();
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var writer = XpsDocument.CreateXpsDocumentWriter(document);
            writer.WritingProgressChanged += (_, e) => progress.Add((e.WritingLevel, e.Number));

            await Assert.That(writer.CancelAsync).Throws<XpsWriterException>();
            writer.Write(CreateDocument(TwoPages));
            await Assert.That(() => writer.Write(CreateDocument(1))).Throws<XpsWriterException>();
            await Assert.That(() => writer.CreateVisualsCollator()).Throws<XpsWriterException>();
            writer.CancelAsync();
            await Assert.That(writer.CancelAsync).Throws<XpsWriterException>();
        }

        await Assert.That(static () => XpsDocument.CreateXpsDocumentWriter(null!)).Throws<ArgumentNullException>();
        await Assert.That(progress).IsEquivalentTo(DocumentProgress);
        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies the print ticket of the caller answers the level of the written object and the event answers the other levels.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintTicketOfTheCallerAnswersItsLevel()
    {
        var requests = new List<(PrintTicketLevel Level, int Sequence)>();
        var requestsWithoutTicket = 0;
        await using var stream = new MemoryStream();
        await using var other = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var writer = XpsDocument.CreateXpsDocumentWriter(document);
            writer.WritingPrintTicketRequired += (_, e) =>
            {
                requests.Add((e.CurrentPrintTicketLevel, e.Sequence));
                e.CurrentPrintTicket = new() { CopyCount = e.CurrentPrintTicketLevel == PrintTicketLevel.FixedPagePrintTicket ? PageCopies : SequenceCopies };
            };
            writer.Write(CreateDocument(TwoPages), new PrintTicket { CopyCount = DocumentCopies });
        }

        using (var package = Package.Open(other, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var writer = XpsDocument.CreateXpsDocumentWriter(document);
            writer.WritingPrintTicketRequired += (_, _) => requestsWithoutTicket++;
            writer.Write(CreateDocument(1), null);
        }

        var copies = ReadCopies(stream);

        await Assert.That(requests).IsEquivalentTo(RequestsAroundADocumentTicket);
        await Assert.That(copies.Sequence).IsEqualTo(SequenceCopies);
        await Assert.That(copies.Document).IsEqualTo(DocumentCopies);
        await Assert.That(copies.LastPage).IsEqualTo(PageCopies);
        await Assert.That(requestsWithoutTicket).IsEqualTo(0);
    }

    /// <summary>Verifies a collator writes visuals as the pages of one document with the print tickets it was given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollatorWritesVisualsAsPages()
    {
        var requests = new List<(PrintTicketLevel Level, int Sequence)>();
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var writer = XpsDocument.CreateXpsDocumentWriter(document);
            writer.WritingPrintTicketRequired += (_, e) => requests.Add((e.CurrentPrintTicketLevel, e.Sequence));
            var collator = writer.CreateVisualsCollator(new() { CopyCount = SequenceCopies }, new() { CopyCount = DocumentCopies });
            collator.BeginBatchWrite();

            await Assert.That(() => writer.Write(CreateVisual())).Throws<XpsWriterException>();
            await Assert.That(() => writer.CreateVisualsCollator()).Throws<XpsWriterException>();
            collator.Write(CreateVisual());
            collator.Write(CreateVisual(), new() { CopyCount = PageCopies });
            await Assert.That(() => collator.WriteAsync(CreateVisual())).Throws<XpsWriterException>();
            await Assert.That(collator.CancelAsync).Throws<XpsWriterException>();
            collator.EndBatchWrite();
            await Assert.That(() => collator.Write(CreateVisual())).Throws<XpsWriterException>();
            await Assert.That(collator.Cancel).Throws<XpsWriterException>();
        }

        var copies = ReadCopies(stream);

        await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(requests).IsEquivalentTo(new[] { (PrintTicketLevel.FixedPagePrintTicket, 1) });
        await Assert.That(copies.Sequence).IsEqualTo(SequenceCopies);
        await Assert.That(copies.Document).IsEqualTo(DocumentCopies);
        await Assert.That(copies.LastPage).IsEqualTo(PageCopies);
    }

    /// <summary>Verifies a batch that wrote nothing cannot be ended.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EmptyBatchCannotBeEnded()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var writer = XpsDocument.CreateXpsDocumentWriter(document);
        var collator = writer.CreateVisualsCollator();

        await Assert.That(collator.EndBatchWrite).Throws<XpsWriterException>();
        await Assert.That(() => writer.Write(CreateVisual())).Throws<XpsWriterException>();
    }

    /// <summary>Verifies writing an XPS file copies its pages and print tickets, and a file cannot be passed on unchanged into a document.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FileIsCopiedWithItsPrintTickets()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        var emptyPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            using (var source = new XpsDocument(path, FileAccess.ReadWrite))
            {
                var sourceWriter = XpsDocument.CreateXpsDocumentWriter(source);
                sourceWriter.WritingPrintTicketRequired += static (_, e) => e.CurrentPrintTicket = new() { CopyCount = (int)e.CurrentPrintTicketLevel + 1 };
                sourceWriter.Write(CreateDocument(TwoPages));
            }

            using (var empty = new XpsDocument(emptyPath, FileAccess.ReadWrite))
            {
                await Assert.That(empty.FixedDocumentSequenceReader).IsNull();
            }

            await using var stream = new MemoryStream();
            using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
            {
                using var document = new XpsDocument(package);
                XpsDocument.CreateXpsDocumentWriter(document).Write(path);

                await Assert.That(() => XpsDocument.CreateXpsDocumentWriter(document).Write(path, XpsDocumentNotificationLevel.None)).Throws<NotSupportedException>();
                await Assert.That(() => XpsDocument.CreateXpsDocumentWriter(document).Write(emptyPath)).Throws<XpsWriterException>();
                await Assert.That(() => XpsDocument.CreateXpsDocumentWriter(document).WriteAsync(emptyPath, XpsDocumentNotificationLevel.None)).Throws<XpsWriterException>();
            }

            var copies = ReadCopies(stream);

            await Assert.That(XpsSavedPackage.ReadPageCounts(stream)).IsEquivalentTo(TwoPagesInOneDocument);
            await Assert.That(copies.Sequence).IsEqualTo((int)PrintTicketLevel.FixedDocumentSequencePrintTicket + 1);
            await Assert.That(copies.Document).IsEqualTo((int)PrintTicketLevel.FixedDocumentPrintTicket + 1);
            await Assert.That(copies.LastPage).IsEqualTo((int)PrintTicketLevel.FixedPagePrintTicket + 1);
        }
        finally
        {
            File.Delete(path);
            File.Delete(emptyPath);
        }
    }

    /// <summary>Verifies a background write reports its completion with the state of the caller, and a cancellation as canceled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BackgroundWriteReportsItsCompletion()
    {
        var state = new object();
        var written = RunBackground(writer => writer.WriteAsync(CreateDocument(TwoPages), state));
        var canceled = RunBackground(static writer =>
        {
            writer.WriteAsync(CreateDocument(TwoPages));
            writer.CancelAsync();
        });
        var batch = RunBackground(writer =>
        {
            var collator = writer.CreateVisualsCollator();
            collator.WriteAsync(CreateVisual(), state);
            collator.WriteAsync(CreateVisual());
            collator.EndBatchWrite();
        });

        await Assert.That(written.CompletedBeforeDispatch).IsEqualTo(0);
        await Assert.That(written.Completed.Count).IsEqualTo(1);
        await Assert.That(written.Completed[0].Cancelled).IsFalse();
        await Assert.That(written.Completed[0].UserState).IsSameReferenceAs(state);
        await Assert.That(written.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(canceled.Completed.Count).IsEqualTo(1);
        await Assert.That(canceled.Completed[0].Cancelled).IsTrue();
        await Assert.That(batch.Completed.Count).IsEqualTo(1);
        await Assert.That(batch.Completed[0].UserState).IsSameReferenceAs(state);
        await Assert.That(batch.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
    }

    /// <summary>Verifies a writer belongs to the thread that first used it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterBelongsToItsFirstThread()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var writer = XpsDocument.CreateXpsDocumentWriter(document);
        var collator = writer.CreateVisualsCollator();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                collator.BeginBatchWrite();
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }
        });
        thread.Start();
        thread.Join();

        await Assert.That(failure).IsNotNull();
    }

    /// <summary>Verifies the writer exception keeps its message and its cause.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterExceptionKeepsMessageAndCause()
    {
        var cause = new InvalidOperationException("cause");
        var exception = new XpsWriterException("message", cause);

        await Assert.That(exception.Message).IsEqualTo("message");
        await Assert.That(exception.InnerException).IsSameReferenceAs(cause);
        await Assert.That(new XpsWriterException("only").InnerException).IsNull();
        await Assert.That(new XpsWriterException().Message).IsNotEmpty();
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

    /// <summary>Reads the copy counts of the print tickets of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The copy counts of the sequence, the first document and its last page.</returns>
    private static (int? Sequence, int? Document, int? LastPage) ReadCopies(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var sequence = document.FixedDocumentSequenceReader;
        var fixedDocument = sequence.FixedDocuments[0];
        return (sequence.PrintTicket?.CopyCount, fixedDocument.PrintTicket?.CopyCount, fixedDocument.FixedPages[^1].PrintTicket?.CopyCount);
    }

    /// <summary>Uses a writer for a background write on the dispatcher of the calling thread and records the completions.</summary>
    /// <param name="use">Starts the write.</param>
    /// <returns>What was written and reported.</returns>
    private static BackgroundRun RunBackground(Action<XpsDocumentWriter> use)
    {
        using var stream = new MemoryStream();
        var completed = new List<WritingCompletedEventArgs>();
        int completedBeforeDispatch;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var writer = XpsDocument.CreateXpsDocumentWriter(document);
            writer.WritingCompleted += (_, e) => completed.Add(e);
            use(writer);
            completedBeforeDispatch = completed.Count;
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new DispatcherOperationCallback(ExitFrame), frame);
            Dispatcher.PushFrame(frame);
        }

        var failed = completed.Count == 0 || completed[0].Cancelled || completed[0].Error is not null;
        return new(completedBeforeDispatch, completed, failed ? [] : XpsSavedPackage.ReadPageCounts(stream));
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object? ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }

    /// <summary>Describes what a background write wrote and reported.</summary>
    /// <param name="CompletedBeforeDispatch">The completions reported before the dispatcher ran.</param>
    /// <param name="Completed">The completions reported in the end.</param>
    /// <param name="PageCounts">The page counts of the documents of the package; empty when the write did not finish.</param>
    private sealed record BackgroundRun(int CompletedBeforeDispatch, List<WritingCompletedEventArgs> Completed, List<int> PageCounts);
}
