// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Runs bounded folder snapshots without retaining GTK objects on worker threads.</summary>
internal sealed class GtkFolderSnapshotScheduler : IDisposable
{
    /// <summary>The maximum number of foreground filesystem calls in flight per scheduler.</summary>
    private const int MaximumActive = 2;

    /// <summary>Protects scheduling and version state.</summary>
    private readonly Lock _gate = new();

    /// <summary>Foreground directories awaiting an available slot.</summary>
    private readonly LinkedList<string> _pending = [];

    /// <summary>Periodic directories awaiting separate periodic slots.</summary>
    private readonly LinkedList<string> _periodicPending = [];

    /// <summary>Queued requests indexed by path for coalescing and promotion.</summary>
    private readonly Dictionary<string, Pending> _queued = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Work currently being enumerated or awaiting delivery.</summary>
    private readonly Dictionary<string, Work> _active = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Completed snapshots awaiting owner-thread delivery.</summary>
    private readonly Queue<Completion> _completed = new();

    /// <summary>The snapshot implementation.</summary>
    private readonly GtkFolderCancellableSnapshotReader _reader;

    /// <summary>Whether hidden entries are included.</summary>
    private bool _showHidden;

    /// <summary>Foreground requests running or awaiting delivery.</summary>
    private int _activeForeground;

    /// <summary>Periodic requests running or awaiting delivery.</summary>
    private int _activePeriodic;

