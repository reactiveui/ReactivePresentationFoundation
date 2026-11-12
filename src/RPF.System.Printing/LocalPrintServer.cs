// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the local print server.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public sealed class LocalPrintServer : PrintServer
{
    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    public LocalPrintServer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    public LocalPrintServer(LocalPrintServerIndexedProperty[] propertiesFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public LocalPrintServer(LocalPrintServerIndexedProperty[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : base(desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="desiredAccess">The desired access.</param>
    public LocalPrintServer(PrintSystemDesiredAccess desiredAccess)
        : base(desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    public LocalPrintServer(string[] propertiesFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public LocalPrintServer(string[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : base(desiredAccess)
    {
    }

    /// <summary>Gets or sets the default print queue.</summary>
    public PrintQueue DefaultPrintQueue { get; set; }

    /// <summary>Gets the default print queue.</summary>
    /// <returns>The print queue.</returns>
    public static PrintQueue GetDefaultPrintQueue() => throw new NotSupportedException("LocalPrintServer.GetDefaultPrintQueue is not implemented by RPF yet.");

    /// <summary>Performs the connect to print queue operation.</summary>
    /// <param name="printer">The printer.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool ConnectToPrintQueue(PrintQueue printer) => throw new NotSupportedException("LocalPrintServer.ConnectToPrintQueue(PrintQueue) is not implemented by RPF yet.");

    /// <summary>Performs the connect to print queue operation.</summary>
    /// <param name="printQueuePath">The print queue path.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool ConnectToPrintQueue(string printQueuePath) => throw new NotSupportedException("LocalPrintServer.ConnectToPrintQueue(String) is not implemented by RPF yet.");

    /// <summary>Performs the disconnect from print queue operation.</summary>
    /// <param name="printer">The printer.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool DisconnectFromPrintQueue(PrintQueue printer) =>
        throw new NotSupportedException("LocalPrintServer.DisconnectFromPrintQueue(PrintQueue) is not implemented by RPF yet.");

    /// <summary>Performs the disconnect from print queue operation.</summary>
    /// <param name="printQueuePath">The print queue path.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool DisconnectFromPrintQueue(string printQueuePath) =>
        throw new NotSupportedException("LocalPrintServer.DisconnectFromPrintQueue(String) is not implemented by RPF yet.");
}
