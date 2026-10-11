// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Interop;

/// <summary>Converts print settings between a print ticket and a DEVMODE for one printer.</summary>
internal interface IPrintTicketProvider : IDisposable
{
    /// <summary>Converts a DEVMODE to a print ticket.</summary>
    /// <param name="devMode">The bytes of the DEVMODE, including the private data of the driver.</param>
    /// <param name="scope">The scope of the settings the print ticket receives.</param>
    /// <returns>The print ticket.</returns>
    PrintTicket ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope);

    /// <summary>Converts a print ticket to a DEVMODE.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="baseType">The defaults the DEVMODE starts from.</param>
    /// <param name="scope">The scope of the settings the DEVMODE receives.</param>
    /// <returns>The bytes of the DEVMODE, including the private data of the driver.</returns>
    byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope);
}
