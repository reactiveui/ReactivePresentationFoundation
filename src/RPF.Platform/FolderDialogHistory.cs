// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Remembers accepted folder locations for explicit client identifiers.</summary>
internal sealed class FolderDialogHistory
{
    /// <summary>The most recently accepted folder for each client identifier.</summary>
    private readonly ConcurrentDictionary<Guid, string> _directories = new();

    /// <summary>The optional persistent store for platform dialogs.</summary>
    private readonly DialogClientStateStore? _persistent;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogHistory"/> class.</summary>
    /// <param name="persistent">The store to use for accepted folders.</param>
    internal FolderDialogHistory(DialogClientStateStore? persistent = null) => _persistent = persistent;

    /// <summary>Publishes a tentative selection and remembers it only after it is accepted.</summary>
    /// <param name="client">The identifier captured before the dialog is shown.</param>
    /// <param name="names">The tentative selection.</param>
    /// <param name="accept">The selection callback.</param>
    /// <param name="ownerClosed">The token that signals committed owner closure.</param>
    /// <returns>Whether the selection was accepted.</returns>
    internal bool TryAccept(Guid? client, string[] names, Func<string[], bool> accept, CancellationToken ownerClosed = default)
    {
        ArgumentNullException.ThrowIfNull(accept);
        if (ownerClosed.IsCancellationRequested || !accept(names) || ownerClosed.IsCancellationRequested)
        {
            return false;
        }

        Remember(client, names);
        return true;
    }

    /// <summary>Records the first path of an accepted nonempty selection.</summary>
    /// <param name="client">The explicit client identifier, or null.</param>
    /// <param name="names">The accepted selection.</param>
    internal void Remember(Guid? client, string[] names)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (client is not Guid value || names.Length == 0)
        {
            return;
        }

        _directories[value] = names[0];
        _persistent?.Write(value, names[0]);
    }

    /// <summary>Chooses an existing initial folder, remembered folder, or default, in that order.</summary>
    /// <param name="client">The explicit client identifier, or null.</param>
    /// <param name="initial">The explicit initial directory.</param>
    /// <param name="fallback">The default directory.</param>
    /// <returns>The absolute directory path, or null when no hint exists.</returns>
    internal string? ChooseInitial(Guid? client, string initial, string fallback)
    {
        if (DirectoryExists(initial))
        {
            return Path.GetFullPath(initial);
        }

        var remembered = _persistent?.Read(client);
        if (remembered is null && client is Guid value)
        {
            _ = _directories.TryGetValue(value, out remembered);
        }

        if (DirectoryExists(remembered))
        {
            return Path.GetFullPath(remembered);
        }

        return DirectoryExists(fallback) ? Path.GetFullPath(fallback) : null;
    }

    /// <summary>Checks a used directory without allowing lossy Unix path conversion.</summary>
    /// <param name="path">The directory path, if any.</param>
    /// <returns>Whether the directory exists.</returns>
    private static bool DirectoryExists([NotNullWhen(true)] string? path)
    {
        UnixFileSystemPath.Validate(path);
        return Directory.Exists(path);
    }
}
