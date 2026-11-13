// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling.Schema;
using System.Text;

namespace RPF.Printing.Tests;

/// <summary>Tests the print capabilities and the print ticket merging of a print queue, against a print system inside the test process.</summary>
public sealed class PrintQueueTicketTests
{
    /// <summary>The name of the queue.</summary>
    private const string QueueName = "Office";

    /// <summary>The width of A4 media in device-independent units.</summary>
    private const double A4Width = 210_000 / 25_400.0 * 96;

    /// <summary>The height of A4 media in device-independent units.</summary>
    private const double A4Height = 297_000 / 25_400.0 * 96;

    /// <summary>The width of Letter media in device-independent units.</summary>
    private const double LetterWidth = 816;

    /// <summary>The height of Letter media in device-independent units.</summary>
    private const double LetterHeight = 1056;

    /// <summary>The largest number of copies of the generic printer.</summary>
    private const int MaxCopies = 9999;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The resolution of the generic printer.</summary>
    private const int Resolution = 600;

    /// <summary>A margin of a printer with unprintable edges, in microns.</summary>
    private const int Margin = 5_000;

    /// <summary>A wider margin of a printer with unprintable edges, in microns.</summary>
    private const int WideMargin = 10_000;

    /// <summary>The margin in device-independent units.</summary>
    private const double MarginUnits = Margin / 25_400.0 * 96;

    /// <summary>The wider margin in device-independent units.</summary>
    private const double WideMarginUnits = WideMargin / 25_400.0 * 96;

    /// <summary>The largest difference between two sizes that count as equal.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The pages-per-sheet counts of the generic printer.</summary>
    private static readonly int[] PagesPerSheet = [1, 2, 4, 6, 9, 16];

    /// <summary>Gets a print ticket written with other prefixes than WPF writes: landscape, and a color mode no printer has.</summary>
    private static ReadOnlySpan<byte> ForeignTicket =>
        """
        <f:PrintTicket xmlns:f="http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework"
          xmlns:k="http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords" version="1">
          <f:Feature name="k:PageOrientation"><f:Option name="k:Landscape"/></f:Feature>
          <f:Feature name="k:PageOutputColor"><f:Option name="k:Sepia"/></f:Feature>
        </f:PrintTicket>
        """u8;

    /// <summary>Verifies the capabilities of a queue list what its printer can do, and the print ticket defaults select the first of each.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CapabilitiesListWhatThePrinterCanDo()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);

        var capabilities = queue.GetPrintCapabilities();
        var defaults = queue.DefaultPrintTicket;
        List<PageMediaSizeName?> media = [];
        foreach (var size in capabilities.PageMediaSizeCapability)
        {
            media.Add(size.PageMediaSizeName);
        }

        await Assert.That(media[0]).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(media).Contains(PageMediaSizeName.NorthAmericaLetter);
        await Assert.That(capabilities.PageOrientationCapability).IsEquivalentTo([PageOrientation.Portrait, PageOrientation.Landscape]);
        await Assert.That(capabilities.DuplexingCapability).IsEquivalentTo([Duplexing.OneSided, Duplexing.TwoSidedLongEdge, Duplexing.TwoSidedShortEdge]);
        await Assert.That(capabilities.CollationCapability).IsEquivalentTo([Collation.Collated, Collation.Uncollated]);
        await Assert.That(capabilities.OutputColorCapability).IsEquivalentTo([OutputColor.Color, OutputColor.Grayscale, OutputColor.Monochrome]);
        await Assert.That(capabilities.OutputQualityCapability).IsEquivalentTo([OutputQuality.Normal, OutputQuality.Draft, OutputQuality.High]);
        await Assert.That(capabilities.PageOrderCapability).IsEquivalentTo([PageOrder.Standard, PageOrder.Reverse]);
        await Assert.That(capabilities.PagesPerSheetCapability).IsEquivalentTo(PagesPerSheet);
        await Assert.That(capabilities.MaxCopyCount).IsEqualTo(MaxCopies);
        await Assert.That(capabilities.PageResolutionCapability[0].X).IsEqualTo(Resolution);
        await Assert.That(capabilities.OrientedPageMediaWidth!.Value).IsEqualTo(A4Width).Within(Tolerance);
        await Assert.That(capabilities.OrientedPageMediaHeight!.Value).IsEqualTo(A4Height).Within(Tolerance);
        await Assert.That(capabilities.PageImageableArea.OriginWidth).IsEqualTo(0);
        await Assert.That(capabilities.PageImageableArea.ExtentWidth).IsEqualTo(A4Width).Within(Tolerance);
        await Assert.That(defaults.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(defaults.PageOrientation).IsEqualTo(PageOrientation.Portrait);
        await Assert.That(defaults.Duplexing).IsEqualTo(Duplexing.OneSided);
        await Assert.That(defaults.Collation).IsEqualTo(Collation.Collated);
        await Assert.That(defaults.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(defaults.CopyCount).IsEqualTo(1);
        await Assert.That(defaults.PagesPerSheet).IsEqualTo(1);
    }

    /// <summary>Verifies the imageable area follows the media size and the orientation of a print ticket, and the markup starts at its root.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CapabilitiesFollowThePrintTicket()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var ticket = new PrintTicket { PageMediaSize = new(PageMediaSizeName.NorthAmericaLetter), PageOrientation = PageOrientation.Landscape };

        var capabilities = queue.GetPrintCapabilities(ticket);
        await using var markup = queue.GetPrintCapabilitiesAsXml();
        await using var ticketMarkup = queue.GetPrintCapabilitiesAsXml(ticket);
        var text = Encoding.UTF8.GetString(markup.ToArray());

        await Assert.That(capabilities.OrientedPageMediaWidth!.Value).IsEqualTo(LetterHeight).Within(Tolerance);
        await Assert.That(capabilities.OrientedPageMediaHeight!.Value).IsEqualTo(LetterWidth).Within(Tolerance);
        await Assert.That(markup.Position).IsEqualTo(0);
        await Assert.That(text).Contains("<psf:PrintCapabilities");
        await Assert.That(text).Contains("psk:JobCopiesAllDocuments");
        await Assert.That(ticketMarkup.Length).IsGreaterThan(0);
    }