    /// <summary>Whether the scheduler has been closed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderSnapshotScheduler"/> class.</summary>
    /// <param name="reader">The managed snapshot operation.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    internal GtkFolderSnapshotScheduler(GtkFolderSnapshotReader reader, bool showHidden)
        : this(
            (string folder, bool includeHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks) => reader(folder, includeHidden, out paths, out hasLinks),
            showHidden)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderSnapshotScheduler"/> class.</summary>
    /// <param name="reader">The cancellation-aware managed snapshot operation.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    internal GtkFolderSnapshotScheduler(GtkFolderCancellableSnapshotReader reader, bool showHidden)
    {
        _reader = reader;
        _showHidden = showHidden;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _pending.Clear();
            _periodicPending.Clear();
            _queued.Clear();
            _completed.Clear();
            foreach (var work in _active.Values)
            {
                work.Cancel();
                _ = work.Ticket?.Cancel();
            }

            _active.Clear();
        }
    }

    /// <summary>Invalidates snapshots of a path and its descendants.</summary>
    /// <param name="folder">The changed path.</param>
    internal void Invalidate(string folder)
    {
        lock (_gate)
        {
            var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
            foreach (var work in _active.Values)
            {
                if (string.Equals(work.Folder, folder, StringComparison.Ordinal) || work.Folder.StartsWith(prefix, StringComparison.Ordinal))
                {
                    work.Invalidate();
                }
            }
        }
    }

    /// <summary>Invalidates all snapshots after a monitor error.</summary>
    internal void InvalidateAll()
    {
        lock (_gate)
        {
            foreach (var work in _active.Values)
            {
                work.Invalidate();
            }
        }
    }

    /// <summary>Changes hidden-entry visibility and invalidates snapshots using the old setting.</summary>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <returns>Whether the setting changed.</returns>
    internal bool SetShowHidden(bool showHidden)
    {
        lock (_gate)
        {
            if (_closed || _showHidden == showHidden)
            {
                return false;
            }

            _showHidden = showHidden;
            foreach (var work in _active.Values)
            {
                work.Invalidate();
            }

            return true;
        }
    }

    /// <summary>Invalidates a removed subtree and drops its queued work.</summary>
    /// <param name="folder">The removed subtree root.</param>
    internal void ForgetTree(string folder) => _ = ForgetTreeCore(folder, preserveForeground: false);

    /// <summary>Retires a subtree while identifying foreground work needing another watch bracket.</summary>
    /// <param name="folder">The subtree being rebound.</param>
    /// <returns>Distinct foreground paths retired or removed from the queue.</returns>
    internal string[] ForgetTreePreservingForeground(string folder) => ForgetTreeCore(folder, preserveForeground: true);

    /// <summary>Checks whether a foreground replacement is queued for a path.</summary>
    /// <param name="folder">The requested folder.</param>
    /// <returns>Whether a foreground request is queued.</returns>
    internal bool HasQueuedForeground(string folder)
    {
        lock (_gate)
        {
            return _queued.TryGetValue(folder, out var pending) && !pending.Periodic;
        }
    }

    /// <summary>Queues a snapshot, coalescing duplicate requests.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="periodic">Whether this is background periodic work.</param>
    internal void Request(string folder, bool periodic = false)
    {
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }

            if (_queued.TryGetValue(folder, out var queued))
            {
                if (!periodic && queued.Periodic)
                {
                    RemoveQueued(folder);
                    AddQueued(folder, periodic: false);
                }
            }
            else
            {
                AddQueued(folder, periodic);
            }

            if (!periodic && _active.TryGetValue(folder, out var active) && active.Periodic && active.Ticket?.Cancel() == true)
            {
                _ = _active.Remove(folder);
                _activePeriodic--;
            }

            StartReady();
        }
    }

    /// <summary>Checks and delivers one completed snapshot under the invalidation gate.</summary>
    /// <param name="deliver">The owner-thread callback; the boolean is false for stale results.</param>
    /// <returns>Whether a result was delivered.</returns>
    internal bool TryDeliver(Action<Result, bool> deliver)
    {
        lock (_gate)
        {
            if (_closed || !_completed.TryDequeue(out var completed))
            {
                return false;
            }

            _ = _active.Remove(completed.Result.Folder);
            if (completed.Work.Periodic)
            {
                _activePeriodic--;
            }
            else
            {
                _activeForeground--;
            }

            try
            {
                var result = completed.Work.Retired ? completed.Result with { Retired = true } : completed.Result;
                deliver(result, !completed.Work.Stale);
            }
            finally
            {
                StartReady();
            }

            return true;
        }
    }

    /// <summary>Retires queued and active work under the scheduling gate.</summary>
    /// <param name="folder">The retired subtree.</param>
    /// <param name="preserveForeground">Whether to return foreground work requiring replacement.</param>
    /// <returns>The foreground paths requiring replacement.</returns>
    private string[] ForgetTreeCore(string folder, bool preserveForeground)
    {
        lock (_gate)
        {
            Invalidate(folder);
            var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
            HashSet<string>? foreground = preserveForeground ? [with(comparer: StringComparer.Ordinal)] : null;
            var removed = FindQueuedSubtree(folder, prefix, foreground);
            if (foreground is not null)
            {
                CollectActiveForeground(folder, prefix, foreground);
            }

            foreach (var item in removed)
            {
                RemoveQueued(item);
            }

            CancelPendingSubtree(folder, prefix);
            StartReady();
            return foreground is null ? [] : [.. foreground];
        }
    }

    /// <summary>Finds queued work and records foreground requests in a retired subtree.</summary>
    /// <param name="folder">The subtree root.</param>
    /// <param name="prefix">The descendant prefix.</param>
    /// <param name="foreground">An optional set to receive foreground paths.</param>
    /// <returns>The queued paths to remove.</returns>
    private List<string> FindQueuedSubtree(string folder, string prefix, HashSet<string>? foreground)
    {
        List<string> removed = [];
        foreach (var (item, pending) in _queued)
        {
            if (!string.Equals(item, folder, StringComparison.Ordinal) && !item.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            removed.Add(item);
            if (foreground is not null && !pending.Periodic)
            {
                _ = foreground.Add(item);
            }
        }

        return removed;
    }

    /// <summary>Records active foreground reads in a retired subtree.</summary>
    /// <param name="folder">The subtree root.</param>
    /// <param name="prefix">The descendant prefix.</param>
    /// <param name="foreground">The foreground paths collected so far.</param>
    private void CollectActiveForeground(string folder, string prefix, HashSet<string> foreground)
    {
        foreach (var work in _active.Values)
        {
            if (!work.Periodic && (string.Equals(work.Folder, folder, StringComparison.Ordinal) || work.Folder.StartsWith(prefix, StringComparison.Ordinal)))
            {
                _ = foreground.Add(work.Folder);
            }
        }
    }

    /// <summary>Removes matching globally queued work while holding the scheduler gate.</summary>
    /// <param name="folder">The removed subtree root.</param>
    /// <param name="prefix">The root with its trailing separator.</param>
    private void CancelPendingSubtree(string folder, string prefix)
    {
        List<string> cancelled = [];
        foreach (var work in _active.Values)
        {
            if (!string.Equals(work.Folder, folder, StringComparison.Ordinal) && !work.Folder.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            work.Retired = true;
            work.Cancel();
            if (work.Ticket?.Cancel() == true)
            {
                cancelled.Add(work.Folder);
            }
        }

        foreach (var item in cancelled)
        {
            var work = _active[item];
            _ = _active.Remove(item);
            if (work.Periodic)
            {
                _activePeriodic--;
            }
            else
            {
                _activeForeground--;
            }
        }
    }

    /// <summary>Adds a coalesced request while holding the scheduler gate.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="periodic">Whether to use the periodic lane.</param>
    private void AddQueued(string folder, bool periodic)
    {
        var queue = periodic ? _periodicPending : _pending;
        _queued.Add(folder, new(queue.AddLast(folder), periodic));
    }

    /// <summary>Removes a queued request while holding the scheduler gate.</summary>
    /// <param name="folder">The directory to remove.</param>
    private void RemoveQueued(string folder)
    {
        if (!_queued.Remove(folder, out var request))
        {
            return;
        }

        (request.Periodic ? _periodicPending : _pending).Remove(request.Node);
    }

    /// <summary>Starts available distinct pending directories while holding the gate.</summary>
    private void StartReady()
    {
        StartLane(_pending, periodic: false);
        StartLane(_periodicPending, periodic: true);
    }

    /// <summary>Starts queued work in one lane, retaining same-path serialization.</summary>
    /// <param name="queue">The lane's pending paths.</param>
    /// <param name="periodic">Whether this is the periodic lane.</param>
    private void StartLane(LinkedList<string> queue, bool periodic)
    {
        var remaining = queue.Count;
        while (!_closed && (periodic ? _activePeriodic < MaximumActive : _activeForeground < MaximumActive) && remaining > 0 && queue.First is { } node)
        {
            remaining--;
            var folder = node.Value;
            if (_active.ContainsKey(folder))
            {
                queue.Remove(node);
                queue.AddLast(node);
                continue;
            }

            RemoveQueued(folder);
            var work = new Work(folder, periodic);
            _active.Add(folder, work);
            if (periodic)
            {
                _activePeriodic++;
            }
            else
            {
                _activeForeground++;
            }

            work.Ticket = GtkFolderSnapshotExecutor.Enqueue(() => Read(work), periodic);
        }
    }

    /// <summary>Reads one snapshot on a worker and publishes managed data only.</summary>
    /// <param name="work">The current work ticket.</param>
    private void Read(Work work)
    {
        bool showHidden;
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }

            // An invalidation while waiting in the shared queue predates enumeration.
            // Only changes observed after this point make the new snapshot stale.
            if (!work.Retired)
            {
                work.Stale = false;
            }

            work.Started = true;
            showHidden = _showHidden;
        }

        Result result;
        try
        {
            var success = _reader(work.Folder, showHidden, work.IsCancelled, out var paths, out var hasLinks);
            result = new(work.Folder, success, paths, hasLinks, null, work.Periodic);
        }
        catch (OperationCanceledException) when (work.IsCancelled())
        {
            result = new(work.Folder, false, [], false, null, work.Periodic);
        }
        catch (Exception exception)
        {
            result = new(work.Folder, false, [], false, ExceptionDispatchInfo.Capture(exception), work.Periodic);
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _completed.Enqueue(new(result, work));
            }
        }
    }

    /// <summary>Tracks invalidation of one running or completed snapshot.</summary>
    /// <param name="folder">The enumerated directory.</param>
    /// <param name="periodic">Whether the periodic lane owns this work.</param>
    private sealed class Work(string folder, bool periodic)
    {
        /// <summary>Whether retirement or disposal has requested cancellation.</summary>
        private int _cancelled;

        /// <summary>Gets the enumerated directory.</summary>
        internal string Folder { get; } = folder;

        /// <summary>Gets whether the read uses the periodic lane.</summary>
        internal bool Periodic { get; } = periodic;

        /// <summary>Gets or sets whether the result was invalidated.</summary>
        internal bool Stale { get; set; }

        /// <summary>Gets or sets whether the worker sampled snapshot settings, under the scheduler gate.</summary>
        internal bool Started { get; set; }

        /// <summary>Gets or sets whether the original subtree has been forgotten.</summary>
        internal bool Retired { get; set; }

        /// <summary>Gets or sets the shared executor ticket for work not yet started.</summary>
        internal GtkFolderSnapshotExecutor.Ticket? Ticket { get; set; }

        /// <summary>Signals cancellation to a running snapshot without blocking it.</summary>
        internal void Cancel() => Volatile.Write(ref _cancelled, 1);

        /// <summary>Invalidates a snapshot under the scheduler gate and stops a started read.</summary>
        internal void Invalidate()
        {
            Stale = true;
            if (!Started)
            {
                return;
            }

            Cancel();
        }

        /// <summary>Checks cancellation from the snapshot worker.</summary>
        /// <returns>Whether cancellation has been requested.</returns>
        internal bool IsCancelled() => Volatile.Read(ref _cancelled) != 0;
    }

    /// <summary>A completed managed snapshot.</summary>
    /// <param name="Folder">The enumerated directory.</param>
    /// <param name="Success">Whether enumeration completed.</param>
    /// <param name="Paths">The sorted child paths.</param>
    /// <param name="HasLinks">Whether visible links were found.</param>
    /// <param name="Error">An unexpected failure, if any.</param>
    /// <param name="Periodic">Whether the snapshot used the periodic lane.</param>
    internal sealed record Result(string Folder, bool Success, string[] Paths, bool HasLinks, ExceptionDispatchInfo? Error, bool Periodic)
    {
        /// <summary>Gets whether the work's subtree was retired before delivery.</summary>
        internal bool Retired { get; init; }
    }

    /// <summary>A coalesced pending request and its lane.</summary>
    /// <param name="Node">The linked queue entry.</param>
    /// <param name="Periodic">Whether the request uses the periodic lane.</param>
    private sealed record Pending(LinkedListNode<string> Node, bool Periodic);

    /// <summary>A result and its still-active work ticket.</summary>
    /// <param name="Result">The managed result.</param>
    /// <param name="Work">The work ticket.</param>
    private sealed record Completion(Result Result, Work Work);
}

/// <summary>Reads one directory snapshot.</summary>
/// <param name="folder">The directory to enumerate.</param>
/// <param name="showHidden">Whether hidden entries are included.</param>
/// <param name="paths">The sorted child paths.</param>
/// <param name="hasLinks">Whether visible links were found.</param>
/// <returns>Whether the snapshot succeeded.</returns>
internal delegate bool GtkFolderSnapshotReader(string folder, bool showHidden, out string[] paths, out bool hasLinks);

/// <summary>Reads one directory snapshot with cooperative cancellation.</summary>
/// <param name="folder">The directory to enumerate.</param>
/// <param name="showHidden">Whether hidden entries are included.</param>
/// <param name="isCancelled">Checks whether the snapshot has been cancelled.</param>
/// <param name="paths">The sorted child paths.</param>
/// <param name="hasLinks">Whether visible links were found.</param>
/// <returns>Whether the snapshot succeeded.</returns>
internal delegate bool GtkFolderCancellableSnapshotReader(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks);
