// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
namespace System.Printing;

#nullable disable annotations

/// <content>The print jobs of a print queue.</content>
public partial class PrintQueue
{
    /// <summary>Performs the add job operation.</summary>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo AddJob() => throw new NotSupportedException("PrintQueue.AddJob() is not implemented by RPF yet.");

    /// <summary>Performs the add job operation.</summary>
    /// <param name="jobName">The job name.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo AddJob(string jobName) => throw new NotSupportedException("PrintQueue.AddJob(String) is not implemented by RPF yet.");

    /// <summary>Performs the add job operation.</summary>
    /// <param name="jobName">The job name.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo AddJob(string jobName, PrintTicket printTicket) =>
        throw new NotSupportedException("PrintQueue.AddJob(String, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Performs the add job operation.</summary>
    /// <param name="jobName">The job name.</param>
    /// <param name="documentPath">The document path.</param>
    /// <param name="fastCopy">The fast copy.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy) =>
        throw new NotSupportedException("PrintQueue.AddJob(String, String, Boolean) is not implemented by RPF yet.");

    /// <summary>Performs the add job operation.</summary>
    /// <param name="jobName">The job name.</param>
    /// <param name="documentPath">The document path.</param>
    /// <param name="fastCopy">The fast copy.</param>
    /// <param name="printTicket">The print ticket.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy, PrintTicket printTicket) =>
        throw new NotSupportedException("PrintQueue.AddJob(String, String, Boolean, PrintTicket) is not implemented by RPF yet.");

    /// <summary>Gets the job.</summary>
    /// <param name="jobId">The job id.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo GetJob(int jobId) => throw new NotSupportedException("PrintQueue.GetJob is not implemented by RPF yet.");

    /// <summary>Gets the print job info collection.</summary>
    /// <returns>The print job info collection.</returns>
    public PrintJobInfoCollection GetPrintJobInfoCollection() => throw new NotSupportedException("PrintQueue.GetPrintJobInfoCollection is not implemented by RPF yet.");
}
