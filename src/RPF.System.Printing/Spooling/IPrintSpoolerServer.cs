// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling;

/// <summary>An open print server.</summary>
/// <remarks>An operation the print system refuses throws <see cref="Win32Exception"/> with a code of <see cref="PrintSpoolerError"/>.</remarks>
internal interface IPrintSpoolerServer : IDisposable
{
    /// <summary>Reads a setting of the server.</summary>
    /// <param name="name">The name of the setting, as <see cref="PrintServerIndexedProperty"/> names it.</param>
    /// <returns>The value, of the type the print server property has.</returns>
    object? GetValue(string name);

    /// <summary>Changes a setting of the server.</summary>
    /// <param name="name">The name of the setting, as <see cref="PrintServerIndexedProperty"/> names it.</param>
    /// <param name="value">The new value.</param>
    void SetValue(string name, object? value);

    /// <summary>Lists the print queues of the server.</summary>
    /// <param name="types">The kinds of queues to list.</param>
    /// <returns>The names of the queues; a connection to a queue of another server is listed with its path.</returns>
    IReadOnlyList<string> GetQueueNames(EnumeratedPrintQueueTypes types);

    /// <summary>Opens a print queue of the server.</summary>
    /// <param name="name">The name of the queue.</param>
    /// <param name="access">The access the caller asks for.</param>
    /// <returns>The queue.</returns>
    /// <exception cref="Win32Exception">The server has no queue with this name.</exception>
    IPrintSpoolerQueue OpenQueue(string name, PrintSystemDesiredAccess access);

    /// <summary>Installs a print queue on the server.</summary>
    /// <param name="name">The name of the new queue.</param>
    /// <param name="values">The settings of the new queue, by the names of <see cref="PrintQueueValueNames"/>.</param>
    /// <exception cref="Win32Exception">A queue with this name exists, or a setting is not usable.</exception>
    void AddQueue(string name, IReadOnlyDictionary<string, object?> values);
}
