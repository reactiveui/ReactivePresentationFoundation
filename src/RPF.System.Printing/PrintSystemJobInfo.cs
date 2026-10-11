// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintSystemJobInfo.cpp.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Printing.IndexedProperties;
using System.Printing.Spooling;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a print job: its place and status in a print queue and the commands that control it.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public partial class PrintSystemJobInfo : PrintSystemObject
{
    /// <summary>The resource key of the failure to create a print job or its information.</summary>
    internal const string CreateFailure = "PrintSystemException.PrintSystemJobInfo.Create";

    /// <summary>The name of a job the caller did not name.</summary>
    private const string DefaultJobName = "Print System Document";

    /// <summary>The resource key of the failure to control a print job.</summary>
    private const string GenericFailure = "PrintSystemException.PrintSystemJobInfo.Generic";

    /// <summary>The size of the buffer a document is copied to the printer with.</summary>
    private const int CopyBufferSize = 0x10000;

    /// <summary>The names of the values read from the print system, in the order WPF keeps them.</summary>
    private static readonly string[] SpoolerNames =
    [
        PrintJobValueNames.Name,
        PrintJobValueNames.JobIdentifier,
        PrintJobValueNames.Submitter,
        PrintJobValueNames.Priority,
        PrintJobValueNames.PositionInQueue,
        PrintJobValueNames.StartTimeOfDay,
        PrintJobValueNames.UntilTimeOfDay,
        PrintJobValueNames.NumberOfPages,
        PrintJobValueNames.NumberOfPagesPrinted,
        PrintJobValueNames.JobSize,
        PrintJobValueNames.TimeJobSubmitted,
        PrintJobValueNames.TimeSinceStartedPrinting,
        PrintJobValueNames.JobStatus,
    ];

    /// <summary>Ties the job to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>The queue the job is in.</summary>
    private readonly PrintQueue _hostingPrintQueue;

    /// <summary>Stores the stream the document of the job is written to; null for a job that was only looked up.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The stream is released in InternalDispose, the dispose method WPF gives print system objects.")]
    private PrintQueueStream _printStream;

    /// <summary>Stores the name of the job.</summary>
    private string _jobName;

    /// <summary>Stores the identifier of the job in its queue.</summary>
    private int _jobIdentifier;

    /// <summary>Stores the user who submitted the job.</summary>
    private string _submitter;

    /// <summary>Stores the priority of the job.</summary>
    private PrintJobPriority _priority;

    /// <summary>Stores the position of the job in its queue.</summary>
    private int _positionInPrintQueue;

    /// <summary>Stores the first minute of the day the job may print.</summary>
    private int _startTimeOfDay;

    /// <summary>Stores the last minute of the day the job may print.</summary>
    private int _untilTimeOfDay;

    /// <summary>Stores the number of pages of the job.</summary>
    private int _numberOfPages;

    /// <summary>Stores the number of pages already printed.</summary>
    private int _numberOfPagesPrinted;

    /// <summary>Stores the size of the job in bytes.</summary>
    private int _jobSize;

    /// <summary>Stores the time the job was submitted.</summary>
    private DateTime _timeJobSubmitted;

    /// <summary>Stores the milliseconds since the job started to print.</summary>
    private int _timeSinceStartedPrinting;

    /// <summary>Stores the status of the job.</summary>
    private PrintJobStatus _jobStatus;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemJobInfo"/> class for a new job the caller writes through <see cref="JobStream"/>.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <param name="printTicket">The print ticket of the job.</param>
    /// <exception cref="PrintJobException">The queue is null, or the job cannot be started.</exception>
    internal PrintSystemJobInfo(PrintQueue printQueue, string jobName, PrintTicket printTicket)
        : this(printQueue, jobName)
    {
        try
        {
            _printStream = new(printQueue, _jobName, false, printTicket);
            LoadNumber(PrintJobValueNames.JobIdentifier, _printStream.JobIdentifier);
            Populate();
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), CreateFailure, failure);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="PrintSystemJobInfo"/> class for a new job that prints an XPS document file.</summary>
    /// <param name="printQueue">The queue the job is added to.</param>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="fastCopy">True to copy the file to the printer as it is, which needs a queue that takes XPS documents.</param>
    /// <param name="printTicket">The print ticket of the job.</param>
    /// <exception cref="PrintJobException">The queue is null, the file cannot be read, or the job cannot be started.</exception>
    internal PrintSystemJobInfo(PrintQueue printQueue, string jobName, string documentPath, bool fastCopy, PrintTicket printTicket)
        : this(printQueue, jobName)
    {
        try
        {
            if (fastCopy)
            {
                CopyDocumentFile(documentPath, printTicket);
                Populate();
                return;
            }

            PrintDocumentFile(documentPath, printTicket);
            PopulateIfQueued();
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), CreateFailure, failure);
        }
        catch (SystemException failure) when (failure is not PrintSystemException)
        {
            throw new PrintJobException(CreateFailure, failure);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="PrintSystemJobInfo"/> class for a job that is in a queue.</summary>
    /// <param name="printQueue">The queue the job is in.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <exception cref="PrintJobException">The queue is null, or it has no such job.</exception>
    internal PrintSystemJobInfo(PrintQueue printQueue, int jobIdentifier)
        : this(printQueue, null)
    {
        try
        {
            LoadNumber(PrintJobValueNames.JobIdentifier, jobIdentifier);
            Populate();
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), CreateFailure, failure);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="PrintSystemJobInfo"/> class with its properties and its name.</summary>
    /// <param name="printQueue">The queue the job is in.</param>
    /// <param name="jobName">The name of the job; null for the default name.</param>
    /// <exception cref="PrintJobException">The queue is null.</exception>
    private PrintSystemJobInfo(PrintQueue printQueue, string jobName)
    {
        _hostingPrintQueue = printQueue ?? throw new PrintJobException(CreateFailure, new ArgumentNullException(nameof(printQueue)));
        AddProperties();
        PropertiesCollection.GetProperty(nameof(Name)).Load(jobName ?? DefaultJobName);
    }

    /// <summary>Gets the queue the job is in.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public PrintQueue HostingPrintQueue
    {
        get
        {
            VerifyAccess();
            return _hostingPrintQueue;
        }
    }

    /// <summary>Gets the print server of the queue the job is in.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public PrintServer HostingPrintServer
    {
        get
        {
            VerifyAccess();
            return _hostingPrintQueue.HostingPrintServer;
        }
    }

    /// <summary>Gets a value indicating whether an error state of an earlier job blocks the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsBlocked => HasStatus(PrintJobStatus.Blocked);

    /// <summary>Gets a value indicating whether the job has finished printing, with or without errors.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsCompleted => HasStatus(PrintJobStatus.Completed);

    /// <summary>Gets a value indicating whether the job was removed from the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsDeleted => HasStatus(PrintJobStatus.Deleted);

    /// <summary>Gets a value indicating whether the job is being removed from the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsDeleting => HasStatus(PrintJobStatus.Deleting);

    /// <summary>Gets a value indicating whether the job is in an error state.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsInError => HasStatus(PrintJobStatus.Error);

    /// <summary>Gets a value indicating whether the printer is offline.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsOffline => HasStatus(PrintJobStatus.Offline);

    /// <summary>Gets a value indicating whether the printer is out of the paper the job needs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsPaperOut => HasStatus(PrintJobStatus.PaperOut);

    /// <summary>Gets a value indicating whether the job is paused.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsPaused => HasStatus(PrintJobStatus.Paused);

    /// <summary>Gets a value indicating whether the job has printed.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsPrinted => HasStatus(PrintJobStatus.Printed);

    /// <summary>Gets a value indicating whether the job is printing.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsPrinting => HasStatus(PrintJobStatus.Printing);

    /// <summary>Gets a value indicating whether the job was blocked and has restarted.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsRestarted => HasStatus(PrintJobStatus.Restarted);

    /// <summary>Gets a value indicating whether the job stays in the queue after it has printed.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsRetained => HasStatus(PrintJobStatus.Retained);

    /// <summary>Gets a value indicating whether the job is being spooled.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsSpooling => HasStatus(PrintJobStatus.Spooling);

    /// <summary>Gets a value indicating whether the printer needs the user to correct an error.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public bool IsUserInterventionRequired => HasStatus(PrintJobStatus.UserIntervention);

    /// <summary>Gets the identifier of the job in its queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int JobIdentifier
    {
        get
        {
            VerifyAccess();
            return _jobIdentifier;
        }
    }

    /// <summary>Gets or sets the name of the job. A new name stays in this object; the print system keeps the name the job was started with.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public string JobName
    {
        get
        {
            VerifyAccess();
            return _jobName;
        }

        set
        {
            VerifyAccess();
            _jobName = value;
        }
    }

    /// <summary>Gets the size of the job in bytes.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int JobSize
    {
        get
        {
            VerifyAccess();
            return _jobSize;
        }
    }

    /// <summary>Gets the status of the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public PrintJobStatus JobStatus
    {
        get
        {
            VerifyAccess();
            return _jobStatus;
        }
    }

    /// <summary>Gets the stream the document of the job is written to; null for a job that was looked up in its queue or copied from a file.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public Stream JobStream
    {
        get
        {
            VerifyAccess();
            return _printStream;
        }
    }

    /// <summary>Gets the number of pages of the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int NumberOfPages
    {
        get
        {
            VerifyAccess();
            return _numberOfPages;
        }
    }

    /// <summary>Gets the number of pages that have printed.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int NumberOfPagesPrinted
    {
        get
        {
            VerifyAccess();
            return _numberOfPagesPrinted;
        }
    }

    /// <summary>Gets the position of the job in its queue, starting at one.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int PositionInPrintQueue
    {
        get
        {
            VerifyAccess();
            return _positionInPrintQueue;
        }
    }

    /// <summary>Gets the priority of the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public PrintJobPriority Priority
    {
        get
        {
            VerifyAccess();
            return _priority;
        }
    }

    /// <summary>Gets the first minute of the day, in coordinated universal time, at which the job may print.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int StartTimeOfDay
    {
        get
        {
            VerifyAccess();
            return _startTimeOfDay;
        }
    }

    /// <summary>Gets the name of the user who submitted the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public string Submitter
    {
        get
        {
            VerifyAccess();
            return _submitter;
        }
    }

    /// <summary>Gets the time the job was submitted, in coordinated universal time.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public DateTime TimeJobSubmitted
    {
        get
        {
            VerifyAccess();
            return _timeJobSubmitted;
        }
    }

    /// <summary>Gets the milliseconds since the job started to print.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int TimeSinceStartedPrinting
    {
        get
        {
            VerifyAccess();
            return _timeSinceStartedPrinting;
        }
    }

    /// <summary>Gets the last minute of the day, in coordinated universal time, at which the job may print.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    public int UntilTimeOfDay
    {
        get
        {
            VerifyAccess();
            return _untilTimeOfDay;
        }
    }

    /// <summary>Gets the information of a job in a queue.</summary>
    /// <param name="printQueue">The queue.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The job.</returns>
    /// <exception cref="PrintJobException">The queue is null, or it has no such job.</exception>
    public static PrintSystemJobInfo Get(PrintQueue printQueue, int jobIdentifier) => new(printQueue, jobIdentifier);

    /// <summary>Removes the job from its queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="PrintJobException">The job is already removed, or the print system refused.</exception>
    public void Cancel() => Control(PrintJobCommand.Cancel);

    /// <summary>Not supported; a print job has no properties to write.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="NotSupportedException">Always.</exception>
    public override void Commit()
    {
        VerifyAccess();
        throw new NotSupportedException();
    }

    /// <summary>Holds the job back.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="PrintJobException">The job is removed, or the print system refused.</exception>
    public void Pause() => Control(PrintJobCommand.Pause);

    /// <summary>Reads the values of the job from the print system again. A job that left its queue is marked as deleted.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="PrintJobException">The values cannot be read.</exception>
    public override void Refresh()
    {
        VerifyAccess();
        try
        {
            Populate();
        }
        catch (Win32Exception failure) when (failure.NativeErrorCode == PrintSpoolerError.InvalidParameter)
        {
            LoadStatus(PrintJobStatus.Deleted);
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), "PrintSystemException.PrintSystemJobInfo.Refresh", failure);
        }
    }

    /// <summary>Prints the job again from its start.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="PrintJobException">The job is removed, or the print system refused.</exception>
    public void Restart() => Control(PrintJobCommand.Restart);

    /// <summary>Lets a paused job print.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    /// <exception cref="PrintJobException">The job is removed, or the print system refused.</exception>
    public void Resume() => Control(PrintJobCommand.Resume);

    /// <summary>Gets the names of the properties of a print job.</summary>
    /// <returns>The names of the values the print system keeps for a job.</returns>
    internal static string[] GetAllPropertiesFilter() => [.. SpoolerNames];

    /// <inheritdoc/>
    protected override void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            if (disposing)
            {
                _printStream?.Dispose();
                _printStream = null;
            }
        }
        finally
        {
            try
            {
                base.InternalDispose(disposing);
            }
            finally
            {
                IsDisposed = true;
            }
        }
    }

    /// <summary>Copies a file to the stream of a print job.</summary>
    /// <param name="documentPath">The path of the file.</param>
    /// <param name="printStream">The stream of the job.</param>
    private static void CopyFileToPrinter(string documentPath, PrintQueueStream printStream)
    {
        using var file = new FileStream(documentPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var buffer = new byte[CopyBufferSize];
        int read;
        while ((read = file.Read(buffer, 0, buffer.Length)) > 0)
        {
            printStream.Write(buffer, 0, read);
        }
    }

    /// <summary>Prints an XPS document file page by page, which lets the queue report progress and convert the pages for its printer.</summary>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="printTicket">The print ticket of the job; may be null.</param>
    private partial void PrintDocumentFile(string documentPath, PrintTicket printTicket);

    /// <summary>Copies an XPS document file to the printer as it is, as a new job.</summary>
    /// <param name="documentPath">The path of the XPS document.</param>
    /// <param name="printTicket">The print ticket of the job; may be null.</param>
    /// <exception cref="NotSupportedException">The queue does not take XPS documents.</exception>
    private void CopyDocumentFile(string documentPath, PrintTicket printTicket)
    {
        if (!_hostingPrintQueue.TakesXpsDocuments)
        {
            throw new NotSupportedException();
        }

        using var stream = new PrintQueueStream(_hostingPrintQueue, _jobName, false, printTicket, true);
        CopyFileToPrinter(documentPath, stream);
        LoadNumber(PrintJobValueNames.JobIdentifier, stream.JobIdentifier);
        stream.Close();
    }

    /// <summary>Reads the values of the job from the print system, unless the job already left its queue because it finished printing.</summary>
    /// <exception cref="Win32Exception">The print system refused for another reason than a missing job.</exception>
    private void PopulateIfQueued()
    {
        try
        {
            Populate();
        }
        catch (Win32Exception failure) when (failure.NativeErrorCode == PrintSpoolerError.InvalidParameter)
        {
            // As in WPF a job that is already gone keeps the values it has.
        }
    }

    /// <summary>Adds the properties of the job to the property collection, each linked to the field that holds its value.</summary>
    private void AddProperties()
    {
        var properties = PropertiesCollection;
        properties.GetProperty(nameof(Name)).ValueChanged = value =>
        {
            Name = (string)value;
            _jobName = (string)value;
        };
        properties.Add(new PrintInt32Property(PrintJobValueNames.JobIdentifier) { ValueChanged = value => _jobIdentifier = (int)value });
        properties.Add(new PrintStringProperty(PrintJobValueNames.Submitter) { ValueChanged = value => _submitter = (string)value });
        properties.Add(new PrintJobPriorityProperty(PrintJobValueNames.Priority) { ValueChanged = value => _priority = (PrintJobPriority)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.PositionInQueue) { ValueChanged = value => _positionInPrintQueue = (int)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.StartTimeOfDay) { ValueChanged = value => _startTimeOfDay = (int)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.UntilTimeOfDay) { ValueChanged = value => _untilTimeOfDay = (int)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.NumberOfPages) { ValueChanged = value => _numberOfPages = (int)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.NumberOfPagesPrinted) { ValueChanged = value => _numberOfPagesPrinted = (int)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.JobSize) { ValueChanged = value => _jobSize = (int)value });
        properties.Add(new PrintDateTimeProperty(PrintJobValueNames.TimeJobSubmitted) { ValueChanged = value => _timeJobSubmitted = (DateTime)value });
        properties.Add(new PrintInt32Property(PrintJobValueNames.TimeSinceStartedPrinting) { ValueChanged = value => _timeSinceStartedPrinting = (int)value });
        properties.Add(new PrintJobStatusProperty(PrintJobValueNames.JobStatus) { ValueChanged = value => _jobStatus = (PrintJobStatus)value });
        var queue = new PrintQueueProperty(nameof(HostingPrintQueue));
        queue.Load(_hostingPrintQueue);
        properties.Add(queue);
        var server = new PrintServerProperty(nameof(HostingPrintServer));
        server.Load(_hostingPrintQueue.HostingPrintServer);
        properties.Add(server);
    }

    /// <summary>Reads the values of the job from the print system.</summary>
    /// <exception cref="Win32Exception">The print system refused; the queue has no such job when the code is an invalid parameter.</exception>
    private void Populate()
    {
        var queue = _hostingPrintQueue.Queue;
        queue.Refresh();
        foreach (var name in SpoolerNames)
        {
            var property = PropertiesCollection.GetProperty(name);
            var value = queue.GetJobValue(_jobIdentifier, name);
            if (value is null && property is not PrintStringProperty)
            {
                property.MarkSupplied();
                continue;
            }

            property.Load(value);
        }
    }

    /// <summary>Stores a number the print system supplies in a property.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The number.</param>
    private void LoadNumber(string name, int value) => PropertiesCollection.GetProperty(name).Load(value);

    /// <summary>Stores the status of the job as the print system reports it.</summary>
    /// <param name="status">The status.</param>
    private void LoadStatus(PrintJobStatus status) => PropertiesCollection.GetProperty(PrintJobValueNames.JobStatus).Load(status);

    /// <summary>Tells whether the job has a status flag.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the status has the flag.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    private bool HasStatus(PrintJobStatus flag)
    {
        VerifyAccess();
        return (_jobStatus & flag) != 0;
    }

    /// <summary>Sends a command for the job to the print system and updates the status as WPF does, without reading it again.</summary>
    /// <param name="command">What to do.</param>
    /// <exception cref="PrintJobException">The job is removed, or the print system refused.</exception>
    private void Control(PrintJobCommand command)
    {
        VerifyAccess();
        if ((_jobStatus & PrintJobStatus.Deleted) != 0)
        {
            throw new PrintJobException("PrintSystemException.PrintSystemJobInfo.Deleted");
        }

        try
        {
            _hostingPrintQueue.Queue.ControlJob(_jobIdentifier, command);
        }
        catch (Win32Exception failure)
        {
            throw new PrintJobException(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), GenericFailure, failure);
        }

        LoadStatus(command switch
        {
            PrintJobCommand.Pause => _jobStatus | PrintJobStatus.Paused,
            PrintJobCommand.Resume => _jobStatus & ~PrintJobStatus.Paused,
            PrintJobCommand.Cancel => PrintJobStatus.Deleted,
            _ => _jobStatus | PrintJobStatus.Restarted,
        });
    }

    /// <summary>Fails when the calling thread is not the thread that created the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the job.</exception>
    private void VerifyAccess() => _access.VerifyAccess();
}
