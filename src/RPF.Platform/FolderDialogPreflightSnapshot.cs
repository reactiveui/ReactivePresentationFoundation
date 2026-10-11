// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Owns only immutable startup values, never the dialog or its collection.</summary>
internal sealed class FolderDialogPreflightSnapshot
{
    /// <summary>Initializes a new instance of the <see cref="FolderDialogPreflightSnapshot"/> class.</summary>
    /// <param name="client">The client identifier.</param>
    /// <param name="initial">The initial hint.</param>
    /// <param name="fallback">The fallback hint.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">The deferred process-directory error.</param>
    /// <param name="places">The captured shortcuts.</param>
    private FolderDialogPreflightSnapshot(Guid? client, string initial, string fallback, string currentDirectory, ExceptionDispatchInfo? currentDirectoryError, List<FolderDialogPlaceSnapshot> places)
    {
        Client = client;
        Initial = initial;
        Fallback = fallback;
        CurrentDirectory = currentDirectory;
        CurrentDirectoryError = currentDirectoryError;
        Places = places.AsReadOnly();
    }

    /// <summary>Gets the captured client identifier.</summary>
    internal Guid? Client { get; }

    /// <summary>Gets the captured initial hint.</summary>
    internal string Initial { get; }

    /// <summary>Gets the captured default hint.</summary>
    internal string Fallback { get; }

    /// <summary>Gets the process directory captured before dispatching work.</summary>
    internal string CurrentDirectory { get; }

    /// <summary>Gets a process-directory failure deferred until a relative directory hint needs it.</summary>
    internal ExceptionDispatchInfo? CurrentDirectoryError { get; }

    /// <summary>Gets ordered immutable shortcut descriptors and deferred failures.</summary>
    internal ReadOnlyCollection<FolderDialogPlaceSnapshot> Places { get; }

    /// <summary>Copies startup values without resolving any filesystem locations.</summary>
    /// <param name="client">The client identifier.</param>
    /// <param name="initial">The initial hint.</param>
    /// <param name="fallback">The default hint.</param>
    /// <param name="places">The caller-owned shortcuts.</param>
    /// <param name="currentDirectory">An optional captured process directory.</param>
    /// <param name="getCurrentDirectory">An optional process-directory reader for testing capture failures.</param>
    /// <param name="root">The optional navigation root, used to decide whether the process directory is needed.</param>
    /// <returns>The detached immutable request.</returns>
    internal static FolderDialogPreflightSnapshot Capture(
        Guid? client,
        string initial,
        string fallback,
        IList<FileDialogCustomPlace>? places,
        string? currentDirectory = null,
        Func<string>? getCurrentDirectory = null,
        string? root = null)
    {
        var copied = new List<FolderDialogPlaceSnapshot>();
        CapturePlaces(places, copied);

        root = root is null ? null : FolderDialogNameSyntax.InitialName(root);
        if (HasNoWork(client, initial, fallback, copied.Count) && (string.IsNullOrEmpty(root) || Path.IsPathFullyQualified(root)))
        {
            return new(client, initial, fallback, currentDirectory ?? string.Empty, null, copied);
        }

        ExceptionDispatchInfo? currentDirectoryError = null;
        try
        {
            currentDirectory ??= getCurrentDirectory is null ? Environment.CurrentDirectory : getCurrentDirectory();
        }
        catch (Exception exception)
        {
            currentDirectoryError = ExceptionDispatchInfo.Capture(exception);
        }

        return new(client, initial, fallback, currentDirectory ?? string.Empty, currentDirectoryError, copied);
    }

    /// <summary>Captures hints and a directory before deferred shortcut enumeration.</summary>
    /// <param name="client">The client identifier.</param>
    /// <param name="initial">The initial hint.</param>
    /// <param name="fallback">The default hint.</param>
    /// <returns>The detached hint request with its process-directory result.</returns>
    internal static FolderDialogPreflightSnapshot CaptureForDeferredPlaces(Guid? client, string initial, string fallback)
    {
        try
        {
            return new(client, initial, fallback, Environment.CurrentDirectory, null, []);
        }
        catch (Exception exception)
        {
            return new(client, initial, fallback, string.Empty, ExceptionDispatchInfo.Capture(exception), []);
        }
    }

