// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace System.Printing.Spooling.WinSpool;

/// <summary>A print server of the Windows spooler.</summary>
internal sealed class WinSpoolPrintServer : IPrintSpoolerServer
{
    /// <summary>The flag that lists the printers installed on this machine.</summary>
    private const uint EnumLocal = 2;

    /// <summary>The flag that lists the printers of other machines the user is connected to.</summary>
    private const uint EnumConnections = 4;

    /// <summary>The flag that lists the printers of a named server.</summary>
    private const uint EnumName = 8;

    /// <summary>The print processor and the data type of a printer that states none.</summary>
    private const string DefaultPrintProcessor = "winprint";

    /// <summary>The data type of a printer that states none.</summary>
    private const string DefaultDataType = "RAW";

    /// <summary>The kinds of queues that say where a queue is, in place of an attribute it has.</summary>
    private const EnumeratedPrintQueueTypes Places = EnumeratedPrintQueueTypes.Local | EnumeratedPrintQueueTypes.Connections;

    /// <summary>Stores the spooler.</summary>
    private readonly WinSpoolPrintSpooler _spooler;

    /// <summary>Stores the name of the server, with its leading backslashes; null for the server of this machine.</summary>
    private readonly string? _remoteName;

    /// <summary>Stores the handle of the server.</summary>
    private readonly SafeHandle _handle;

    /// <summary>Initializes a new instance of the <see cref="WinSpoolPrintServer"/> class.</summary>
    /// <param name="spooler">The spooler.</param>
    /// <param name="remoteName">The name of the server, with its leading backslashes; null for the server of this machine.</param>
    /// <param name="handle">The handle of the server, which this object releases.</param>
    internal WinSpoolPrintServer(WinSpoolPrintSpooler spooler, string? remoteName, SafeHandle handle)
    {
        _spooler = spooler;
        _remoteName = remoteName;
        _handle = handle;
    }

    /// <summary>Gets the name of the server.</summary>
    private string ServerName => _remoteName ?? _spooler.LocalServerName;

    /// <inheritdoc/>
    public object? GetValue(string name) => WinSpoolServerValues.Read(_spooler.Api, _handle, name);

    /// <inheritdoc/>
    public void SetValue(string name, object? value)
    {
        if (WinSpoolServerValues.Write(_spooler.Api, _handle, name, value))
        {
            return;
        }

        throw new Win32Exception(PrintSpoolerError.NotSupported);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetQueueNames(EnumeratedPrintQueueTypes types)
    {
        var flags = _remoteName is null ? LocalFlags(types) : EnumName;
        var attributes = (uint)(types & ~Places);
        var prefix = ServerName + '\\';
        List<string> names = [];
        foreach (var printer in flags == 0 ? [] : _spooler.Api.EnumPrinters(flags, _remoteName))
        {
            if ((printer.Attributes & attributes) != attributes)
            {
                continue;
            }

            // A server lists its printers with its own name in front, which the queue of that server does not carry.
            var name = printer.PrinterName;
            names.Add(name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? name[prefix.Length..] : name);
        }

        return names;
    }

    /// <inheritdoc/>
    public IPrintSpoolerQueue OpenQueue(string name, PrintSystemDesiredAccess access)
    {
        var fullName = _remoteName is null ? name : _remoteName + '\\' + name;
        return new WinSpoolPrintQueue(_spooler, fullName, ServerName, _spooler.Api.OpenPrinter(fullName, (uint)access));
    }

    /// <inheritdoc/>
    public void AddQueue(string name, IReadOnlyDictionary<string, object?> values)
    {
        var printer = new WinPrinterInfo(null, name, null, null, null, null, null, null, null, DefaultPrintProcessor, DefaultDataType, null, 0, 0, 0, 0, 0, 0, 0, 0);
        foreach (var (key, value) in values)
        {
            // A setting without a value is one the caller did not state.
            printer = value is null ? printer : WinSpoolPrinterValues.With(printer, key, value) ?? printer;
        }

        _spooler.Api.AddPrinter(_remoteName, printer);
    }

    /// <inheritdoc/>
    public void Dispose() => _handle.Dispose();

    /// <summary>Selects the lists of this machine that hold the kinds of queues asked for.</summary>
    /// <param name="types">The kinds of queues.</param>
    /// <returns>The flags; zero when no list holds them.</returns>
    private static uint LocalFlags(EnumeratedPrintQueueTypes types)
    {
        var local = (types & ~EnumeratedPrintQueueTypes.Connections) != 0 ? EnumLocal : 0;
        var connections = (types & EnumeratedPrintQueueTypes.Connections) != 0 ? EnumConnections : 0;
        return local | connections;
    }
}
