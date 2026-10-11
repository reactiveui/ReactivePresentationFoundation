// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
namespace System.Printing;

/// <content>The status and the attributes of a print queue, one property per flag.</content>
public partial class PrintQueue
{
    /// <summary>Gets a value indicating whether the printer has an unspecified paper problem.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool HasPaperProblem => HasStatus(PrintQueueStatus.PaperProblem);

    /// <summary>Gets a value indicating whether the printer has toner.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool HasToner => !HasStatus(PrintQueueStatus.NoToner);

    /// <summary>Gets a value indicating whether the queue talks to the printer in both directions.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsBidiEnabled => HasAttributes(PrintQueueAttributes.EnableBidi);

    /// <summary>Gets a value indicating whether the printer is busy.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsBusy => HasStatus(PrintQueueStatus.Busy);

    /// <summary>Gets a value indicating whether the queue holds its jobs when the document and the printer settings do not match.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsDevQueryEnabled => HasAttributes(PrintQueueAttributes.EnableDevQuery);

    /// <summary>Gets a value indicating whether the queue sends jobs straight to the printer without spooling them.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsDirect => HasAttributes(PrintQueueAttributes.Direct);

    /// <summary>Gets a value indicating whether a door of the printer is open.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsDoorOpened => HasStatus(PrintQueueStatus.DoorOpen);

    /// <summary>Gets a value indicating whether the queue is hidden from the user.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsHidden => HasAttributes(PrintQueueAttributes.Hidden);

    /// <summary>Gets a value indicating whether the printer is in an error state.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsInError => HasStatus(PrintQueueStatus.Error);

    /// <summary>Gets a value indicating whether the printer is initializing.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsInitializing => HasStatus(PrintQueueStatus.Initializing);

    /// <summary>Gets a value indicating whether the printer exchanges data with the print server.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsIOActive => HasStatus(PrintQueueStatus.IOActive);

    /// <summary>Gets a value indicating whether the printer waits for paper to be fed by hand.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsManualFeedRequired => HasStatus(PrintQueueStatus.ManualFeed);

    /// <summary>Gets a value indicating whether status information is not available.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsNotAvailable => HasStatus(PrintQueueStatus.NotAvailable);

    /// <summary>Gets a value indicating whether the printer is offline.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsOffline => HasStatus(PrintQueueStatus.Offline);

    /// <summary>Gets a value indicating whether the printer is out of memory.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsOutOfMemory => HasStatus(PrintQueueStatus.OutOfMemory);

    /// <summary>Gets a value indicating whether the printer is out of the paper the job needs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsOutOfPaper => HasStatus(PrintQueueStatus.PaperOut);

    /// <summary>Gets a value indicating whether the output bin of the printer is full.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsOutputBinFull => HasStatus(PrintQueueStatus.OutputBinFull);

    /// <summary>Gets a value indicating whether paper is jammed in the printer.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsPaperJammed => HasStatus(PrintQueueStatus.PaperJam);

    /// <summary>Gets a value indicating whether the queue is paused.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsPaused => HasStatus(PrintQueueStatus.Paused);

    /// <summary>Gets a value indicating whether the queue is being removed.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsPendingDeletion => HasStatus(PrintQueueStatus.PendingDeletion);

    /// <summary>Gets a value indicating whether the printer is in power save mode.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsPowerSaveOn => HasStatus(PrintQueueStatus.PowerSave);

    /// <summary>Gets a value indicating whether the printer is printing.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsPrinting => HasStatus(PrintQueueStatus.Printing);

    /// <summary>Gets a value indicating whether the printer is processing a job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsProcessing => HasStatus(PrintQueueStatus.Processing);

    /// <summary>Gets a value indicating whether the queue is published in a directory service.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsPublished => HasAttributes(PrintQueueAttributes.Published);

    /// <summary>Gets a value indicating whether the queue holds more than one job at a time.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsQueued => HasAttributes(PrintQueueAttributes.Queued);

    /// <summary>Gets a value indicating whether the queue only takes jobs in the raw data type.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsRawOnlyEnabled => HasAttributes(PrintQueueAttributes.RawOnly);

    /// <summary>Gets a value indicating whether the printer is in an error state the server cannot name.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsServerUnknown => HasStatus(PrintQueueStatus.ServerUnknown);

    /// <summary>Gets a value indicating whether the queue is shared with other users.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool IsShared => HasAttributes(PrintQueueAttributes.Shared);

    /// <summary>Gets a value indicating whether the printer is low on toner.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsTonerLow => HasStatus(PrintQueueStatus.TonerLow);

    /// <summary>Gets a value indicating whether the printer waits for a job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsWaiting => HasStatus(PrintQueueStatus.Waiting);

    /// <summary>Gets a value indicating whether the printer is warming up.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool IsWarmingUp => HasStatus(PrintQueueStatus.WarmingUp);

    /// <summary>Gets a value indicating whether the queue keeps jobs after it has printed them.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool KeepPrintedJobs => HasAttributes(PrintQueueAttributes.KeepPrintedJobs);

    /// <summary>Gets a value indicating whether the printer needs the user to correct an error.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool NeedUserIntervention => HasStatus(PrintQueueStatus.UserIntervention);

    /// <summary>Gets a value indicating whether the printer cannot print the current page.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The status cannot be read.</exception>
    public bool PagePunt => HasStatus(PrintQueueStatus.PagePunt);

    /// <summary>Gets a value indicating whether the queue prints fully spooled jobs before jobs that are still spooling.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The attributes cannot be read.</exception>
    public bool ScheduleCompletedJobsFirst => HasAttributes(PrintQueueAttributes.ScheduleCompletedJobsFirst);

    /// <summary>Tells whether the queue has a status flag, reading the status first when the print system has not supplied it.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the status has the flag.</returns>
    private bool HasStatus(PrintQueueStatus flag) => (QueueStatus & flag) != 0;

    /// <summary>Tells whether the queue has an attribute, reading the attributes first when the print system has not supplied them.</summary>
    /// <param name="flag">The attribute.</param>
    /// <returns>True when the queue has the attribute.</returns>
    private bool HasAttributes(PrintQueueAttributes flag) => (QueueAttributes & flag) != 0;
}