    /// <summary>Copies shortcuts after earlier startup stages while retaining the original directory capture.</summary>
    /// <param name="places">The caller-owned shortcuts.</param>
    /// <param name="ownerClosed">Signals that collection callbacks should stop.</param>
    /// <returns>A detached request containing only shortcut work.</returns>
    internal FolderDialogPreflightSnapshot WithPlaces(IList<FileDialogCustomPlace>? places, CancellationToken ownerClosed)
    {
        var copied = new List<FolderDialogPlaceSnapshot>();
        CapturePlaces(places, copied, ownerClosed);
        return new(null, string.Empty, string.Empty, CurrentDirectory, CurrentDirectoryError, copied);
    }

    /// <summary>Captures one descriptor without advancing the caller's enumerator.</summary>
    /// <param name="place">The current caller-provided descriptor.</param>
    /// <returns>A detached request containing that shortcut only.</returns>
    internal FolderDialogPreflightSnapshot WithPlace(FileDialogCustomPlace place) =>
        new(null, string.Empty, string.Empty, CurrentDirectory, CurrentDirectoryError, [new(place.KnownFolder, place.Path, null)]);

    /// <summary>Anchors a navigation root to the process directory captured before dispatcher reentry.</summary>
    /// <param name="root">The captured root option.</param>
    /// <returns>The anchored root, or null when no root was specified.</returns>
    internal string? AnchorRoot(string? root)
    {
        root = root is null ? null : FolderDialogNameSyntax.InitialName(root);
        UnixFileSystemPath.Validate(root);
        if (string.IsNullOrEmpty(root))
        {
            return null;
        }

        if (!Path.IsPathFullyQualified(root))
        {
            CurrentDirectoryError?.Throw();
            root = Path.Combine(CurrentDirectory, root);
        }

        // Validate now, but retain parent components for filesystem-aware worker resolution.
        _ = Path.GetFullPath(root);
        return root;
    }

    /// <summary>Copies caller-provided places or records the first enumeration failure.</summary>
    /// <param name="places">The caller-owned shortcuts.</param>
    /// <param name="copied">The destination for captured descriptors.</param>
    /// <param name="ownerClosed">Signals that collection callbacks should stop.</param>
    private static void CapturePlaces(IList<FileDialogCustomPlace>? places, List<FolderDialogPlaceSnapshot> copied, CancellationToken ownerClosed = default)
    {
        try
        {
            if (!ownerClosed.IsCancellationRequested && places is not null && places.Count != 0 && !ownerClosed.IsCancellationRequested)
            {
                CaptureEnumerator(places, copied, ownerClosed);
            }
        }
        catch (Exception exception)
        {
            copied.Add(new(default, null, ExceptionDispatchInfo.Capture(exception)));
        }
    }

    /// <summary>Copies descriptors while observing closure between collection callbacks.</summary>
    /// <param name="places">The caller-owned collection.</param>
    /// <param name="copied">The captured descriptors.</param>
    /// <param name="ownerClosed">Signals that enumeration should stop.</param>
    private static void CaptureEnumerator(IList<FileDialogCustomPlace> places, List<FolderDialogPlaceSnapshot> copied, CancellationToken ownerClosed)
    {
        using var enumerator = places.GetEnumerator();
        while (!ownerClosed.IsCancellationRequested && enumerator.MoveNext())
        {
            if (ownerClosed.IsCancellationRequested)
            {
                break;
            }

            var place = enumerator.Current;
            if (ownerClosed.IsCancellationRequested)
            {
                break;
            }

            copied.Add(new(place.KnownFolder, place.Path, null));
        }
    }

    /// <summary>Checks whether startup requires no history, hint or shortcut work.</summary>
    /// <param name="client">The optional history client.</param>
    /// <param name="initial">The initial hint.</param>
    /// <param name="fallback">The fallback hint.</param>
    /// <param name="placeCount">The number of captured shortcuts.</param>
    /// <returns>Whether no filesystem work is required.</returns>
    private static bool HasNoWork(Guid? client, string initial, string fallback, int placeCount) =>
        client is null && string.IsNullOrEmpty(initial) && string.IsNullOrEmpty(fallback) && placeCount == 0;
}
