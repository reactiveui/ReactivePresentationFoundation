// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <content>Consumes asynchronous identity brackets and detects path replacement.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Minimum delay between identity sweeps.</summary>
    private const int IdentitySweepMilliseconds = 1000;

    /// <summary>Delay between full rebinds when identity sampling is unavailable.</summary>
    private const int IdentityFallbackMilliseconds = 5000;

    /// <summary>Last identities accepted on the GTK owner thread.</summary>
    private readonly Dictionary<string, GtkFolderIdentity> _identities = [];

    /// <summary>Paths whose identity was temporarily unavailable.</summary>
    private readonly HashSet<string> _identityUnavailable = [];

    /// <summary>Paths awaiting asynchronous verification.</summary>
    private readonly Queue<string> _identityPending = [];

    /// <summary>Paths requiring a snapshot once their watch preparation completes, with their periodic flags.</summary>
    private readonly Dictionary<string, bool> _snapshotPending = [];

    /// <summary>Paths whose latest watch bracket completed successfully.</summary>
    private readonly HashSet<string> _watchReady = [];

    /// <summary>Earliest time to start another sweep.</summary>
    private long _identitySweepAt;

    /// <summary>Whether identity queries are unsupported by the host.</summary>
    private bool _identityUnsupported;

    /// <summary>Whether the pending parent-watch recovery is periodic maintenance.</summary>
    private bool? _parentRebindPeriodic;

    /// <summary>Queues a bounded number of identity brackets on each event-pump tick.</summary>
    private void CheckWatchedIdentities()
    {
        if (_monitor is null)
        {
            return;
        }

        var now = Environment.TickCount64;
        if (_identityPending.Count == 0)
        {
            if (now < _identitySweepAt)
            {
                return;
            }

            StartIdentitySweep(now);
        }

        for (var count = 0; count < RefreshBatchSize && _identityPending.TryDequeue(out var folder); count++)
        {
            if (_loaded.Contains(folder) && !HasForegroundSnapshotPending(folder))
            {
                _watches.Request(folder, _monitor, periodic: true);
            }
        }
    }

    /// <summary>Creates a fair queue for the next asynchronous identity sweep.</summary>
    /// <param name="now">The current monotonic timestamp.</param>
    private void StartIdentitySweep(long now)
    {
        _identitySweepAt = now + (_identityUnsupported ? IdentityFallbackMilliseconds : IdentitySweepMilliseconds);
        if (_identityUnsupported)
        {
            // Identity-less filesystems still need periodic complete watcher rebinding.
            RebindChangedIdentity(_rootParent ?? _root, periodic: true);
            return;
        }

        foreach (var folder in _loaded)
        {
            _identityPending.Enqueue(folder);
        }
    }

    /// <summary>Applies managed watch completions without making filesystem calls on GTK.</summary>
    private void DrainWatchResults()
    {
        for (var count = 0; count < RefreshBatchSize && _watches.TryTake(out var result); count++)
        {
            ApplyWatchResult(result);
        }
    }

    /// <summary>Accepts one live watch completion on the owner thread.</summary>
    /// <param name="result">The completed watch bracket.</param>
    private void ApplyWatchResult(GtkFolderWatchScheduler.Result result)
    {
        var folder = result.Folder;
        var parent = string.Equals(folder, _rootParent, StringComparison.Ordinal);
        if (!parent && !_loaded.Contains(folder))
        {
            return;
        }

        result.Error?.Throw();
        var accepted = AcceptIdentityBracket(result);
        ConfirmAcceptedWatch(result, accepted);

        if (!accepted)
        {
            _ = _watchReady.Remove(folder);
            RebindChangedIdentity(folder, result.Periodic);
            return;
        }

        if (parent)
        {
            ApplyParentWatchResult(result);
            return;
        }

        _ = _watchReady.Add(folder);
        UpdateWatchRetry(folder, result.Watched);
    }

    /// <summary>Marks an installed watch reusable only after a verified identity bracket.</summary>
    /// <param name="result">The completed watch preparation.</param>
    /// <param name="accepted">Whether the owner accepted the bracket.</param>
    private void ConfirmAcceptedWatch(GtkFolderWatchScheduler.Result result, bool accepted)
    {
        if (result.Generation is not { } generation)
        {
            return;
        }

        _monitor?.ConfirmWatch(
            result.Folder,
            generation,
            accepted && result.Watched &&
            result.BeforeStatus == GtkFolderIdentity.Status.Available &&
            result.AfterStatus == GtkFolderIdentity.Status.Available);
    }

    /// <summary>Applies a completed parent watch bracket.</summary>
    /// <param name="result">The parent watch result.</param>
    private void ApplyParentWatchResult(GtkFolderWatchScheduler.Result result)
    {
        if (result.Watched && !_parentWatched)
        {
            QueueInvalidation(_root, _parentRebindPeriodic ?? result.Periodic);
        }

        _parentWatched = result.Watched;
        if (!result.Watched)
        {
            return;
        }

        _parentRebindPeriodic = null;
    }

    /// <summary>Schedules the appropriate retry after watch preparation.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <param name="watched">Whether watch preparation succeeded.</param>
    private void UpdateWatchRetry(string folder, bool watched)
    {
        if (watched)
        {
            _ = _retryAt.Remove(folder);
            _ = _backgroundWatchRetryAt.Remove(folder);
        }
        else
        {
            // A background bracket can repair a missing watch without generating foreground scans.
            var retries = HasForegroundSnapshotPending(folder) ? _retryAt : _backgroundWatchRetryAt;
            _ = retries.TryAdd(folder, Environment.TickCount64 + RetryDelayMilliseconds);
        }
    }

    /// <summary>Checks whether the folder needs a foreground snapshot after watch setup.</summary>
    /// <param name="folder">The watched folder.</param>
    /// <returns>Whether a foreground scan is pending.</returns>
    private bool HasForegroundSnapshotPending(string folder) =>
        _snapshotPending.TryGetValue(folder, out var periodic) && !periodic;

    /// <summary>Accepts a stable bracket and rejects replacement observed before or during setup.</summary>
    /// <param name="result">The completed bracket.</param>
    /// <returns>Whether the prepared watcher can precede a snapshot.</returns>
    private bool AcceptIdentityBracket(GtkFolderWatchScheduler.Result result)
    {
        if (result.BeforeStatus == GtkFolderIdentity.Status.Unsupported || result.AfterStatus == GtkFolderIdentity.Status.Unsupported)
        {
            if (!_identityUnsupported)
            {
                _identityUnsupported = true;
                _identitySweepAt = Environment.TickCount64 + IdentityFallbackMilliseconds;
            }

            return true;
        }

        return AcceptSupportedIdentity(result);
    }

    /// <summary>Checks stable supported identities against the previous accepted sample.</summary>
    /// <param name="result">The completed watch bracket.</param>
    /// <returns>Whether the watched identity remains unchanged.</returns>
    private bool AcceptSupportedIdentity(GtkFolderWatchScheduler.Result result)
    {
        var folder = result.Folder;
        var stable = result.BeforeStatus == result.AfterStatus &&
            (result.AfterStatus != GtkFolderIdentity.Status.Available || result.BeforeIdentity == result.AfterIdentity);
        if (result.AfterStatus != GtkFolderIdentity.Status.Available)
        {
            var changed = _identityUnavailable.Add(folder) && _identities.ContainsKey(folder);
            return stable && !changed;
        }

        var returned = _identityUnavailable.Remove(folder);
        var replaced = _identities.TryGetValue(folder, out var previous) && previous != result.BeforeIdentity;
        _identities[folder] = result.AfterIdentity;
        return stable && !returned && !replaced;
    }

    /// <summary>Starts scans only after the relevant watch preparations have completed.</summary>
    private void FlushPreparedSnapshots()
    {
        if (_rootParent is not null && _watches.IsPending(_rootParent))
        {
            return;
        }

        List<string> ready = [];
        foreach (var folder in _snapshotPending.Keys)
        {
            if (_watchReady.Contains(folder) && !_watches.IsPending(folder) &&
                !(_dirty.TryGetValue(folder, out var dirty) && (dirty & PeriodicInvalidation) == 0))
            {
                ready.Add(folder);
            }
        }

        foreach (var folder in ready)
        {
            _ = _snapshotPending.Remove(folder, out var periodic);
            _ = _watchReady.Remove(folder);
            if (_loaded.Contains(folder))
            {
                _snapshots.Request(folder, periodic);
            }
        }
    }

    /// <summary>Invalidates a replaced path and, for the parent, its old watch.</summary>
    /// <param name="folder">The changed directory.</param>
    /// <param name="periodic">Whether the rebind is periodic maintenance.</param>
    private void RebindChangedIdentity(string folder, bool periodic)
    {
        if (string.Equals(folder, _rootParent, StringComparison.Ordinal))
        {
            if (!periodic || _parentRebindPeriodic is null)
            {
                _parentRebindPeriodic = periodic;
            }

            RetireWatchTree(folder, preserveForeground: periodic);
            _parentWatched = false;
            _parentWatchAt = 0;
            QueueInvalidation(_root, periodic);
        }
        else
        {
            QueueInvalidation(folder, periodic);
        }
    }

    /// <summary>Forgets identity state for an obsolete subtree.</summary>
    /// <param name="folder">The removed subtree root.</param>
    private void ForgetIdentities(string folder)
    {
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
        ForgetSubtreeEntries(_identities, folder, prefix);
        ForgetSubtreeEntries(_snapshotPending, folder, prefix);
        _ = _identityUnavailable.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
        _ = _watchReady.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
    }
}
