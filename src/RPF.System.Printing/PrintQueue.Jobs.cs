// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.ComponentModel;
using System.Printing.Spooling;

namespace System.Printing;

#nullable disable annotations

/// <content>The print jobs of a print queue.</content>
public partial class PrintQueue
{
    /// <summary>Adds a print job with the default name and the print ticket of the user; the caller writes the document to the stream of the job.</summary>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintSystemJobInfo AddJob() => AddJob(null);

    /// <summary>Adds a print job with the print ticket of the user; the caller writes the document to the stream of the job.</summary>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintSystemJobInfo AddJob(string jobName)
    {
        VerifyAccess();
        return new(this, jobName, UserPrintTicket ?? DefaultPrintTicket);
    }

    /// <summary>Adds a print job with a print ticket; the caller writes the document to the stream of the job.</summary>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <param name="printTicket">The print ticket of the job.</param>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The job cannot be started.</exception>
    public PrintSystemJobInfo AddJob(string jobName, PrintTicket printTicket)
    {
        VerifyAccess();
        return new(this, jobName, printTicket);
    }

    /// <summary>Adds a print job that prints an XPS document file. A queue that does not take XPS documents gets the print ticket of the user.</summary>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="fastCopy">True to copy the file to the printer as it is, without page-by-page feedback; that needs a queue that takes XPS documents.</param>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The file cannot be read, or the job cannot be started.</exception>
    public PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy)
    {
        VerifyAccess();
        return new(this, jobName, documentPath, fastCopy, TakesXpsDocuments ? null : UserPrintTicket ?? DefaultPrintTicket);
    }

    /// <summary>Adds a print job that prints an XPS document file with a print ticket.</summary>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="fastCopy">True to copy the file to the printer as it is, without page-by-page feedback; that needs a queue that takes XPS documents.</param>
    /// <param name="printTicket">The print ticket of the job.</param>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The file cannot be read, or the job cannot be started.</exception>
    public PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy, PrintTicket printTicket)
    {
        VerifyAccess();
        return new(this, jobName, documentPath, fastCopy, printTicket);
    }

    /// <summary>Gets a job of the queue.</summary>
    /// <param name="jobId">The identifier of the job.</param>
    /// <returns>The job.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintJobException">The queue has no such job.</exception>
    public PrintSystemJobInfo GetJob(int jobId)
    {
        VerifyAccess();
        return PrintSystemJobInfo.Get(this, jobId);
    }

    /// <summary>Lists the jobs of the queue.</summary>
    /// <returns>The jobs, in the order they print.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The jobs cannot be listed.</exception>
    public PrintJobInfoCollection GetPrintJobInfoCollection()
    {
        VerifyAccess();
        return new(this, PrintSystemJobInfo.GetAllPropertiesFilter());
    }

    /// <summary>Starts a print job on the queue.</summary>
    /// <param name="name">The name of the job.</param>
    /// <param name="ticket">The print ticket of the job; null for the defaults of the queue.</param>
    /// <param name="fastCopy">True when the document is copied to the printer as it is.</param>
    /// <returns>The job, ready to be written.</returns>
    /// <exception cref="Win32Exception">The print system refused.</exception>
    internal IPrintSpoolerJobWriter StartJob(string name, PrintTicket ticket, bool fastCopy) => Queue.StartJob(name, ticket, fastCopy);
}
