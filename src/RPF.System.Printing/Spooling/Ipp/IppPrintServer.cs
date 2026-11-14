// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.Ipp;

/// <summary>The print server of a CUPS server.</summary>
internal sealed class IppPrintServer : IPrintSpoolerServer
{
    /// <summary>The value of the printer state "idle".</summary>
    private const int Idle = 3;

    /// <summary>The spooler the server belongs to.</summary>
    private readonly IppPrintSpooler _spooler;

    /// <summary>Initializes a new instance of the <see cref="IppPrintServer"/> class.</summary>
    /// <param name="spooler">The spooler the server belongs to.</param>
    internal IppPrintServer(IppPrintSpooler spooler) => _spooler = spooler;

    /// <summary>Reads a setting of the server. A CUPS server has none of the settings of a Windows print server.</summary>
    /// <param name="name">The name of the setting; not used.</param>
    /// <returns>Null, which leaves the setting at its default.</returns>
    public object? GetValue(string name) => null;

    /// <summary>Not supported: a CUPS server has none of the settings of a Windows print server.</summary>
    /// <param name="name">The name of the setting; not used.</param>
    /// <param name="value">The value; not used.</param>
    /// <exception cref="Win32Exception">Always.</exception>
    public void SetValue(string name, object? value) => throw new Win32Exception(PrintSpoolerError.NotSupported);

    /// <summary>Lists the printers of the server. A CUPS server has no connections, so asking only for connections lists nothing.</summary>
    /// <param name="types">The kinds of queues to list.</param>
    /// <returns>The names of the printers.</returns>
    public IReadOnlyList<string> GetQueueNames(EnumeratedPrintQueueTypes types)
    {
        List<string> names = [];
        if ((types & ~EnumeratedPrintQueueTypes.Connections) == 0)
        {
            return names;
        }

        var (request, operation) = _spooler.Client.Create(IppOperation.CupsGetPrinters, null);
        _ = operation.Add("requested-attributes", IppTag.Keyword, IppPrintSpooler.PrinterName);
        foreach (var group in _spooler.Client.Send(IppClient.ServerPath, request).Groups)
        {
            if (group.Tag == IppTag.PrinterGroup && group.Find(IppPrintSpooler.PrinterName)?.Text is { } name)
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <inheritdoc/>
    public IPrintSpoolerQueue OpenQueue(string name, PrintSystemDesiredAccess access)
    {
        var queue = new IppPrintQueue(_spooler, name);
        _ = queue.ReadPrinter();
        return queue;
    }

    /// <summary>Adds a printer to the server, enabled and accepting jobs. The driver and the print processor are Windows notions and are not sent.</summary>
    /// <param name="name">The name of the printer.</param>
    /// <param name="values">The settings of the printer.</param>
    /// <exception cref="Win32Exception">A printer with this name exists, or the server refuses, which it does for a caller that is no administrator.</exception>
    public void AddQueue(string name, IReadOnlyDictionary<string, object?> values)
    {
        foreach (var existing in GetQueueNames(EnumeratedPrintQueueTypes.Local))
        {
            if (string.Equals(existing, name, StringComparison.OrdinalIgnoreCase))
            {
                throw new Win32Exception(PrintSpoolerError.PrinterAlreadyExists);
            }
        }

        var (request, _) = _spooler.Client.Create(IppOperation.CupsAddModifyPrinter, name);
        var printer = request.AddGroup(IppTag.PrinterGroup)
            .Add("printer-state", IppTag.Enum, Idle)
            .Add("printer-is-accepting-jobs", IppTag.Boolean, true);
        foreach (var (key, value) in values)
        {
            // A setting without a value is one the caller did not state.
            _ = value is not null && IppPrinterValues.AddSetting(printer, key, value);
        }

        _ = _spooler.Client.Send(IppClient.AdminPath, request);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The server holds no connection between requests.
    }
}
