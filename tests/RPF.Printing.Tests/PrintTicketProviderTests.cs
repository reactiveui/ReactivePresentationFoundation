// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Printing;
using System.Printing.Interop;
using System.Printing.Spooling.Ipp;
using System.Runtime.InteropServices;

namespace RPF.Printing.Tests;

/// <summary>
/// Tests the providers behind <see cref="PrintTicketConverter"/>: the one that calls the print ticket provider of Windows, run against a
/// fake of its functions, and the one that starts from the defaults a CUPS server reports.
/// </summary>
public sealed class PrintTicketProviderTests
{
    /// <summary>The HRESULT of ERROR_INVALID_PRINTER_NAME.</summary>
    private const int InvalidPrinterNameResult = unchecked((int)0x80070709);

    /// <summary>The name of a printer the print system does not know.</summary>
    private const string MissingPrinter = "Missing";

    /// <summary>The name of the test printer.</summary>
    private const string Printer = "Office";

    /// <summary>The name of the IPP printer with defaults.</summary>
    private const string Defaults = "Defaults";

    /// <summary>The HRESULT of an invalid printer name.</summary>
    private const int InvalidPrinterName = unchecked((int)0x80070709);

    /// <summary>The HRESULT of a print ticket that is not well formed.</summary>
    private const int PrintTicketFormat = unchecked((int)0x80040003);

    /// <summary>The HRESULT of a failure with no Win32 facility.</summary>
    private const int OtherFailure = unchecked((int)0x80004005);

    /// <summary>The size of a DEVMODE with private data of a driver.</summary>
    private const int PrivateDevModeSize = 300;

    /// <summary>The number of copies in the markup of the fake.</summary>
    private const int MarkupCopies = 3;

    /// <summary>The number of copies the CUPS server reports as its default.</summary>
    private const int DefaultCopies = 3;

    /// <summary>The number of copies of the user print ticket.</summary>
    private const int UserCopies = 4;

    /// <summary>The number of copies a DEVMODE states.</summary>
    private const short DevModeCopies = 5;

    /// <summary>The offset of the orientation in a DEVMODE.</summary>
    private const int OrientationOffset = 76;

    /// <summary>The offset of the paper size code in a DEVMODE.</summary>
    private const int PaperSizeOffset = 78;

    /// <summary>The offset of the number of copies in a DEVMODE.</summary>
    private const int CopiesOffset = 86;

    /// <summary>The offset of the color mode in a DEVMODE.</summary>
    private const int ColorOffset = 92;

    /// <summary>The offset of the duplex mode in a DEVMODE.</summary>
    private const int DuplexOffset = 94;

    /// <summary>The orientation code of a landscape page.</summary>
    private const short Landscape = 2;

    /// <summary>The paper size code of A4.</summary>
    private const short A4 = 9;

    /// <summary>The color code of monochrome output.</summary>
    private const short Monochrome = 1;

    /// <summary>The duplex code of two-sided output turned on the long edge.</summary>
    private const short LongEdge = 2;

    /// <summary>The IPP name of A4 media.</summary>
    private const string A4Name = "iso_a4_210x297mm";

