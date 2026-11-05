// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <content>Refreshes loaded folder rows on the GTK owner thread.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Limits the number of directories reconciled in one event-pump tick.</summary>
    private const int RefreshBatchSize = 8;

    /// <summary>Delays retries after a temporarily unavailable watch or snapshot.</summary>
    private const int RetryDelayMilliseconds = 1000;

    /// <summary>Marks a recursive invalidation.</summary>
    private const byte RecursiveInvalidation = 1;

    /// <summary>Marks periodic maintenance work.</summary>
    private const byte PeriodicInvalidation = 2;

    /// <summary>Marks recursive maintenance whose descendants remain periodic.</summary>
    private const byte PeriodicDescendants = 4;

    /// <summary>Queues a directory invalidation without accessing GTK from the watcher thread.</summary>
    /// <param name="folder">The watched folder, or null when all watches need reconciliation.</param>
    private void InvalidateFolder(string? folder)
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        if (folder is null)
        {
            _snapshots.ForgetTree(_root);
            _ = Interlocked.Exchange(ref _parentWatchInvalid, 1);
            _ = Interlocked.Exchange(ref _dirtyAll, 1);
        }
        else
        {
            QueueInvalidation(string.Equals(folder, _rootParent, StringComparison.Ordinal) ? _root : folder);
        }
    }

    /// <summary>Queues a recursive invalidation, promoting a pending descendant refresh if necessary.</summary>
    /// <param name="folder">The changed directory.</param>
    /// <param name="periodic">Whether this is periodic maintenance.</param>
    private void QueueInvalidation(string folder, bool periodic = false)
    {
        _snapshots.Invalidate(folder);
        QueueDirty(folder, (byte)(RecursiveInvalidation | (periodic ? PeriodicInvalidation | PeriodicDescendants : 0)));
    }

    /// <summary>Coalesces dirty work, preserving recursive and foreground requests.</summary>
    /// <param name="folder">The folder to refresh.</param>
    /// <param name="flags">The requested invalidation flags.</param>
    private void QueueDirty(string folder, byte flags) =>
        _ = _dirty.AddOrUpdate(
            folder,
            static (_, value) => value,
            static (_, existing, value) => MergeInvalidation(existing, value),
            flags);

    /// <summary>Applies coalesced changes from the GTK event pump.</summary>
    private void DrainInvalidations()
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        DrainWatchResults();
        EnsureRootParentWatch();
        CheckWatchedIdentities();
        QueueDueRetries();

        if (Interlocked.Exchange(ref _dirtyAll, 0) != 0)
        {
            QueueInvalidation(_root);
        }

        var processed = 0;
        foreach (var entry in _dirty)
        {
            if (processed >= RefreshBatchSize)
            {
                break;
            }

            var folder = entry.Key;
            if (_dirty.TryRemove(folder, out var flags) && _loaded.Contains(folder) && TryFindLoadedFolder(folder, out _))
            {
                var periodic = (flags & PeriodicInvalidation) != 0;
                if ((flags & RecursiveInvalidation) != 0)
                {
                    RebindSubtree(folder, (flags & PeriodicDescendants) != 0);
                }

                ProcessFolder(folder, periodic);
                processed++;
            }
        }

        DrainBackgroundRetries();
        DrainLinkRescans();
        DrainFolderRescans();
        FlushPreparedSnapshots();
        DrainSnapshotResults();
    }

    /// <summary>Watches the root's parent before scanning and retries a lost watch.</summary>
    private void EnsureRootParentWatch()
    {
        if (_rootParent is null || _monitor is null)
        {
            return;
        }

        if (Interlocked.Exchange(ref _parentWatchInvalid, 0) != 0)
        {
            RetireWatchTree(_rootParent);
            _parentWatched = false;
            _parentWatchAt = 0;
            _parentRebindPeriodic = false;
        }

        var foreground = _snapshotPending.ContainsValue(false);
        var now = Environment.TickCount64;
        if (now >= _parentWatchAt)
        {
            _parentWatchAt = now + RetryDelayMilliseconds;
        }
        else if (!foreground || !_watches.IsPending(_rootParent))
        {
            return;
        }

        RequestParentWatch(_rootParent, _monitor, foreground);
    }

    /// <summary>Requests the parent watch using the strongest pending priority.</summary>
    /// <param name="parent">The root's parent.</param>
    /// <param name="monitor">The tree's monitor.</param>
    /// <param name="foreground">Whether a foreground snapshot is pending.</param>
    private void RequestParentWatch(string parent, GtkFolderRootMonitor monitor, bool foreground)
    {
        if (!foreground && _parentRebindPeriodic != false)
        {
            if (!_parentWatched)
            {
                _parentRebindPeriodic = true;
            }

            _watches.Request(parent, monitor, periodic: true);
            return;
        }

        _watches.Request(parent, monitor);
    }

    /// <summary>Moves due retries into the coalesced invalidation queue.</summary>
    private void QueueDueRetries()
    {
        foreach (var folder in TakeDueRetries(_retryAt, int.MaxValue))
        {
            QueueInvalidation(folder);
        }

        foreach (var folder in TakeDueRetries(_foregroundSnapshotRetryAt, int.MaxValue))
        {
            QueueInvalidation(folder);
        }
    }

    /// <summary>Retries periodic snapshots and background watch preparations with bounded work.</summary>
    private void DrainBackgroundRetries()
    {
        foreach (var folder in TakeDueRetries(_periodicSnapshotRetryAt, RescanBatchSize))
        {
            if (_loaded.Contains(folder) && TryFindLoadedFolder(folder, out _))
            {
                ProcessFolder(folder, periodic: true);
            }
        }

        if (_monitor is null)
        {
            return;
        }

        foreach (var folder in TakeDueRetries(_backgroundWatchRetryAt, RescanBatchSize))
        {
            if (_loaded.Contains(folder) && !HasForegroundSnapshotPending(folder))
            {
                _watches.Request(folder, _monitor, periodic: true);
            }
        }
    }

    /// <summary>Reopens descendant watches after a possible same-path replacement.</summary>
    /// <param name="folder">The changed folder.</param>
    /// <param name="periodic">Whether this is periodic maintenance.</param>
    private void RebindSubtree(string folder, bool periodic)
    {
        QueueDescendantRefreshes(folder, periodic);
        RetireWatchTree(folder, preserveForeground: periodic);
    }

    /// <summary>Queues replacement scans for loaded descendants of a rebound folder.</summary>
    /// <param name="folder">The rebound folder.</param>
    /// <param name="periodic">Whether descendant refreshes are periodic maintenance.</param>
    private void QueueDescendantRefreshes(string folder, bool periodic)
    {
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
        foreach (var loaded in _loaded)
        {
            if (loaded.StartsWith(prefix, StringComparison.Ordinal))
            {
                QueueDirty(loaded, periodic ? PeriodicInvalidation : (byte)0);
            }
        }
    }

    /// <summary>Starts monitoring before scanning and retries transient failures.</summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="periodic">Whether the scan is background periodic work.</param>
    private void ProcessFolder(string folder, bool periodic = false)
    {
        var alreadyPending = _snapshotPending.TryGetValue(folder, out var previousPeriodic);
        if (!alreadyPending || !periodic)
        {
            _snapshotPending[folder] = periodic;
        }

        EnsureRootParentWatch();
        _ = _periodicSnapshotRetryAt.Remove(folder);
        if (_monitor is null || (alreadyPending && (periodic || !previousPeriodic) && _watchReady.Contains(folder)))
        {
            return;
        }

        _ = _watchReady.Remove(folder);
        _watches.Request(folder, _monitor, _snapshotPending[folder]);
    }

    /// <summary>Finds an already-populated folder without expanding new rows.</summary>
    /// <param name="folder">The loaded folder path.</param>
    /// <param name="iter">The matching row.</param>
    /// <returns>Whether the row is still present.</returns>
    private bool TryFindLoadedFolder(string folder, out UnsafeNativeMethods.TreeIter iter)
    {
        if (UnsafeNativeMethods.TreeModelIterFirst(_model, out iter) == 0)
        {
            return false;
        }

        var relative = Path.GetRelativePath(_root, folder);
        if (relative == ".")
        {
            return true;
        }

        if (relative == ".." || relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            return false;
        }

        var path = _root;
        foreach (var segment in relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            path = Path.Combine(path, segment);
            if (!FindChild(ref iter, path, out var child))
            {
                return false;
            }

            iter = child;
        }

        return true;
    }

    /// <summary>Delivers completed snapshots on the GTK owner thread.</summary>
    private void DrainSnapshotResults()
    {
        for (var count = 0; count < RefreshBatchSize; count++)
        {
            bool delivered;
            try
            {
                delivered = _snapshots.TryDeliver(ApplySnapshot);
            }
            finally
            {
                FinishSnapshotDelivery();
            }

            if (!delivered)
            {
                return;
            }
        }
    }

    /// <summary>Completes watcher and selection work after releasing the snapshot gate.</summary>
    private void FinishSnapshotDelivery()
    {
        foreach (var folder in _deferredUnwatch)
        {
            RetireWatchTree(folder);
        }

        _deferredUnwatch.Clear();
        foreach (var (folder, periodic) in _deferredSnapshotRequests)
        {
            if (_loaded.Contains(folder))
            {
                ProcessFolder(folder, periodic);
            }
        }

        _deferredSnapshotRequests.Clear();
        if (!_snapshotNeedsSelection)
        {
            return;
        }

        _snapshotNeedsSelection = false;
        SynchronizeCurrentFolder();
    }

    /// <summary>Applies a current snapshot to a row that still exists.</summary>
    /// <param name="result">The managed snapshot.</param>
    /// <param name="current">Whether no invalidation occurred during enumeration.</param>
    private void ApplySnapshot(GtkFolderSnapshotScheduler.Result result, bool current)
    {
        if (!_loaded.Contains(result.Folder) || !TryFindLoadedFolder(result.Folder, out var parent))
        {
            return;
        }

        if (!current)
        {
            ApplyStaleSnapshot(result);
            return;
        }

        result.Error?.Throw();
        if (!result.Success)
        {
            var retries = result.Periodic ? _periodicSnapshotRetryAt : _foregroundSnapshotRetryAt;
            _ = retries.TryAdd(result.Folder, Environment.TickCount64 + RetryDelayMilliseconds);
            return;
        }

        _ = _periodicSnapshotRetryAt.Remove(result.Folder);
        _ = _foregroundSnapshotRetryAt.Remove(result.Folder);
        UpdateLinkParent(result.Folder, result.HasLinks);

        var previous = _synchronizing;
        _synchronizing = true;
        _applyingSnapshot = true;
        try
        {
            _ = ReconcileChildren(ref parent, result.Paths);
        }
        finally
        {
            _synchronizing = previous;
            _applyingSnapshot = false;
        }

        if (previous)
        {
            return;
        }

        _snapshotNeedsSelection = true;
    }

    /// <summary>Retries a stale snapshot unless its retired foreground work has been replaced.</summary>
    /// <param name="result">The stale snapshot.</param>
    private void ApplyStaleSnapshot(GtkFolderSnapshotScheduler.Result result)
    {
        if (result.Retired && !result.Periodic && HasForegroundReplacement(result.Folder))
        {
            return;
        }

        _ = _deferredSnapshotRequests.TryAdd(result.Folder, result.Periodic);
    }

    /// <summary>Checks whether a retired foreground read already has a foreground replacement.</summary>
    /// <param name="folder">The retired folder.</param>
    /// <returns>Whether a replacement is pending in the tree or snapshot scheduler.</returns>
    private bool HasForegroundReplacement(string folder) =>
        (_dirty.TryGetValue(folder, out var flags) && (flags & PeriodicInvalidation) == 0) ||
        HasForegroundSnapshotPending(folder) ||
        _snapshots.HasQueuedForeground(folder);

    /// <summary>Retains unchanged rows and their subtrees while applying additions and removals.</summary>
    /// <param name="parent">The parent row.</param>
    /// <param name="paths">The sorted current child paths.</param>
    /// <returns>Whether the model changed.</returns>
    private bool ReconcileChildren(ref UnsafeNativeMethods.TreeIter parent, string[] paths)
    {
        HashSet<string> desired = [.. paths];
        HashSet<string> existing = [];
        var valid = UnsafeNativeMethods.TreeModelIterChildren(_model, out var child, ref parent) != 0;
        while (valid)
        {
            var path = GetFolder(ref child);
            _ = existing.Add(path);
            valid = UnsafeNativeMethods.TreeModelIterNext(_model, ref child) != 0;
        }

        var changed = InsertMissingChildren(ref parent, paths, existing);

        valid = UnsafeNativeMethods.TreeModelIterChildren(_model, out child, ref parent) != 0;
        while (valid)
        {
            var path = GetFolder(ref child);
            if (path.Length == 0 || desired.Contains(path))
            {
                valid = UnsafeNativeMethods.TreeModelIterNext(_model, ref child) != 0;
                continue;
            }

            ForgetSubtree(path);
            valid = UnsafeNativeMethods.TreeStoreRemove(_model, ref child) != 0;
            changed = true;
        }

        if (UnsafeNativeMethods.TreeModelIterChildren(_model, out var first, ref parent) != 0 && GetFolder(ref first).Length == 0)
        {
            _ = UnsafeNativeMethods.TreeStoreRemove(_model, ref first);
            changed = true;
        }

        return changed;
    }

    /// <summary>Inserts missing children with one forward scan over the sorted existing rows.</summary>
    /// <param name="parent">The parent row.</param>
    /// <param name="paths">The sorted desired paths.</param>
    /// <param name="existing">The existing child paths.</param>
    /// <returns>Whether any rows were inserted.</returns>
    private unsafe bool InsertMissingChildren(ref UnsafeNativeMethods.TreeIter parent, string[] paths, HashSet<string> existing)
    {
        var parentCopy = parent;
        var valid = UnsafeNativeMethods.TreeModelIterChildren(_model, out var child, ref parent) != 0;
        var changed = false;
        foreach (var path in paths)
        {
            if (existing.Contains(path))
            {
                continue;
            }

            while (valid)
            {
                var current = GetFolder(ref child);
                if (current.Length != 0 && string.CompareOrdinal(current, path) > 0)
                {
                    break;
                }

                valid = UnsafeNativeMethods.TreeModelIterNext(_model, ref child) != 0;
            }

            AddFolder(path, &parentCopy, valid ? &child : null);
            changed = true;
        }

        return changed;
    }

    /// <summary>Releases cached descendants and watches for a removed subtree.</summary>
    /// <param name="folder">The removed subtree root.</param>
    private void ForgetSubtree(string folder)
    {
        _deferredUnwatch.Add(folder);
        _snapshots.ForgetTree(folder);
        ForgetIdentities(folder);
        ForgetLinkParents(folder);
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
        _ = _loaded.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
        ForgetSubtreeEntries(_retryAt, folder, prefix);
        ForgetSubtreeEntries(_foregroundSnapshotRetryAt, folder, prefix);
        ForgetSubtreeEntries(_periodicSnapshotRetryAt, folder, prefix);
        ForgetSubtreeEntries(_backgroundWatchRetryAt, folder, prefix);
        ForgetSubtreeEntries(_deferredSnapshotRequests, folder, prefix);
    }
}
