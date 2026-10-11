// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace System.Printing.Spooling;

/// <summary>An open print queue.</summary>
/// <remarks>An operation the print system refuses throws <see cref="Win32Exception"/> with a code of <see cref="PrintSpoolerError"/>.</remarks>
internal interface IPrintSpoolerQueue : IDisposable
{
    /// <summary>Gets a value indicating whether the queue takes XPS documents without conversion.</summary>
    bool IsXpsDevice { get; }

    /// <summary>Gets the kind of document the queue wants its pages in when a page writer is available.</summary>
    PrintPageDocumentFormat PageDocumentFormat { get; }

    /// <summary>Forgets what the handle remembers of the queue and its jobs, so that the next read asks the print system.</summary>
    void Refresh();

    /// <summary>Reads a setting of the queue.</summary>
    /// <param name="name">The name of the setting, one of <see cref="PrintQueueValueNames"/>.</param>
    /// <returns>The value, of the type <see cref="PrintQueueValueNames"/> documents.</returns>
    object? GetValue(string name);

    /// <summary>Changes a setting of the queue.</summary>
    /// <param name="name">The name of the setting, one of <see cref="PrintQueueValueNames"/>.</param>
    /// <param name="value">The new value.</param>
    void SetValue(string name, object? value);

    /// <summary>Pauses, resumes or purges the queue.</summary>
    /// <param name="command">What to do.</param>
    void Control(PrintQueueCommand command);

    /// <summary>Starts a print job.</summary>
    /// <param name="name">The name of the job.</param>
    /// <param name="ticket">The print ticket of the job; null for the defaults of the queue.</param>
    /// <param name="fastCopy">True when the document is copied to the printer as it is.</param>
    /// <returns>The job, ready to be written.</returns>
    IPrintSpoolerJobWriter StartJob(string name, PrintTicket? ticket, bool fastCopy);

    /// <summary>Lists the jobs of the queue in the order they print.</summary>
    /// <returns>The identifiers of the jobs.</returns>
    IReadOnlyList<int> GetJobIdentifiers();

    /// <summary>Reads a value of a job.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="name">The name of the value, one of <see cref="PrintJobValueNames"/>.</param>
    /// <returns>The value, of the type <see cref="PrintJobValueNames"/> documents.</returns>
    /// <exception cref="Win32Exception">The queue has no such job; the code is <see cref="PrintSpoolerError.InvalidParameter"/>.</exception>
    object? GetJobValue(int jobIdentifier, string name);

    /// <summary>Pauses, resumes, cancels or restarts a job.</summary>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="command">What to do.</param>
    /// <exception cref="Win32Exception">The queue has no such job, or the caller may not control it.</exception>
    void ControlJob(int jobIdentifier, PrintJobCommand command);

    /// <summary>Describes what the printer of the queue can do, as the markup of print capabilities.</summary>
    /// <param name="printTicket">The markup of the print ticket the capabilities are reported for; null for the defaults of the queue.</param>
    /// <returns>The markup, positioned at its start.</returns>
    MemoryStream GetPrintCapabilities(Stream? printTicket);

    /// <summary>Merges a print ticket with changes and fits the result to what the printer of the queue can do.</summary>
    /// <param name="basePrintTicket">The markup of the print ticket to start from.</param>
    /// <param name="deltaPrintTicket">The markup of the print ticket whose settings win; may be null.</param>
    /// <param name="scope">The level the result is for.</param>
    /// <param name="conflictStatus">Whether a setting the printer cannot do was replaced.</param>
    /// <returns>The markup of the resulting print ticket, positioned at its start.</returns>
    MemoryStream MergeAndValidatePrintTicket(Stream basePrintTicket, Stream? deltaPrintTicket, PrintTicketScope scope, out ConflictStatus conflictStatus);

    /// <summary>Removes the queue from its server.</summary>
    /// <returns>True when the queue was removed.</returns>
    bool Delete();
}
