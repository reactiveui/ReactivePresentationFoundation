// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>Holds the print system the print servers and print queues of this process talk to.</summary>
internal static class PrintSpooler
{
    /// <summary>Stores the print system in use.</summary>
    private static IPrintSpooler _current = new MemoryPrintSpooler();

    /// <summary>Gets or sets the print system in use. It starts as a spooler inside this process with no print queues.</summary>
    internal static IPrintSpooler Current
    {
        get => Volatile.Read(ref _current);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Volatile.Write(ref _current, value);
        }
    }
}
