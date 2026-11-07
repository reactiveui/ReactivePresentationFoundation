// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Stages detached folder startup in WPF preparation order.</summary>
internal static class FolderDialogStartupPreparation
{
    /// <summary>Prepares hints, root, name and shortcuts while the caller pumps its dispatcher.</summary>
    /// <param name="request">The captured startup inputs and owner-thread callbacks.</param>
    /// <param name="prepared">The resulting folder and shortcuts.</param>
    /// <param name="resolvedRoot">The existing root, if any.</param>
    /// <returns>Whether all stages completed before closure.</returns>
    internal static bool Run(
        FolderDialogStartupRequest request,
        out FolderDialogPreflightResult? prepared,
        out string? resolvedRoot)
    {
        prepared = null;
        resolvedRoot = null;
        using var hints = new FolderDialogPreflight(request.Snapshot, request.History, resolveDirectory: request.ResolveDirectory, ownerClosed: request.OwnerClosed);
        FolderDialogPreflightResult? hintResult = null;
        if (!request.Wait(() => hints.TryTake(out hintResult)) || hintResult is null || request.OwnerClosed.IsCancellationRequested)
        {
            return false;
        }

        if (!PrepareRoot(request, out resolvedRoot))
        {
            return false;
        }

        UnixFileSystemPath.Validate(FolderDialogNameSyntax.InitialName(request.Name));
        if (request.OwnerClosed.IsCancellationRequested)
        {
            return false;
        }

        var places = request.Snapshot.WithPlaces(request.GetPlaces(), request.OwnerClosed);
        if (request.OwnerClosed.IsCancellationRequested)
        {
            return false;
        }

        using var shortcuts = new FolderDialogPreflight(places, request.History, resolvePlace: request.ResolvePlace, ownerClosed: request.OwnerClosed);
        FolderDialogPreflightResult? placeResult = null;
        if (!request.Wait(() => shortcuts.TryTake(out placeResult)) || placeResult is null || request.OwnerClosed.IsCancellationRequested)
        {
            return false;
        }

        prepared = new(hintResult.InitialDirectory, placeResult.Places);
        return true;
    }

    /// <summary>Resolves the root before name and shortcut preparation.</summary>
    /// <param name="request">The captured inputs and owner-thread wait.</param>
    /// <param name="resolvedRoot">The existing root, if any.</param>
    /// <returns>Whether root preparation completed before closure.</returns>
    private static bool PrepareRoot(FolderDialogStartupRequest request, out string? resolvedRoot)
    {
        resolvedRoot = null;
        var anchored = request.Snapshot.AnchorRoot(request.Root);
        if (anchored is null)
        {
            return !request.OwnerClosed.IsCancellationRequested;
        }

        using var probe = new FolderDialogRootProbe(anchored, request.ResolveRoot);
        string? found = null;
        if (!request.Wait(() => probe.TryTake(out found)) || request.OwnerClosed.IsCancellationRequested)
        {
            return false;
        }

        resolvedRoot = found;
        return true;
    }
}
