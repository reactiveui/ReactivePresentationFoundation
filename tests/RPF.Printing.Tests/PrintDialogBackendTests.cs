// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Interop;
using System.Windows;
using System.Windows.Controls;
using MS.Internal.Printing;
using RPF.Presentation;

namespace RPF.Printing.Tests;

/// <summary>Tests the backends of the print dialog: the one of Windows with a fake of the system dialog, the one of a host, and the structure that names the printer.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class PrintDialogBackendTests
{
    /// <summary>The name of the first printer.</summary>
    private const string Office = "Office";

    /// <summary>The name of the second printer.</summary>
    private const string Lab = "Lab";

    /// <summary>The highest page of the test document.</summary>
    private const uint LastPage = 20;

    /// <summary>The size of the header of the structure that names the printer, in bytes.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The number of terminators after the name of the printer.</summary>
    private const int Terminators = 3;

    /// <summary>The size of a character in bytes.</summary>
    private const int CharBytes = 2;

    /// <summary>A length that is less than the size of the header.</summary>
    private const int TooShort = 4;

    /// <summary>A number of copies.</summary>
    private const int Copies = 4;

    /// <summary>The first page of a range.</summary>
    private const int FromPage = 2;

    /// <summary>The last page of a range.</summary>
    private const int ToPage = 5;

    /// <summary>Verifies the structure that names the printer holds the name and is read back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DevNamesRoundTrip()
    {
        var data = PrintDevNames.Create(Office);

        await Assert.That(PrintDevNames.ReadDeviceName(data)).IsEqualTo(Office);
        await Assert.That(data.Length).IsEqualTo(HeaderBytes + ((Office.Length + Terminators) * CharBytes));
        await Assert.That(PrintDevNames.ReadDeviceName(data.AsSpan(0, TooShort))).IsEqualTo(string.Empty);
        await Assert.That(PrintDevNames.ReadDeviceName(PrintDevNames.Create(string.Empty))).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies the flags and the page range the system dialog starts with.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RequestCarriesTheFlagsAndThePages()
    {
        var ranged = Win32PrintDialog.CreateRequest(
            new PrintDialogSettings
            {
                MinPage = 1,
                MaxPage = LastPage,
                PageRangeEnabled = true,
                PageRange = new(FromPage, ToPage),
                PageRangeSelection = PageRangeSelection.UserPages,
            },
            1);
        var current = Win32PrintDialog.CreateRequest(
            new PrintDialogSettings { SelectedPagesEnabled = true, CurrentPageEnabled = true, PageRangeSelection = PageRangeSelection.CurrentPage },
            0);
        var selection = Win32PrintDialog.CreateRequest(
            new PrintDialogSettings { SelectedPagesEnabled = true, CurrentPageEnabled = true, PageRangeSelection = PageRangeSelection.SelectedPages },
            0);

        await Assert.That(ranged.Owner).IsEqualTo((nint)1);
        await Assert.That(ranged.OffersPageRange).IsTrue();
        await Assert.That(ranged.HasPageRange).IsTrue();
        await Assert.That(ranged.RangeFrom).IsEqualTo((uint)FromPage);
        await Assert.That(ranged.RangeTo).IsEqualTo((uint)ToPage);
        await Assert.That(ranged.MaxPage).IsEqualTo(LastPage);
        await Assert.That(ranged.Flags & PrintDlgExFlags.PageNumbers).IsEqualTo(PrintDlgExFlags.PageNumbers);
        await Assert.That(ranged.Flags & PrintDlgExFlags.NoSelection).IsEqualTo(PrintDlgExFlags.NoSelection);
        await Assert.That(ranged.Flags & PrintDlgExFlags.NoCurrentPage).IsEqualTo(PrintDlgExFlags.NoCurrentPage);
        await Assert.That(ranged.Flags & PrintDlgExFlags.NoPageNumbers).IsEqualTo(0U);
        await Assert.That(current.Flags & PrintDlgExFlags.CurrentPage).IsEqualTo(PrintDlgExFlags.CurrentPage);
        await Assert.That(current.Flags & (PrintDlgExFlags.NoCurrentPage | PrintDlgExFlags.NoSelection)).IsEqualTo(0U);
        await Assert.That(current.Flags & PrintDlgExFlags.NoPageNumbers).IsEqualTo(PrintDlgExFlags.NoPageNumbers);
        await Assert.That(current.OffersPageRange).IsFalse();
        await Assert.That(selection.Flags & PrintDlgExFlags.Selection).IsEqualTo(PrintDlgExFlags.Selection);
        await Assert.That(selection.Flags & PrintDlgExFlags.CurrentPage).IsEqualTo(0U);
    }

    /// <summary>Verifies the system dialog starts with the printer and the DEVMODE of the print ticket.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task RequestCarriesThePrinterAndTheDevMode()
    {
        var observed = Run();

        await Assert.That(observed.DeviceName).IsEqualTo(Lab);
        await Assert.That(observed.DevMode).IsNotNull();
        await Assert.That(observed.Copies).IsEqualTo(Copies);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (string? DeviceName, byte[]? DevMode, int? Copies) Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Office, Lab], static _ => { }, static _ =>
            {
                using var server = new LocalPrintServer();
                using var queue = server.GetPrintQueue(Lab);
                var request = Win32PrintDialog.CreateRequest(new PrintDialogSettings { PrintQueue = queue, PrintTicket = new() { CopyCount = Copies } }, 0);
                using var converter = new PrintTicketConverter(Lab, PrintTicketConverter.MaxPrintSchemaVersion);
                var copies = request.DevMode is { } devMode ? converter.ConvertDevModeToPrintTicket(devMode).CopyCount : null;
                return (request.DeviceName, request.DevMode, copies);
            });
            return observed;
        }
    }

    /// <summary>Verifies what the system dialog returns becomes the choices of the print dialog.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task PrintTakesWhatTheSystemDialogReturns()
    {
        var observed = Run();

        await Assert.That(observed.Result).IsEqualTo(PrintDialogResult.Print);
        await Assert.That(observed.Queue).IsEqualTo(Lab);
        await Assert.That(observed.Copies).IsEqualTo(Copies);
        await Assert.That(observed.Selection).IsEqualTo(PageRangeSelection.UserPages);
        await Assert.That(observed.Range).IsEqualTo(new(FromPage, ToPage));

        // The print objects belong to one thread, so the print work runs without awaits.
        static (PrintDialogResult? Result, string? Queue, int? Copies, PageRangeSelection Selection, PageRange Range) Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Office, Lab], static _ => { }, static _ =>
            {
                var settings = new PrintDialogSettings { MaxPage = LastPage, PageRangeEnabled = true };
                var dialog = new Win32PrintDialog(new FakeDlgEx(Respond(PrintDlgExFlags.ResultPrint, PrintDlgExFlags.PageNumbers)), static () => 0);
                var result = dialog.Show(settings);
                return (result, settings.PrintQueue?.FullName, settings.PrintTicket?.CopyCount, settings.PageRangeSelection, settings.PageRange);
            });
            return observed;
        }
    }

    /// <summary>Verifies applying takes the choices too, and the selection and the current page are mapped.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ApplyAndTheOtherRangesAreMapped()
    {
        var observed = Run();

        await Assert.That(observed.Applied).IsEqualTo(PrintDialogResult.Apply);
        await Assert.That(observed.Selected).IsEqualTo(PageRangeSelection.SelectedPages);
        await Assert.That(observed.Current).IsEqualTo(PageRangeSelection.CurrentPage);
        await Assert.That(observed.All).IsEqualTo(PageRangeSelection.AllPages);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (PrintDialogResult? Applied, PageRangeSelection Selected, PageRangeSelection Current, PageRangeSelection All) Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Office, Lab], static _ => { }, static spooler =>
            {
                var applied = Ask(Respond(PrintDlgExFlags.ResultApply, PrintDlgExFlags.AllPages), out _);
                _ = Ask(Respond(PrintDlgExFlags.ResultPrint, PrintDlgExFlags.Selection), out var selected);
                _ = Ask(Respond(PrintDlgExFlags.ResultPrint, PrintDlgExFlags.CurrentPage), out var current);
                _ = Ask(Respond(PrintDlgExFlags.ResultPrint, PrintDlgExFlags.AllPages), out var all);
                return (applied, selected, current, all);
            });
            return observed;
        }
    }

    /// <summary>Verifies a range entered backwards is put in order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ABackwardsRangeIsPutInOrder()
    {
        var observed = Run();

        await Assert.That(observed).IsEqualTo(new(FromPage, ToPage));

        // The print objects belong to one thread, so the print work runs without awaits.
        static PageRange Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Lab], static _ => { }, static spooler =>
            {
                var response = Respond(PrintDlgExFlags.ResultPrint, PrintDlgExFlags.PageNumbers);
                response.RangeFrom = ToPage;
                response.RangeTo = FromPage;
                var settings = new PrintDialogSettings { MaxPage = LastPage, PageRangeEnabled = true };
                _ = new Win32PrintDialog(new FakeDlgEx(response), static () => 0).Show(settings);
                return settings.PageRange;
            });
            return observed;
        }
    }

    /// <summary>Verifies canceling, or a system dialog that returns nothing, changes nothing, and a system without the dialog leaves it to the fallback.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task CancelChangesNothingAndAMissingSystemFallsBack()
    {
        var observed = Run();

        await Assert.That(observed.Canceled).IsEqualTo(PrintDialogResult.Cancel);
        await Assert.That(observed.Nothing).IsEqualTo(PrintDialogResult.Cancel);
        await Assert.That(observed.Queue).IsNull();
        await Assert.That(observed.Missing).IsNull();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (PrintDialogResult? Canceled, PrintDialogResult? Nothing, string? Queue, PrintDialogResult? Missing) Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Lab], static _ => { }, static _ =>
            {
                var settings = new PrintDialogSettings();
                var canceled = new Win32PrintDialog(new FakeDlgEx(Respond(PrintDlgExFlags.ResultCancel, PrintDlgExFlags.AllPages)), static () => 0).Show(settings);
                var nothing = new Win32PrintDialog(new FakeDlgEx((PrintDlgExResponse?)null), static () => 0).Show(settings);
                var missing = new Win32PrintDialog(new FakeDlgEx(new PrintingNotSupportedException()), static () => 0).Show(settings);
                return (canceled, nothing, settings.PrintQueue?.FullName, missing);
            });
            return observed;
        }
    }

    /// <summary>Verifies the backend of a host maps the choices of the host, and a host that declines leaves the dialog to the fallback.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AHostServiceTakesPartInTheDialog()
    {
        var service = new FakeService(PrintDialogOutcome.Print);
        var settings = new PrintDialogSettings { MaxPage = LastPage, PageRangeEnabled = true, SelectedPagesEnabled = true };
        var printed = new ServicePrintDialogBackend(service).Show(settings);
        var applied = new ServicePrintDialogBackend(new FakeService(PrintDialogOutcome.Apply)).Show(new());
        var canceled = new ServicePrintDialogBackend(new FakeService(PrintDialogOutcome.Cancel)).Show(new());
        var declined = new ServicePrintDialogBackend(new FakeService(null)).Show(new());

        await Assert.That(printed).IsEqualTo(PrintDialogResult.Print);
        await Assert.That(applied).IsEqualTo(PrintDialogResult.Apply);
        await Assert.That(canceled).IsEqualTo(PrintDialogResult.Cancel);
        await Assert.That(declined).IsNull();
        await Assert.That(service.Seen?.MaxPage).IsEqualTo(LastPage);
        await Assert.That(service.Seen?.UserPageRangeEnabled).IsTrue();
        await Assert.That(service.Seen?.SelectedPagesEnabled).IsTrue();
        await Assert.That(settings.PageRange).IsEqualTo(new(FromPage, ToPage));
        await Assert.That(settings.PageRangeSelection).IsEqualTo(PageRangeSelection.UserPages);
        await Assert.That(settings.PrintTicket?.CopyCount).IsEqualTo(Copies);
    }

    /// <summary>Verifies the print dialog uses the service of the host and the backend it is given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThePrintDialogUsesTheHostServiceAndAGivenBackend()
    {
        var previous = PresentationRuntime.PrintDialogService;
        PresentationRuntime.PrintDialogService = new FakeService(PrintDialogOutcome.Print);
        bool? hosted;
        int? copies;
        try
        {
            var dialog = new PrintDialog();
            hosted = dialog.ShowDialog();
            copies = dialog.PrintTicket.CopyCount;
        }
        finally
        {
            PresentationRuntime.PrintDialogService = previous;
        }

        var given = new PrintDialog { Backend = new FakeBackend(PrintDialogResult.Apply) };
        var applied = given.ShowDialog();

        await Assert.That(hosted).IsTrue();
        await Assert.That(copies).IsEqualTo(Copies);
        await Assert.That(applied).IsFalse();
        await Assert.That(given.PrintTicket.CopyCount).IsEqualTo(Copies);
    }

    /// <summary>Creates a response of the system dialog for a printer with four copies.</summary>
    /// <param name="action">How the dialog ended.</param>
    /// <param name="flags">The flags the user left.</param>
    /// <returns>The response.</returns>
    private static PrintDlgExResponse Respond(uint action, uint flags)
    {
        using var converter = new PrintTicketConverter(Lab, PrintTicketConverter.MaxPrintSchemaVersion);
        return new()
        {
            ResultAction = action,
            Flags = flags,
            RangeFrom = FromPage,
            RangeTo = ToPage,
            DeviceName = Lab,
            DevMode = converter.ConvertPrintTicketToDevMode(new PrintTicket { CopyCount = Copies }, BaseDevModeType.UserDefault),
        };
    }

    /// <summary>Shows a print dialog whose system dialog returns a response.</summary>
    /// <param name="response">The response.</param>
    /// <param name="selection">Receives the choice of pages.</param>
    /// <returns>How the dialog ended.</returns>
    private static PrintDialogResult? Ask(PrintDlgExResponse response, out PageRangeSelection selection)
    {
        var settings = new PrintDialogSettings { MaxPage = LastPage, PageRangeEnabled = true, SelectedPagesEnabled = true, CurrentPageEnabled = true };
        var result = new Win32PrintDialog(new FakeDlgEx(response), static () => 0).Show(settings);
        selection = settings.PageRangeSelection;
        return result;
    }

    /// <summary>A fake of the system dialog.</summary>
    private sealed class FakeDlgEx : IPrintDlgEx
    {
        /// <summary>The response; null for a dialog that returns nothing.</summary>
        private readonly PrintDlgExResponse? _response;

        /// <summary>What the dialog throws.</summary>
        private readonly Exception? _failure;

        /// <summary>Initializes a new instance of the <see cref="FakeDlgEx"/> class.</summary>
        /// <param name="response">The response.</param>
        internal FakeDlgEx(PrintDlgExResponse? response) => _response = response;

        /// <summary>Initializes a new instance of the <see cref="FakeDlgEx"/> class.</summary>
        /// <param name="failure">What the dialog throws.</param>
        internal FakeDlgEx(Exception failure) => _failure = failure;

        /// <inheritdoc/>
        public PrintDlgExResponse? Show(PrintDlgExRequest request) => _failure is null ? _response : throw _failure;
    }

    /// <summary>A fake of the print dialog of a host, which prints three pages starting at the second and chooses four copies.</summary>
    /// <param name="outcome">How the fake ends the dialog; null for a host that declines.</param>
    private sealed class FakeService(PrintDialogOutcome? outcome) : IPrintDialogService
    {
        /// <summary>Gets the request the host saw.</summary>
        internal PrintDialogRequest? Seen { get; private set; }

        /// <inheritdoc/>
        public PrintDialogOutcome? Show(Window? owner, PrintDialogRequest request)
        {
            Seen = request;
            request.PrintTicket = new PrintTicket { CopyCount = Copies };
            request.PageRange = new(FromPage, ToPage);
            request.PageRangeSelection = PageRangeSelection.UserPages;
            return outcome;
        }
    }

    /// <summary>A backend that ends with a result and chooses four copies.</summary>
    /// <param name="result">How the backend ends the dialog.</param>
    private sealed class FakeBackend(PrintDialogResult result) : IPrintDialogBackend
    {
        /// <inheritdoc/>
        public PrintDialogResult? Show(PrintDialogSettings settings)
        {
            settings.PrintTicket = new PrintTicket { CopyCount = Copies };
            return result;
        }
    }
}
