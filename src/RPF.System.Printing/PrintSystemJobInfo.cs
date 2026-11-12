// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print system job info.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public class PrintSystemJobInfo : PrintSystemObject
{
    /// <summary>Initializes a new instance of the <see cref="PrintSystemJobInfo"/> class.</summary>
    internal PrintSystemJobInfo()
    {
    }

    /// <summary>Gets the hosting print queue.</summary>
    public PrintQueue HostingPrintQueue { get; }

    /// <summary>Gets the hosting print server.</summary>
    public PrintServer HostingPrintServer { get; }

    /// <summary>Gets a value indicating whether is blocked applies.</summary>
    public bool IsBlocked { get; }

    /// <summary>Gets a value indicating whether is completed applies.</summary>
    public bool IsCompleted { get; }

    /// <summary>Gets a value indicating whether is deleted applies.</summary>
    public bool IsDeleted { get; }

    /// <summary>Gets a value indicating whether is deleting applies.</summary>
    public bool IsDeleting { get; }

    /// <summary>Gets a value indicating whether is in error applies.</summary>
    public bool IsInError { get; }

    /// <summary>Gets a value indicating whether is offline applies.</summary>
    public bool IsOffline { get; }

    /// <summary>Gets a value indicating whether is paper out applies.</summary>
    public bool IsPaperOut { get; }

    /// <summary>Gets a value indicating whether is paused applies.</summary>
    public bool IsPaused { get; }

    /// <summary>Gets a value indicating whether is printed applies.</summary>
    public bool IsPrinted { get; }

    /// <summary>Gets a value indicating whether is printing applies.</summary>
    public bool IsPrinting { get; }

    /// <summary>Gets a value indicating whether is restarted applies.</summary>
    public bool IsRestarted { get; }

    /// <summary>Gets a value indicating whether is retained applies.</summary>
    public bool IsRetained { get; }

    /// <summary>Gets a value indicating whether is spooling applies.</summary>
    public bool IsSpooling { get; }

    /// <summary>Gets a value indicating whether is user intervention required applies.</summary>
    public bool IsUserInterventionRequired { get; }

    /// <summary>Gets the job identifier.</summary>
    public int JobIdentifier { get; }

    /// <summary>Gets or sets the job name.</summary>
    public string JobName { get; set; }

    /// <summary>Gets the job size.</summary>
    public int JobSize { get; }

    /// <summary>Gets the job status.</summary>
    public PrintJobStatus JobStatus { get; }

    /// <summary>Gets the job stream.</summary>
    public Stream JobStream { get; }

    /// <summary>Gets the number of pages.</summary>
    public int NumberOfPages { get; }

    /// <summary>Gets the number of pages printed.</summary>
    public int NumberOfPagesPrinted { get; }

    /// <summary>Gets the position in print queue.</summary>
    public int PositionInPrintQueue { get; }

    /// <summary>Gets the priority.</summary>
    public PrintJobPriority Priority { get; }

    /// <summary>Gets the start time of day.</summary>
    public int StartTimeOfDay { get; }

    /// <summary>Gets the submitter.</summary>
    public string Submitter { get; }

    /// <summary>Gets the time job submitted.</summary>
    public DateTime TimeJobSubmitted { get; }

    /// <summary>Gets the time since started printing.</summary>
    public int TimeSinceStartedPrinting { get; }

    /// <summary>Gets the until time of day.</summary>
    public int UntilTimeOfDay { get; }

    /// <summary>Performs the get operation.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <param name="jobIdentifier">The job identifier.</param>
    /// <returns>The print system job info.</returns>
    public static PrintSystemJobInfo Get(PrintQueue printQueue, int jobIdentifier) => throw new NotSupportedException("PrintSystemJobInfo.Get is not implemented by RPF yet.");

    /// <summary>Performs the cancel operation.</summary>
    public void Cancel() => throw new NotSupportedException("PrintSystemJobInfo.Cancel is not implemented by RPF yet.");

    /// <summary>Performs the commit operation.</summary>
    public override void Commit() => throw new NotSupportedException("PrintSystemJobInfo.Commit is not implemented by RPF yet.");

    /// <summary>Performs the pause operation.</summary>
    public void Pause() => throw new NotSupportedException("PrintSystemJobInfo.Pause is not implemented by RPF yet.");

    /// <summary>Performs the refresh operation.</summary>
    public override void Refresh() => throw new NotSupportedException("PrintSystemJobInfo.Refresh is not implemented by RPF yet.");

    /// <summary>Performs the restart operation.</summary>
    public void Restart() => throw new NotSupportedException("PrintSystemJobInfo.Restart is not implemented by RPF yet.");

    /// <summary>Performs the resume operation.</summary>
    public void Resume() => throw new NotSupportedException("PrintSystemJobInfo.Resume is not implemented by RPF yet.");
}
