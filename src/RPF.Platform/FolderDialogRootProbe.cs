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
    private readonly Func<string, Func<bool>, string?> _resolve;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogRootProbe"/> class.</summary>
    /// <param name="root">The absolute root path.</param>
    /// <param name="resolve">An optional filesystem operation for testing.</param>
    internal FolderDialogRootProbe(string root, Func<string, string?>? resolve = null)
        : this(root, resolve is null ? Resolve : (path, _) => resolve(path))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FolderDialogRootProbe"/> class with a cancellable resolver.</summary>
    /// <param name="root">The absolute root path.</param>
    /// <param name="resolve">The cancellable filesystem operation.</param>
    internal FolderDialogRootProbe(string root, Func<string, Func<bool>, string?> resolve)
    {
        _resolve = resolve;
        _scheduler = new(Read, false);
        _scheduler.Request(root);
    }

    /// <inheritdoc />
    public void Dispose() => _scheduler.Dispose();

    /// <summary>Consumes the result on the owning thread when it is ready.</summary>
    /// <param name="root">The resolved root, or null when it was unavailable.</param>
    /// <returns>Whether the probe completed.</returns>
    internal bool TryTake(out string? root)
    {
        string? found = null;
        var completed = _scheduler.TryDeliver((result, current) =>
        {
            result.Error?.Throw();
            found = current && result.Success ? result.Paths[0] : null;
        });
        root = found;
        return completed;
    }

    /// <summary>Resolves existing parent components without blocking the panel thread.</summary>
    /// <param name="folder">The anchored root path.</param>
    /// <param name="isCancelled">Reports whether the probe was retired.</param>
    /// <returns>The filesystem-aware root, or null when unavailable.</returns>
    private static string? Resolve(string folder, Func<bool> isCancelled)
    {
        var resolved = UnixFileSystemPath.ResolveEntryCancellable(folder, null, isCancelled);
        return resolved is not null && !isCancelled() && Directory.Exists(resolved) ? resolved : null;
    }

    /// <summary>Adapts the existence check to the snapshot scheduler.</summary>
    /// <param name="folder">The root path.</param>
    /// <param name="showHidden">The unused visibility option.</param>
    /// <param name="isCancelled">Reports whether the probe was retired.</param>
    /// <param name="paths">The resolved root, when available.</param>
    /// <param name="hasLinks">The unused link flag.</param>
    /// <returns>Whether the folder exists.</returns>
    private bool Read(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
    {
        hasLinks = false;
        var root = _resolve(folder, isCancelled);
        if (isCancelled())
        {
            paths = [];
            return false;
        }

        paths = root is null ? [] : [root];
        return root is not null;
    }
}
