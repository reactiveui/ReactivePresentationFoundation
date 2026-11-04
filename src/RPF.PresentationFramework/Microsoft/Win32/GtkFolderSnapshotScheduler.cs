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

    /// <summary>Per-path invalidation versions, including ancestor paths.</summary>
    private readonly Dictionary<string, long> _versions = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Queued directories, coalesced by path.</summary>
    private readonly Queue<string> _pending = new();

    /// <summary>Directories already in the pending queue.</summary>
    private readonly HashSet<string> _queued = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Directories currently being enumerated or awaiting delivery.</summary>
    private readonly HashSet<string> _active = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Completed snapshots awaiting owner-thread delivery.</summary>
    private readonly Queue<Completion> _completed = new();

    /// <summary>The snapshot implementation.</summary>
    private readonly GtkFolderSnapshotReader _reader;

    /// <summary>Whether hidden entries are included.</summary>
    private readonly bool _showHidden;

    /// <summary>The current global invalidation version.</summary>
    private long _epoch;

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
        }
    }

    /// <summary>Invalidates snapshots of a path and its descendants.</summary>
    /// <param name="folder">The changed path.</param>
    internal void Invalidate(string folder)
    {
        lock (_gate)
        {
            _ = _versions.TryGetValue(folder, out var value);
            _versions[folder] = value + 1;
        }
    }

    /// <summary>Invalidates all snapshots after a monitor error.</summary>
    internal void InvalidateAll()
    {
        lock (_gate)
        {
            _epoch++;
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
            deliver(completed.Result, IsCurrent(completed));
            StartReady();
            return true;
        }
    }

    /// <summary>Starts available distinct pending directories while holding the gate.</summary>
    private void StartReady()
    {
        var remaining = _pending.Count;
        while (!_closed && _active.Count < MaximumActive && remaining > 0 && _pending.TryDequeue(out var folder))
        {
            remaining--;
            if (_active.Contains(folder))
            {
                _pending.Enqueue(folder);
                continue;
            }

            _ = _queued.Remove(folder);
            _ = _active.Add(folder);
            var requested = folder;
            var versions = CaptureVersions(folder);
            var epoch = _epoch;
            _ = Task.Run(() => Read(requested, epoch, versions));
        }
    }

    /// <summary>Captures the directory and ancestor versions before enumeration.</summary>
    /// <param name="folder">The requested path.</param>
    /// <returns>The captured versions.</returns>
    private KeyValuePair<string, long>[] CaptureVersions(string folder)
    {
        List<KeyValuePair<string, long>> versions = [];
        for (var path = folder; path is not null; path = Path.GetDirectoryName(path))
        {
            _ = _versions.TryGetValue(path, out var version);
            versions.Add(new(path, version));
        }

        return [.. versions];
    }

    /// <summary>Reads one snapshot on a worker and publishes managed data only.</summary>
    /// <param name="folder">The directory.</param>
    /// <param name="epoch">The captured global version.</param>
    /// <param name="versions">The captured path versions.</param>
    private void Read(string folder, long epoch, KeyValuePair<string, long>[] versions)
    {
        Result result;
        try
        {
            var success = _reader(folder, _showHidden, out var paths, out var hasLinks);
            result = new(folder, success, paths, hasLinks, null);
        }
        catch (Exception exception)
        {
            result = new(folder, false, [], false, ExceptionDispatchInfo.Capture(exception));
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _completed.Enqueue(new(result, epoch, versions));
            }
        }
    }

    /// <summary>Checks a completion against invalidations observed since it started.</summary>
    /// <param name="completion">The completed work.</param>
    /// <returns>Whether the result is still current.</returns>
    private bool IsCurrent(Completion completion)
    {
        if (completion.Epoch != _epoch)
        {
            return false;
        }

        foreach (var item in completion.Versions)
        {
            _ = _versions.TryGetValue(item.Key, out var version);
            if (version != item.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A completed managed snapshot.</summary>
    /// <param name="Folder">The enumerated directory.</param>
    /// <param name="Success">Whether enumeration completed.</param>
    /// <param name="Paths">The sorted child paths.</param>
    /// <param name="HasLinks">Whether visible links were found.</param>
    /// <param name="Error">An unexpected failure, if any.</param>
    internal sealed record Result(string Folder, bool Success, string[] Paths, bool HasLinks, ExceptionDispatchInfo? Error);

    /// <summary>A result and the versions captured when it was requested.</summary>
    /// <param name="Result">The managed result.</param>
    /// <param name="Epoch">The global version.</param>
    /// <param name="Versions">The path and ancestor versions.</param>
    private sealed record Completion(Result Result, long Epoch, KeyValuePair<string, long>[] Versions);
}

/// <summary>Reads one directory snapshot.</summary>
/// <param name="folder">The directory to enumerate.</param>
/// <param name="showHidden">Whether hidden entries are included.</param>
/// <param name="paths">The sorted child paths.</param>
/// <param name="hasLinks">Whether visible links were found.</param>
/// <returns>Whether the snapshot succeeded.</returns>
internal delegate bool GtkFolderSnapshotReader(string folder, bool showHidden, out string[] paths, out bool hasLinks);
