// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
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

    /// <summary>Invokes acceptance on the owner thread while its owner remains open.</summary>
    /// <param name="names">The tentative selection.</param>
    /// <param name="accept">The selection callback.</param>
    /// <param name="ownerClosed">The token that signals committed owner closure.</param>
    /// <returns>Whether the selection was accepted before closure.</returns>
    internal static bool TryPublish(string[] names, Func<string[], bool> accept, CancellationToken ownerClosed)
    {
        ArgumentNullException.ThrowIfNull(accept);
        return !ownerClosed.IsCancellationRequested && accept(names) && !ownerClosed.IsCancellationRequested;
    }

    /// <summary>Publishes a tentative selection and remembers it only after it is accepted.</summary>
    /// <param name="client">The identifier captured before the dialog is shown.</param>
    /// <param name="names">The tentative selection.</param>
    /// <param name="accept">The selection callback.</param>
    /// <param name="ownerClosed">The token that signals committed owner closure.</param>
    /// <returns>Whether the selection was accepted.</returns>
    internal bool TryAccept(Guid? client, string[] names, Func<string[], bool> accept, CancellationToken ownerClosed = default)
    {
        if (!TryPublish(names, accept, ownerClosed))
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

        Remember(value, names[0]);
    }

    /// <summary>Records the first accepted folder for an explicit client.</summary>
    /// <param name="client">The explicit client identifier.</param>
    /// <param name="folder">The first accepted folder.</param>
    internal void Remember(Guid client, string folder)
    {
        _directories[client] = folder;
        _persistent?.Write(client, folder);
    }

    /// <summary>Chooses an existing initial folder, remembered folder, or default, in that order.</summary>
    /// <param name="client">The explicit client identifier, or null.</param>
    /// <param name="initial">The explicit initial directory.</param>
    /// <param name="fallback">The default directory.</param>
    /// <returns>The absolute directory path, or null when no hint exists.</returns>
    internal string? ChooseInitial(Guid? client, string initial, string fallback) =>
        ChooseInitial(client, initial, fallback, UnixFileSystemPath.ResolveDirectoryHint);

    /// <summary>Chooses a hint with a caller-supplied resolver and cancellation between reads.</summary>
    /// <param name="client">The captured client identifier.</param>
    /// <param name="initial">The captured initial directory.</param>
    /// <param name="fallback">The captured default directory.</param>
    /// <param name="resolve">The directory resolver.</param>
    /// <param name="cancelled">Whether further filesystem work should stop.</param>
    /// <returns>The first existing directory, or null.</returns>
    internal string? ChooseInitial(Guid? client, string initial, string fallback, Func<string?, string?> resolve, Func<bool>? cancelled = null)
    {
        if (IsCancelled(cancelled))
        {
            return null;
        }

        var candidate = resolve(FolderDialogNameSyntax.InitialName(initial));
        if (candidate is not null)
        {
            return candidate;
        }

        if (IsCancelled(cancelled))
        {
            return null;
        }

        var remembered = ReadRemembered(client, cancelled);

        if (IsCancelled(cancelled))
        {
            return null;
        }

        candidate = resolve(remembered);
        return candidate ?? (IsCancelled(cancelled) ? null : resolve(FolderDialogNameSyntax.InitialName(fallback)));
    }

    /// <summary>Checks whether further startup work was cancelled.</summary>
    /// <param name="cancelled">The optional cancellation check.</param>
    /// <returns>Whether the request was cancelled.</returns>
    private static bool IsCancelled(Func<bool>? cancelled) => cancelled?.Invoke() == true;

    /// <summary>Reads the persisted or in-memory folder for a client.</summary>
    /// <param name="client">The explicit client identifier.</param>
    /// <param name="cancelled">Whether the requesting dialog has abandoned the read.</param>
    /// <returns>The remembered directory, or null.</returns>
    private string? ReadRemembered(Guid? client, Func<bool>? cancelled)
    {
        var remembered = _persistent?.Read(client, cancelled);
        if (IsCancelled(cancelled))
        {
            return null;
        }

        if (remembered is null && client is Guid value)
        {
            _ = _directories.TryGetValue(value, out remembered);
        }

        return remembered;
    }
}
