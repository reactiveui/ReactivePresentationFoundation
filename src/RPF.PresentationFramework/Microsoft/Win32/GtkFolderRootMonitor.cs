// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security;

namespace Microsoft.Win32;

/// <summary>Watches the directories currently represented by the GTK folder tree.</summary>
internal sealed class GtkFolderRootMonitor : IDisposable
{
    /// <summary>Protects monitor state.</summary>
    private readonly Lock _gate = new();

    /// <summary>Active directory watchers.</summary>
    private readonly Dictionary<string, WatchState> _watchers = [with(comparer: OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)];

    /// <summary>Queues tree reconciliation; it must tolerate a concurrent disposal.</summary>
    private readonly Action<string?> _invalidate;

    /// <summary>Creates a filesystem watcher for a directory.</summary>
    private readonly Func<string, FileSystemWatcher> _watcherFactory;

    /// <summary>Completes when the current callbacks have finished.</summary>
    private TaskCompletionSource? _callbacksIdle;

    /// <summary>Number of callbacks executing outside the lock.</summary>
    private int _callbacks;

    /// <summary>Whether monitoring has stopped.</summary>
    private bool _disposed;

    /// <summary>Whether a broad invalidation is already queued.</summary>
    private bool _errorPending;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootMonitor"/> class.</summary>
    /// <param name="invalidate">Receives the watched parent, or null after a watcher error.</param>
    internal GtkFolderRootMonitor(Action<string?> invalidate)
        : this(invalidate, static path => new FileSystemWatcher(path))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootMonitor"/> class with a watcher factory.</summary>
    /// <param name="invalidate">Receives filesystem notifications.</param>
    /// <param name="watcherFactory">Creates a directory watcher.</param>
    internal GtkFolderRootMonitor(Action<string?> invalidate, Func<string, FileSystemWatcher> watcherFactory)
    {
        _invalidate = invalidate ?? throw new ArgumentNullException(nameof(invalidate));
        _watcherFactory = watcherFactory ?? throw new ArgumentNullException(nameof(watcherFactory));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        List<WatchState> removed = [];
        Task? callbacks;
        lock (_gate)
        {
            if (!_disposed)
            {
                _disposed = true;
                removed = [.. _watchers.Values];
                _watchers.Clear();
            }

            callbacks = _callbacksIdle?.Task;
        }

        foreach (var watch in removed)
        {
            watch.Watcher?.Dispose();
        }

        callbacks?.GetAwaiter().GetResult();
    }

    /// <summary>Installs a nonrecursive watcher before the directory is scanned.</summary>
    /// <param name="path">The directory to watch.</param>
    /// <returns>Whether the directory is watched.</returns>
    internal bool Watch(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        GtkFileSystemPath.Validate(path);
        WatchState watch;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_watchers.TryGetValue(path, out var existing))
            {
                return existing.Watcher is not null;
            }

