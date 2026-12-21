// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.ComponentModel;
using System.Printing;
using System.Printing.Spooling;
using System.Printing.Spooling.WinSpool;

namespace RPF.Printing.Tests;

/// <summary>Tests the print system of Windows against a spooler that lives in memory.</summary>
public sealed class WinSpoolPrintSpoolerTests
{
    /// <summary>The name of a shared printer.</summary>
    private const string Office = "Office";

    /// <summary>The name of a plain printer.</summary>
    private const string Lab = "Lab";

    /// <summary>The name of another machine.</summary>
    private const string Elsewhere = @"\\elsewhere";

    /// <summary>The name of a printer of the other machine.</summary>
    private const string Remote = "Remote";

    /// <summary>A comment.</summary>
    private const string Comment = "Second floor";

    /// <summary>A location.</summary>
    private const string Location = "Room 2.14";

    /// <summary>The name of a driver.</summary>
    private const string Driver = "Generic XPS Driver";

    /// <summary>The name of a port.</summary>
    private const string Port = "IP_10.0.0.7";

    /// <summary>The name of the print processor.</summary>
    private const string Processor = "winprint";

    /// <summary>The width of Letter paper in tenths of a millimeter.</summary>
    private const int LetterWidth = 2159;

    /// <summary>The height of Letter paper in tenths of a millimeter.</summary>
    private const int LetterHeight = 2794;

    /// <summary>The width of A4 paper in tenths of a millimeter.</summary>
    private const int A4Width = 2100;

    /// <summary>The height of A4 paper in tenths of a millimeter.</summary>
    private const int A4Height = 2970;

    /// <summary>The side of a paper the print schema has no name for.</summary>
    private const int CustomSide = 1000;

    /// <summary>The status of the shared printer.</summary>
    private const uint OfficeStatus = (uint)(PrintQueueStatus.PaperOut | PrintQueueStatus.TonerLow);

    /// <summary>The attributes of the shared printer.</summary>
    private const uint OfficeAttributes = (uint)(PrintQueueAttributes.Shared | PrintQueueAttributes.Queued | PrintQueueAttributes.EnableBidi);

    /// <summary>The name of a job.</summary>
    private const string JobName = "Report";

    /// <summary>The average speed of the shared printer.</summary>
    private const int PagesPerMinute = 30;

    /// <summary>The largest number of copies of the shared printer.</summary>
    private const int MaxCopies = 99;

    /// <summary>A number of copies.</summary>
    private const int Copies = 2;

    /// <summary>A resolution in dots per inch.</summary>
    private const int Dpi = 600;

    /// <summary>The size of the public part of a DEVMODE.</summary>
    private const int DevModeSize = 220;

    /// <summary>The offset of the size in a DEVMODE.</summary>
    private const int DevModeSizeOffset = 68;

    /// <summary>The offset of the set fields in a DEVMODE.</summary>
    private const int DevModeFieldsOffset = 72;

    /// <summary>The offset of the orientation in a DEVMODE.</summary>
    private const int DevModeOrientationOffset = 76;

    /// <summary>The offset of the paper size in a DEVMODE.</summary>
    private const int DevModePaperOffset = 78;

    /// <summary>The offset of the duplex setting in a DEVMODE.</summary>
    private const int DevModeDuplexOffset = 94;

    /// <summary>The DEVMODE fields for orientation, paper size and duplex.</summary>
    private const uint DevModeFields = 0x1 | 0x2 | 0x1000;

    /// <summary>The DEVMODE value of a landscape page.</summary>
    private const short Landscape = 2;

    /// <summary>The DMPAPER code of A4.</summary>
    private const short PaperA4 = 9;

    /// <summary>The DMPAPER code of Letter.</summary>
    private const short PaperLetter = 1;

    /// <summary>The DEVMODE value of printing on both sides, turned at the long edge.</summary>
    private const short DuplexLongEdge = 2;

    /// <summary>The spooler command that pauses.</summary>
    private const int Pause = 1;

