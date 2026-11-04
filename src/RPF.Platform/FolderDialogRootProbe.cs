// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Checks a folder root on the bounded snapshot workers.</summary>
internal sealed class FolderDialogRootProbe : IDisposable
{
    /// <summary>The bounded scheduler owning this one-shot probe.</summary>
    private readonly GtkFolderSnapshotScheduler _scheduler;

    /// <summary>The injected filesystem operation.</summary>
    private readonly Func<string, bool> _exists;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogRootProbe"/> class.</summary>
    /// <param name="root">The absolute root path.</param>
    /// <param name="exists">An optional filesystem operation for testing.</param>
    internal FolderDialogRootProbe(string root, Func<string, bool>? exists = null)
    {
        _exists = exists ?? Directory.Exists;
        _scheduler = new(Read, false);
        _scheduler.Request(root);
    }

    /// <inheritdoc />
    public void Dispose() => _scheduler.Dispose();

    /// <summary>Consumes the result on the owning thread when it is ready.</summary>
    /// <param name="exists">Whether the root existed at the time of the check.</param>
    /// <returns>Whether the probe completed.</returns>
    internal bool TryTake(out bool exists)
    {
        var found = false;
        var completed = _scheduler.TryDeliver((result, current) =>
        {
            result.Error?.Throw();
            found = current && result.Success;
        });
        exists = found;
        return completed;
    }

    /// <summary>Adapts the existence check to the snapshot scheduler.</summary>
    /// <param name="folder">The root path.</param>
    /// <param name="showHidden">The unused visibility option.</param>
    /// <param name="paths">The empty snapshot.</param>
    /// <param name="hasLinks">The unused link flag.</param>
    /// <returns>Whether the folder exists.</returns>
    private bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
    {
        paths = [];
        hasLinks = false;
        return _exists(folder);
    }
}
