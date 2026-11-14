// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling.Ipp;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Xps;

namespace RPF.Printing.Tests;

/// <summary>
/// Tests printing to a queue that takes no XPS, such as a CUPS printer: the pages are drawn into a PDF document by the writer the
/// rendering host registered. The tests register a writer that records the pages.
/// </summary>
[NotInParallel(nameof(PrintQueuePageTests))]
public sealed class PrintQueuePageTests
{
    /// <summary>The name of the printer.</summary>
    private const string Office = "Office";

    /// <summary>The size of the pages of the test document.</summary>
    private const double PageSize = 100;

    /// <summary>The width of the pages of the test paginator.</summary>
    private const double PaginatorWidth = 200;

    /// <summary>The height of the pages of the test paginator.</summary>
    private const double PaginatorHeight = 300;

    /// <summary>The width of Letter media, which a page without a size gets.</summary>
    private const double LetterWidth = 816;

    /// <summary>The height of Letter media.</summary>
    private const double LetterHeight = 1056;

    /// <summary>The number of pages of the test documents.</summary>
    private const int TwoPages = 2;

    /// <summary>The number of pages of the test paginator.</summary>
    private const int ThreePages = 3;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The format CUPS is told for a PDF document.</summary>
    private const string Pdf = "application/pdf";

    /// <summary>The format CUPS is told for an XPS document.</summary>
    private const string Xps = "application/vnd.ms-xpsdocument";

    /// <summary>Verifies a fixed document is drawn page by page into one PDF job, with the print ticket and the progress of an XPS job.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentIsDrawnIntoAPdfJob()
    {
        var observed = Run();

        await Assert.That(observed.Document).IsEqualTo(Document(RecordingDocumentWriterFactory.Page(nameof(FixedPage), PageSize, PageSize), TwoPages));
        await Assert.That(observed.Format).IsEqualTo(Pdf);
        await Assert.That(observed.JobCopies).IsEqualTo(Copies);
        await Assert.That(observed.Progress).IsEqualTo(TwoPages + TwoPages);
        await Assert.That(observed.Tickets).IsEqualTo(ThreePages);
        await Assert.That(observed.Disposed).IsEqualTo(1);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string Document, string? Format, int? JobCopies, int Progress, int Tickets, int Disposed) Run()
        {
            var factory = new RecordingDocumentWriterFactory();
            var cups = CreateCups();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(cups, PrintSystemProbe.Machine));
            using var queue = server.GetPrintQueue(Office);
            var progress = 0;
            var tickets = 0;
            ImageServices.VisualDocumentWriterFactory = factory;
            try
            {
                var writer = PrintQueue.CreateXpsDocumentWriter(queue);
                writer.WritingProgressChanged += (_, _) => progress++;
                writer.WritingPrintTicketRequired += (_, _) => tickets++;
                writer.Write(CreateDocument(TwoPages), new PrintTicket { CopyCount = Copies });
            }
            finally
            {
                ImageServices.VisualDocumentWriterFactory = null;
            }

