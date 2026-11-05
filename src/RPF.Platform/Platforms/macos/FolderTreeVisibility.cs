// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>Synchronizes loaded folder snapshots with the panel's hidden-file setting.</summary>
internal static class FolderTreeVisibility
{
    /// <summary>Invalidates old snapshots and requests updated loaded folders when visibility changes.</summary>
    /// <param name="snapshots">The folder snapshot scheduler.</param>
    /// <param name="showHidden">The panel's current hidden-file setting.</param>
    /// <param name="loadedFolders">Paths currently loaded in the tree.</param>
    internal static void Refresh(GtkFolderSnapshotScheduler snapshots, bool showHidden, IEnumerable<string> loadedFolders)
    {
        if (!snapshots.SetShowHidden(showHidden))
        {
            return;
        }

        foreach (var folder in loadedFolders)
        {
            snapshots.Request(folder);
        }
    }
}
