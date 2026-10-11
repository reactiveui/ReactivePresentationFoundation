// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Printing;
using System.Printing.Spooling;
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Tests the print system for CUPS against a CUPS server inside the test process.</summary>
public sealed class IppPrintSpoolerTests
{
    /// <summary>The name of the printer with all attributes.</summary>
    private const string Office = "Office";

    /// <summary>The name of a second printer.</summary>
    private const string Lab = "Lab";

    /// <summary>The description of the printer.</summary>
    private const string Info = "Second floor";

    /// <summary>The location of the printer.</summary>
    private const string Location = "Room 2.14";

    /// <summary>The make and model of the printer.</summary>
    private const string Model = "Generic PDF Printer";

    /// <summary>The device of the printer.</summary>
    private const string Device = "ipp://printer.example/ipp/print";

    /// <summary>The speed of the printer.</summary>
    private const int PagesPerMinute = 30;

    /// <summary>The largest number of copies of the printer.</summary>
    private const int MaxCopies = 99;

    /// <summary>A number of copies.</summary>
    private const int Copies = 2;

    /// <summary>The resolution of the printer.</summary>
    private const int Dpi = 600;

    /// <summary>The unit code of dots per inch.</summary>
    private const int DotsPerInch = 3;

    /// <summary>The left margin of the printer in hundredths of a millimeter.</summary>
    private const int LeftMargin = 423;

    /// <summary>The name of the attribute with the description of a printer.</summary>
    private const string PrinterInfo = "printer-info";

    /// <summary>The Win32 code for a missing default print queue.</summary>
    private const int FileNotFound = 2;

    /// <summary>The name of the test job.</summary>
    private const string JobName = "Report";

    /// <summary>The IPP name of A4 media.</summary>
    private const string A4 = "iso_a4_210x297mm";

    /// <summary>The job attributes the print ticket of the test job turns into.</summary>
    private static readonly object?[] SentAttributes = [Copies, "two-sided-short-edge", A4, IppKeywords.Landscape, "monochrome"];

    /// <summary>The pages-per-sheet counts of the printer.</summary>
    private static readonly int[] PagesPerSheet = [1, 2, 4];

    /// <summary>A small PDF document.</summary>
    private static readonly byte[] Pdf = "%PDF-1.7\n%%EOF\n"u8.ToArray();

