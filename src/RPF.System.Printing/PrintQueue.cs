// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print queue.</summary>
[SuppressMessage("Style", "SST1419", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Style", "RCS1043", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Naming", "CA1716", Justification = "WPF declares these member names.")]
[SuppressMessage("Naming", "CA1711", Justification = "WPF declares this type name.")]
public partial class PrintQueue : PrintSystemObject
{
    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    public PrintQueue(PrintServer printServer, string printQueueName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="printSchemaVersion">The print schema version.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, int printSchemaVersion)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="printSchemaVersion">The print schema version.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, int printSchemaVersion, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="propertyFilter">The property filter.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintQueueIndexedProperty[] propertyFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="propertyFilter">The property filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintQueueIndexedProperty[] propertyFilter, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="propertyFilter">The property filter.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, string[] propertyFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The print server.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="propertyFilter">The property filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintQueue(PrintServer printServer, string printQueueName, string[] propertyFilter, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Gets the max print schema version.</summary>
    public static int MaxPrintSchemaVersion { get; }

    /// <summary>Gets the average pages per minute.</summary>
    public virtual int AveragePagesPerMinute { get; }

    /// <summary>Gets the client print schema version.</summary>
    public int ClientPrintSchemaVersion { get; }

    /// <summary>Gets or sets the comment.</summary>
    public virtual string Comment { get; set; }

    /// <summary>Gets the current job settings.</summary>
    public PrintJobSettings CurrentJobSettings { get; }

    /// <summary>Gets or sets the default print ticket.</summary>
    public virtual PrintTicket DefaultPrintTicket { get; set; }

    /// <summary>Gets or sets the default priority.</summary>
    public virtual int DefaultPriority { get; set; }

    /// <summary>Gets the description.</summary>
    public virtual string Description { get; }

    /// <summary>Gets the full name.</summary>
    public string FullName { get; }

    /// <summary>Gets a value indicating whether has paper problem applies.</summary>
    public bool HasPaperProblem { get; }

    /// <summary>Gets a value indicating whether has toner applies.</summary>
    public bool HasToner { get; }

    /// <summary>Gets the hosting print server.</summary>
    public virtual PrintServer HostingPrintServer { get; protected set; }

    /// <summary>Gets or sets a value indicating whether in partial trust applies.</summary>
    public bool InPartialTrust { get; set; }

    /// <summary>Gets a value indicating whether is bidi enabled applies.</summary>
    public bool IsBidiEnabled { get; }

    /// <summary>Gets a value indicating whether is busy applies.</summary>
    public bool IsBusy { get; }

    /// <summary>Gets a value indicating whether is dev query enabled applies.</summary>
    public bool IsDevQueryEnabled { get; }

    /// <summary>Gets a value indicating whether is direct applies.</summary>
    public bool IsDirect { get; }

    /// <summary>Gets a value indicating whether is door opened applies.</summary>
    public bool IsDoorOpened { get; }

    /// <summary>Gets a value indicating whether is hidden applies.</summary>
    public bool IsHidden { get; }

    /// <summary>Gets a value indicating whether is in error applies.</summary>
    public bool IsInError { get; }

    /// <summary>Gets a value indicating whether is initializing applies.</summary>
    public bool IsInitializing { get; }

    /// <summary>Gets a value indicating whether is io active applies.</summary>
    public bool IsIOActive { get; }

    /// <summary>Gets a value indicating whether is manual feed required applies.</summary>
    public bool IsManualFeedRequired { get; }

    /// <summary>Gets a value indicating whether is not available applies.</summary>
    public bool IsNotAvailable { get; }

    /// <summary>Gets a value indicating whether is offline applies.</summary>
    public bool IsOffline { get; }

    /// <summary>Gets a value indicating whether is out of memory applies.</summary>
    public bool IsOutOfMemory { get; }

    /// <summary>Gets a value indicating whether is out of paper applies.</summary>
    public bool IsOutOfPaper { get; }

    /// <summary>Gets a value indicating whether is output bin full applies.</summary>
    public bool IsOutputBinFull { get; }

    /// <summary>Gets a value indicating whether is paper jammed applies.</summary>
    public bool IsPaperJammed { get; }

    /// <summary>Gets a value indicating whether is paused applies.</summary>
    public bool IsPaused { get; }

    /// <summary>Gets a value indicating whether is pending deletion applies.</summary>
    public bool IsPendingDeletion { get; }

    /// <summary>Gets a value indicating whether is power save on applies.</summary>
    public bool IsPowerSaveOn { get; }

    /// <summary>Gets a value indicating whether is printing applies.</summary>
    public bool IsPrinting { get; }

    /// <summary>Gets a value indicating whether is processing applies.</summary>
    public bool IsProcessing { get; }

    /// <summary>Gets a value indicating whether is published applies.</summary>
    public bool IsPublished { get; }

    /// <summary>Gets a value indicating whether is queued applies.</summary>
    public bool IsQueued { get; }

    /// <summary>Gets a value indicating whether is raw only enabled applies.</summary>
    public bool IsRawOnlyEnabled { get; }

    /// <summary>Gets a value indicating whether is server unknown applies.</summary>
    public bool IsServerUnknown { get; }

    /// <summary>Gets a value indicating whether is shared applies.</summary>
    public bool IsShared { get; }

    /// <summary>Gets a value indicating whether is toner low applies.</summary>
    public bool IsTonerLow { get; }

    /// <summary>Gets a value indicating whether is waiting applies.</summary>
    public bool IsWaiting { get; }

    /// <summary>Gets a value indicating whether is warming up applies.</summary>
    public bool IsWarmingUp { get; }

    /// <summary>Gets a value indicating whether is xps device applies.</summary>
    public bool IsXpsDevice { get; }

    /// <summary>Gets a value indicating whether keep printed jobs applies.</summary>
    public bool KeepPrintedJobs { get; }

    /// <summary>Gets or sets the location.</summary>
    public virtual string Location { get; set; }

    /// <summary>Gets a value indicating whether need user intervention applies.</summary>
    public bool NeedUserIntervention { get; }

    /// <summary>Gets the number of jobs.</summary>
    public virtual int NumberOfJobs { get; }

    /// <summary>Gets a value indicating whether page punt applies.</summary>
    public bool PagePunt { get; }

    /// <summary>Gets or sets a value indicating whether printing is cancelled applies.</summary>
    public bool PrintingIsCancelled { get; set; }

    /// <summary>Gets or sets the priority.</summary>
    public virtual int Priority { get; set; }

    /// <summary>Gets the queue attributes.</summary>
    public PrintQueueAttributes QueueAttributes { get; }

    /// <summary>Gets or sets the queue driver.</summary>
    public virtual PrintDriver QueueDriver { get; set; }

    /// <summary>Gets or sets the queue port.</summary>
    public virtual PrintPort QueuePort { get; set; }

    /// <summary>Gets or sets the queue print processor.</summary>
    public virtual PrintProcessor QueuePrintProcessor { get; set; }

    /// <summary>Gets the queue status.</summary>
    public PrintQueueStatus QueueStatus { get; }

    /// <summary>Gets a value indicating whether schedule completed jobs first applies.</summary>
    public bool ScheduleCompletedJobsFirst { get; }

    /// <summary>Gets or sets the separator file.</summary>
    public virtual string SeparatorFile { get; set; }

    /// <summary>Gets or sets the share name.</summary>
    public virtual string ShareName { get; set; }

    /// <summary>Gets or sets the start time of day.</summary>
    public virtual int StartTimeOfDay { get; set; }

    /// <summary>Gets or sets the until time of day.</summary>
    public virtual int UntilTimeOfDay { get; set; }

    /// <summary>Gets or sets the user print ticket.</summary>
    public virtual PrintTicket UserPrintTicket { get; set; }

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

    /// <summary>Performs the commit operation.</summary>
    public override void Commit() => throw new NotSupportedException("PrintQueue.Commit is not implemented by RPF yet.");

    /// <summary>Gets the job.</summary>
    /// <param name="jobId">The job id.</param>
    /// <returns>The print system job info.</returns>
    public PrintSystemJobInfo GetJob(int jobId) => throw new NotSupportedException("PrintQueue.GetJob is not implemented by RPF yet.");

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

    /// <summary>Gets the print job info collection.</summary>
    /// <returns>The print job info collection.</returns>
    public PrintJobInfoCollection GetPrintJobInfoCollection() => throw new NotSupportedException("PrintQueue.GetPrintJobInfoCollection is not implemented by RPF yet.");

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

    /// <summary>Performs the pause operation.</summary>
    public virtual void Pause() => throw new NotSupportedException("PrintQueue.Pause is not implemented by RPF yet.");

    /// <summary>Performs the purge operation.</summary>
    public virtual void Purge() => throw new NotSupportedException("PrintQueue.Purge is not implemented by RPF yet.");

    /// <summary>Performs the refresh operation.</summary>
    public override void Refresh() => throw new NotSupportedException("PrintQueue.Refresh is not implemented by RPF yet.");

    /// <summary>Performs the resume operation.</summary>
    public virtual void Resume() => throw new NotSupportedException("PrintQueue.Resume is not implemented by RPF yet.");
}
