// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Printing;
using System.Printing.Interop;
using System.Printing.Spooling;

namespace RPF.Printing.Tests;

/// <summary>Exercises the public converter with an installed printer without submitting any documents.</summary>
public sealed class InstalledPrintTicketConverterTests
{
    /// <summary>Checks that a missing Windows printer produces the native bind error.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MissingWindowsPrinterReportsItsNameAndError()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows print ticket provider.");
        }

        const string missing = "RPF-absent-5f4b17ba";
        const int invalidPrinterName = unchecked((int)0x80070709);
        var failure = await Assert.That(static () => new PrintTicketConverter(missing, 1)).Throws<PrintQueueException>();
        await Assert.That(failure!.PrinterName).IsEqualTo(missing);
        await Assert.That(failure.HResult).IsEqualTo(invalidPrinterName);
    }

    /// <summary>Converts job settings in both directions through the provider selected by the public constructor.</summary>
    /// <param name="defaults">The DEVMODE defaults to start from.</param>
    /// <param name="orientation">The orientation to preserve.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(BaseDevModeType.PrinterDefault, PageOrientation.Landscape)]
    [Arguments(BaseDevModeType.PrinterDefault, PageOrientation.Portrait)]
    [Arguments(BaseDevModeType.UserDefault, PageOrientation.Landscape)]
    [Arguments(BaseDevModeType.UserDefault, PageOrientation.Portrait)]
    [NotInParallel]
    public async Task InstalledQueueRoundTripsJobSettings(BaseDevModeType defaults, PageOrientation orientation)
    {
        var printer = NativePrintingFixture.QueueName();
        using var transport = NativePrintingFixture.CreateTransport();
        var previous = PrintSpooler.Current;
        try
        {
            PrintSpooler.Current = NativePrintingFixture.CreateSpooler(transport);
            await CheckRoundTrip(printer, defaults, orientation);
        }
        finally
        {
            PrintSpooler.Current = previous;
        }
    }

    /// <summary>Checks both the public settings and the driver data.</summary>
    /// <param name="printer">The installed printer.</param>
    /// <param name="defaults">The DEVMODE defaults to start from.</param>
    /// <param name="orientation">The orientation to preserve.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckRoundTrip(string printer, BaseDevModeType defaults, PageOrientation orientation)
    {
        const int copies = 2;
        const int sizeOffset = 68;
        const int privateSizeOffset = 70;
        using var converter = new PrintTicketConverter(printer, PrintTicketConverter.MaxPrintSchemaVersion);
        var ticket = new PrintTicket { PageOrientation = orientation, CopyCount = copies };
        var mode = converter.ConvertPrintTicketToDevMode(ticket, defaults);
        var restored = converter.ConvertDevModeToPrintTicket(mode);
        var second = converter.ConvertPrintTicketToDevMode(restored, defaults);
        var publicSize = BinaryPrimitives.ReadUInt16LittleEndian(mode.AsSpan(sizeOffset));
        var privateSize = BinaryPrimitives.ReadUInt16LittleEndian(mode.AsSpan(privateSizeOffset));
        await Assert.That(restored.PageOrientation).IsEqualTo(orientation);
        await Assert.That(restored.CopyCount).IsEqualTo(copies);
        await Assert.That(mode.Length).IsEqualTo(publicSize + privateSize);
        await Assert.That(second.Length).IsEqualTo(mode.Length);
        await Assert.That(second.AsSpan(publicSize).SequenceEqual(mode.AsSpan(publicSize))).IsTrue();
    }
}
