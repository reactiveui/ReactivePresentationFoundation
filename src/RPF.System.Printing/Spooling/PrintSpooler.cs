// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling.Ipp;
using System.Printing.Spooling.WinSpool;

namespace System.Printing.Spooling;

/// <summary>Holds the print system the print servers and print queues of this process talk to.</summary>
internal static class PrintSpooler
{
    /// <summary>Stores the print system in use; null until it is first asked for or assigned.</summary>
    private static IPrintSpooler? _current;

    /// <summary>
    /// Gets or sets the print system in use. Until one is assigned it is the spooler of Windows, the CUPS server of this machine on
    /// Linux and macOS when one can be found, and else a spooler inside this process with no print queues.
    /// </summary>
    internal static IPrintSpooler Current
    {
        get => Volatile.Read(ref _current) ?? Interlocked.CompareExchange(ref _current, CreateDefault(), null) ?? Volatile.Read(ref _current)!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Volatile.Write(ref _current, value);
        }
    }

    /// <summary>Creates the print system of this machine.</summary>
    /// <returns>The spooler of Windows, the print system for the CUPS server when the machine has one, else a spooler inside this process.</returns>
    private static IPrintSpooler CreateDefault()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WinSpoolPrintSpooler(new WinSpoolNative(), Environment.MachineName);
        }

        return IppEndpoint.FindCups() is { } endpoint ? new IppPrintSpooler(new HttpIppTransport(endpoint), Environment.MachineName) : new MemoryPrintSpooler();
    }
}