    /// <summary>Verifies a printer the provider cannot be bound to fails as WPF does: with a print queue exception that names the printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BindingFailureNamesThePrinter()
    {
        var native = new FakeNative { OpenResult = InvalidPrinterName };

        var failure = PrintSystemProbe.Catch<PrintQueueException>(() => _ = new NativePrintTicketProvider(native, "Ghost", 1, 1));

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.PrinterName).IsEqualTo("Ghost");
        await Assert.That(failure.HResult).IsEqualTo(InvalidPrinterName);
        await Assert.That(failure.Message).Contains("failed to bind to printer");
        await Assert.That(native.Calls).IsEquivalentTo(["open Ghost"]);
    }

    /// <summary>Verifies the bytes of a DEVMODE, including the private data of the driver, reach the provider and come back unchanged.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DriverPrivateBytesRoundTrip()
    {
        var native = new FakeNative(CreateDriverBytes());
        using var converter = new PrintTicketConverter(new NativePrintTicketProvider(native, Printer, 1, 1));
        var ticket = new PrintTicket { CopyCount = MarkupCopies };

        var devMode = converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.PrinterDefault, PrintTicketScope.DocumentScope);
        var back = converter.ConvertDevModeToPrintTicket(devMode, PrintTicketScope.PageScope);

        await Assert.That(devMode).IsEquivalentTo(CreateDriverBytes());
        await Assert.That(native.ReceivedDevMode).IsEquivalentTo(CreateDriverBytes());
        await Assert.That(native.ReceivedBase).IsEqualTo(BaseDevModeType.PrinterDefault);
        await Assert.That(native.ReceivedScopes).IsEquivalentTo([PrintTicketScope.DocumentScope, PrintTicketScope.PageScope]);
        await Assert.That(native.ReceivedMarkup).IsEquivalentTo(ticket.GetXmlStream().ToArray());
        await Assert.That(back.CopyCount).IsEqualTo(MarkupCopies);
    }

    /// <summary>Verifies a markup the provider rejects is an argument error, and any other failure a print queue exception with the text of the provider.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConversionFailuresAreMappedLikeWpf()
    {
        var native = new FakeNative { ToDevModeResult = PrintTicketFormat, ErrorMessage = "line 1" };
        using var provider = new NativePrintTicketProvider(native, Printer, 1, 1);
        var ticket = new PrintTicket();

        var malformed = PrintSystemProbe.Catch<ArgumentException>(() => _ = provider.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault, PrintTicketScope.JobScope));
        native.ToDevModeResult = OtherFailure;
        native.ErrorMessage = "driver says no";
        var failed = PrintSystemProbe.Catch<PrintQueueException>(() => _ = provider.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault, PrintTicketScope.JobScope));
        native.ToTicketResult = OtherFailure;
        var toTicket = PrintSystemProbe.Catch<PrintQueueException>(() => _ = provider.ConvertDevModeToPrintTicket(CreateDriverBytes(), PrintTicketScope.JobScope));

        await Assert.That(malformed).IsNotNull();
        await Assert.That(malformed!.ParamName).IsEqualTo("printTicket");
        await Assert.That(malformed.Message).Contains("line 1");
        await Assert.That(failed).IsNotNull();
        await Assert.That(failed!.PrinterName).IsEqualTo(Printer);
        await Assert.That(failed.Message).Contains("driver says no");
        await Assert.That(toTicket).IsNotNull();
        await Assert.That(toTicket!.Message).Contains("convert DEVMODE to PrintTicket");
    }

    /// <summary>Verifies disposing the converter closes the provider once, after which it converts nothing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisposeClosesTheProviderOnce()
    {
        var native = new FakeNative();
        var provider = new NativePrintTicketProvider(native, Printer, 1, 1);
        var converter = new PrintTicketConverter(provider);

        converter.Dispose();
        converter.Dispose();
        provider.Dispose();
        var after = PrintSystemProbe.Catch<ObjectDisposedException>(() => _ = provider.ConvertDevModeToPrintTicket(CreateDriverBytes(), PrintTicketScope.JobScope));
        var viaConverter = PrintSystemProbe.Catch<ObjectDisposedException>(() => _ = converter.ConvertDevModeToPrintTicket(CreateDriverBytes()));

        await Assert.That(native.Calls).IsEquivalentTo(["open Office", "close"]);
        await Assert.That(after).IsNotNull();
        await Assert.That(viaConverter).IsNotNull();
    }

    /// <summary>Verifies a print ticket that states nothing becomes a DEVMODE with the defaults the CUPS server reports for the printer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CupsDefaultsFillTheDevMode()
    {
        var (_, spooler) = Create();
        using var converter = new PrintTicketConverter(new ManagedPrintTicketProvider(Defaults, new SpoolerPrintTicketDefaults(spooler)));

        var devMode = converter.ConvertPrintTicketToDevMode(new(), BaseDevModeType.PrinterDefault);
        var overridden = converter.ConvertPrintTicketToDevMode(new() { Duplexing = Duplexing.OneSided }, BaseDevModeType.PrinterDefault);

        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(CopiesOffset))).IsEqualTo((short)DefaultCopies);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(PaperSizeOffset))).IsEqualTo(A4);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(DuplexOffset))).IsEqualTo(LongEdge);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(ColorOffset))).IsEqualTo(Monochrome);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(devMode.AsSpan(OrientationOffset))).IsEqualTo(Landscape);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(overridden.AsSpan(DuplexOffset))).IsEqualTo((short)1);
        await Assert.That(BinaryPrimitives.ReadInt16LittleEndian(overridden.AsSpan(CopiesOffset))).IsEqualTo((short)DefaultCopies);
    }

    /// <summary>Verifies the settings a DEVMODE does not state come from the defaults of the CUPS printer, and the ones it states win.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CupsDefaultsFillTheTicket()
    {
        var (_, spooler) = Create();
        using var converter = new PrintTicketConverter(new ManagedPrintTicketProvider(Defaults, new SpoolerPrintTicketDefaults(spooler)));
        var devMode = DevMode.Create(Defaults);
        devMode.Copies = DevModeCopies;

        var ticket = converter.ConvertDevModeToPrintTicket(devMode.Data);
        var pageScope = converter.ConvertDevModeToPrintTicket(devMode.Data, PrintTicketScope.PageScope);

        await Assert.That(ticket.CopyCount).IsEqualTo((int)DevModeCopies);
        await Assert.That(ticket.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);
        await Assert.That(ticket.OutputColor).IsEqualTo(OutputColor.Monochrome);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(ticket.PageMediaSize!.PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(pageScope.CopyCount).IsNull();
        await Assert.That(pageScope.Duplexing).IsNull();
        await Assert.That(pageScope.PageOrientation).IsEqualTo(PageOrientation.Landscape);
    }

    /// <summary>Verifies the defaults of the user are the ones the user set, the defaults of the printer the ones of the server, and an unknown printer has none.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UserAndPrinterDefaultsDiffer()
    {
        var (_, spooler) = Create();
        spooler.SetUserTicket(Defaults, new() { CopyCount = UserCopies });
        var source = new SpoolerPrintTicketDefaults(spooler);

        var user = source.GetDefaults(Defaults, BaseDevModeType.UserDefault);
        var printer = source.GetDefaults(@"\\" + PrintSystemProbe.Machine + @"\" + Defaults, BaseDevModeType.PrinterDefault);
        var missing = source.GetDefaults(MissingPrinter, BaseDevModeType.UserDefault);

        await Assert.That(user!.CopyCount).IsEqualTo(UserCopies);
        await Assert.That(printer!.CopyCount).IsEqualTo(DefaultCopies);
        await Assert.That(missing).IsNull();
    }

    /// <summary>Verifies a printer the print system does not know fails to bind, as the print ticket provider of Windows reports it, and a printer it knows binds.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnknownPrinterFailsToBind()
    {
        var (_, spooler) = Create();
        var source = new SpoolerPrintTicketDefaults(spooler);

        var failure = PrintSystemProbe.Catch<PrintQueueException>(() => _ = new ManagedPrintTicketProvider(MissingPrinter, source));
        var known = new ManagedPrintTicketProvider(Defaults, source);
        var unasked = new ManagedPrintTicketProvider(MissingPrinter, null);

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.PrinterName).IsEqualTo(MissingPrinter);
        await Assert.That(failure.HResult).IsEqualTo(InvalidPrinterNameResult);
        await Assert.That(source.IsKnown(Defaults)).IsTrue();
        await Assert.That(source.IsKnown(MissingPrinter)).IsFalse();
        await Assert.That(known).IsNotNull();
        await Assert.That(unasked).IsNotNull();
    }

    /// <summary>Creates a DEVMODE with the private data of a driver after its public part.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] CreateDriverBytes()
    {
        var bytes = new byte[PrivateDevModeSize];
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] = (byte)(index % byte.MaxValue);
        }

        return bytes;
    }

    /// <summary>Creates a CUPS server with a printer that states its defaults.</summary>
    /// <returns>The server and the print system.</returns>
    private static (FakeCupsServer Cups, IppPrintSpooler Spooler) Create()
    {
        var cups = new FakeCupsServer();
        _ = cups.AddPrinter(Defaults)
            .Add("media-default", IppTag.Keyword, A4Name)
            .Add("sides-default", IppTag.Keyword, "two-sided-long-edge")
            .Add("print-color-mode-default", IppTag.Keyword, "monochrome")
            .Add("orientation-requested-default", IppTag.Enum, IppKeywords.Landscape)
            .Add("copies-default", IppTag.Integer, DefaultCopies);
        return (cups, new(cups, PrintSystemProbe.Machine));
    }

    /// <summary>Stands in for the functions of the print ticket provider of Windows and records how they are called.</summary>
    /// <param name="devModeResult">The DEVMODE the fake returns for markup.</param>
    private sealed class FakeNative(byte[]? devModeResult = null) : IPrintTicketNative
    {
        /// <summary>The handle the fake hands out.</summary>
        private const nint Handle = 7;

        /// <summary>Gets or sets the HRESULT of opening the provider.</summary>
        internal int OpenResult { get; set; }

        /// <summary>Gets or sets the HRESULT of converting markup to a DEVMODE.</summary>
        internal int ToDevModeResult { get; set; }

        /// <summary>Gets or sets the HRESULT of converting a DEVMODE to markup.</summary>
        internal int ToTicketResult { get; set; }

        /// <summary>Gets or sets the text the fake reports for markup it rejects.</summary>
        internal string? ErrorMessage { get; set; }

        /// <summary>Gets or sets the DEVMODE the fake returns.</summary>
        internal byte[] DevModeResult { get; } = devModeResult ?? [];

        /// <summary>Gets the calls the fake saw.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets the scopes the fake saw.</summary>
        internal List<PrintTicketScope> ReceivedScopes { get; } = [];

        /// <summary>Gets the DEVMODE the fake last received.</summary>
        internal byte[] ReceivedDevMode { get; private set; } = [];

        /// <summary>Gets the markup the fake last received.</summary>
        internal byte[] ReceivedMarkup { get; private set; } = [];

        /// <summary>Gets the base type the fake last received.</summary>
        internal BaseDevModeType ReceivedBase { get; private set; }

        /// <inheritdoc/>
        public int OpenProvider(string deviceName, int maxVersion, int preferredVersion, out nint provider, out int usedVersion)
        {
            Calls.Add($"open {deviceName}");
            provider = Handle;
            usedVersion = preferredVersion;
            return OpenResult;
        }

        /// <inheritdoc/>
        public void CloseProvider(nint provider) => Calls.Add("close");

        /// <inheritdoc/>
        public int ConvertDevModeToPrintTicket(SafeHandle provider, byte[] devMode, PrintTicketScope scope, out byte[] printTicketXml)
        {
            ReceivedDevMode = devMode;
            ReceivedScopes.Add(scope);
            printTicketXml = new PrintTicket { CopyCount = MarkupCopies }.GetXmlStream().ToArray();
            return ToTicketResult;
        }

        /// <inheritdoc/>
        public int ConvertPrintTicketToDevMode(SafeHandle provider, byte[] printTicketXml, BaseDevModeType baseType, PrintTicketScope scope, out byte[] devMode, out string? errorMessage)
        {
            ReceivedMarkup = printTicketXml;
            ReceivedBase = baseType;
            ReceivedScopes.Add(scope);
            devMode = DevModeResult;
            errorMessage = ErrorMessage;
            return ToDevModeResult;
        }
    }
}
