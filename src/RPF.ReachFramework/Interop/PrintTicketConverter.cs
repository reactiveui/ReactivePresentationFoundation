// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Interop;

#nullable disable annotations

/// <summary>Represents the print ticket converter.</summary>
public sealed class PrintTicketConverter : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="PrintTicketConverter"/> class.</summary>
    /// <param name="deviceName">The device name.</param>
    /// <param name="clientPrintSchemaVersion">The client print schema version.</param>
    public PrintTicketConverter(string deviceName, int clientPrintSchemaVersion)
    {
    }

    /// <summary>Gets the max print schema version.</summary>
    public static int MaxPrintSchemaVersion { get; }

    /// <summary>Performs the convert dev mode to print ticket operation.</summary>
    /// <param name="devMode">The dev mode.</param>
    /// <returns>The print ticket.</returns>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode) =>
        throw new NotSupportedException("PrintTicketConverter.ConvertDevModeToPrintTicket(Byte[]) is not implemented by RPF yet.");

    /// <summary>Performs the convert dev mode to print ticket operation.</summary>
    /// <param name="devMode">The dev mode.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>The print ticket.</returns>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope) =>
        throw new NotSupportedException("PrintTicketConverter.ConvertDevModeToPrintTicket(Byte[], PrintTicketScope) is not implemented by RPF yet.");

    /// <summary>Performs the convert print ticket to dev mode operation.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="baseType">The base type.</param>
    /// <returns>The byte.</returns>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType) =>
        throw new NotSupportedException("PrintTicketConverter.ConvertPrintTicketToDevMode(PrintTicket, BaseDevModeType) is not implemented by RPF yet.");

    /// <summary>Performs the convert print ticket to dev mode operation.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="baseType">The base type.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>The byte.</returns>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope) =>
        throw new NotSupportedException("PrintTicketConverter.ConvertPrintTicketToDevMode(PrintTicket, BaseDevModeType, PrintTicketScope) is not implemented by RPF yet.");

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
    }
}
