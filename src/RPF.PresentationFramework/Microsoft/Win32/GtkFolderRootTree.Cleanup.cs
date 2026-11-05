// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <content>Retires filesystem watches without waiting on the GTK owner thread.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Stores failures from background watcher cleanup.</summary>
    private readonly CleanupErrors _cleanupErrors = new();

    /// <summary>Releases detached resources and records unexpected failures.</summary>
    /// <param name="retired">The cleanup scope.</param>
    /// <param name="errors">The managed error receiver.</param>
    private static void Cleanup(IDisposable retired, CleanupErrors errors)
    {
        try
        {
            retired.Dispose();
        }
        catch (Exception exception)
        {
            errors.Capture(exception);
        }
    }

    /// <summary>Detaches a watched subtree before queuing its cleanup.</summary>
    /// <param name="folder">The removed subtree root.</param>
    /// <param name="preserveForeground">Whether foreground snapshots need replacement after maintenance.</param>
    private void RetireWatchTree(string folder, bool preserveForeground = false)
    {
        if (preserveForeground)
        {
            foreach (var path in _snapshots.ForgetTreePreservingForeground(folder))
            {
                _snapshotPending[path] = false;
                QueueDirty(path, 0);
            }
        }
        else
        {
            _snapshots.ForgetTree(folder);
        }

        if (_monitor is null)
        {
            return;
        }

        RetireWatchers(_monitor.RetireTree(folder));
        _watches.ForgetTree(folder);
        var prefix = System.IO.Path.EndsInDirectorySeparator(folder) ? folder : folder + System.IO.Path.DirectorySeparatorChar;
        _ = _watchReady.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
    }

    /// <summary>Queues detached watcher cleanup on a bounded worker.</summary>
    /// <param name="retired">The detached cleanup scope.</param>
    private void RetireWatchers(IDisposable retired)
    {
        _cleanupErrors.Queue(retired);
    }

    /// <summary>Transfers the first cleanup failure back to the owner thread.</summary>
    private sealed class CleanupErrors
    {
        /// <summary>The first captured cleanup failure.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Whether the owner has stopped observing failures.</summary>
        private int _closed;

        /// <summary>Whether the failure was traced after closure.</summary>
        private int _reported;

        /// <summary>Queues detached cleanup without retaining the tree.</summary>
        /// <param name="retired">The cleanup scope.</param>
        internal void Queue(IDisposable retired) =>
            _ = GtkFolderMaintenanceExecutor.Enqueue(() => Cleanup(retired, this));

        /// <summary>Records a failure from a worker.</summary>
        /// <param name="exception">The cleanup failure.</param>
        internal void Capture(Exception exception)
        {
            if (Interlocked.CompareExchange(ref _failure, ExceptionDispatchInfo.Capture(exception), null) is not null)
            {
                return;
            }

            if (Volatile.Read(ref _closed) == 0)
            {
                return;
            }

            Report(exception);
        }

        /// <summary>Records that the owner can no longer observe cleanup failures.</summary>
        internal void Close()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0)
            {
                return;
            }

            var failure = Volatile.Read(ref _failure);
            if (failure is null)
            {
                return;
            }

            Report(failure.SourceException);
        }

        /// <summary>Rethrows the first recorded failure on the GTK owner thread.</summary>
        internal void ThrowIfFailed() => Volatile.Read(ref _failure)?.Throw();

        /// <summary>Traces the first late failure at most once.</summary>
        /// <param name="exception">The cleanup failure.</param>
        private void Report(Exception exception)
        {
            if (Interlocked.Exchange(ref _reported, 1) != 0)
            {
                return;
            }

            Trace.TraceError("GTK folder watcher cleanup failed after the tree closed: {0}", exception);
        }
    }
}
