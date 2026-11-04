// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Runs bounded folder snapshots without retaining GTK objects on worker threads.</summary>
internal sealed class GtkFolderSnapshotScheduler : IDisposable
{
    /// <summary>The maximum number of filesystem calls that can be in flight.</summary>
    private const int MaximumActive = 2;

    /// <summary>Protects scheduling and version state.</summary>
    private readonly Lock _gate = new();

    /// <summary>Queued directories, coalesced by path.</summary>
    private readonly Queue<string> _pending = new();

    /// <summary>Directories already in the pending queue.</summary>
    private readonly HashSet<string> _queued = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Work currently being enumerated or awaiting delivery.</summary>
    private readonly Dictionary<string, Work> _active = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Completed snapshots awaiting owner-thread delivery.</summary>
    private readonly Queue<Completion> _completed = new();

    /// <summary>The snapshot implementation.</summary>
    private readonly GtkFolderSnapshotReader _reader;

    /// <summary>Whether hidden entries are included.</summary>
    private bool _showHidden;

    /// <summary>Whether the scheduler has been closed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderSnapshotScheduler"/> class.</summary>
    /// <param name="reader">The managed snapshot operation.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    internal GtkFolderSnapshotScheduler(GtkFolderSnapshotReader reader, bool showHidden)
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
            _queued.Clear();
            _completed.Clear();
            foreach (var work in _active.Values)
            {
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
                    work.Stale = true;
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
                work.Stale = true;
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
                work.Stale = true;
            }

            return true;
        }
    }

    /// <summary>Invalidates a removed subtree and drops its queued work.</summary>
    /// <param name="folder">The removed subtree root.</param>
    internal void ForgetTree(string folder)
    {
        lock (_gate)
        {
            Invalidate(folder);
            var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
            var count = _pending.Count;
            while (count > 0 && _pending.TryDequeue(out var item))
            {
                count--;
                if (string.Equals(item, folder, StringComparison.Ordinal) || item.StartsWith(prefix, StringComparison.Ordinal))
                {
                    _ = _queued.Remove(item);
                }
                else
                {
                    _pending.Enqueue(item);
                }
            }

            CancelPendingSubtree(folder, prefix);
            StartReady();
        }
    }

    /// <summary>Queues a snapshot, coalescing duplicate requests.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    internal void Request(string folder)
    {
        lock (_gate)
        {
            if (_closed || !_queued.Add(folder))
            {
                return;
            }

            _pending.Enqueue(folder);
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
            try
            {
                deliver(completed.Result, !completed.Work.Stale);
            }
            finally
            {
                StartReady();
            }

            return true;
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
            if (work.Ticket?.Cancel() == true)
            {
                cancelled.Add(work.Folder);
            }
        }

        foreach (var item in cancelled)
        {
            _ = _active.Remove(item);
        }
    }

    /// <summary>Starts available distinct pending directories while holding the gate.</summary>
    private void StartReady()
    {
        var remaining = _pending.Count;
        while (!_closed && _active.Count < MaximumActive && remaining > 0 && _pending.TryDequeue(out var folder))
        {
            remaining--;
            if (_active.ContainsKey(folder))
            {
                _pending.Enqueue(folder);
                continue;
            }

            _ = _queued.Remove(folder);
            var work = new Work(folder);
            _active.Add(folder, work);
            work.Ticket = GtkFolderSnapshotExecutor.Enqueue(() => Read(work));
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

            showHidden = _showHidden;
        }

        Result result;
        try
        {
            var success = _reader(work.Folder, showHidden, out var paths, out var hasLinks);
            result = new(work.Folder, success, paths, hasLinks, null);
        }
        catch (Exception exception)
        {
            result = new(work.Folder, false, [], false, ExceptionDispatchInfo.Capture(exception));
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
    private sealed class Work(string folder)
    {
        /// <summary>Gets the enumerated directory.</summary>
        internal string Folder { get; } = folder;

        /// <summary>Gets or sets whether the result was invalidated.</summary>
        internal bool Stale { get; set; }

        /// <summary>Gets or sets whether the original subtree has been forgotten.</summary>
        internal bool Retired { get; set; }

        /// <summary>Gets or sets the shared executor ticket for work not yet started.</summary>
        internal GtkFolderSnapshotExecutor.Ticket? Ticket { get; set; }
    }

    /// <summary>A completed managed snapshot.</summary>
    /// <param name="Folder">The enumerated directory.</param>
    /// <param name="Success">Whether enumeration completed.</param>
    /// <param name="Paths">The sorted child paths.</param>
    /// <param name="HasLinks">Whether visible links were found.</param>
    /// <param name="Error">An unexpected failure, if any.</param>
    internal sealed record Result(string Folder, bool Success, string[] Paths, bool HasLinks, ExceptionDispatchInfo? Error);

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
