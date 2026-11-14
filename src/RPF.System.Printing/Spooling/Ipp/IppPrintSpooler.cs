// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.Ipp;

/// <summary>The print system of a CUPS server, reached with the Internet Printing Protocol.</summary>
internal sealed class IppPrintSpooler : IPrintSpooler
{
    /// <summary>The name of the attribute that names a printer.</summary>
    internal const string PrinterName = "printer-name";

    /// <summary>The print tickets stored as user defaults during this process, by queue name. CUPS keeps user defaults in a file the print system does not write.</summary>
    private readonly Dictionary<string, PrintTicket> _userTickets = [with(StringComparer.Ordinal)];

    /// <summary>Guards the user print tickets.</summary>
    private readonly Lock _gate = new();

    /// <summary>Initializes a new instance of the <see cref="IppPrintSpooler"/> class.</summary>
    /// <param name="transport">The transport that reaches the server.</param>
    /// <param name="machineName">The name of the machine the local print server is named after.</param>
    /// <param name="clock">The clock that ages the attributes a queue remembers; null for the system clock.</param>
    internal IppPrintSpooler(IIppTransport transport, string machineName, TimeProvider? clock = null)
    {
        Client = new(transport, "localhost");
        LocalServerName = PrintQueuePath.Prefix + machineName;
        Clock = clock ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public string LocalServerName { get; }

    /// <summary>Gets or sets the name of the default printer of the server.</summary>
    /// <exception cref="Win32Exception">The server has no default printer, or it refuses to change it.</exception>
    public string DefaultQueueName
    {
        get
        {
            var (request, _) = Client.Create(IppOperation.CupsGetDefault, null);
            try
            {
                return Client.Send(IppClient.ServerPath, request).Find(IppTag.PrinterGroup)?.Find(PrinterName)?.Text
                    ?? throw new Win32Exception(PrintSpoolerError.FileNotFound);
            }
            catch (Win32Exception failure) when (failure.NativeErrorCode == PrintSpoolerError.InvalidPrinterName)
            {
                // CUPS answers "not found" when no default printer is set.
                throw new Win32Exception(PrintSpoolerError.FileNotFound);
            }
        }

        set
        {
            var (request, _) = Client.Create(IppOperation.CupsSetDefault, value);
            _ = Client.Send(IppClient.AdminPath, request);
        }
    }

    /// <summary>Gets the client that sends the requests.</summary>
    internal IppClient Client { get; }

    /// <summary>Gets the clock that ages the attributes a queue remembers.</summary>
    internal TimeProvider Clock { get; }

    /// <inheritdoc/>
    public IPrintSpoolerServer OpenServer(string? name, PrintSystemDesiredAccess access)
    {
        var isLocal = string.IsNullOrEmpty(name)
            || string.Equals(name, LocalServerName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, LocalServerName[PrintQueuePath.Prefix.Length..], StringComparison.OrdinalIgnoreCase);
        return isLocal ? new IppPrintServer(this) : throw new Win32Exception(PrintSpoolerError.ServerUnavailable);
    }

    /// <summary>Not supported: a CUPS server lists the queues of other servers itself and has no per-user connections.</summary>
    /// <param name="path">The path of the queue; not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="Win32Exception">Always.</exception>
    public bool Connect(string path) => throw new Win32Exception(PrintSpoolerError.NotSupported);

    /// <summary>Not supported: a CUPS server has no per-user connections.</summary>
    /// <param name="path">The path of the queue; not used.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="Win32Exception">Always.</exception>
    public bool Disconnect(string path) => throw new Win32Exception(PrintSpoolerError.NotSupported);

    /// <summary>Gets the print ticket a user stored as the default for a queue during this process.</summary>
    /// <param name="queueName">The name of the queue.</param>
    /// <returns>A copy of the print ticket; null when none was stored.</returns>
    internal PrintTicket? GetUserTicket(string queueName)
    {
        lock (_gate)
        {
            return _userTickets.GetValueOrDefault(queueName)?.Clone();
        }
    }

    /// <summary>Stores the print ticket of the user for a queue for the rest of this process.</summary>
    /// <param name="queueName">The name of the queue.</param>
    /// <param name="ticket">The print ticket; null forgets the stored one.</param>
    internal void SetUserTicket(string queueName, PrintTicket? ticket)
    {
        lock (_gate)
        {
            if (ticket is null)
            {
                _ = _userTickets.Remove(queueName);
                return;
            }

            _userTickets[queueName] = ticket.Clone();
        }
    }
}
