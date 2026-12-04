// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Printing.Spooling;

namespace System.Printing.Interop;

/// <summary>Reads the default settings of a printer from the print system: the defaults a CUPS server reports for its printers.</summary>
/// <param name="spooler">The print system.</param>
internal sealed class SpoolerPrintTicketDefaults(IPrintSpooler spooler) : IPrintTicketDefaults
{
    /// <summary>The start of the full name of a queue of a print server.</summary>
    private const string ServerPrefix = "\\\\";

    /// <inheritdoc/>
    public PrintTicket? GetDefaults(string deviceName, BaseDevModeType baseType)
    {
        try
        {
            var separator = deviceName.StartsWith(ServerPrefix, StringComparison.Ordinal) ? deviceName.IndexOf('\\', ServerPrefix.Length) : -1;
            using var server = spooler.OpenServer(separator < 0 ? null : deviceName[..separator], PrintSystemDesiredAccess.None);
            using var queue = server.OpenQueue(separator < 0 ? deviceName : deviceName[(separator + 1)..], PrintSystemDesiredAccess.UsePrinter);
            var name = baseType == BaseDevModeType.PrinterDefault ? PrintQueueValueNames.DefaultPrintTicket : PrintQueueValueNames.UserPrintTicket;
            return queue.GetValue(name) as PrintTicket;
        }
        catch (Win32Exception)
        {
            // A printer the print system does not know has no defaults, and the settings are converted without them.
            return null;
        }
    }
}
