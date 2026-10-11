// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling;

/// <summary>The print system of a machine: its print servers, its default print queue and its connections to shared print queues.</summary>
/// <remarks>An operation the print system refuses throws <see cref="Win32Exception"/> with a code of <see cref="PrintSpoolerError"/>.</remarks>
internal interface IPrintSpooler
{
    /// <summary>Gets the name of the print server of this machine, in the form \\machine.</summary>
    string LocalServerName { get; }

    /// <summary>Gets or sets the full name of the default print queue.</summary>
    /// <exception cref="Win32Exception">No default print queue is set, or the queue to set does not exist.</exception>
    string DefaultQueueName { get; set; }

    /// <summary>Opens a print server.</summary>
    /// <param name="name">The name of the server; null or empty for the server of this machine.</param>
    /// <param name="access">The access the caller asks for.</param>
    /// <returns>The server.</returns>
    /// <exception cref="Win32Exception">The server cannot be reached.</exception>
    IPrintSpoolerServer OpenServer(string? name, PrintSystemDesiredAccess access);

    /// <summary>Connects this machine to a shared print queue.</summary>
    /// <param name="path">The path of the queue, in the form \\server\queue.</param>
    /// <returns>True when the connection exists afterwards.</returns>
    bool Connect(string path);

    /// <summary>Removes the connection of this machine to a shared print queue.</summary>
    /// <param name="path">The path of the queue, in the form \\server\queue.</param>
    /// <returns>True when a connection was removed.</returns>
    bool Disconnect(string path);
}