    /// <summary>The spooler command that resumes.</summary>
    private const int Resume = 2;

    /// <summary>The spooler command that purges a printer.</summary>
    private const int Purge = 3;

    /// <summary>The spooler command that restarts a job.</summary>
    private const int Restart = 4;

    /// <summary>The spooler command that removes a job.</summary>
    private const int Delete = 5;

    /// <summary>The thread priority Windows counts as one above normal.</summary>
    private const int AboveNormal = 1;

    /// <summary>The start of an XPS package.</summary>
    private static readonly byte[] Package = [(byte)'P', (byte)'K', 3, 4, 20, 0];

    /// <summary>Verifies the server lists the printers of this machine, the connections and the printers of another server, and keeps the default printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerListsPrintersConnectionsAndTheDefault()
    {
        var (api, spooler) = Create();
        string[] local;
        string[] connections;
        string[] remote;
        using (var server = PrintSystemProbe.OpenServer(spooler))
        {
            local = Names(server, EnumeratedPrintQueueTypes.Local);
            connections = Names(server, EnumeratedPrintQueueTypes.Connections);
            using var shared = server.GetPrintQueues([EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Shared]);
            using var other = spooler.OpenServer(Elsewhere[PrintQueuePath.Prefix.Length..], PrintSystemDesiredAccess.None);
            remote = [.. other.GetQueueNames(EnumeratedPrintQueueTypes.Local)];
            using var remoteQueue = other.OpenQueue(Remote, PrintSystemDesiredAccess.None);
            local = [.. local, .. Names(shared), (string)remoteQueue.GetValue(PrintQueueValueNames.HostingPrintServer)!];
        }

        var noDefault = PrintSystemProbe.Catch<Win32Exception>(() => _ = spooler.DefaultQueueName);
        spooler.DefaultQueueName = Lab;
        var connected = spooler.Connect($@"{Elsewhere}\{Remote}") && spooler.Disconnect($@"{Elsewhere}\{Remote}");

        await Assert.That(local).IsEquivalentTo([Office, Lab, Office, Elsewhere]);
        await Assert.That(connections).IsEquivalentTo([Remote]);
        await Assert.That(remote).IsEquivalentTo([Remote]);
        await Assert.That(noDefault!.NativeErrorCode).IsEqualTo(PrintSpoolerError.FileNotFound);
        await Assert.That(api.DefaultPrinter).IsEqualTo(Lab);
        await Assert.That(spooler.DefaultQueueName).IsEqualTo(Lab);
        await Assert.That(connected).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo([$@"connect {Elsewhere}\{Remote}", $@"disconnect {Elsewhere}\{Remote}"]);
        await Assert.That(spooler.LocalServerName).IsEqualTo(PrintSystemProbe.ServerName);
    }

    /// <summary>Checks handle ownership independently of queues finalized after enumeration.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisposingQueueAndServerClosesBothHandles()
    {
        const int ServerAndQueue = 2;
        var (api, spooler) = Create();
        int opened;
        int serverOnly;
        using (var handle = spooler.OpenServer(null, PrintSystemDesiredAccess.None))
        {
            using (handle.OpenQueue(Office, PrintSystemDesiredAccess.None))
            {
                opened = api.OpenHandles;
            }

            serverOnly = api.OpenHandles;
        }

        await Assert.That(opened).IsEqualTo(ServerAndQueue);
        await Assert.That(serverOnly).IsEqualTo(1);
        await Assert.That(api.OpenHandles).IsEqualTo(0);
    }

