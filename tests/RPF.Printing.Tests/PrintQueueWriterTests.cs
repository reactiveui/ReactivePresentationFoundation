// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Printing.Spooling;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests the document writer that prints to a print queue, against a print system inside the test process.</summary>
public sealed class PrintQueueWriterTests
{
    /// <summary>The name of the queue.</summary>
    private const string QueueName = "Office";

    /// <summary>A job description.</summary>
    private const string Description = "Quarterly report";

    /// <summary>The name WPF gives a job without a description.</summary>
    private const string DefaultJobName = "Xps Document";

    /// <summary>The size of the test pages and of the square they hold.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the test document and of the batch.</summary>
    private const int TwoPages = 2;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The page counts of a package with one two-page document.</summary>
    private static readonly int[] TwoPagesInOneDocument = [TwoPages];

    /// <summary>The content of a file that is no XPS document.</summary>
    private static readonly byte[] NotAPackage = [1, 2, 3];

    /// <summary>Verifies a write prints a document as one job with the description, the print ticket and the pages of the write.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WriterPrintsADocumentAsAJob()
    {
        var observed = Run();

        await Assert.That(observed.Names).IsEquivalentTo([Description, DefaultJobName]);
        await Assert.That(observed.Spooling).IsFalse();
        await Assert.That(observed.Pages).IsEqualTo(TwoPages);
        await Assert.That(observed.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(observed.JobCopies).IsEqualTo(Copies);
        await Assert.That(observed.DocumentCopies).IsEqualTo(Copies);
        await Assert.That(observed.Progress).IsEqualTo(TwoPages + TwoPages);
        await Assert.That(observed.ReusedWriterFailed).IsTrue();
        await Assert.That(static () => PrintQueue.CreateXpsDocumentWriter((PrintQueue)null!)).Throws<ArgumentNullException>();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string[] Names, bool Spooling, int Pages, List<int> PageCounts, int? JobCopies, int? DocumentCopies, int Progress, bool ReusedWriterFailed) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var jobs = spooler.FindQueue(QueueName).Jobs;
            var progress = 0;
            queue.CurrentJobSettings.Description = Description;
            var writer = PrintQueue.CreateXpsDocumentWriter(queue);
            writer.WritingProgressChanged += (_, _) => progress++;
            writer.Write(CreateDocument(TwoPages), new PrintTicket { CopyCount = Copies });
            var reused = PrintSystemProbe.Catch<XpsWriterException>(() => writer.Write(CreateDocument(1))) is not null;
            queue.CurrentJobSettings.Description = null;
            PrintQueue.CreateXpsDocumentWriter(queue).Write(CreateVisual());
            using var listed = queue.GetPrintJobInfoCollection();
            List<string> names = [];
            foreach (var job in listed)
            {
                names.Add(job.JobName);
            }

            using var first = queue.GetJob(1);
            using var package = OpenJob(jobs, 1);
            return ([.. names], first.IsSpooling, first.NumberOfPages, XpsSavedPackage.ReadPageCounts(package), jobs.GetTicket(1)?.CopyCount, ReadDocumentCopies(package), progress, reused);
        }
    }

    /// <summary>Verifies a batch of visuals prints as one job whose print ticket is the one of the sequence.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BatchPrintsVisualsAsOneJob()
    {
        var observed = Run();

        await Assert.That(observed.JobsWhileOpen).IsEqualTo(1);
        await Assert.That(observed.SpoolingWhileOpen).IsTrue();
        await Assert.That(observed.Spooling).IsFalse();
        await Assert.That(observed.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(observed.JobCopies).IsEqualTo(Copies);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int JobsWhileOpen, bool SpoolingWhileOpen, bool Spooling, List<int> PageCounts, int? JobCopies) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var jobs = spooler.FindQueue(QueueName).Jobs;
            var collator = PrintQueue.CreateXpsDocumentWriter(queue).CreateVisualsCollator(new() { CopyCount = Copies }, null);
            collator.BeginBatchWrite();
            collator.Write(CreateVisual());
            collator.Write(CreateVisual());
            queue.Refresh();
            var jobsWhileOpen = queue.NumberOfJobs;
            using var job = queue.GetJob(1);
            var spoolingWhileOpen = job.IsSpooling;
            collator.EndBatchWrite();
            job.Refresh();
            using var package = OpenJob(jobs, 1);
            return (jobsWhileOpen, spoolingWhileOpen, job.IsSpooling, XpsSavedPackage.ReadPageCounts(package), jobs.GetTicket(1)?.CopyCount);
        }
    }

    /// <summary>Verifies a background write prints when the dispatcher runs, and a canceled background write gives its job up.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BackgroundWritePrintsOrGivesUp()
    {
        var observed = Run();

        await Assert.That(observed.Completed).IsEquivalentTo([false, true]);
        await Assert.That(observed.PageCounts).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(observed.Jobs).IsEqualTo(1);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (List<bool> Completed, List<int> PageCounts, int Jobs) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            List<bool> completed = [];
            var writer = PrintQueue.CreateXpsDocumentWriter(queue);
            writer.WritingCompleted += (_, e) => completed.Add(e.Cancelled);
            writer.WriteAsync(CreateDocument(TwoPages));
            PumpDispatcher();
            var canceled = PrintQueue.CreateXpsDocumentWriter(queue);
            canceled.WritingCompleted += (_, e) => completed.Add(e.Cancelled);
            canceled.WriteAsync(CreateDocument(TwoPages));
            canceled.CancelAsync();
            PumpDispatcher();
            queue.Refresh();
            using var package = OpenJob(spooler.FindQueue(QueueName).Jobs, 1);
            return (completed, XpsSavedPackage.ReadPageCounts(package), queue.NumberOfJobs);
        }
    }

    /// <summary>Verifies canceling printing on the queue during a write gives the job up and reports the cancellation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CanceledPrintingIsReported()
    {
        var observed = Run();

        await Assert.That(observed.Cancellations).IsEqualTo(1);
        await Assert.That(observed.Jobs).IsEqualTo(0);
        await Assert.That(observed.FlagIsReset).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int Cancellations, int Jobs, bool FlagIsReset) Run()
        {
            using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var cancellations = 0;
            var writer = PrintQueue.CreateXpsDocumentWriter(queue);
            writer.WritingProgressChanged += (_, _) => queue.PrintingIsCancelled = true;
            writer.WritingCancelled += (_, e) => cancellations += e.Error is PrintingCanceledException ? 1 : 0;
            writer.Write(CreateDocument(TwoPages));
            queue.Refresh();
            return (cancellations, queue.NumberOfJobs, !queue.PrintingIsCancelled);
        }
    }

    /// <summary>Verifies an XPS file is printed page by page with notifications, copied as it is without them, and printed page by page by a job without fast copy.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilesArePrintedOrCopied()
    {
        var observed = Run();

        await Assert.That(observed.RewrittenPages).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(observed.CopiedAsItIs).IsTrue();
        await Assert.That(observed.JobPages).IsEquivalentTo(TwoPagesInOneDocument);
        await Assert.That(observed.JobName).IsEqualTo(Description);
        await Assert.That(observed.JobHasStream).IsFalse();
        await Assert.That(observed.Jobs).IsEqualTo(Copies);
        await Assert.That(observed.BadFileFailed).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (List<int> RewrittenPages, bool CopiedAsItIs, List<int> JobPages, string JobName, bool JobHasStream, int Jobs, bool BadFileFailed) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var jobs = spooler.FindQueue(QueueName).Jobs;
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
            var badPath = $"{path}.bad";
            try
            {
                using var source = new MemoryStream();
                XpsSavedPackage.Save(source, CreateDocument(TwoPages));
                var file = source.ToArray();
                File.WriteAllBytes(path, file);
                File.WriteAllBytes(badPath, NotAPackage);
                PrintQueue.CreateXpsDocumentWriter(queue).Write(path);
                PrintQueue.CreateXpsDocumentWriter(queue).Write(path, XpsDocumentNotificationLevel.ReceiveNotificationDisabled);
                using var job = queue.AddJob(Description, path, false);
                var badFile = PrintSystemProbe.Catch<PrintJobException>(() => queue.AddJob(Description, badPath, false)) is not null;
                queue.Refresh();
                using var rewritten = OpenJob(jobs, 1);
                using var printed = OpenJob(jobs, job.JobIdentifier);
                var copied = jobs.GetDocument(TwoPages).AsSpan().SequenceEqual(file);
                return (XpsSavedPackage.ReadPageCounts(rewritten), copied, XpsSavedPackage.ReadPageCounts(printed), job.JobName, job.JobStream is not null, queue.NumberOfJobs, badFile);
            }
            finally
            {
                File.Delete(path);
                File.Delete(badPath);
            }
        }
    }

    /// <summary>Opens the document a job holds.</summary>
    /// <param name="jobs">The jobs of the queue.</param>
    /// <param name="identifier">The identifier of the job.</param>
    /// <returns>The document, as a stream.</returns>
    private static MemoryStream OpenJob(MemoryPrintJobList jobs, int identifier) => new(jobs.GetDocument(identifier));

    /// <summary>Reads the copy count of the print ticket of the first document of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The copy count; null when the document has no print ticket or the ticket has no copy count.</returns>
    private static int? ReadDocumentCopies(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        return document.FixedDocumentSequenceReader.FixedDocuments[0].PrintTicket?.CopyCount;
    }

    /// <summary>Runs the work the dispatcher of the calling thread holds.</summary>
    private static void PumpDispatcher()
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
}
