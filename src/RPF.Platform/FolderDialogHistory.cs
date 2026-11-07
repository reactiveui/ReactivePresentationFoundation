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
    private readonly ConcurrentDictionary<Guid, CacheState> _directories = new();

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
        var state = Acquire(client);
        lock (state.Gate)
        {
            state.Directory = folder;
            state.Clock++;
            state.WriteVersion++;
            state.PendingWrites++;
        }

        try
        {
            _persistent?.Write(client, folder);
        }
        finally
        {
            lock (state.Gate)
            {
                state.PendingWrites--;
            }

            Release(client, state);
        }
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

        var defaultHint = FolderDialogNameSyntax.InitialName(fallback);
        var defaultDirectory = string.IsNullOrEmpty(defaultHint) ? null : resolve(defaultHint);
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
        return candidate ?? (IsCancelled(cancelled) ? null : defaultDirectory);
    }

    /// <summary>Checks whether a sample was isolated from other history operations.</summary>
    /// <param name="state">The locked client state.</param>
    /// <param name="remembered">The stored sample.</param>
    /// <param name="eligible">Whether no operation was pending when the read began.</param>
    /// <param name="version">The sequence assigned to the read.</param>
    /// <returns>Whether the sample can replace the fallback.</returns>
    private static bool CanCache(CacheState state, string? remembered, bool eligible, long version) =>
        remembered is not null && eligible && state.PendingWrites == 0 && state.PendingReads == 1 && version == state.Clock;

    /// <summary>Checks whether a local accepted write overlaps a persisted read.</summary>
    /// <param name="state">The locked client state.</param>
    /// <param name="writePending">Whether a write was in progress when the read began.</param>
    /// <param name="writeVersion">The local write generation captured before storage access.</param>
    /// <returns>Whether the accepted local directory takes precedence.</returns>
    private static bool PreferLocal(CacheState state, bool writePending, long writeVersion) =>
        state.Directory is not null && (writePending || state.PendingWrites != 0 || writeVersion != state.WriteVersion);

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
        if (client is not Guid value)
        {
            return null;
        }

        var state = Acquire(value);
        try
        {
            long version;
            long writeVersion;
            bool eligible;
            bool writePending;
            lock (state.Gate)
            {
                version = ++state.Clock;
                writeVersion = state.WriteVersion;
                writePending = state.PendingWrites != 0;
                eligible = state.PendingWrites == 0 && state.PendingReads == 0;
                state.PendingReads++;
            }

            try
            {
                var remembered = _persistent?.Read(client, cancelled);
                lock (state.Gate)
                {
                    if (IsCancelled(cancelled))
                    {
                        return null;
                    }

                    if (PreferLocal(state, writePending, writeVersion))
                    {
                        return state.Directory;
                    }

                    if (CanCache(state, remembered, eligible, version))
                    {
                        state.Directory = remembered;
                    }

                    return remembered ?? state.Directory;
                }
            }
            finally
            {
                lock (state.Gate)
                {
                    state.PendingReads--;
                }
            }
        }
        finally
        {
            Release(value, state);
        }
    }

    /// <summary>Retains a client's cache state until its operation has completed.</summary>
    /// <param name="client">The history client.</param>
    /// <returns>The retained state.</returns>
    private CacheState Acquire(Guid client)
    {
        while (true)
        {
            var state = _directories.GetOrAdd(client, static _ => new());
            lock (state.Gate)
            {
                if (_directories.TryGetValue(client, out var current) && ReferenceEquals(current, state))
                {
                    state.Active++;
                    return state;
                }
            }
        }
    }

    /// <summary>Discards idle states that have never retained a directory.</summary>
    /// <param name="client">The history client.</param>
    /// <param name="state">The state retained by the operation.</param>
    private void Release(Guid client, CacheState state)
    {
        lock (state.Gate)
        {
            state.Active--;
            if (state.Active == 0 && state.Directory is null)
            {
                _ = _directories.TryRemove(client, out _);
            }
        }
    }

    /// <summary>Orders cached observations and writes for one client without holding a lock during I/O.</summary>
    private sealed class CacheState
    {
        /// <summary>Gets the lock protecting the cache state.</summary>
        internal Lock Gate { get; } = new();

        /// <summary>Gets or sets the last accepted or observed directory.</summary>
        internal string? Directory { get; set; }

        /// <summary>Gets or sets the next observation sequence.</summary>
        internal long Clock { get; set; }

        /// <summary>Gets or sets the generation of locally accepted writes.</summary>
        internal long WriteVersion { get; set; }

        /// <summary>Gets or sets the number of writes not yet completed.</summary>
        internal int PendingWrites { get; set; }

        /// <summary>Gets or sets the number of reads not yet completed.</summary>
        internal int PendingReads { get; set; }

        /// <summary>Gets or sets the number of operations retaining this state.</summary>
        internal int Active { get; set; }
    }
}
