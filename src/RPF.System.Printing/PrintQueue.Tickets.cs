// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.ComponentModel;
using System.IO;
using System.Printing.Interop;

namespace System.Printing;

#nullable disable annotations

/// <content>The print tickets and the capabilities of a print queue.</content>
public partial class PrintQueue
{
    /// <summary>The resource key of the failure of a print ticket operation.</summary>
    private const string TicketFailure = "PrintSystemException.PrintQueue.Generic";

    /// <summary>Gets what the printer of the queue can do with its default settings.</summary>
    /// <returns>The capabilities.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public PrintCapabilities GetPrintCapabilities() => GetPrintCapabilities(null);

    /// <summary>Gets what the printer of the queue can do for a print ticket; the imageable area depends on its media size and orientation.</summary>
    /// <param name="printTicket">The print ticket; null for the default settings.</param>
    /// <returns>The capabilities.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public PrintCapabilities GetPrintCapabilities(PrintTicket printTicket)
    {
        using var markup = GetPrintCapabilitiesAsXml(printTicket);
        return new(markup);
    }

    /// <summary>Gets what the printer of the queue can do with its default settings, as Print Schema markup.</summary>
    /// <returns>The markup, positioned at its start.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public MemoryStream GetPrintCapabilitiesAsXml() => GetPrintCapabilitiesAsXml(null);

    /// <summary>Gets what the printer of the queue can do for a print ticket, as Print Schema markup.</summary>
    /// <param name="printTicket">The print ticket; null for the default settings.</param>
    /// <returns>The markup, positioned at its start.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public MemoryStream GetPrintCapabilitiesAsXml(PrintTicket printTicket)
    {
        VerifyAccess();
        VerifyPrintSchemaVersion();
        using var ticket = printTicket?.GetXmlStream();
        try
        {
            return Queue.GetPrintCapabilities(ticket);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, TicketFailure);
        }
    }

    /// <summary>Merges a print ticket with changes for a whole job and fits the result to what the printer of the queue can do.</summary>
    /// <param name="basePrintTicket">The print ticket to start from.</param>
    /// <param name="deltaPrintTicket">The print ticket whose settings win; may be null.</param>
    /// <returns>The resulting print ticket and whether a setting the printer cannot do was replaced.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public ValidationResult MergeAndValidatePrintTicket(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket) =>
        MergeAndValidatePrintTicket(basePrintTicket, deltaPrintTicket, PrintTicketScope.JobScope);

    /// <summary>Merges a print ticket with changes and fits the result to what the printer of the queue can do.</summary>
    /// <param name="basePrintTicket">The print ticket to start from.</param>
    /// <param name="deltaPrintTicket">The print ticket whose settings win; may be null.</param>
    /// <param name="scope">The level the result is for: a page, a document or a job. Settings of a wider level are left out.</param>
    /// <returns>The resulting print ticket and whether a setting the printer cannot do was replaced.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The level is not one of the three.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public ValidationResult MergeAndValidatePrintTicket(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket, PrintTicketScope scope)
    {
        VerifyAccess();
        VerifyPrintSchemaVersion();
        ArgumentNullException.ThrowIfNull(basePrintTicket);
        if (scope is not (PrintTicketScope.PageScope or PrintTicketScope.DocumentScope or PrintTicketScope.JobScope))
        {
            throw new ArgumentOutOfRangeException(nameof(scope));
        }

        using var baseMarkup = basePrintTicket.GetXmlStream();
        using var deltaMarkup = deltaPrintTicket?.GetXmlStream();
        try
        {
            return new(Queue.MergeAndValidatePrintTicket(baseMarkup, deltaMarkup, scope, out var conflictStatus), conflictStatus);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, TicketFailure);
        }
    }

    /// <summary>Fails when the queue was created for a version of the Print Schema the print system does not understand, as WPF does at the first print ticket operation.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The version is below one or above <see cref="MaxPrintSchemaVersion"/>.</exception>
    private void VerifyPrintSchemaVersion()
    {
        var clientPrintSchemaVersion = ClientPrintSchemaVersion;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clientPrintSchemaVersion);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clientPrintSchemaVersion, PrintTicketConverter.MaxPrintSchemaVersion);
    }
}
