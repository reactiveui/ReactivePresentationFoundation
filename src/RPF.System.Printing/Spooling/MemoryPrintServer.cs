// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling;

/// <summary>An open handle to the print server of a <see cref="MemoryPrintSpooler"/>.</summary>
internal sealed class MemoryPrintServer : IPrintSpoolerServer
{
    /// <summary>The access bit that allows changing the server.</summary>
    private const int AdministerBit = 1;

    /// <summary>The spooler the server belongs to.</summary>
    private readonly MemoryPrintSpooler _spooler;

    /// <summary>The access the handle was opened with.</summary>
    private readonly PrintSystemDesiredAccess _access;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintServer"/> class.</summary>
    /// <param name="spooler">The spooler the server belongs to.</param>
    /// <param name="access">The access the caller asked for.</param>
    internal MemoryPrintServer(MemoryPrintSpooler spooler, PrintSystemDesiredAccess access)
    {
        _spooler = spooler;
        _access = access;
    }

    /// <inheritdoc/>
    public object? GetValue(string name) => _spooler.GetServerValue(name);

    /// <inheritdoc/>
    public void SetValue(string name, object? value)
    {
        if (((int)_access & AdministerBit) == 0)
        {
            throw new Win32Exception(PrintSpoolerError.AccessDenied);
        }

        _spooler.SetServerValue(name, value);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetQueueNames(EnumeratedPrintQueueTypes types) =>
        _spooler.GetQueueNames((types & ~EnumeratedPrintQueueTypes.Connections) != 0, (types & EnumeratedPrintQueueTypes.Connections) != 0);

    /// <inheritdoc/>
    public IPrintSpoolerQueue OpenQueue(string name, PrintSystemDesiredAccess access) => new MemoryPrintQueue(_spooler.FindQueue(name), access);

    /// <inheritdoc/>
    public void AddQueue(string name, IReadOnlyDictionary<string, object?> values) => _spooler.AddQueue(name, values);

    /// <inheritdoc/>
    public void Dispose()
    {
        // The handle holds nothing to release.
    }
}
