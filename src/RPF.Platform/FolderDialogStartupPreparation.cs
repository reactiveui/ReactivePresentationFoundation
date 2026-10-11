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
        if (!request.Wait(() => hints.TryTake(out hintResult)) || hintResult is null || IsStopping(request))
        {
            return false;
        }

        if (!PrepareRoot(request, out resolvedRoot))
        {
            return false;
        }

        UnixFileSystemPath.Validate(FolderDialogNameSyntax.InitialName(request.Name));
        if (IsStopping(request))
        {
            return false;
        }

        if (!PreparePlaces(request, out var places))
        {
            return false;
        }

        prepared = new(hintResult.InitialDirectory, places);
        return true;
    }

    /// <summary>Enumerates places on the owner thread and resolves each before advancing.</summary>
    /// <param name="request">The startup inputs and owner-thread callbacks.</param>
    /// <param name="paths">The usable shortcuts in collection order.</param>
    /// <returns>Whether the collection completed before closure.</returns>
    private static bool PreparePlaces(FolderDialogStartupRequest request, out string[] paths)
    {
        var resolved = new List<string>();
        paths = [];
        var places = request.GetPlaces();
        if (IsStopping(request))
        {
            return false;
        }

        if (places is not null && places.Count != 0 && (IsStopping(request) || !EnumeratePlaces(request, places, resolved)))
        {
            return false;
        }

        paths = [.. resolved];
        return !IsStopping(request);
    }

    /// <summary>Processes each descriptor before the next caller collection callback.</summary>
    /// <param name="request">The startup inputs.</param>
    /// <param name="places">The owner-thread collection.</param>
    /// <param name="resolved">The accumulated paths.</param>
    /// <returns>Whether enumeration completed before closure.</returns>
    private static bool EnumeratePlaces(FolderDialogStartupRequest request, IList<FileDialogCustomPlace> places, List<string> resolved)
    {
        using var enumerator = places.GetEnumerator();
        while (!IsStopping(request) && enumerator.MoveNext())
        {
            if (IsStopping(request))
            {
                return false;
            }

            var place = enumerator.Current;
            if (IsStopping(request) || !PreparePlace(request, place, resolved))
            {
                return false;
            }
        }

        return !IsStopping(request);
    }

    /// <summary>Runs the detached filesystem lookup for one descriptor.</summary>
    /// <param name="request">The startup inputs.</param>
    /// <param name="place">The current caller-provided descriptor.</param>
    /// <param name="resolved">The accumulated paths.</param>
    /// <returns>Whether lookup completed before closure.</returns>
    private static bool PreparePlace(FolderDialogStartupRequest request, FileDialogCustomPlace place, List<string> resolved)
    {
        var snapshot = request.Snapshot.WithPlace(place);
        using var shortcut = new FolderDialogPreflight(snapshot, request.History, resolvePlace: request.ResolvePlace, ownerClosed: request.OwnerClosed);
        FolderDialogPreflightResult? result = null;
        if (!request.Wait(() => shortcut.TryTake(out result)) || result is null || IsStopping(request))
        {
            return false;
        }

        resolved.AddRange(result.Places);
        return true;
    }

    /// <summary>Checks owner closure or dispatcher shutdown between collection callbacks.</summary>
    /// <param name="request">The startup inputs.</param>
    /// <returns>Whether startup must stop.</returns>
    private static bool IsStopping(FolderDialogStartupRequest request) =>
        request.OwnerClosed.IsCancellationRequested || request.StopRequested?.Invoke() == true;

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
            return !IsStopping(request);
        }

        using var probe = new FolderDialogRootProbe(anchored, request.ResolveRoot);
        string? found = null;
        if (!request.Wait(() => probe.TryTake(out found)) || IsStopping(request))
        {
            return false;
        }

        resolvedRoot = found;
        return true;
    }
}
