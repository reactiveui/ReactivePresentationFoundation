// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Printing;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests the print dialog against print queues: its defaults, its printable area and its print methods.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class PrintDialogPrintingTests
{
    /// <summary>The name of the queue of a print system of its own.</summary>
    private const string QueueName = "Office";

    /// <summary>The name of the queue a test makes the default of the process.</summary>
    private const string DefaultQueue = "PrintDialogPrintingTests default";

    /// <summary>A job description.</summary>
    private const string Description = "Label";

    /// <summary>The size of the test pages and of the square they hold.</summary>
    private const double Size = 100;

    /// <summary>The number of pages of the test document.</summary>
    private const int TwoPages = 2;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The width of A4 media in device-independent units.</summary>
    private const double A4Width = 210_000 / 25_400.0 * 96;

    /// <summary>The height of A4 media in device-independent units.</summary>
    private const double A4Height = 297_000 / 25_400.0 * 96;

    /// <summary>The width WPF assumes when nothing states the media size.</summary>
    private const double FallbackWidth = 816;

    /// <summary>The height WPF assumes when nothing states the media size.</summary>
    private const double FallbackHeight = 1056;

    /// <summary>A media width in device-independent units.</summary>
    private const double CustomWidth = 300;

    /// <summary>A media height in device-independent units.</summary>
    private const double CustomHeight = 500;

    /// <summary>The largest difference between two sizes that count as equal.</summary>
    private const double Tolerance = 0.01;

    /// <summary>Verifies the dialog prints a visual and a document as jobs on its queue, with the description and the print ticket.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DialogPrintsToItsQueue()
    {
        var observed = Run();

        await Assert.That(observed.Names).IsEquivalentTo([Description, QueueName]);
        await Assert.That(observed.PageCounts).IsEquivalentTo([1, TwoPages]);
        await Assert.That(observed.JobCopies).IsEqualTo(Copies);
        await Assert.That(observed.SequenceCopies).IsEqualTo(Copies);
        await Assert.That(observed.TicketIsUserTicket).IsTrue();
        await Assert.That(observed.BadArguments).DoesNotContain(false);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (List<string> Names, List<int> PageCounts, int? JobCopies, int? SequenceCopies, bool TicketIsUserTicket, bool[] BadArguments) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var jobs = spooler.FindQueue(QueueName).Jobs;
            var dialog = new PrintDialog { PrintQueue = queue };
            var isUserTicket = ReferenceEquals(dialog.PrintTicket, queue.UserPrintTicket);
            dialog.PrintTicket.CopyCount = Copies;
            dialog.PrintVisual(CreateVisual(), Description);
            dialog.PrintDocument(CreateDocument(TwoPages).DocumentPaginator, QueueName);
            var noVisual = PrintSystemProbe.Catch<ArgumentNullException>(() => dialog.PrintVisual(null!, Description)) is not null;
            var noDocument = PrintSystemProbe.Catch<ArgumentNullException>(() => dialog.PrintDocument(null!, Description)) is not null;
            List<string> names = [];
            List<int> pageCounts = [];
            using var listed = queue.GetPrintJobInfoCollection();
            foreach (var job in listed)
            {
                names.Add(job.JobName);
                using var document = new MemoryStream(jobs.GetDocument(job.JobIdentifier));
                pageCounts.AddRange(XpsSavedPackage.ReadPageCounts(document));
            }

            using var first = new MemoryStream(jobs.GetDocument(1));
            return (names, pageCounts, jobs.GetTicket(1)?.CopyCount, ReadSequenceCopies(first), isUserTicket, [noVisual, noDocument]);
        }
    }

    /// <summary>Spools the ticket captured by the AppKit process without accessing an installed printer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedPanelTicketReachesJob()
    {
        const int AcceptedCopies = 2;
        var path = Environment.GetEnvironmentVariable("RPF_ACCEPTED_PRINT_TICKET");
        if (string.IsNullOrEmpty(path))
        {
            Skip.Test("Requires the ticket exported by the native print panel test.");
            return;
        }

        var result = Submit(path);
        await Assert.That(result.Copies).IsEqualTo(AcceptedCopies);
        await Assert.That(result.Collation).IsNotNull();
        await Assert.That(result.JobCopies).IsEqualTo(result.Copies);
        await Assert.That(result.JobCollation).IsEqualTo(result.Collation);
        await Assert.That(result.SequenceCopies).IsEqualTo(result.Copies);

        static (int? Copies, Collation? Collation, int? JobCopies, Collation? JobCollation, int? SequenceCopies) Submit(string file)
        {
            using var input = File.OpenRead(file);
            var ticket = new PrintTicket(input);
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var dialog = new PrintDialog { PrintQueue = queue, PrintTicket = ticket };
            dialog.PrintVisual(CreateVisual(), Description);
            var jobs = spooler.FindQueue(QueueName).Jobs;
            var submitted = jobs.GetTicket(1);
            using var document = new MemoryStream(jobs.GetDocument(1));
            return (ticket.CopyCount, ticket.Collation, submitted?.CopyCount, submitted?.Collation, ReadSequenceCopies(document));
        }
    }

    /// <summary>Verifies the printable area is what the printer reports for the print ticket, and is computed again as WPF computes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintableAreaFollowsTheQueueAndTheTicket()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var dialog = new PrintDialog { PrintQueue = queue };

        var width = dialog.PrintableAreaWidth;
        var height = dialog.PrintableAreaHeight;
        dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
        var staleHeight = dialog.PrintableAreaHeight;
        var landscapeWidth = dialog.PrintableAreaWidth;
        var landscapeHeight = dialog.PrintableAreaHeight;

        await Assert.That(width).IsEqualTo(A4Width).Within(Tolerance);
        await Assert.That(height).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(staleHeight).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(landscapeWidth).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(landscapeHeight).IsEqualTo(A4Width).Within(Tolerance);
    }

    /// <summary>Verifies a dialog without a print queue falls back to the media size of its print ticket, has nothing to print to, and keeps the page limit quirk of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DialogWithoutAQueueFallsBack()
    {
        var dialog = new PrintDialog();
        var sized = new PrintDialog { PrintTicket = new() { PageMediaSize = new(CustomWidth, CustomHeight), PageOrientation = PageOrientation.ReverseLandscape } };

        var queue = dialog.PrintQueue;
        double[] letter = [dialog.PrintableAreaWidth, dialog.PrintableAreaHeight];
        double[] custom = [sized.PrintableAreaWidth, sized.PrintableAreaHeight];
        var visual = PrintSystemProbe.Catch<ArgumentNullException>(() => dialog.PrintVisual(CreateVisual(), Description));
        var document = PrintSystemProbe.Catch<ArgumentNullException>(() => dialog.PrintDocument(CreateDocument(1).DocumentPaginator, Description));
        dialog.MinPage = 0;
        dialog.MaxPage = 0;
        var minimum = PrintSystemProbe.Catch<ArgumentException>(() => dialog.MinPage = 1);
        var maximum = PrintSystemProbe.Catch<ArgumentException>(() => dialog.MaxPage = 1);

        await Assert.That(queue).IsNull();
        await Assert.That(letter).IsEquivalentTo([FallbackWidth, FallbackHeight]);
        await Assert.That(custom).IsEquivalentTo([CustomHeight, CustomWidth]);
        await Assert.That(visual).IsNotNull();
        await Assert.That(visual!.ParamName).IsEqualTo("printQueue");
        await Assert.That(document).IsNotNull();
        await Assert.That(minimum).IsNotNull();
        await Assert.That(maximum).IsNotNull();
        await Assert.That(dialog.PageRange.PageFrom).IsEqualTo(0);
    }

    /// <summary>Verifies a new dialog starts with the default print queue of the machine and the print ticket of that queue.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DialogStartsWithTheDefaultQueue()
    {
        using var server = new LocalPrintServer();
        using var queue = PrintSystemProbe.Install(server, DefaultQueue);
        string? name;
        PageMediaSizeName? media;
        try
        {
            server.DefaultPrintQueue = queue;
            server.Commit();
            var dialog = new PrintDialog();
            name = dialog.PrintQueue?.Name;
            media = dialog.PrintTicket.PageMediaSize?.PageMediaSizeName;
        }
        finally
        {
            _ = PrintServer.DeletePrintQueue(DefaultQueue);
        }

        await Assert.That(name).IsEqualTo(DefaultQueue);
        await Assert.That(media).IsNotNull();
    }

    /// <summary>Reads the copy count of the print ticket of the sequence of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The copy count; null when the sequence has no print ticket or the ticket has no copy count.</returns>
    private static int? ReadSequenceCopies(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        return document.FixedDocumentSequenceReader.PrintTicket?.CopyCount;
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