    /// <summary>Verifies the print server lists the printers of the CUPS server and finds its default printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerListsPrintersAndTheDefault()
    {
        var (cups, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queues = server.GetPrintQueues();
        using var connections = server.GetPrintQueues([EnumeratedPrintQueueTypes.Connections]);
        List<string> names = [];
        foreach (var queue in queues)
        {
            names.Add(queue.Name);
        }

        var noDefault = PrintSystemProbe.Catch<Win32Exception>(() => _ = spooler.DefaultQueueName);
        spooler.DefaultQueueName = Lab;
        var setDefault = cups.DefaultPrinter;
        var readDefault = spooler.DefaultQueueName;
        var otherServer = PrintSystemProbe.Catch<Win32Exception>(() => spooler.OpenServer(@"\\elsewhere", PrintSystemDesiredAccess.None));
        var connect = PrintSystemProbe.Catch<Win32Exception>(() => spooler.Connect(@"\\elsewhere\queue"));
        var disconnect = PrintSystemProbe.Catch<Win32Exception>(() => spooler.Disconnect(@"\\elsewhere\queue"));
        var hasConnections = false;
        foreach (var queue in connections)
        {
            hasConnections |= queue is not null;
        }

        cups.IsReachable = false;
        var unreachable = PrintSystemProbe.Catch<PrintServerException>(() => server.GetPrintQueues());

        await Assert.That(names).IsEquivalentTo([Office, Lab]);
        await Assert.That(hasConnections).IsFalse();
        await Assert.That(noDefault!.NativeErrorCode).IsEqualTo(FileNotFound);
        await Assert.That(setDefault).IsEqualTo(Lab);
        await Assert.That(readDefault).IsEqualTo(Lab);
        await Assert.That(otherServer!.NativeErrorCode).IsEqualTo(PrintSpoolerError.ServerUnavailable);
        await Assert.That(connect!.NativeErrorCode).IsEqualTo(PrintSpoolerError.NotSupported);
        await Assert.That(disconnect!.NativeErrorCode).IsEqualTo(PrintSpoolerError.NotSupported);
        await Assert.That(unreachable).IsNotNull();
        await Assert.That(server.Name).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(server.BeepEnabled).IsFalse();
    }

    /// <summary>Verifies a queue reports the attributes and the state of its CUPS printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueReportsItsPrinter()
    {
        var (_, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);

        using var queue = server.GetPrintQueue(Office);
        using var plain = server.GetPrintQueue(Lab);
        string[] texts = [queue.Name, queue.FullName, queue.ShareName, queue.Comment, queue.Location, queue.Description, queue.QueueDriver.Name, queue.QueuePort.Name];
        bool[] flags = [queue.IsShared, queue.IsQueued, queue.IsOutOfPaper, queue.IsTonerLow, queue.IsPaused, queue.IsXpsDevice, plain.IsShared];
        var status = queue.QueueStatus;
        var speed = queue.AveragePagesPerMinute;
        var missing = PrintSystemProbe.Catch<PrintQueueException>(() => server.GetPrintQueue("Missing"));

        await Assert.That(texts).IsEquivalentTo([Office, Office, Office, Info, Location, $"{Office},{Model},{Location}", Model, Device]);
        await Assert.That(flags).IsEquivalentTo([true, true, true, true, false, false, false]);
        await Assert.That(status).IsEqualTo(PrintQueueStatus.PaperOut | PrintQueueStatus.TonerLow);
        await Assert.That(speed).IsEqualTo(PagesPerMinute);
        await Assert.That(plain.Comment).IsNull();
        await Assert.That(plain.QueueDriver).IsNull();
        await Assert.That(plain.SeparatorFile).IsNull();
        await Assert.That(missing).IsNotNull();
        await Assert.That(missing!.PrinterName).IsEqualTo("Missing");
    }

    /// <summary>Verifies changes and commands reach the CUPS server, which refuses them for a caller that is no administrator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangesNeedAnAdministrator()
    {
        var (cups, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.GetPrintQueue(Lab);

        queue.Comment = Info;
        queue.Location = Location;
        queue.ShareName = Lab;
        queue.Commit();
        queue.Pause();
        queue.Refresh();
        bool[] changed = [queue.IsPaused, queue.IsShared];
        string[] stored = [queue.Comment, queue.Location];
        queue.Resume();
        queue.Refresh();
        var resumed = !queue.IsPaused;
        queue.Priority = Copies;
        var unknownSetting = PrintSystemProbe.Catch<PrintCommitAttributesException>(queue.Commit);
        queue.Refresh();
        cups.IsAdministrator = false;
        queue.Comment = Model;
        var commit = PrintSystemProbe.Catch<PrintCommitAttributesException>(queue.Commit);
        var pause = PrintSystemProbe.Catch<PrintQueueException>(queue.Pause);
        var purge = PrintSystemProbe.Catch<PrintQueueException>(queue.Purge);
        var setDefault = PrintSystemProbe.Catch<Win32Exception>(() => spooler.DefaultQueueName = Lab);
        var serverSetting = PrintSystemProbe.Catch<Win32Exception>(() => spooler.OpenServer(null, PrintSystemDesiredAccess.AdministrateServer).SetValue(nameof(PrintServer.BeepEnabled), true));

        await Assert.That(changed).IsEquivalentTo([true, true]);
        await Assert.That(stored).IsEquivalentTo([Info, Location]);
        await Assert.That(resumed).IsTrue();
        await Assert.That(unknownSetting).IsNotNull();
        await Assert.That(commit).IsNotNull();
        await Assert.That(commit!.FailedAttributesCollection).IsEquivalentTo([nameof(PrintQueue.Comment)]);
        await Assert.That(pause).IsNotNull();
        await Assert.That(purge).IsNotNull();
        await Assert.That(setDefault!.NativeErrorCode).IsEqualTo(PrintSpoolerError.AccessDenied);
        await Assert.That(serverSetting!.NativeErrorCode).IsEqualTo(PrintSpoolerError.NotSupported);
    }

    /// <summary>Verifies the capabilities and the default print ticket come from what the printer supports, its defaults first.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CapabilitiesComeFromThePrinter()
    {
        var (_, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.GetPrintQueue(Office);
        using var other = server.GetPrintQueue(Office);

        var capabilities = queue.GetPrintCapabilities();
        var defaults = queue.DefaultPrintTicket;
        var tooMany = queue.MergeAndValidatePrintTicket(defaults, new() { CopyCount = MaxCopies + Copies });
        queue.UserPrintTicket = new() { CopyCount = Copies };
        queue.Commit();
        other.Refresh();
        var userCopies = other.UserPrintTicket.CopyCount;
        List<PageMediaSizeName> media = [];
        foreach (var size in capabilities.PageMediaSizeCapability)
        {
            media.Add(size.PageMediaSizeName.GetValueOrDefault());
        }

        await Assert.That(media).IsEquivalentTo([PageMediaSizeName.ISOA4, PageMediaSizeName.NorthAmericaLetter]);
        await Assert.That(capabilities.DuplexingCapability).IsEquivalentTo([Duplexing.TwoSidedLongEdge, Duplexing.OneSided]);
        await Assert.That(capabilities.OutputColorCapability).IsEquivalentTo([OutputColor.Color, OutputColor.Grayscale]);
        await Assert.That(capabilities.PageOrientationCapability).IsEquivalentTo([PageOrientation.Portrait, PageOrientation.Landscape]);
        await Assert.That(capabilities.PagesPerSheetCapability).IsEquivalentTo(PagesPerSheet);
        await Assert.That(capabilities.MaxCopyCount).IsEqualTo(MaxCopies);
        await Assert.That(capabilities.PageResolutionCapability[0].X).IsEqualTo(Dpi);
        await Assert.That(capabilities.PageImageableArea.OriginWidth).IsGreaterThan(0);
        await Assert.That(capabilities.PageImageableArea.OriginHeight).IsEqualTo(0);
        await Assert.That(defaults.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(defaults.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(defaults.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(defaults.CopyCount).IsEqualTo(1);
        await Assert.That(tooMany.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(tooMany.ValidatedPrintTicket.CopyCount).IsEqualTo(MaxCopies);
        await Assert.That(userCopies).IsEqualTo(Copies);
    }

    /// <summary>Verifies a job is created with its print ticket and gets its document when its stream closes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobIsCreatedAndSent()
    {
        var observed = Run();

        await Assert.That(observed.Sent).IsEquivalentTo(SentAttributes);
        await Assert.That(observed.Texts).IsEquivalentTo([JobName, Environment.UserName, "application/pdf"]);
        await Assert.That(observed.Flags).DoesNotContain(false);
        await Assert.That(observed.Document).IsEquivalentTo(Pdf);
        await Assert.That(observed.Counts).IsEquivalentTo([1, 1]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (object?[] Sent, string[] Texts, bool[] Flags, byte[]? Document, int[] Counts) Run()
        {
            var (cups, spooler) = Create();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = server.GetPrintQueue(Office);
            var ticket = new PrintTicket
            {
                CopyCount = Copies,
                Duplexing = Duplexing.TwoSidedShortEdge,
                PageMediaSize = new(PageMediaSizeName.ISOA4),
                PageOrientation = PageOrientation.Landscape,
                OutputColor = OutputColor.Grayscale,
            };
            using var job = queue.AddJob(JobName, ticket);
            var created = cups.Jobs[0].Attributes;
            var sent = ReadSent(created);
            var spooling = job.IsSpooling;
            job.JobStream.Write(Pdf, 0, Pdf.Length);
            job.JobStream.Close();
            job.Refresh();
            queue.Refresh();
            var listedCount = CountListed(queue, job.JobIdentifier);
            var sentOut = !job.IsSpooling && job.JobSize > 0 && job.PositionInPrintQueue == 1;
            return (sent, [job.JobName, job.Submitter, cups.Jobs[0].Format ?? string.Empty], [spooling, sentOut], cups.Jobs[0].Document, [queue.NumberOfJobs, listedCount]);
        }
    }

    /// <summary>Verifies jobs are held, released, restarted and canceled on the CUPS server, and a job without data is given up.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobsAreControlled()
    {
        var observed = Run();

        await Assert.That(observed.Flags).DoesNotContain(false);
        await Assert.That(observed.Counts).IsEquivalentTo([0, 0]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (bool[] Flags, int[] Counts) Run()
        {
            var (cups, spooler) = Create();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = server.GetPrintQueue(Office);
            using var job = queue.AddJob(JobName);
            job.JobStream.Write(Pdf, 0, Pdf.Length);
            job.JobStream.Close();
            job.Pause();
            var paused = job.IsPaused && cups.Jobs[0].Attributes.Find("job-state")?.Number == IppKeywords.Normal;
            job.Resume();
            job.Restart();
            var resumed = !job.IsPaused && job.IsRestarted;
            job.Cancel();
            var jobsAfterCancel = cups.Jobs.Count;
            var gone = PrintSystemProbe.Catch<PrintJobException>(() => queue.GetJob(job.JobIdentifier)) is not null;
            using var empty = queue.AddJob("Empty");
            empty.JobStream.Close();
            return ([paused, resumed, gone], [jobsAfterCancel, cups.Jobs.Count]);
        }
    }

    /// <summary>Verifies a queue is installed on and removed from the CUPS server.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueuesAreInstalledAndRemoved()
    {
        var (cups, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);

        using var queue = server.InstallPrintQueue("New", Model, [Device], null, PrintQueueAttributes.Shared, null, Info, Location, null, 1, 0);
        string[] texts = [queue.Name, queue.Comment, queue.Location, queue.QueuePort.Name];
        var shared = queue.IsShared;
        var duplicate = PrintSystemProbe.Catch<PrintServerException>(() => PrintSystemProbe.Install(server, Office));
        using var handle = spooler.OpenServer(null, PrintSystemDesiredAccess.AdministrateServer).OpenQueue("New", PrintSystemDesiredAccess.AdministratePrinter);
        var deleted = handle.Delete();
        var afterDelete = PrintSystemProbe.Catch<PrintQueueException>(() => server.GetPrintQueue("New"));
        var rename = PrintSystemProbe.Catch<Win32Exception>(() => handle.SetValue(nameof(PrintQueue.Name), "Other"));

        await Assert.That(texts).IsEquivalentTo(["New", Info, Location, Device]);
        await Assert.That(shared).IsTrue();
        await Assert.That(duplicate).IsNotNull();
        await Assert.That(deleted).IsTrue();
        await Assert.That(afterDelete).IsNotNull();
        await Assert.That(rename!.NativeErrorCode).IsEqualTo(PrintSpoolerError.NotSupported);
        await Assert.That(cups.Requests.Exists(static request => request is { Path: "/admin/", Operation: IppOperation.CupsDeletePrinter })).IsTrue();
    }

    /// <summary>Reads the job attributes a print ticket was sent as.</summary>
    /// <param name="job">The attributes of the job on the server.</param>
    /// <returns>The copies, the sides, the media, the orientation and the color mode.</returns>
    private static object?[] ReadSent(IppGroup job) =>
    [
        job.Find("copies")?.Number,
        job.Find("sides")?.Text,
        job.Find("media")?.Text,
        job.Find("orientation-requested")?.Number,
        job.Find("print-color-mode")?.Text,
    ];

    /// <summary>Counts how often the job list of a queue holds a job.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The number of entries for the job.</returns>
    private static int CountListed(PrintQueue queue, int jobIdentifier)
    {
        using var listed = queue.GetPrintJobInfoCollection();
        var count = 0;
        foreach (var entry in listed)
        {
            count += entry.JobIdentifier == jobIdentifier ? 1 : 0;
        }

        return count;
    }

    /// <summary>Creates a CUPS server with two printers and the print system for it.</summary>
    /// <returns>The server and the print system.</returns>
    private static (FakeCupsServer Cups, IppPrintSpooler Spooler) Create()
    {
        var cups = new FakeCupsServer();
        _ = cups.AddPrinter(Office)
            .Add(PrinterInfo, IppTag.Text, Info)
            .Add("printer-location", IppTag.Text, Location)
            .Add("printer-make-and-model", IppTag.Text, Model)
            .Add("device-uri", IppTag.Uri, Device)
            .Add("printer-is-shared", IppTag.Boolean, true)
            .Add("pages-per-minute", IppTag.Integer, PagesPerMinute)
            .Add("printer-state-reasons", IppTag.Keyword, "media-empty-warning", "toner-low-report", "cups-waiting-for-job-completed")
            .Add("media-supported", IppTag.Keyword, "na_letter_8.5x11in", A4, "custom_min_50x50mm")
            .Add("media-default", IppTag.Keyword, A4)
            .Add("sides-supported", IppTag.Keyword, "one-sided", "two-sided-long-edge")
            .Add("sides-default", IppTag.Keyword, "two-sided-long-edge")
            .Add("print-color-mode-supported", IppTag.Keyword, "monochrome", "color", "auto")
            .Add("print-color-mode-default", IppTag.Keyword, "color")
            .Add("orientation-requested-supported", IppTag.Enum, IppKeywords.Portrait, IppKeywords.Landscape)
            .Add("copies-supported", IppTag.Range, (1, MaxCopies))
            .Add("copies-default", IppTag.Integer, 1)
            .Add("number-up-supported", IppTag.Integer, 1, Copies, Copies + Copies)
            .Add("printer-resolution-supported", IppTag.Resolution, (Dpi, Dpi, DotsPerInch))
            .Add("media-left-margin-supported", IppTag.Integer, LeftMargin + LeftMargin, LeftMargin);
        _ = cups.AddPrinter(Lab);
        return (cups, new(cups, PrintSystemProbe.Machine));
    }
}
