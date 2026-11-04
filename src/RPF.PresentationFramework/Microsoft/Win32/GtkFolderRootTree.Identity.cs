// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <content>Checks whether a watched path still names the same directory.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Minimum delay between identity sweeps.</summary>
    private const int IdentitySweepMilliseconds = 1000;

    /// <summary>Delay between full rebinds when identity sampling is unavailable.</summary>
    private const int IdentityFallbackMilliseconds = 5000;

    /// <summary>Known identities recorded before installing watchers.</summary>
    private readonly Dictionary<string, GtkFolderIdentity> _identities = [];

    /// <summary>Paths whose identity could not be read during the previous sweep.</summary>
    private readonly HashSet<string> _identityUnavailable = [];

    /// <summary>Paths awaiting identity verification on the GTK thread.</summary>
    private readonly Queue<string> _identityPending = [];

    /// <summary>Earliest time to start another sweep.</summary>
    private long _identitySweepAt;

    /// <summary>Whether identity queries are unsupported by the host.</summary>
    private bool _identityUnsupported;

    /// <summary>Records an initial identity before a watcher is installed.</summary>
    /// <param name="folder">The watched directory.</param>
    private void TrackIdentity(string folder)
    {
        if (_identityUnsupported || _identities.ContainsKey(folder))
        {
            return;
        }

        var status = GtkFolderIdentity.Get(folder, out var identity);
        if (status == GtkFolderIdentity.Status.Available)
        {
            _identities.Add(folder, identity);
        }
        else if (status == GtkFolderIdentity.Status.Unsupported)
        {
            _identityUnsupported = true;
        }
        else
        {
            _ = _identityUnavailable.Add(folder);
        }
    }

    /// <summary>Checks a bounded number of watched paths on each event-pump tick.</summary>
    private void CheckWatchedIdentities()
    {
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
            if (string.Equals(folder, _rootParent, StringComparison.Ordinal) || _loaded.Contains(folder))
            {
                CheckIdentity(folder);
            }
        }
    }

    /// <summary>Creates a bounded-work queue for the next identity sweep.</summary>
    /// <param name="now">The current monotonic timestamp.</param>
    private void StartIdentitySweep(long now)
    {
        _identitySweepAt = now + (_identityUnsupported ? IdentityFallbackMilliseconds : IdentitySweepMilliseconds);
        if (_rootParent is not null)
        {
            _identityPending.Enqueue(_rootParent);
        }

        if (_identityUnsupported)
        {
            if (_rootParent is null)
            {
                _identityPending.Enqueue(_root);
            }

            return;
        }

        foreach (var folder in _loaded)
        {
            _identityPending.Enqueue(folder);
        }
    }

    /// <summary>Queues a rebind when a directory's identity changes or returns.</summary>
    /// <param name="folder">The watched directory.</param>
    private void CheckIdentity(string folder)
    {
        GtkFolderIdentity identity = default;
        var status = _identityUnsupported ? GtkFolderIdentity.Status.Unsupported : GtkFolderIdentity.Get(folder, out identity);
        if (status == GtkFolderIdentity.Status.Unsupported)
        {
            HandleUnsupportedIdentity(folder);
            return;
        }

        if (status != GtkFolderIdentity.Status.Available)
        {
            if (_identityUnavailable.Add(folder))
            {
                RebindChangedIdentity(folder);
            }

            return;
        }

        var returned = _identityUnavailable.Remove(folder);
        if (_identities.TryGetValue(folder, out var previous) && previous == identity && !returned)
        {
            return;
        }

        _identities[folder] = identity;
        RebindChangedIdentity(folder);
    }

    /// <summary>Falls back to one complete rebind per sweep when identity is unavailable.</summary>
    /// <param name="folder">The path being checked.</param>
    private void HandleUnsupportedIdentity(string folder)
    {
        if (!_identityUnsupported)
        {
            _identityUnsupported = true;
            RebindChangedIdentity(_rootParent ?? _root);
        }
        else if (string.Equals(folder, _rootParent ?? _root, StringComparison.Ordinal))
        {
            RebindChangedIdentity(folder);
        }
    }

    /// <summary>Invalidates a replaced path and, for the parent, its old watch.</summary>
    /// <param name="folder">The changed directory.</param>
    private void RebindChangedIdentity(string folder)
    {
        if (string.Equals(folder, _rootParent, StringComparison.Ordinal))
        {
            _monitor?.ForgetTree(folder);
            _parentWatched = false;
            _parentWatchAt = 0;
            QueueInvalidation(_root);
        }
        else
        {
            QueueInvalidation(folder);
        }
    }

    /// <summary>Forgets identity state for an obsolete subtree.</summary>
    /// <param name="folder">The removed subtree root.</param>
    private void ForgetIdentities(string folder)
    {
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
        List<string> removed = [];
        foreach (var path in _identities.Keys)
        {
            if (string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal))
            {
                removed.Add(path);
            }
        }

        foreach (var path in removed)
        {
            _ = _identities.Remove(path);
        }

        _ = _identityUnavailable.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
    }
}
