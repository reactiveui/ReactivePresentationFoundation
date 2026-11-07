// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Owner-thread inputs and detached worker operations for folder startup.</summary>
/// <param name="Snapshot">The captured hint and working-directory values.</param>
/// <param name="Root">The navigation root hint.</param>
/// <param name="Name">The folder-name hint.</param>
/// <param name="GetPlaces">Reads the caller-owned collection on the owner thread.</param>
/// <param name="History">The folder history service.</param>
/// <param name="Wait">Pumps until a result is ready, or returns false on closure.</param>
/// <param name="OwnerClosed">Signals that later stages should not begin.</param>
internal sealed record FolderDialogStartupRequest(
    FolderDialogPreflightSnapshot Snapshot,
    string? Root,
    string Name,
    Func<IList<FileDialogCustomPlace>?> GetPlaces,
    FolderDialogHistory History,
    Func<Func<bool>, bool> Wait,
    CancellationToken OwnerClosed)
{
    /// <summary>Gets an optional hint resolver for tests.</summary>
    internal Func<string?, string, string?>? ResolveDirectory { get; init; }

    /// <summary>Gets an optional root resolver for tests.</summary>
    internal Func<string, string?>? ResolveRoot { get; init; }

    /// <summary>Gets an optional shortcut resolver for tests.</summary>
    internal Func<FolderDialogPlaceSnapshot, string, string?>? ResolvePlace { get; init; }

    /// <summary>Gets an optional owner-thread dispatcher shutdown check.</summary>
    internal Func<bool>? StopRequested { get; init; }
}
