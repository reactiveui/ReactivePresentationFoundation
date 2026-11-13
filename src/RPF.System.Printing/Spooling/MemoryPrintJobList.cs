// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Xps.Packaging;

namespace System.Printing.Spooling;

/// <summary>The print jobs of a queue of a <see cref="MemoryPrintSpooler"/>. Nothing prints them: a finished job waits in the queue until it is canceled or the queue is purged.</summary>
internal sealed class MemoryPrintJobList
{
    /// <summary>The spooler whose lock guards the jobs.</summary>
    private readonly MemoryPrintSpooler _spooler;

    /// <summary>The jobs, in the order they were started.</summary>
    private readonly List<MemoryPrintJob> _jobs = [];

    /// <summary>Stores the identifier of the last job.</summary>
    private int _lastIdentifier;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintJobList"/> class.</summary>
    /// <param name="spooler">The spooler whose lock guards the jobs.</param>
    internal MemoryPrintJobList(MemoryPrintSpooler spooler) => _spooler = spooler;

    /// <summary>Gets the number of jobs. The caller holds the lock of the spooler.</summary>
    internal int Count => _jobs.Count;

    /// <summary>Starts a job.</summary>
    /// <param name="name">The name of the job.</param>
    /// <param name="ticket">The print ticket of the job.</param>
    /// <param name="priority">The priority of the job.</param>
    /// <returns>The writer of the job.</returns>
    internal MemoryPrintJobWriter Start(string name, PrintTicket? ticket, PrintJobPriority priority) =>
        _spooler.Locked(
            (List: this, Name: name, Ticket: ticket, Priority: priority),
            static state =>
            {
                var list = state.List;
                list._lastIdentifier++;
                var job = new MemoryPrintJob(list._lastIdentifier, state.Name, state.Ticket, state.Priority, list._spooler.Clock.GetUtcNow().UtcDateTime);
                state.List._jobs.Add(job);
                return new MemoryPrintJobWriter(state.List, job);
            });

    /// <summary>Lists the identifiers of the jobs, in the order they were started.</summary>
    /// <returns>The identifiers.</returns>
    internal int[] GetIdentifiers() =>
        _spooler.Locked(
            _jobs,
            static jobs =>
            {
                var identifiers = new int[jobs.Count];
                for (var index = 0; index < identifiers.Length; index++)
                {
                    identifiers[index] = jobs[index].Identifier;
                }

                return identifiers;
            });

    /// <summary>Reads a value of a job.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <param name="name">The name of the value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="Win32Exception">No job has this identifier, or a job has no such value.</exception>
    internal object? GetValue(int identifier, string name) =>
        _spooler.Locked((List: this, Identifier: identifier, Name: name), static state => state.List.Read(state.Identifier, state.Name));

    /// <summary>Copies the document a job holds.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <returns>The bytes the writer handed over to the queue.</returns>
    /// <exception cref="Win32Exception">No job has this identifier.</exception>
    internal byte[] GetDocument(int identifier) =>
        _spooler.Locked(
            (List: this, Identifier: identifier),
            static state =>
            {
                var job = state.List.Find(state.Identifier);
                return job.Data.GetBuffer().AsSpan(0, job.CommittedBytes).ToArray();
            });

    /// <summary>Copies the print ticket a job was started with.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <returns>The print ticket; null when the job was started without one.</returns>
    /// <exception cref="Win32Exception">No job has this identifier.</exception>
    internal PrintTicket? GetTicket(int identifier) =>
        _spooler.Locked((List: this, Identifier: identifier), static state => state.List.Find(state.Identifier).Ticket?.Clone());

    /// <summary>Pauses, resumes, cancels or restarts a job.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <param name="command">What to do.</param>
    /// <exception cref="Win32Exception">No job has this identifier.</exception>
    internal void Control(int identifier, PrintJobCommand command) =>
        _ = _spooler.Locked(
            (List: this, Identifier: identifier, Command: command),
            static state =>
            {
                var job = state.List.Find(state.Identifier);
                if (state.Command == PrintJobCommand.Cancel)
                {
                    state.List.Drop(job);
                    return true;
                }

                job.Status = state.Command switch
                {
                    PrintJobCommand.Pause => job.Status | PrintJobStatus.Paused,
                    PrintJobCommand.Resume => job.Status & ~PrintJobStatus.Paused,
                    _ => job.Status | PrintJobStatus.Restarted,
                };
                return true;
            });

