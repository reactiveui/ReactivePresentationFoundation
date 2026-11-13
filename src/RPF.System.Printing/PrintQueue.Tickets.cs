// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <content>The print tickets and the capabilities of a print queue.</content>
public partial class PrintQueue
{
    /// <summary>Gets the print capabilities.</summary>
    /// <returns>The print capabilities.</returns>
    public PrintCapabilities GetPrintCapabilities() => throw new NotSupportedException("PrintQueue.GetPrintCapabilities() is not implemented by RPF yet.");

    /// <summary>Gets the print capabilities.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <returns>The print capabilities.</returns>
    public PrintCapabilities GetPrintCapabilities(PrintTicket printTicket) =>
        throw new NotSupportedException("PrintQueue.GetPrintCapabilities(PrintTicket) is not implemented by RPF yet.");

    /// <summary>Gets the print capabilities as xml.</summary>
    /// <returns>The memory stream.</returns>
    public MemoryStream GetPrintCapabilitiesAsXml() => throw new NotSupportedException("PrintQueue.GetPrintCapabilitiesAsXml() is not implemented by RPF yet.");

    /// <summary>Gets the print capabilities as xml.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <returns>The memory stream.</returns>
    public MemoryStream GetPrintCapabilitiesAsXml(PrintTicket printTicket) =>
        throw new NotSupportedException("PrintQueue.GetPrintCapabilitiesAsXml(PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the merge and validate print ticket operation.</summary>
    /// <param name="basePrintTicket">The base print ticket.</param>
    /// <param name="deltaPrintTicket">The delta print ticket.</param>
    /// <returns>The validation result.</returns>
    public ValidationResult MergeAndValidatePrintTicket(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket) =>
        throw new NotSupportedException("PrintQueue.MergeAndValidatePrintTicket(PrintTicket, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the merge and validate print ticket operation.</summary>
    /// <param name="basePrintTicket">The base print ticket.</param>
    /// <param name="deltaPrintTicket">The delta print ticket.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>The validation result.</returns>
    public ValidationResult MergeAndValidatePrintTicket(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket, PrintTicketScope scope) =>
        throw new NotSupportedException("PrintQueue.MergeAndValidatePrintTicket(PrintTicket, PrintTicket, PrintTicketScope) is not implemented by RPF yet.");
}
