// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Schedules background refreshes separately from user-requested folder reads.</summary>
internal static class FolderTreePeriodicRefresh
{
    /// <summary>Requests periodic snapshots for all loaded folders.</summary>
    /// <param name="snapshots">The owning tree's snapshot scheduler.</param>
    /// <param name="loadedFolders">The folders currently loaded in the tree.</param>
    internal static void Request(GtkFolderSnapshotScheduler snapshots, IEnumerable<string> loadedFolders)
    {
        foreach (var folder in loadedFolders)
        {
            snapshots.Request(folder, periodic: true);
        }
    }
}
