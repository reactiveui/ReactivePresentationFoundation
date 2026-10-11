// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Prepares watches and samples identities without retaining GTK objects on workers.</summary>
internal sealed class GtkFolderWatchScheduler : IDisposable
{
    /// <summary>Protects queued work and managed completions.</summary>
    private readonly Lock _gate = new();

    /// <summary>Current work, coalesced by path.</summary>
    private readonly Dictionary<string, Work> _active = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Completed operations awaiting owner-thread delivery.</summary>
    private readonly Queue<Completion> _completed = [];

    /// <summary>The identity operation, which can block.</summary>
    private readonly GtkFolderIdentityReader _identityReader;

    /// <summary>The first unexpected detached cleanup failure.</summary>
    private readonly CleanupFailures _cleanupErrors = new();

    /// <summary>Whether the owning tree has closed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderWatchScheduler"/> class.</summary>
    /// <param name="identityReader">An optional identity operation.</param>
    internal GtkFolderWatchScheduler(GtkFolderIdentityReader? identityReader = null) =>
        _identityReader = identityReader ?? GtkFolderIdentity.Get;

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            foreach (var work in _active.Values)
            {
                _ = work.Ticket?.Cancel();
                Retire(work);
            }

            _active.Clear();
            foreach (var completion in _completed)
            {
                CaptureDiscarded(completion.Result);
            }