            watch = new();
            _watchers.Add(path, watch);
        }

        FileSystemWatcher? watcher = null;
        var installed = false;
        try
        {
            watcher = _watcherFactory(path);
            watcher.IncludeSubdirectories = false;
            watcher.NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName;
            watcher.Created += (_, _) => QueueChange(path, watch);
            watcher.Deleted += (_, _) => QueueChange(path, watch);
            watcher.Renamed += (_, _) => QueueChange(path, watch);
            watcher.Error += (_, _) => OnError(path, watch);
            watcher.EnableRaisingEvents = true;

            lock (_gate)
            {
                if (!_disposed && _watchers.TryGetValue(path, out var current) && ReferenceEquals(current, watch))
                {
                    watch.Watcher = watcher;
                    installed = true;
                }
            }

            return installed;
        }
        catch (Exception exception) when (IsExpectedSetupFailure(exception, path))
        {
            return false;
        }
        finally
        {
            if (!installed)
            {
                lock (_gate)
                {
                    if (_watchers.TryGetValue(path, out var current) && ReferenceEquals(current, watch))
                    {
                        _ = _watchers.Remove(path);
                    }
                }

                watcher?.Dispose();
            }
        }
    }

    /// <summary>Stops watching a removed subtree.</summary>
    /// <param name="path">The subtree root.</param>
    internal void ForgetTree(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        List<WatchState> removed = [];
        lock (_gate)
        {
            var prefix = Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            List<string> paths = [];
            foreach (var watchedPath in _watchers.Keys)
            {
                if (string.Equals(watchedPath, path, comparison) || watchedPath.StartsWith(prefix, comparison))
                {
                    paths.Add(watchedPath);
                }
            }

            foreach (var watchedPath in paths)
            {
                _ = _watchers.Remove(watchedPath, out var watch);
                removed.Add(watch!);
            }
        }

        foreach (var watch in removed)
        {
            watch.Watcher?.Dispose();
        }
    }

    /// <summary>Recognizes ordinary filesystem failures while retaining programming errors.</summary>
    /// <param name="exception">The setup exception.</param>
    /// <param name="path">The requested directory.</param>
    /// <returns>Whether the failure can be retried later.</returns>
    private static bool IsExpectedSetupFailure(Exception exception, string path) =>
        exception is IOException or UnauthorizedAccessException or SecurityException || (exception is ArgumentException && !Directory.Exists(path));

    /// <summary>Coalesces pending events without examining their native filenames.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="watch">The watcher that raised the event.</param>
    private void QueueChange(string path, WatchState watch)
    {
        lock (_gate)
        {
            if (_disposed || watch.Pending || !_watchers.TryGetValue(path, out var current) || !ReferenceEquals(current, watch))
            {
                return;
            }

            watch.Pending = true;
        }

        _ = ThreadPool.QueueUserWorkItem(
            static state =>
            {
                var (monitor, watchedPath, watched) = state;
                lock (monitor._gate)
                {
                    if (monitor._disposed || !monitor._watchers.TryGetValue(watchedPath, out var current) || !ReferenceEquals(current, watched))
                    {
                        return;
                    }

                    // Clear before invoking so an event arriving during reconciliation schedules another pass.
                    watched.Pending = false;
                    monitor.StartCallback();
                }

                monitor.InvokeCallback(watchedPath);
            },
            (this, path, watch),
            preferLocal: false);
    }

    /// <summary>Discards a failed watcher and queues a broad reconciliation.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="watch">The watcher that failed.</param>
    private void OnError(string path, WatchState watch)
    {
        bool queue;
        lock (_gate)
        {
            if (_disposed || !_watchers.TryGetValue(path, out var current) || !ReferenceEquals(current, watch))
            {
                return;
            }

            _ = _watchers.Remove(path);
            queue = !_errorPending;
            _errorPending = true;
        }

        watch.Watcher?.Dispose();
        if (!queue)
        {
            return;
        }

        _ = ThreadPool.QueueUserWorkItem(
                static monitor =>
                {
                    lock (monitor._gate)
                    {
                        if (monitor._disposed)
                        {
                            return;
                        }

                        monitor._errorPending = false;
                        monitor.StartCallback();
                    }

                    monitor.InvokeCallback(null);
                },
                this,
                preferLocal: false);
    }

    /// <summary>Marks a callback as executing while the gate is held.</summary>
    private void StartCallback()
    {
        _callbacks++;
        if (_callbacks != 1)
        {
            return;
        }

        _callbacksIdle = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Invokes an already-counted callback outside the gate.</summary>
    /// <param name="path">The changed directory, or null for a broad refresh.</param>
    private void InvokeCallback(string? path)
    {
        try
        {
            _invalidate(path);
        }
        finally
        {
            lock (_gate)
            {
                _callbacks--;
                if (_callbacks == 0)
                {
                    _callbacksIdle!.SetResult();
                    _callbacksIdle = null;
                }
            }
        }
    }

    /// <summary>Tracks one watcher's queued invalidation.</summary>
    private sealed class WatchState
    {
        /// <summary>Gets or sets the installed operating-system watcher.</summary>
        internal FileSystemWatcher? Watcher { get; set; }

        /// <summary>Gets or sets whether an invalidation is queued.</summary>
        internal bool Pending { get; set; }
    }
}
