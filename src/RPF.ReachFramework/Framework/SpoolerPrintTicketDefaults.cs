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
            var name = baseType == BaseDevModeType.PrinterDefault ? PrintQueueValueNames.DefaultPrintTicket : PrintQueueValueNames.UserPrintTicket;
            return Open(deviceName, name, static (queue, valueName) => queue.GetValue(valueName) as PrintTicket);
        }
        catch (Win32Exception)
        {
            // A printer the print system does not know has no defaults; IsKnown reports it.
            return null;
        }
    }

    /// <inheritdoc/>
    public bool IsKnown(string deviceName)
    {
        try
        {
            return Open(deviceName, 0, static (_, _) => true);
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>Opens the queue of a printer and reads from it while its server is open.</summary>
    /// <typeparam name="TState">The type of the state the read needs.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="deviceName">The name of the printer, with the name of its server in front for a printer of another machine.</param>
    /// <param name="state">The state passed to <paramref name="read"/>.</param>
    /// <param name="read">Reads from the queue.</param>
    /// <returns>What <paramref name="read"/> returns.</returns>
    /// <exception cref="Win32Exception">The print system has no printer of this name.</exception>
    private TResult Open<TState, TResult>(string deviceName, TState state, Func<IPrintSpoolerQueue, TState, TResult> read)
    {
        var separator = deviceName.StartsWith(ServerPrefix, StringComparison.Ordinal) ? deviceName.IndexOf('\\', ServerPrefix.Length) : -1;
        using var server = spooler.OpenServer(separator < 0 ? null : deviceName[..separator], PrintSystemDesiredAccess.None);
        using var queue = server.OpenQueue(separator < 0 ? deviceName : deviceName[(separator + 1)..], PrintSystemDesiredAccess.UsePrinter);
        return read(queue, state);
    }
}
