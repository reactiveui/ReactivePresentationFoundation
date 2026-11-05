// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Security;

namespace Microsoft.Win32;

/// <summary>Watches the directories currently represented by the GTK folder tree.</summary>
internal sealed class GtkFolderRootMonitor : IDisposable
{
    /// <summary>Protects monitor state.</summary>
    private readonly Lock _gate = new();

    /// <summary>Active directory watchers.</summary>
    private readonly Dictionary<string, WatchState> _watchers = [with(comparer: OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)];

    /// <summary>Current path generations, including setup that has not reserved a watcher yet.</summary>
    private readonly Dictionary<string, Generation> _generations = [with(comparer: OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal)];

    /// <summary>Creates a filesystem watcher for a directory.</summary>
    private readonly Func<string, FileSystemWatcher> _watcherFactory;

    /// <summary>Optionally schedules detached cleanup away from the caller.</summary>
    private readonly Action<IDisposable>? _scheduleCleanup;

    /// <summary>Queues tree reconciliation until the monitor closes.</summary>
    private Action<string?>? _invalidate;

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
        : this(invalidate, static path => new FileSystemWatcher(path), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootMonitor"/> class with a cleanup scheduler.</summary>
    /// <param name="invalidate">Receives filesystem notifications.</param>
    /// <param name="scheduleCleanup">Schedules detached cleanup.</param>
    internal GtkFolderRootMonitor(Action<string?> invalidate, Action<IDisposable> scheduleCleanup)
        : this(invalidate, static path => new FileSystemWatcher(path), scheduleCleanup)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootMonitor"/> class with a watcher factory.</summary>
    /// <param name="invalidate">Receives filesystem notifications.</param>
    /// <param name="watcherFactory">Creates a directory watcher.</param>
    internal GtkFolderRootMonitor(Action<string?> invalidate, Func<string, FileSystemWatcher> watcherFactory)
        : this(invalidate, watcherFactory, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootMonitor"/> class with injected operations.</summary>
    /// <param name="invalidate">Receives filesystem notifications.</param>
    /// <param name="watcherFactory">Creates a directory watcher.</param>
    /// <param name="scheduleCleanup">Optionally schedules detached cleanup.</param>
    internal GtkFolderRootMonitor(Action<string?> invalidate, Func<string, FileSystemWatcher> watcherFactory, Action<IDisposable>? scheduleCleanup)
    {
        _invalidate = invalidate ?? throw new ArgumentNullException(nameof(invalidate));
        _watcherFactory = watcherFactory ?? throw new ArgumentNullException(nameof(watcherFactory));
        _scheduleCleanup = scheduleCleanup;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        ScheduleCleanup(Close());
    }

    /// <summary>Logically closes the monitor and returns its potentially blocking cleanup.</summary>
    /// <returns>A cleanup scope that releases detached watchers and waits for callbacks.</returns>
    internal IDisposable Close()
    {
        List<WatchState> removed = [];
        Task? callbacks;
        lock (_gate)
        {
            if (!_disposed)
            {
                _disposed = true;
                _invalidate = null;
                removed = [.. _watchers.Values];
                _watchers.Clear();
                _generations.Clear();
            }

            callbacks = _callbacksIdle?.Task;
        }

        return new RetiredWatches(removed, callbacks);
    }

    /// <summary>Installs a nonrecursive watcher before the directory is scanned.</summary>
    /// <param name="path">The directory to watch.</param>
    /// <returns>Whether the directory is watched.</returns>
    internal bool Watch(string path) => WatchCore(path, null);

    /// <summary>Installs a watcher only for a path lifetime that has not been retired.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="generation">The generation captured before queuing.</param>
    /// <returns>Whether the directory is watched in that lifetime.</returns>
    internal bool Watch(string path, Generation generation) => WatchCore(path, generation);

    /// <summary>Captures a path generation before background work is queued.</summary>
    /// <param name="path">The directory path.</param>
    /// <returns>The current generation, or null after closure.</returns>
    internal Generation? GetGeneration(string path)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return null;
            }

            ref var generation = ref CollectionsMarshal.GetValueRefOrAddDefault(_generations, path, out _);
            return generation ??= new();
        }
    }

    /// <summary>Checks whether queued work still belongs to the current path lifetime.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="generation">The captured generation.</param>
    /// <returns>Whether the generation is current.</returns>
    internal bool IsCurrent(string path, Generation generation)
    {
        lock (_gate)
        {
            return IsCurrentCore(path, generation);
        }
    }

    /// <summary>Records the owner's acceptance of the identity bracket for an installed watch.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="generation">The completed generation.</param>
    /// <param name="confirmed">Whether the bracket verified the directory's identity.</param>
    internal void ConfirmWatch(string path, Generation generation, bool confirmed)
    {
        lock (_gate)
        {
            if (IsCurrentCore(path, generation) && _watchers.TryGetValue(path, out var watch) && watch.Watcher is not null)
            {
                watch.Confirmed = confirmed;
            }
        }
    }

    /// <summary>Retires a running generation while retaining its previously confirmed watcher.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="generation">The generation to supersede.</param>
    /// <returns>The replacement generation, or null if there is no current confirmed watcher.</returns>
    internal Generation? TrySupersedeConfirmedWatch(string path, Generation generation)
    {
        lock (_gate)
        {
            if (!IsCurrentCore(path, generation) || !_watchers.TryGetValue(path, out var watch) || !watch.Confirmed)
            {
                return null;
            }

            // Keep the watcher state so callbacks already queued for it can still deliver.
            var replacement = new Generation();
            generation.Retired = true;
            _generations[path] = replacement;
            return replacement;
        }
    }

    /// <summary>Retires exactly the lifetime owned by a cancelled operation.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="generation">The cancelled generation.</param>
    /// <returns>The detached watcher cleanup, if any.</returns>
    internal IDisposable RetireGeneration(string path, Generation generation)
    {
        List<WatchState> removed = [];
        lock (_gate)
        {
            if (IsCurrentCore(path, generation))
            {
                generation.Retired = true;
                _ = _generations.Remove(path);
                if (_watchers.Remove(path, out var watch))
                {
                    removed.Add(watch);
                }
            }
        }

        return new RetiredWatches(removed, null);
    }

    /// <summary>Stops watching a removed subtree.</summary>
    /// <param name="path">The subtree root.</param>
    internal void ForgetTree(string path)
        => RetireTree(path).Dispose();

    /// <summary>Detaches a subtree immediately and returns its potentially blocking cleanup.</summary>
    /// <param name="path">The subtree root.</param>
    /// <returns>A cleanup scope that releases the detached watchers.</returns>
    internal IDisposable RetireTree(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        List<WatchState> removed = [];
        lock (_gate)
        {
            var prefix = Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            RetireGenerationsCore(path, prefix, comparison);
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

        return new RetiredWatches(removed, null);
    }

    /// <summary>Recognizes ordinary filesystem failures while retaining programming errors.</summary>
    /// <param name="exception">The setup exception.</param>
    /// <param name="path">The requested directory.</param>
    /// <returns>Whether the failure can be retried later.</returns>
    private static bool IsExpectedSetupFailure(Exception exception, string path) =>
        exception is IOException or UnauthorizedAccessException or SecurityException || (exception is ArgumentException && !Directory.Exists(path));

    /// <summary>Retires queued generations below a subtree while holding the monitor gate.</summary>
    /// <param name="path">The retired root.</param>
    /// <param name="prefix">The descendant prefix.</param>
    /// <param name="comparison">The host's path comparison.</param>
    private void RetireGenerationsCore(string path, string prefix, StringComparison comparison)
    {
        List<string> removed = [];
        foreach (var candidate in _generations.Keys)
        {
            if (string.Equals(candidate, path, comparison) || candidate.StartsWith(prefix, comparison))
            {
                removed.Add(candidate);
            }
        }

        foreach (var candidate in removed)
        {
            _generations[candidate].Retired = true;
            _ = _generations.Remove(candidate);
        }
    }

    /// <summary>Checks a generation while holding the retirement gate.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="generation">The captured generation.</param>
    /// <returns>Whether the generation is current.</returns>
    private bool IsCurrentCore(string path, Generation generation) =>
        !_disposed && !generation.Retired && _generations.TryGetValue(path, out var current) && ReferenceEquals(current, generation);

    /// <summary>Reserves and publishes setup under the same gate used for retirement.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="generation">An optional queued-work generation.</param>
    /// <returns>Whether the directory is watched.</returns>
    private bool WatchCore(string path, Generation? generation)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        GtkFileSystemPath.Validate(path);
        WatchState watch;
        lock (_gate)
        {
            if (generation is not null && !IsCurrentCore(path, generation))
            {
                return false;
            }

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
            ConfigureWatcher(watcher, path, watch);

            installed = TryPublish(path, generation, watch, watcher);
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

    /// <summary>Publishes setup only while its reservation and generation remain current.</summary>
    /// <param name="path">The watched path.</param>
    /// <param name="generation">The optional background generation.</param>
    /// <param name="watch">The provisional watch reservation.</param>
    /// <param name="watcher">The configured watcher.</param>
    /// <returns>Whether publication succeeded.</returns>
    private bool TryPublish(string path, Generation? generation, WatchState watch, FileSystemWatcher watcher)
    {
        lock (_gate)
        {
            if (_disposed || (generation is not null && !IsCurrentCore(path, generation)) || !_watchers.TryGetValue(path, out var current) || !ReferenceEquals(current, watch))
            {
                return false;
            }

            watch.Watcher = watcher;
            return true;
        }
    }

    /// <summary>Releases detached watches, using the owner's cleanup lane when available.</summary>
    /// <param name="cleanup">The detached resources.</param>
    private void ScheduleCleanup(IDisposable cleanup)
    {
        if (_scheduleCleanup is null)
        {
            cleanup.Dispose();
        }
        else
        {
            _scheduleCleanup(cleanup);
        }
    }

    /// <summary>Configures and activates a provisional watcher outside the monitor gate.</summary>
    /// <param name="watcher">The provisional watcher.</param>
    /// <param name="path">The watched directory.</param>
    /// <param name="watch">The watch reservation.</param>
    private void ConfigureWatcher(FileSystemWatcher watcher, string path, WatchState watch)
    {
        watcher.IncludeSubdirectories = false;
        watcher.NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Attributes | NotifyFilters.Security;
        watcher.Created += (_, _) => QueueChange(path, watch);
        watcher.Deleted += (_, _) => QueueChange(path, watch);
        watcher.Renamed += (_, _) => QueueChange(path, watch);
        watcher.Changed += (_, change) =>
        {
            if (!string.Equals(change.Name, ".hidden", StringComparison.Ordinal))
            {
                return;
            }

            QueueChange(path, watch);
        };
        watcher.Error += (_, _) => OnError(path, watch);
        watcher.EnableRaisingEvents = true;
    }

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
            _ = _generations.Remove(path);
            queue = !_errorPending;
            _errorPending = true;
        }

        if (queue)
        {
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

        ScheduleCleanup(new RetiredWatches([watch], null));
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
            Action<string?>? invalidate;
            lock (_gate)
            {
                invalidate = _invalidate;
            }

            invalidate?.Invoke(path);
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

    /// <summary>An opaque identity for one logical path lifetime.</summary>
    internal sealed class Generation
    {
        /// <summary>Gets or sets whether retirement has invalidated this lifetime.</summary>
        internal bool Retired { get; set; }
    }

    /// <summary>Tracks one watcher's queued invalidation.</summary>
    private sealed class WatchState
    {
        /// <summary>Gets or sets the installed operating-system watcher.</summary>
        internal FileSystemWatcher? Watcher { get; set; }

        /// <summary>Gets or sets whether the owner accepted this watcher's identity bracket.</summary>
        internal bool Confirmed { get; set; }

        /// <summary>Gets or sets whether an invalidation is queued.</summary>
        internal bool Pending { get; set; }
    }

    /// <summary>Owns detached watchers until their blocking cleanup is performed.</summary>
    /// <param name="removed">The retired watcher states.</param>
    /// <param name="callbacks">Completion of callbacks that were already running.</param>
    private sealed class RetiredWatches(List<WatchState> removed, Task? callbacks) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            ExceptionDispatchInfo? failure = null;
            foreach (var watch in removed)
            {
                try
                {
                    watch.Watcher?.Dispose();
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }
            }

            try
            {
                callbacks?.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }

            failure?.Throw();
        }
    }
}