    /// <summary>Removes all jobs.</summary>
    internal void Purge() =>
        _ = _spooler.Locked(
            this,
            static list =>
            {
                while (list._jobs.Count > 0)
                {
                    list.Drop(list._jobs[^1]);
                }

                return true;
            });

    /// <summary>Counts more bytes of a job as ready to print.</summary>
    /// <param name="job">The job.</param>
    /// <param name="count">The number of bytes.</param>
    /// <exception cref="Win32Exception">The job was canceled.</exception>
    internal void Commit(MemoryPrintJob job, int count) =>
        _ = _spooler.Locked(
            (Job: job, Count: count),
            static state =>
            {
                if (state.Job.IsRemoved)
                {
                    throw new Win32Exception(PrintSpoolerError.PrintCancelled);
                }

                state.Job.CommittedBytes += state.Count;
                return true;
            });

    /// <summary>Counts the finished pages of a job.</summary>
    /// <param name="job">The job.</param>
    /// <param name="action">The kind of part of the document that was written.</param>
    /// <param name="count">The number of parts of that kind.</param>
    internal void ReportProgress(MemoryPrintJob job, PackagingAction action, int count) =>
        _ = _spooler.Locked(
            (Job: job, Action: action, Count: count),
            static state =>
            {
                state.Job.Pages += state.Action == PackagingAction.FixedPageCompleted ? state.Count : 0;
                return true;
            });

    /// <summary>Marks a job as completely spooled.</summary>
    /// <param name="job">The job.</param>
    internal void End(MemoryPrintJob job) =>
        _ = _spooler.Locked(
            job,
            static job =>
            {
                job.Status &= ~PrintJobStatus.Spooling;
                return true;
            });

    /// <summary>Removes a job its writer gave up.</summary>
    /// <param name="job">The job.</param>
    internal void Remove(MemoryPrintJob job) =>
        _ = _spooler.Locked(
            (List: this, Job: job),
            static state =>
            {
                state.List.Drop(state.Job);
                return true;
            });

    /// <summary>Removes a job from the list. The caller holds the lock of the spooler.</summary>
    /// <param name="job">The job.</param>
    private void Drop(MemoryPrintJob job)
    {
        job.IsRemoved = true;
        job.Status = PrintJobStatus.Deleted;
        _ = _jobs.Remove(job);
    }

    /// <summary>Finds a job. The caller holds the lock of the spooler.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <returns>The job.</returns>
    /// <exception cref="Win32Exception">No job has this identifier.</exception>
    private MemoryPrintJob Find(int identifier)
    {
        foreach (var job in _jobs)
        {
            if (job.Identifier == identifier)
            {
                return job;
            }
        }

        throw new Win32Exception(PrintSpoolerError.InvalidParameter);
    }

    /// <summary>Reads a value of a job. The caller holds the lock of the spooler.</summary>
    /// <param name="identifier">The identifier of the job.</param>
    /// <param name="name">The name of the value.</param>
    /// <returns>The value.</returns>
    private object? Read(int identifier, string name)
    {
        var job = Find(identifier);
        return name switch
        {
            PrintJobValueNames.Name => job.Name,
            PrintJobValueNames.JobIdentifier => job.Identifier,
            PrintJobValueNames.Submitter => job.Submitter,
            PrintJobValueNames.Priority => job.Priority,
            PrintJobValueNames.PositionInQueue => _jobs.IndexOf(job) + 1,
            PrintJobValueNames.NumberOfPages => job.Pages,
            PrintJobValueNames.JobSize => job.CommittedBytes,
            PrintJobValueNames.TimeJobSubmitted => job.Submitted,
            PrintJobValueNames.JobStatus => job.Status,
            PrintJobValueNames.StartTimeOfDay or PrintJobValueNames.UntilTimeOfDay or PrintJobValueNames.NumberOfPagesPrinted or PrintJobValueNames.TimeSinceStartedPrinting => 0,
            _ => throw new Win32Exception(PrintSpoolerError.InvalidParameter),
        };
    }
}
