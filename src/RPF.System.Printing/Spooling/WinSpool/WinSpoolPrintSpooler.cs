// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.WinSpool;

/// <summary>The print system of Windows: the spooler that holds the printers of this machine and of the servers it reaches.</summary>
internal sealed class WinSpoolPrintSpooler : IPrintSpooler
{
    /// <summary>Stores the print tickets users chose for queues, by the name the queue was opened with.</summary>
    private readonly Dictionary<string, PrintTicket> _userTickets = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Guards the print tickets.</summary>
    private readonly Lock _gate = new();

    /// <summary>Initializes a new instance of the <see cref="WinSpoolPrintSpooler"/> class.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="machineName">The name of this machine.</param>
    /// <param name="clock">The clock that ages the values read from the spooler; null for the system clock.</param>
    internal WinSpoolPrintSpooler(IWinSpoolApi api, string machineName, TimeProvider? clock = null)
    {
        Api = api;
        LocalServerName = PrintQueuePath.Prefix + machineName;
        Clock = clock ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public string LocalServerName { get; }

    /// <inheritdoc/>
    public string DefaultQueueName
    {
        get => Api.GetDefaultPrinter() ?? throw new Win32Exception(PrintSpoolerError.FileNotFound);
        set => Api.SetDefaultPrinter(value);
    }

    /// <summary>Gets the spooler functions.</summary>
    internal IWinSpoolApi Api { get; }

    /// <summary>Gets the clock that ages the values read from the spooler.</summary>
    internal TimeProvider Clock { get; }

    /// <inheritdoc/>
    public IPrintSpoolerServer OpenServer(string? name, PrintSystemDesiredAccess access)
    {
        var remoteName = IsLocalServer(name) ? null : WithPrefix(name!);
        return new WinSpoolPrintServer(this, remoteName, Api.OpenPrinter(remoteName, (uint)access));
    }

    /// <inheritdoc/>
    public bool Connect(string path)
    {
        Api.AddPrinterConnection(path);
        return true;
    }

    /// <inheritdoc/>
    public bool Disconnect(string path)
    {
        Api.DeletePrinterConnection(path);
        return true;
    }

    /// <summary>Gets the print ticket a user chose for a queue.</summary>
    /// <param name="queueName">The name the queue was opened with.</param>
    /// <returns>A copy of the print ticket; null when the user chose none.</returns>
    internal PrintTicket? GetUserTicket(string queueName)
    {
        lock (_gate)
        {
            return _userTickets.GetValueOrDefault(queueName)?.Clone();
        }
    }

    /// <summary>Keeps the print ticket a user chose for a queue, for as long as the process runs.</summary>
    /// <param name="queueName">The name the queue was opened with.</param>
    /// <param name="ticket">The print ticket; null to forget the choice.</param>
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

    /// <summary>Puts the two backslashes of a server name in front of a name that lacks them.</summary>
    /// <param name="name">The name of a server.</param>
    /// <returns>The name with its backslashes.</returns>
    private static string WithPrefix(string name) => name.StartsWith(PrintQueuePath.Prefix, StringComparison.Ordinal) ? name : PrintQueuePath.Prefix + name;

    /// <summary>Tells whether a server name means the server of this machine.</summary>
    /// <param name="name">The name; null or empty for the local server.</param>
    /// <returns>True for the local server.</returns>
    private bool IsLocalServer(string? name) =>
        string.IsNullOrEmpty(name)
        || string.Equals(name, LocalServerName, StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, LocalServerName[PrintQueuePath.Prefix.Length..], StringComparison.OrdinalIgnoreCase);
}