    /// <summary>Verifies a printer with unprintable edges reports them, turned with a landscape page.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnprintableEdgesShapeTheImageableArea()
    {
        var generic = PrintDeviceDescription.CreateGeneric(false);
        var device = new PrintDeviceDescription(generic.Features, Copies, (Margin, WideMargin, Margin, Margin));
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler(device));
        using var queue = PrintSystemProbe.Install(server, QueueName);

        var portrait = queue.GetPrintCapabilities();
        var landscape = queue.GetPrintCapabilities(new() { PageOrientation = PageOrientation.Landscape });

        await Assert.That(queue.DefaultPrintTicket.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.NorthAmericaLetter);
        await Assert.That(portrait.MaxCopyCount).IsEqualTo(Copies);
        await Assert.That(portrait.PageImageableArea.OriginWidth).IsEqualTo(MarginUnits).Within(Tolerance);
        await Assert.That(portrait.PageImageableArea.OriginHeight).IsEqualTo(WideMarginUnits).Within(Tolerance);
        await Assert.That(portrait.PageImageableArea.ExtentWidth).IsEqualTo(LetterWidth - MarginUnits - MarginUnits).Within(Tolerance);
        await Assert.That(portrait.PageImageableArea.ExtentHeight).IsEqualTo(LetterHeight - MarginUnits - WideMarginUnits).Within(Tolerance);
        await Assert.That(landscape.PageImageableArea.OriginWidth).IsEqualTo(WideMarginUnits).Within(Tolerance);
        await Assert.That(landscape.PageImageableArea.OriginHeight).IsEqualTo(MarginUnits).Within(Tolerance);
        await Assert.That(landscape.PageImageableArea.ExtentWidth).IsEqualTo(LetterHeight - MarginUnits - WideMarginUnits).Within(Tolerance);
    }

    /// <summary>Verifies merging keeps the settings of the base ticket, takes those of the delta ticket and reports no conflict for settings the printer can do.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergeTakesTheChangedSettings()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var changes = new PrintTicket { CopyCount = Copies, PageOrientation = PageOrientation.Landscape, Stapling = Stapling.StapleTopLeft };
        var baseTicket = new PrintTicket { Duplexing = Duplexing.TwoSidedLongEdge, PageOrientation = PageOrientation.Portrait };

        var result = queue.MergeAndValidatePrintTicket(baseTicket, changes);
        var unchanged = queue.MergeAndValidatePrintTicket(baseTicket, null);
        var ticket = result.ValidatedPrintTicket;

        await Assert.That(result.ConflictStatus).IsEqualTo(ConflictStatus.NoConflict);
        await Assert.That(ticket.CopyCount).IsEqualTo(Copies);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(ticket.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(ticket.Stapling).IsEqualTo(Stapling.StapleTopLeft);
        await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(unchanged.ConflictStatus).IsEqualTo(ConflictStatus.NoConflict);
        await Assert.That(unchanged.ValidatedPrintTicket.PageOrientation).IsEqualTo(PageOrientation.Portrait);
        await Assert.That(unchanged.ValidatedPrintTicket.CopyCount).IsEqualTo(1);
        await Assert.That(baseTicket.CopyCount).IsNull();
    }

    /// <summary>Verifies settings the printer cannot do are replaced and reported as a resolved conflict.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergeReplacesWhatThePrinterCannotDo()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var baseTicket = queue.DefaultPrintTicket;

        var media = queue.MergeAndValidatePrintTicket(baseTicket, new() { PageMediaSize = new(PageMediaSizeName.ISOA0) });
        var copies = queue.MergeAndValidatePrintTicket(baseTicket, new() { CopyCount = MaxCopies + Copies });
        var orientation = queue.MergeAndValidatePrintTicket(new() { PageOrientation = PageOrientation.ReversePortrait }, null);
        var pages = queue.MergeAndValidatePrintTicket(baseTicket, new() { PagesPerSheet = Copies });
        var allowedPages = queue.MergeAndValidatePrintTicket(baseTicket, new() { PagesPerSheet = PagesPerSheet[2] });

        await Assert.That(media.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(media.ValidatedPrintTicket.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(copies.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(copies.ValidatedPrintTicket.CopyCount).IsEqualTo(MaxCopies);
        await Assert.That(orientation.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(orientation.ValidatedPrintTicket.PageOrientation).IsEqualTo(PageOrientation.Portrait);
        await Assert.That(pages.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(pages.ValidatedPrintTicket.PagesPerSheet).IsEqualTo(1);
        await Assert.That(allowedPages.ConflictStatus).IsEqualTo(ConflictStatus.NoConflict);
        await Assert.That(allowedPages.ValidatedPrintTicket.PagesPerSheet).IsEqualTo(PagesPerSheet[2]);
    }

    /// <summary>Verifies the result of a merge holds only the settings of its level and of narrower levels.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergeLeavesOutSettingsOfWiderLevels()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var ticket = new PrintTicket { CopyCount = Copies, Duplexing = Duplexing.TwoSidedShortEdge, Collation = Collation.Uncollated, PageOrientation = PageOrientation.Landscape };

        var page = queue.MergeAndValidatePrintTicket(ticket, null, PrintTicketScope.PageScope).ValidatedPrintTicket;
        var document = queue.MergeAndValidatePrintTicket(ticket, null, PrintTicketScope.DocumentScope).ValidatedPrintTicket;
        var job = queue.MergeAndValidatePrintTicket(ticket, null, PrintTicketScope.JobScope).ValidatedPrintTicket;

        await Assert.That(page.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(page.Collation).IsNull();
        await Assert.That(page.Duplexing).IsNull();
        await Assert.That(page.CopyCount).IsNull();
        await Assert.That(document.Collation).IsEqualTo(Collation.Uncollated);
        await Assert.That(document.Duplexing).IsNull();
        await Assert.That(document.CopyCount).IsNull();
        await Assert.That(job.Duplexing).IsEqualTo(Duplexing.TwoSidedShortEdge);
        await Assert.That(job.CopyCount).IsEqualTo(Copies);
    }

    /// <summary>Verifies a print ticket written with other namespace prefixes merges like any other.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergeResolvesOtherPrefixes()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        await using var stream = new MemoryStream(ForeignTicket.ToArray());
        var foreign = new PrintTicket(stream);

        var asDelta = queue.MergeAndValidatePrintTicket(new() { PageOrientation = PageOrientation.Portrait, OutputColor = OutputColor.Monochrome }, foreign);
        var asBase = queue.MergeAndValidatePrintTicket(foreign, new() { CopyCount = Copies });

        await Assert.That(asDelta.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(asDelta.ValidatedPrintTicket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(asDelta.ValidatedPrintTicket.OutputColor).IsEqualTo(OutputColor.Color);
        await Assert.That(asBase.ValidatedPrintTicket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(asBase.ValidatedPrintTicket.CopyCount).IsEqualTo(Copies);
        await Assert.That(asBase.ValidatedPrintTicket.Duplexing).IsEqualTo(Duplexing.OneSided);
    }

    /// <summary>Verifies bad arguments, another thread and a removed queue fail the print ticket operations.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TicketOperationsRejectBadCalls()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = PrintSystemProbe.Install(server, QueueName);
        using var newer = new PrintQueue(server, QueueName, PrintQueue.MaxPrintSchemaVersion + 1);
        var ticket = new PrintTicket();

        var noBase = PrintSystemProbe.Catch<ArgumentNullException>(() => queue.MergeAndValidatePrintTicket(null!, ticket));
        var badScope = PrintSystemProbe.Catch<ArgumentOutOfRangeException>(() => queue.MergeAndValidatePrintTicket(ticket, null, (PrintTicketScope)Copies));
        var newerCapabilities = PrintSystemProbe.Catch<ArgumentOutOfRangeException>(() => newer.GetPrintCapabilities());
        var newerMerge = PrintSystemProbe.Catch<ArgumentOutOfRangeException>(() => newer.MergeAndValidatePrintTicket(ticket, null));
        Action[] calls = [() => queue.GetPrintCapabilities(), () => queue.GetPrintCapabilitiesAsXml(), () => queue.MergeAndValidatePrintTicket(ticket, null)];
        var rejected = PrintSystemProbe.CountRejectedOnOtherThread(calls);
        _ = spooler.FindQueue(QueueName).Delete();
        var removedCapabilities = PrintSystemProbe.Catch<PrintQueueException>(() => queue.GetPrintCapabilities());
        var removedMerge = PrintSystemProbe.Catch<PrintQueueException>(() => queue.MergeAndValidatePrintTicket(ticket, null));

        await Assert.That(noBase).IsNotNull();
        await Assert.That(badScope).IsNotNull();
        await Assert.That(newerCapabilities).IsNotNull();
        await Assert.That(newerMerge).IsNotNull();
        await Assert.That(rejected).IsEqualTo(calls.Length);
        await Assert.That(removedCapabilities).IsNotNull();
        await Assert.That(removedMerge).IsNotNull();
    }
}
