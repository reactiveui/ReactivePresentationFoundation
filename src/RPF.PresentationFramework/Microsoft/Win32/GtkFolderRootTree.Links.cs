// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <content>Rechecks links whose targets can change outside the watched tree.</content>
internal sealed partial class GtkFolderRootTree
{
    /// <summary>Minimum time between scans for externally changed link targets.</summary>
    private const int LinkRescanMilliseconds = 2000;

    /// <summary>Limits scans from each periodic sweep per event-pump tick.</summary>
    private const int RescanBatchSize = 2;

    /// <summary>Minimum delay between sweeps for changes missed by filesystem notifications.</summary>
    private const int FolderRescanMilliseconds = 5000;

    /// <summary>Loaded directories whose snapshots contained visible links.</summary>
    private readonly HashSet<string> _linkParents = [];

    /// <summary>Pending link-parent checks, processed fairly independently of watcher events.</summary>
    private readonly Queue<string> _linkRescans = [];

    /// <summary>Loaded folders awaiting a periodic content check.</summary>
    private readonly Queue<string> _folderRescans = [];

    /// <summary>Earliest time to start a new link-parent sweep.</summary>
    private long _linkRescanAt;

    /// <summary>Earliest time to start another complete folder sweep.</summary>
    private long _folderRescanAt;

    /// <summary>Rechecks loaded folders for changes that a watcher cannot observe.</summary>
    private void DrainFolderRescans()
    {
        if (_folderRescans.Count == 0)
        {
            var now = Environment.TickCount64;
            if (now < _folderRescanAt || _loaded.Count == 0)
            {
                return;
            }

            _folderRescanAt = now + FolderRescanMilliseconds;
            foreach (var folder in _loaded)
            {
                _folderRescans.Enqueue(folder);
            }
        }

        for (var count = 0; count < RescanBatchSize && _folderRescans.TryDequeue(out var folder); count++)
        {
            // Link parents have their own more frequent sweep.
            if (!_linkParents.Contains(folder) && _loaded.Contains(folder) && TryFindLoadedFolder(folder, out _))
            {
                ProcessFolder(folder, periodic: true);
            }
        }
    }

    /// <summary>Records link presence only after a successful snapshot.</summary>
    /// <param name="folder">The enumerated directory.</param>
    /// <param name="hasLinks">Whether visible link entries were found.</param>
    private void UpdateLinkParent(string folder, bool hasLinks)
    {
        if (hasLinks)
        {
            _ = _linkParents.Add(folder);
        }
        else
        {
            _ = _linkParents.Remove(folder);
        }
    }

    /// <summary>Fairly rescans loaded link parents without rebinding unchanged watches.</summary>
    private void DrainLinkRescans()
    {
        if (_linkRescans.Count == 0)
        {
            var now = Environment.TickCount64;
            if (now < _linkRescanAt || _linkParents.Count == 0)
            {
                return;
            }

            StartLinkRescan(now);
        }

        for (var count = 0; count < RescanBatchSize && _linkRescans.TryDequeue(out var folder); count++)
        {
            if (_linkParents.Contains(folder) && _loaded.Contains(folder) && TryFindLoadedFolder(folder, out _))
            {
                ProcessFolder(folder, periodic: true);
            }
        }
    }

    /// <summary>Queues the current link parents for a new sweep.</summary>
    /// <param name="now">The current monotonic timestamp.</param>
    private void StartLinkRescan(long now)
    {
        _linkRescanAt = now + LinkRescanMilliseconds;
        foreach (var folder in _linkParents)
        {
            _linkRescans.Enqueue(folder);
        }
    }

    /// <summary>Forgets link-parent state below a removed row.</summary>
    /// <param name="folder">The removed subtree.</param>
    private void ForgetLinkParents(string folder)
    {
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";
        _ = _linkParents.RemoveWhere(path => string.Equals(path, folder, StringComparison.Ordinal) || path.StartsWith(prefix, StringComparison.Ordinal));
    }
}