            var job = cups.Jobs[0];
            return (Read(job), job.Format, job.Attributes.Find("copies")?.Number, progress, tickets, factory.Disposed);
        }
    }

    /// <summary>Verifies visuals, a batch of visuals and the pages of a paginator are drawn with the sizes the XPS writer gives them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VisualsAndPaginatorsAreDrawn()
    {
        var observed = Run();
        const string visual = nameof(DrawingVisual);

        await Assert.That(observed.Visual).IsEqualTo(Document(RecordingDocumentWriterFactory.Page(visual, LetterWidth, LetterHeight), 1));
        await Assert.That(observed.SizedVisual).IsEqualTo(Document(RecordingDocumentWriterFactory.Page(visual, PaginatorHeight, PaginatorWidth), 1));
        await Assert.That(observed.Batch).IsEqualTo(Document(RecordingDocumentWriterFactory.Page(visual, LetterWidth, LetterHeight), TwoPages));
        await Assert.That(observed.Paginator).IsEqualTo(Document(RecordingDocumentWriterFactory.Page(visual, PaginatorWidth, PaginatorHeight), ThreePages));
        await Assert.That(observed.Jobs).IsEqualTo(TwoPages + TwoPages);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string Visual, string SizedVisual, string Batch, string Paginator, int Jobs) Run()
        {
            var cups = CreateCups();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(cups, PrintSystemProbe.Machine));
            using var queue = server.GetPrintQueue(Office);
            ImageServices.VisualDocumentWriterFactory = new RecordingDocumentWriterFactory();
            try
            {
                PrintQueue.CreateXpsDocumentWriter(queue).Write(CreateVisual());
                var landscape = new PrintTicket { PageMediaSize = new(PaginatorWidth, PaginatorHeight), PageOrientation = PageOrientation.Landscape };
                PrintQueue.CreateXpsDocumentWriter(queue).Write(CreateVisual(), landscape);
                var collator = PrintQueue.CreateXpsDocumentWriter(queue).CreateVisualsCollator();
                collator.BeginBatchWrite();
                collator.Write(CreateVisual());
                collator.Write(CreateVisual());
                collator.EndBatchWrite();
                PrintQueue.CreateXpsDocumentWriter(queue).Write(new VisualPaginator(ThreePages, new(PaginatorWidth, PaginatorHeight)));
            }
            finally
            {
                ImageServices.VisualDocumentWriterFactory = null;
            }

            var jobs = cups.Jobs;
            return (Read(jobs[0]), Read(jobs[1]), Read(jobs[TwoPages]), Read(jobs[ThreePages]), jobs.Count);
        }
    }

    /// <summary>Verifies a canceled job is given up, and a queue gets XPS while no writer for another format is registered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CanceledJobIsGivenUpAndXpsIsTheFallback()
    {
        var observed = Run();

        await Assert.That(observed.Cancellations).IsEqualTo(1);
        await Assert.That(observed.JobsAfterCancel).IsEqualTo(0);
        await Assert.That(observed.Disposed).IsEqualTo(1);
        await Assert.That(observed.FallbackFormat).IsEqualTo(Xps);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int Cancellations, int JobsAfterCancel, int Disposed, string? FallbackFormat) Run()
        {
            var factory = new RecordingDocumentWriterFactory();
            var cups = CreateCups();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(cups, PrintSystemProbe.Machine));
            using var queue = server.GetPrintQueue(Office);
            var cancellations = 0;
            int jobsAfterCancel;
            ImageServices.VisualDocumentWriterFactory = factory;
            try
            {
                var writer = PrintQueue.CreateXpsDocumentWriter(queue);
                writer.WritingProgressChanged += (_, _) => queue.PrintingIsCancelled = true;
                writer.WritingCancelled += (_, e) => cancellations += e.Error is PrintingCanceledException ? 1 : 0;
                writer.Write(CreateDocument(TwoPages));
                jobsAfterCancel = cups.Jobs.Count;
            }
            finally
            {
                ImageServices.VisualDocumentWriterFactory = null;
            }

            PrintQueue.CreateXpsDocumentWriter(queue).Write(CreateVisual());
            return (cancellations, jobsAfterCancel, factory.Disposed, cups.Jobs[0].Format);
        }
    }

    /// <summary>Verifies the pages of an XPS file are drawn, with and without notifications, since the queue cannot take the file as it is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PagesOfAnXpsFileAreDrawn()
    {
        var observed = Run();
        var expected = Document(RecordingDocumentWriterFactory.Page(nameof(FixedPage), PageSize, PageSize), TwoPages);

        await Assert.That(observed.WithNotifications).IsEqualTo(expected);
        await Assert.That(observed.WithoutNotifications).IsEqualTo(expected);
        await Assert.That(observed.WithoutWriterFailed).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string WithNotifications, string WithoutNotifications, bool WithoutWriterFailed) Run()
        {
            var cups = CreateCups();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(cups, PrintSystemProbe.Machine));
            using var queue = server.GetPrintQueue(Office);
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
            try
            {
                using var source = new MemoryStream();
                XpsSavedPackage.Save(source, CreateDocument(TwoPages));
                File.WriteAllBytes(path, source.ToArray());
                ImageServices.VisualDocumentWriterFactory = new RecordingDocumentWriterFactory();
                PrintQueue.CreateXpsDocumentWriter(queue).Write(path);
                PrintQueue.CreateXpsDocumentWriter(queue).Write(path, XpsDocumentNotificationLevel.ReceiveNotificationDisabled);
                ImageServices.VisualDocumentWriterFactory = null;
                var failed = PrintSystemProbe.Catch<Exception>(
                    () => PrintQueue.CreateXpsDocumentWriter(queue).Write(path, XpsDocumentNotificationLevel.ReceiveNotificationDisabled)) is not null;
                return (Read(cups.Jobs[0]), Read(cups.Jobs[1]), failed);
            }
            finally
            {
                ImageServices.VisualDocumentWriterFactory = null;
                File.Delete(path);
            }
        }
    }

    /// <summary>Creates a CUPS server with one printer.</summary>
    /// <returns>The server.</returns>
    private static FakeCupsServer CreateCups()
    {
        var cups = new FakeCupsServer();
        _ = cups.AddPrinter(Office).Add("copies-supported", IppTag.Range, (1, Copies)).Add("copies-default", IppTag.Integer, 1);
        return cups;
    }

    /// <summary>Reads the document of a job as text.</summary>
    /// <param name="job">The job.</param>
    /// <returns>The text; empty when the job has no document.</returns>
    private static string Read(FakeCupsServer.FakeJob job) => Encoding.ASCII.GetString(job.Document ?? []);

    /// <summary>Builds the text of a recorded document with a number of equal pages.</summary>
    /// <param name="page">The line of a page.</param>
    /// <param name="pageCount">The number of pages.</param>
    /// <returns>The text.</returns>
    private static string Document(string page, int pageCount)
    {
        var text = new StringBuilder(RecordingDocumentWriterFactory.Header).Append('\n');
        for (var index = 0; index < pageCount; index++)
        {
            _ = text.Append(page).Append('\n');
        }

        return text.Append(RecordingDocumentWriterFactory.Trailer).Append('\n').ToString();
    }

    /// <summary>Creates a document whose pages each hold one square.</summary>
    /// <param name="pageCount">The number of pages.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int pageCount)
    {
        var document = new FixedDocument();
        for (var index = 0; index < pageCount; index++)
        {
            var page = new FixedPage { Width = PageSize, Height = PageSize };
            _ = page.Children.Add(new Rectangle { Width = PageSize, Height = PageSize, Fill = Brushes.Red });
            _ = document.Pages.Add(new() { Child = page });
        }

        return document;
    }

    /// <summary>Creates a visual that draws a square.</summary>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual()
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Blue, null, new(0, 0, PageSize, PageSize));
        return visual;
    }

    /// <summary>A paginator with a fixed number of pages of one size, each of which draws a square.</summary>
    /// <param name="pageCount">The number of pages.</param>
    /// <param name="pageSize">The size of the pages.</param>
    private sealed class VisualPaginator(int pageCount, Size pageSize) : DocumentPaginator
    {
        /// <inheritdoc/>
        public override bool IsPageCountValid => true;

        /// <inheritdoc/>
        public override int PageCount => pageCount;

        /// <inheritdoc/>
        public override Size PageSize { get; set; } = pageSize;

        /// <inheritdoc/>
        public override IDocumentPaginatorSource? Source => null;

        /// <inheritdoc/>
        public override DocumentPage GetPage(int pageNumber) => new(CreateVisual(), PageSize, new(default, PageSize), new(default, PageSize));
    }
}