    /// <summary>Verifies a queue reports the values, the attributes and the status the spooler holds for its printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueReportsItsPrinter()
    {
        var (_, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.GetPrintQueue(Office);
        using var plain = server.GetPrintQueue(Lab);
        string[] texts = [queue.Name, queue.ShareName, queue.Comment, queue.Location, queue.Description, queue.QueueDriver.Name, queue.QueuePort.Name];
        bool[] flags = [queue.IsShared, queue.IsQueued, queue.IsOutOfPaper, queue.IsTonerLow, queue.IsPaused, queue.IsXpsDevice, plain.IsShared, plain.IsXpsDevice];
        var missing = PrintSystemProbe.Catch<PrintQueueException>(() => server.GetPrintQueue("Missing"));

        await Assert.That(texts).IsEquivalentTo([Office, Office, Comment, Location, $"{Office},{Driver},{Location}", Driver, Port]);
        await Assert.That(flags).IsEquivalentTo([true, true, true, true, false, true, false, false]);
        await Assert.That(queue.QueueStatus).IsEqualTo(PrintQueueStatus.PaperOut | PrintQueueStatus.TonerLow);
        await Assert.That(queue.AveragePagesPerMinute).IsEqualTo(PagesPerMinute);
        await Assert.That(queue.PageDocumentFormat).IsEqualTo(PrintPageDocumentFormat.Xps);
        await Assert.That(queue.TakesXpsDocuments).IsTrue();
        await Assert.That(plain.ShareName).IsNull();
        await Assert.That(missing).IsNotNull();
    }

    /// <summary>Verifies changes are written to the spooler, commands are sent to it, and a user who may not change it is refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangesAndCommandsReachTheSpooler()
    {
        var (api, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.GetPrintQueue(Lab);
        queue.Comment = Comment;
        queue.Location = Location;
        queue.ShareName = Lab;
        queue.Commit();
        var stored = api.Printers[Lab].Info;
        queue.Pause();
        queue.Resume();
        queue.Purge();
        api.IsAdministrator = false;
        queue.Comment = Driver;
        var commit = PrintSystemProbe.Catch<PrintCommitAttributesException>(queue.Commit);
        var pause = PrintSystemProbe.Catch<PrintQueueException>(queue.Pause);

        await Assert.That(stored.Comment).IsEqualTo(Comment);
        await Assert.That(stored.Location).IsEqualTo(Location);
        await Assert.That(stored.ShareName).IsEqualTo(Lab);
        await Assert.That((PrintQueueAttributes)stored.Attributes & PrintQueueAttributes.Shared).IsEqualTo(PrintQueueAttributes.Shared);
        await Assert.That(api.Calls).IsEquivalentTo([$"printer {Pause}", $"printer {Resume}", $"printer {Purge}"]);
        await Assert.That(commit).IsNotNull();
        await Assert.That(pause).IsNotNull();
    }

    /// <summary>Verifies the settings of the server are read from and written to the named values of the spooler, in the types of the print system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerSettingsAreTranslated()
    {
        var (api, spooler) = Create();
        api.ServerData["BeepEnabled"] = 1;
        api.ServerData["PortThreadPriority"] = AboveNormal;
        api.ServerData["EventLog"] = (int)PrintServerEventLoggingTypes.LogPrintingErrorEvents;
        api.ServerData["DefaultSpoolDirectory"] = Location;
        api.ServerData["MajorVersion"] = Copies;
        using var server = spooler.OpenServer(null, PrintSystemDesiredAccess.AdministrateServer);
        object?[] read =
        [
            server.GetValue(nameof(PrintServer.BeepEnabled)),
            server.GetValue(nameof(PrintServer.PortThreadPriority)),
            server.GetValue(nameof(PrintServer.EventLog)),
            server.GetValue(nameof(PrintServer.DefaultSpoolDirectory)),
            server.GetValue(nameof(PrintServer.MajorVersion)),
            server.GetValue(nameof(PrintServer.NetPopup)),
            server.GetValue("Unknown"),
        ];
        server.SetValue(nameof(PrintServer.NetPopup), true);
        server.SetValue(nameof(PrintServer.SchedulerPriority), ThreadPriority.Lowest);
        server.SetValue(nameof(PrintServer.RestartJobOnPoolTimeout), PagesPerMinute);
        var unknown = PrintSystemProbe.Catch<Win32Exception>(() => server.SetValue("Unknown", true));

        object?[] expected = [true, ThreadPriority.AboveNormal, PrintServerEventLoggingTypes.LogPrintingErrorEvents, Location, Copies, null, null];

        await Assert.That(read).IsEquivalentTo(expected);
        await Assert.That(api.ServerData["NetPopup"]).IsEqualTo(1);
        await Assert.That(api.ServerData["SchedulerThreadPriority"]).IsEqualTo(-Copies);
        await Assert.That(api.ServerData["RestartJobOnPoolError"]).IsEqualTo(PagesPerMinute);
        await Assert.That(unknown!.NativeErrorCode).IsEqualTo(PrintSpoolerError.NotSupported);
    }

    /// <summary>Verifies the capabilities come from the driver, the default print ticket from the settings of the printer, and a new default is written back as settings.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CapabilitiesAndTicketsComeFromTheDriver()
    {
        var (api, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.GetPrintQueue(Office);
        using var plain = server.GetPrintQueue(Lab);
        var capabilities = queue.GetPrintCapabilities();
        var plainCapabilities = plain.GetPrintCapabilities();
        var defaults = queue.DefaultPrintTicket;
        var tooMany = queue.MergeAndValidatePrintTicket(defaults, new() { CopyCount = MaxCopies + Copies });
        queue.UserPrintTicket = new() { CopyCount = Copies };
        queue.DefaultPrintTicket = new() { PageOrientation = PageOrientation.Portrait, PageMediaSize = new(PageMediaSizeName.NorthAmericaLetter) };
        queue.Commit();
        var written = api.Printers[Office].Info.DevMode!;
        List<PageMediaSizeName> media = [];
        foreach (var size in capabilities.PageMediaSizeCapability)
        {
            media.Add(size.PageMediaSizeName.GetValueOrDefault());
        }

        await Assert.That(media).IsEquivalentTo([PageMediaSizeName.ISOA4, PageMediaSizeName.NorthAmericaLetter]);
        await Assert.That(capabilities.PageOrientationCapability).IsEquivalentTo([PageOrientation.Landscape, PageOrientation.Portrait]);
        await Assert.That(capabilities.DuplexingCapability).IsEquivalentTo([Duplexing.TwoSidedLongEdge, Duplexing.OneSided, Duplexing.TwoSidedShortEdge]);
        await Assert.That(capabilities.OutputColorCapability).IsEquivalentTo([OutputColor.Color, OutputColor.Monochrome]);
        await Assert.That(capabilities.CollationCapability).IsEquivalentTo([Collation.Uncollated, Collation.Collated]);
        await Assert.That(capabilities.MaxCopyCount).IsEqualTo(MaxCopies);
        await Assert.That(capabilities.PageResolutionCapability[0].X).IsEqualTo(Dpi);

        // The default page is landscape, so the margin at the left edge of the sheet is at the upper edge of the page.
        await Assert.That(capabilities.PageImageableArea.OriginWidth).IsEqualTo(0);
        await Assert.That(capabilities.PageImageableArea.OriginHeight).IsGreaterThan(0);
        await Assert.That(plainCapabilities.DuplexingCapability).IsEquivalentTo([Duplexing.OneSided]);
        await Assert.That(plainCapabilities.OutputColorCapability).IsEquivalentTo([OutputColor.Monochrome]);
        await Assert.That(defaults.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(defaults.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(defaults.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(tooMany.ValidatedPrintTicket.CopyCount).IsEqualTo(MaxCopies);
        await Assert.That(queue.UserPrintTicket.CopyCount).IsEqualTo(Copies);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(written.AsSpan(DevModePaperOffset))).IsEqualTo(PaperLetter);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(written.AsSpan(DevModeOrientationOffset))).IsEqualTo((short)1);
    }

    /// <summary>Verifies a job is known to the spooler from its start and its XPS document and print ticket are handed over when it ends.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobIsSentAsAnXpsDocument()
    {
        var observed = Run();

        await Assert.That(observed.Flags).DoesNotContain(false);
        await Assert.That(observed.Document).IsEquivalentTo(Package);
        await Assert.That(observed.Texts).IsEquivalentTo([JobName, Environment.UserName]);
        await Assert.That(observed.Counts).IsEquivalentTo([1, 1, 1]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (bool[] Flags, byte[] Document, string[] Texts, int[] Counts) Run()
        {
            var (api, spooler) = Create();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = server.GetPrintQueue(Office);
            using var job = queue.AddJob(JobName, new PrintTicket { CopyCount = Copies });
            var spooling = job.IsSpooling && api.Documents[0].GetData().Length == 0;
            job.JobStream.Write(Package, 0, Package.Length);
            job.JobStream.Close();
            job.Refresh();
            queue.Refresh();
            var document = api.Documents[0];
            var ticket = System.Text.Encoding.UTF8.GetString(document.Ticket);
            bool[] flags = [spooling, document.IsEnded, !document.IsAborted, document.IsDisposed, !job.IsSpooling, ticket.Contains("JobCopiesAllDocuments", StringComparison.Ordinal)];
            using var jobs = queue.GetPrintJobInfoCollection();
            var listed = 0;
            foreach (var entry in jobs)
            {
                listed += entry.JobIdentifier == job.JobIdentifier ? 1 : 0;
            }

            return (flags, document.GetData(), [job.JobName, job.Submitter], [job.JobIdentifier, queue.NumberOfJobs, listed]);
        }
    }

    /// <summary>Verifies jobs are paused, resumed, restarted and removed with the commands of the spooler, and a job that is given up leaves the queue.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobsAreControlledAndGivenUp()
    {
        var observed = Run();

        await Assert.That(observed.Calls).IsEquivalentTo([$"job 1 {Pause}", $"job 1 {Resume}", $"job 1 {Restart}", $"job 1 {Delete}"]);
        await Assert.That(observed.Flags).DoesNotContain(false);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string[] Calls, bool[] Flags) Run()
        {
            var (api, spooler) = Create();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = server.GetPrintQueue(Office);
            using var job = queue.AddJob(JobName);
            job.JobStream.Write(Package, 0, Package.Length);
            job.JobStream.Close();
            job.Pause();
            job.Resume();
            job.Restart();
            job.Cancel();
            using var handle = spooler.OpenServer(null, PrintSystemDesiredAccess.None).OpenQueue(Office, PrintSystemDesiredAccess.UsePrinter);
            var abandoned = handle.StartJob("Abandoned", null, false);
            var queued = api.Printers[Office].Jobs.Count;
            abandoned.Dispose();
            var document = api.Documents[^1];
            return ([.. api.Calls], [queued == Copies, document.IsAborted, document.Ticket.Length == 0, api.Printers[Office].Jobs.Count == 1]);
        }
    }

    /// <summary>Verifies a queue is installed with its driver and port and removed again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueuesAreInstalledAndRemoved()
    {
        var (api, spooler) = Create();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = server.InstallPrintQueue("New", Driver, [Port], null, PrintQueueAttributes.Shared, null, Comment, Location, null, 1, 0);
        var installed = api.Printers["New"].Info;
        var duplicate = PrintSystemProbe.Catch<PrintServerException>(() => PrintSystemProbe.Install(server, Office));
        using var handle = spooler.OpenServer(null, PrintSystemDesiredAccess.AdministrateServer).OpenQueue("New", PrintSystemDesiredAccess.AdministratePrinter);
        var deleted = handle.Delete();
        var rename = PrintSystemProbe.Catch<Win32Exception>(() => handle.SetValue(nameof(PrintQueue.Name), "Other"));

        await Assert.That(installed.DriverName).IsEqualTo(Driver);
        await Assert.That(installed.PortName).IsEqualTo(Port);
        await Assert.That(installed.Comment).IsEqualTo(Comment);
        await Assert.That(installed.PrintProcessor).IsEqualTo(Processor);
        await Assert.That(duplicate).IsNotNull();
        await Assert.That(deleted).IsTrue();
        await Assert.That(api.Printers.ContainsKey("New")).IsFalse();
        await Assert.That(rename).IsNotNull();
    }

    /// <summary>Creates a spooler with a shared color printer, a plain printer and a connection to a printer of another machine.</summary>
    /// <returns>The fake spooler functions and the print system on top of them.</returns>
    private static (FakeWinSpoolApi Api, WinSpoolPrintSpooler Spooler) Create()
    {
        var api = new FakeWinSpoolApi();
        var plain = new WinPrinterInfo(null, Office, Office, Port, Driver, Comment, Location, CreateDevMode(), null, Processor, "RAW", null, 0, 1, 0, 0, 0, 0, 0, 0);
        var office = plain with { Attributes = OfficeAttributes, Status = OfficeStatus, AveragePagesPerMinute = PagesPerMinute };
        api.Printers[Office] = new(office)
        {
            IsXpsDriver = true,
            Capabilities = new(
                [(PaperLetter, "Letter", LetterWidth, LetterHeight), (PaperA4, "A4", A4Width, A4Height), (short.MaxValue, "Custom", CustomSide, CustomSide)],
                [(Dpi, Dpi)],
                true,
                true,
                true,
                true,
                MaxCopies,
                (Dpi, 0, Dpi, 0)),
        };
        api.Printers[Lab] = new(new(null, Lab, null, "LPT1:", null, null, null, null, null, Processor, "RAW", null, 0, 1, 0, 0, 0, 0, 0, 0))
        {
            Capabilities = new([(PaperA4, "A4", A4Width, A4Height)], [], false, false, false, false, 1, default),
        };

        // The spooler names a printer of another machine with the name of that machine in front.
        api.Printers[$@"{Elsewhere}\{Remote}"] = new(new(Elsewhere, $@"{Elsewhere}\{Remote}", null, Port, Driver, null, null, null, null, Processor, "RAW", null, 0, 1, 0, 0, 0, 0, 0, 0))
        {
            IsConnection = true,
        };
        return (api, new(api, PrintSystemProbe.Machine));
    }

    /// <summary>Creates the default settings of the shared printer: landscape A4, printed on both sides.</summary>
    /// <returns>The DEVMODE.</returns>
    private static byte[] CreateDevMode()
    {
        var devMode = new byte[DevModeSize];
        BinaryPrimitives.WriteUInt16LittleEndian(devMode.AsSpan(DevModeSizeOffset), DevModeSize);
        BinaryPrimitives.WriteUInt32LittleEndian(devMode.AsSpan(DevModeFieldsOffset), DevModeFields);
        BinaryPrimitives.WriteInt16LittleEndian(devMode.AsSpan(DevModeOrientationOffset), Landscape);
        BinaryPrimitives.WriteInt16LittleEndian(devMode.AsSpan(DevModePaperOffset), PaperA4);
        BinaryPrimitives.WriteInt16LittleEndian(devMode.AsSpan(DevModeDuplexOffset), DuplexLongEdge);
        return devMode;
    }

    /// <summary>Lists the names of the queues of the kinds asked for.</summary>
    /// <param name="server">The print server.</param>
    /// <param name="type">The kind of queues.</param>
    /// <returns>The names.</returns>
    private static string[] Names(PrintServer server, EnumeratedPrintQueueTypes type)
    {
        using var queues = server.GetPrintQueues([type]);
        return Names(queues);
    }

    /// <summary>Lists the names of queues.</summary>
    /// <param name="queues">The queues.</param>
    /// <returns>The names.</returns>
    private static string[] Names(PrintQueueCollection queues)
    {
        List<string> names = [];
        foreach (var queue in queues)
        {
            names.Add(queue.Name);
            queue.Dispose();
        }

        return [.. names];
    }
}