            _completed.Clear();
        }

        _cleanupErrors.Close();
    }

    /// <summary>Queues one pre-identity, watch, post-identity operation per path.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <param name="monitor">The current monitor.</param>
    /// <param name="periodic">Whether the work is periodic maintenance.</param>
    internal void Request(string folder, GtkFolderRootMonitor monitor, bool periodic = false) =>
        _ = RequestCore(folder, monitor, periodic);

    /// <summary>Requests foreground preparation, keeping a running periodic setup when its watch is unconfirmed.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <param name="monitor">The current monitor.</param>
    /// <returns>Whether foreground work must wait for the running periodic setup.</returns>
    internal bool RequestForeground(string folder, GtkFolderRootMonitor monitor) => RequestCore(folder, monitor, periodic: false);

    /// <summary>Gets whether a path has pending setup or an undelivered completion.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <returns>Whether setup is pending.</returns>
    internal bool IsPending(string folder)
    {
        lock (_gate)
        {
            return _active.ContainsKey(folder);
        }
    }

    /// <summary>Forgets queued and running work without waiting for blocking operations.</summary>
    /// <param name="folder">The retired subtree.</param>
    internal void ForgetTree(string folder)
    {
        lock (_gate)
        {
            var prefix = Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar;
            List<string> removed = [];
            foreach (var entry in _active)
            {
                if (string.Equals(entry.Key, folder, StringComparison.Ordinal) || entry.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    _ = entry.Value.Ticket?.Cancel();
                    Retire(entry.Value);
                    removed.Add(entry.Key);
                }
            }

            foreach (var path in removed)
            {
                _ = _active.Remove(path);
            }

            DiscardRetiredCompletions();
        }
    }

    /// <summary>Takes one current completion without calling owner code under a worker gate.</summary>
    /// <param name="result">The managed completion, when present.</param>
    /// <returns>Whether a current completion was taken.</returns>
    internal bool TryTake([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Result? result)
    {
        lock (_gate)
        {
            while (!_closed && _completed.TryDequeue(out var completion))
            {
                var work = completion.Work;
                if (!_active.TryGetValue(work.Folder, out var active) || !ReferenceEquals(active, work))
                {
                    CaptureDiscarded(completion.Result);
                    continue;
                }

                _ = _active.Remove(work.Folder);
                if (work.Monitor.IsCurrent(work.Folder, work.Generation))
                {
                    result = completion.Result.Periodic == work.Periodic
                        ? completion.Result
                        : completion.Result with { Periodic = work.Periodic };
                    return true;
                }

                CaptureDiscarded(completion.Result);
            }
        }

        result = null;
        return false;
    }

    /// <summary>Propagates unexpected detached watcher cleanup failures to the owner.</summary>
    internal void ThrowIfFailed() => _cleanupErrors.ThrowIfFailed();

    /// <summary>Releases detached resources without retaining the scheduler.</summary>
    /// <param name="cleanup">The detached watcher scope.</param>
    /// <param name="errors">The managed error receiver.</param>
    private static void Cleanup(IDisposable cleanup, CleanupFailures errors)
    {
        try
        {
            cleanup.Dispose();
        }
        catch (Exception exception)
        {
            errors.Capture(exception);
        }
    }

    /// <summary>Traces a discarded failure without blocking an owner or scheduler gate.</summary>
    /// <param name="exception">The discarded operation failure.</param>
    private static void QueueTrace(Exception exception) =>
        _ = GtkFolderMaintenanceExecutor.Enqueue(() => Trace.TraceError("Retired GTK folder watch operation failed: {0}", exception));

    /// <summary>Queues or promotes a watch bracket under the scheduler gate.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <param name="monitor">The current monitor.</param>
    /// <param name="periodic">Whether the work is periodic.</param>
    /// <returns>Whether foreground work must wait for the running periodic setup.</returns>
    private bool RequestCore(string folder, GtkFolderRootMonitor monitor, bool periodic)
    {
        lock (_gate)
        {
            if (_closed)
            {
                return false;
            }

            GtkFolderRootMonitor.Generation? generation;
            if (_active.TryGetValue(folder, out var existing))
            {
                if (periodic || !existing.Periodic)
                {
                    return false;
                }

                if (existing.Completed)
                {
                    existing.Periodic = false;
                    return false;
                }

                if (existing.Ticket?.Cancel() == true)
                {
                    existing.Periodic = false;
                    existing.Ticket = GtkFolderWatchExecutor.Enqueue(() => Read(existing));
                    return false;
                }

                generation = monitor.TrySupersedeConfirmedWatch(folder, existing.Generation);
                if (generation is null)
                {
                    return true;
                }
            }
            else
            {
                generation = monitor.GetGeneration(folder);
                if (generation is null)
                {
                    return false;
                }
            }

            var work = new Work(folder, monitor, generation, periodic);
            _active[folder] = work;
            work.Ticket = GtkFolderWatchExecutor.Enqueue(() => Read(work), periodic);
            return false;
        }
    }

    /// <summary>Captures unexpected errors whose completions will no longer be delivered.</summary>
    /// <param name="result">The discarded completion.</param>
    private void CaptureDiscarded(Result result)
    {
        if (result.Error is null)
        {
            return;
        }

        _cleanupErrors.Capture(result.Error.SourceException);
    }

    /// <summary>Removes retired completions and preserves their unexpected failures under the gate.</summary>
    private void DiscardRetiredCompletions()
    {
        var count = _completed.Count;
        while (count > 0 && _completed.TryDequeue(out var completion))
        {
            count--;
            if (_active.TryGetValue(completion.Work.Folder, out var active) && ReferenceEquals(active, completion.Work))
            {
                _completed.Enqueue(completion);
                continue;
            }

            CaptureDiscarded(completion.Result);
        }
    }

    /// <summary>Invalidates cancelled work under the monitor gate before returning to the caller.</summary>
    /// <param name="work">The cancelled operation.</param>
    private void Retire(Work work)
    {
        var cleanup = work.Monitor.RetireGeneration(work.Folder, work.Generation);
        var errors = _cleanupErrors;
        _ = GtkFolderMaintenanceExecutor.Enqueue(() => Cleanup(cleanup, errors));
    }

    /// <summary>Runs the complete bracket on the independent bounded worker lane.</summary>
    /// <param name="work">The captured path lifetime.</param>
    private void Read(Work work)
    {
        if (!work.Monitor.IsCurrent(work.Folder, work.Generation))
        {
            DropRetired(work);
            return;
        }

        Result result;
        try
        {
            var beforeStatus = _identityReader(work.Folder, out var beforeIdentity);
            if (!work.Monitor.IsCurrent(work.Folder, work.Generation))
            {
                DropRetired(work);
                return;
            }

            var watched = work.Monitor.Watch(work.Folder, work.Generation);
            if (!work.Monitor.IsCurrent(work.Folder, work.Generation))
            {
                DropRetired(work);
                return;
            }

            var afterStatus = _identityReader(work.Folder, out var afterIdentity);
            result = new(work.Folder, watched, beforeStatus, beforeIdentity, afterStatus, afterIdentity, null)
            {
                Generation = work.Generation,
                Periodic = work.Periodic,
            };
        }
        catch (Exception exception)
        {
            result = new(work.Folder, false, default, default, default, default, ExceptionDispatchInfo.Capture(exception))
            {
                Generation = work.Generation,
                Periodic = work.Periodic,
            };
        }

        Publish(work, result);
    }

    /// <summary>Publishes a completion only for its exact live path generation.</summary>
    /// <param name="work">The completed operation.</param>
    /// <param name="result">The managed completion.</param>
    private void Publish(Work work, Result result)
    {
        lock (_gate)
        {
            if (!_closed && _active.TryGetValue(work.Folder, out var active) && ReferenceEquals(active, work) && work.Monitor.IsCurrent(work.Folder, work.Generation))
            {
                work.Completed = true;
                _completed.Enqueue(new(work, result));
            }
            else
            {
                if (_active.TryGetValue(work.Folder, out active) && ReferenceEquals(active, work))
                {
                    _ = _active.Remove(work.Folder);
                }

                if (result.Error is not null)
                {
                    QueueTrace(result.Error.SourceException);
                }
            }
        }
    }

    /// <summary>Drops stale work without removing a replacement operation for the same path.</summary>
    /// <param name="work">The retired operation.</param>
    private void DropRetired(Work work)
    {
        lock (_gate)
        {
            if (_active.TryGetValue(work.Folder, out var current) && ReferenceEquals(current, work))
            {
                _ = _active.Remove(work.Folder);
            }
        }
    }

    /// <summary>Tracks one queued operation and its immutable monitor generation.</summary>
    /// <param name="folder">The watched directory.</param>
    /// <param name="monitor">The monitor owning the generation.</param>
    /// <param name="generation">The captured path lifetime.</param>
    /// <param name="periodic">Whether the work is queued for periodic maintenance.</param>
    private sealed class Work(string folder, GtkFolderRootMonitor monitor, GtkFolderRootMonitor.Generation generation, bool periodic)
    {
        /// <summary>Gets the watched path.</summary>
        internal string Folder { get; } = folder;

        /// <summary>Gets the monitor owning this path lifetime.</summary>
        internal GtkFolderRootMonitor Monitor { get; } = monitor;

        /// <summary>Gets the captured path lifetime.</summary>
        internal GtkFolderRootMonitor.Generation Generation { get; } = generation;

        /// <summary>Gets or sets whether the queued work uses the periodic lane.</summary>
        internal bool Periodic { get; set; } = periodic;

        /// <summary>Gets or sets whether the result awaits owner-thread delivery.</summary>
        internal bool Completed { get; set; }

        /// <summary>Gets or sets the removable global worker ticket.</summary>
        internal GtkFolderWatchExecutor.Ticket? Ticket { get; set; }
    }

    /// <summary>Reports the first cleanup failure across owner closure without retaining the scheduler.</summary>
    private sealed class CleanupFailures
    {
        /// <summary>The first cleanup error.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Whether the owner has closed.</summary>
        private int _closed;

        /// <summary>Whether the first failure has been traced.</summary>
        private int _reported;

        /// <summary>Records the first failure and traces it after closure.</summary>
        /// <param name="exception">The cleanup failure.</param>
        internal void Capture(Exception exception)
        {
            if (Interlocked.CompareExchange(ref _failure, ExceptionDispatchInfo.Capture(exception), null) is not null || Volatile.Read(ref _closed) == 0)
            {
                return;
            }

            Report(exception);
        }

        /// <summary>Closes the receiver and reports an unobserved earlier error.</summary>
        internal void Close()
        {
            _ = Interlocked.Exchange(ref _closed, 1);
            var failure = Volatile.Read(ref _failure);
            if (failure is null)
            {
                return;
            }

            Report(failure.SourceException);
        }

        /// <summary>Rethrows a live owner's first failure.</summary>
        internal void ThrowIfFailed() => Volatile.Read(ref _failure)?.Throw();

        /// <summary>Reports the first failure at most once.</summary>
        /// <param name="exception">The cleanup failure.</param>
        private void Report(Exception exception)
        {
            if (Interlocked.Exchange(ref _reported, 1) != 0)
            {
                return;
            }

            QueueTrace(exception);
        }
    }

    /// <summary>The result of one complete identity bracket and watch attempt.</summary>
    /// <param name="Folder">The watched path.</param>
    /// <param name="Watched">Whether the watch was installed.</param>
    /// <param name="BeforeStatus">The initial identity status.</param>
    /// <param name="BeforeIdentity">The initial identity.</param>
    /// <param name="AfterStatus">The final identity status.</param>
    /// <param name="AfterIdentity">The final identity.</param>
    /// <param name="Error">An unexpected operation failure.</param>
    internal sealed record Result(
        string Folder,
        bool Watched,
        GtkFolderIdentity.Status BeforeStatus,
        GtkFolderIdentity BeforeIdentity,
        GtkFolderIdentity.Status AfterStatus,
        GtkFolderIdentity AfterIdentity,
        ExceptionDispatchInfo? Error)
    {
        /// <summary>Gets the exact watch generation sampled by the bracket.</summary>
        internal GtkFolderRootMonitor.Generation? Generation { get; init; }

        /// <summary>Gets whether the delivered result is still periodic maintenance.</summary>
        internal bool Periodic { get; init; }
    }

    /// <summary>Associates a completion with the exact queued operation.</summary>
    /// <param name="Work">The completed operation.</param>
    /// <param name="Result">Its managed result.</param>
    private sealed record Completion(Work Work, Result Result);
}

/// <summary>Reads the current identity of a directory.</summary>
/// <param name="folder">The directory path.</param>
/// <param name="identity">The identity, when available.</param>
/// <returns>The identity lookup status.</returns>
internal delegate GtkFolderIdentity.Status GtkFolderIdentityReader(string folder, out GtkFolderIdentity identity);
