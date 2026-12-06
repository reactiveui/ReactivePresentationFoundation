// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Resolves filesystem-backed shortcuts for native folder dialogs.</summary>
internal static class FolderDialogPlaces
{
    /// <summary>The Windows Downloads known-folder identifier.</summary>
    private static readonly Guid Downloads = new("374DE290-123F-4565-9164-39C4925E467B");

    /// <summary>Maps WPF known-folder identifiers to the platform's configured special folders.</summary>
    private static readonly Dictionary<Guid, Environment.SpecialFolder> KnownFolders = new()
    {
        [FileDialogCustomPlaces.RoamingApplicationData.KnownFolder] = Environment.SpecialFolder.ApplicationData,
        [FileDialogCustomPlaces.LocalApplicationData.KnownFolder] = Environment.SpecialFolder.LocalApplicationData,
        [FileDialogCustomPlaces.Contacts.KnownFolder] = Environment.SpecialFolder.UserProfile,
        [FileDialogCustomPlaces.Cookies.KnownFolder] = Environment.SpecialFolder.Cookies,
        [FileDialogCustomPlaces.Favorites.KnownFolder] = Environment.SpecialFolder.Favorites,
        [FileDialogCustomPlaces.Programs.KnownFolder] = Environment.SpecialFolder.Programs,
        [FileDialogCustomPlaces.Music.KnownFolder] = Environment.SpecialFolder.MyMusic,
        [FileDialogCustomPlaces.Pictures.KnownFolder] = Environment.SpecialFolder.MyPictures,
        [new Guid("18989B1D-99B5-455B-841C-AB7C74E4DDFC")] = Environment.SpecialFolder.MyVideos,
        [new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173")] = Environment.SpecialFolder.UserProfile,
        [FileDialogCustomPlaces.SendTo.KnownFolder] = Environment.SpecialFolder.SendTo,
        [FileDialogCustomPlaces.StartMenu.KnownFolder] = Environment.SpecialFolder.StartMenu,
        [FileDialogCustomPlaces.Startup.KnownFolder] = Environment.SpecialFolder.Startup,
        [FileDialogCustomPlaces.System.KnownFolder] = Environment.SpecialFolder.System,
        [FileDialogCustomPlaces.Templates.KnownFolder] = Environment.SpecialFolder.Templates,
        [FileDialogCustomPlaces.Desktop.KnownFolder] = Environment.SpecialFolder.DesktopDirectory,
        [FileDialogCustomPlaces.Documents.KnownFolder] = Environment.SpecialFolder.MyDocuments,
        [FileDialogCustomPlaces.ProgramFiles.KnownFolder] = Environment.SpecialFolder.ProgramFiles,
        [FileDialogCustomPlaces.ProgramFilesCommon.KnownFolder] = Environment.SpecialFolder.CommonProgramFiles,
    };

    /// <summary>Resolves one immutable descriptor against the captured process directory.</summary>
    /// <param name="place">The detached descriptor.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <returns>The existing absolute directory, or null.</returns>
    internal static string? Resolve(FolderDialogPlaceSnapshot place, string currentDirectory)
        => Resolve(place, currentDirectory, null);

    /// <summary>Resolves a shortcut while preserving unavailable-process-directory existence behavior.</summary>
    /// <param name="place">The detached descriptor.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">A deferred process-directory failure.</param>
    /// <returns>The existing absolute directory, or null.</returns>
    internal static string? Resolve(FolderDialogPlaceSnapshot place, string currentDirectory, ExceptionDispatchInfo? currentDirectoryError)
    {
        place.Error?.Throw();
        var path = ResolvePlace(place.KnownFolder, place.Path, GetKnownFolder, MacDownloadsFolder.GetPath);
        return ResolvePath(path, currentDirectory, currentDirectoryError);
    }

    /// <summary>Returns existing directories in the order supplied by the caller.</summary>
    /// <param name="places">The custom places, or null for no places.</param>
    /// <returns>The available directory paths.</returns>
    internal static string[] Resolve(IList<FileDialogCustomPlace>? places)
    {
        if (places is null)
        {
            return [];
        }

        var paths = new List<string>();
        foreach (var place in places)
        {
            var path = ResolvePlace(place.KnownFolder, place.Path, GetKnownFolder, MacDownloadsFolder.GetPath);
            var resolved = ResolvePath(path, null, null);
            if (resolved is not null)
            {
                paths.Add(resolved);
            }
        }

        return [.. paths];
    }

    /// <summary>Resolves a detached shortcut, stopping between known-folder and filesystem work.</summary>
    /// <param name="place">The detached descriptor.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">A deferred process-directory failure.</param>
    /// <param name="isCancelled">Whether the operation was discarded.</param>
    /// <param name="getKnownFolder">An optional known-folder lookup for testing.</param>
    /// <param name="resolvePath">An optional filesystem resolver for testing.</param>
    /// <param name="getDownloads">An optional Downloads-directory lookup for testing.</param>
    /// <returns>The existing absolute directory, or null.</returns>
    internal static string? ResolveCancellable(
        FolderDialogPlaceSnapshot place,
        string currentDirectory,
        ExceptionDispatchInfo? currentDirectoryError,
        Func<bool> isCancelled,
        Func<Environment.SpecialFolder, string>? getKnownFolder = null,
        Func<string?, string?, ExceptionDispatchInfo?, Func<bool>, string?>? resolvePath = null,
        Func<string?>? getDownloads = null)
    {
        if (isCancelled())
        {
            return null;
        }

        place.Error?.Throw();
        var path = ResolvePlace(place.KnownFolder, place.Path, getKnownFolder ?? GetKnownFolder, getDownloads ?? MacDownloadsFolder.GetPath);
        return isCancelled() ? null : (resolvePath ?? ResolvePathCancellable)(path, currentDirectory, currentDirectoryError, isCancelled);
    }

    /// <summary>Anchors a relative hint without erasing Unix parent traversal.</summary>
    /// <param name="path">The supplied hint.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <returns>The resolved existing directory, or null.</returns>
    internal static string? ResolveHint(string? path, string currentDirectory) =>
        UnixFileSystemPath.ResolveDirectoryHint(string.IsNullOrEmpty(path) || Path.IsPathFullyQualified(path) ? path : Path.Combine(currentDirectory, path));

    /// <summary>Resolves a hint while observing cancellation during filesystem traversal.</summary>
    /// <param name="path">The supplied hint.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="isCancelled">Whether the operation was discarded.</param>
    /// <returns>The existing directory, or null.</returns>
    internal static string? ResolveHintCancellable(string? path, string currentDirectory, Func<bool> isCancelled) =>
        isCancelled() ? null : UnixFileSystemPath.ResolveDirectoryHintCancellable(
            string.IsNullOrEmpty(path) || Path.IsPathFullyQualified(path) ? path : Path.Combine(currentDirectory, path),
            isCancelled);

    /// <summary>Maps a menu selection to a place, excluding the menu's title item.</summary>
    /// <param name="paths">The resolved places in menu order.</param>
    /// <param name="menuIndex">The native menu index, including the title at zero.</param>
    /// <returns>The selected path, or null for the title or an invalid index.</returns>
    internal static string? Select(string[] paths, nint menuIndex) =>
        menuIndex > 0 && menuIndex <= paths.Length ? paths[(int)(menuIndex - 1)] : null;

    /// <summary>Resolves a known-folder identifier or retains a literal path.</summary>
    /// <param name="knownFolder">The known-folder identifier.</param>
    /// <param name="path">The literal path.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <param name="getDownloads">The platform Downloads lookup.</param>
    /// <returns>The configured path or null.</returns>
    private static string? ResolvePlace(Guid knownFolder, string? path, Func<Environment.SpecialFolder, string> getKnownFolder, Func<string?> getDownloads)
    {
        if (knownFolder == Downloads)
        {
            var downloads = getDownloads();
            return downloads is not null && Path.IsPathFullyQualified(downloads) ? downloads : null;
        }

        if (KnownFolders.TryGetValue(knownFolder, out var folder))
        {
            return GetKnownFolderPath(knownFolder, folder, getKnownFolder);
        }

        if (path == "." || (path is { Length: > 1 } && path[0] == '.' && path[1] == '\0'))
        {
            throw new ArgumentException("A single-dot custom place cannot be resolved by the Shell.", nameof(path));
        }

        return path;
    }

    /// <summary>Maps Contacts to the conventional profile subdirectory on Unix.</summary>
    /// <param name="knownFolder">The requested known-folder identifier.</param>
    /// <param name="folder">The corresponding managed special folder.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <returns>The configured or conventional path.</returns>
    private static string GetKnownFolderPath(Guid knownFolder, Environment.SpecialFolder folder, Func<Environment.SpecialFolder, string> getKnownFolder)
    {
        var result = getKnownFolder(folder);
        if (knownFolder != FileDialogCustomPlaces.Contacts.KnownFolder)
        {
            return result;
        }

        return Path.IsPathFullyQualified(result) ? Path.Combine(result, "Contacts") : string.Empty;
    }

    /// <summary>Resolves a custom place without redirecting Unix parent traversal across links.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="currentDirectory">The captured base directory, or null for the current process directory.</param>
    /// <param name="currentDirectoryError">A captured failure to obtain the process directory.</param>
    /// <returns>The existing directory for the native menu, or null.</returns>
    private static string? ResolvePath(string? path, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError)
        => ResolvePathCore(path, currentDirectory, currentDirectoryError, null);

    /// <summary>Resolves a shortcut while observing cancellation between filesystem calls.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="currentDirectory">The captured base directory.</param>
    /// <param name="currentDirectoryError">A captured process-directory failure.</param>
    /// <param name="isCancelled">Whether the operation was discarded.</param>
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolvePathCancellable(string? path, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError, Func<bool> isCancelled)
        => ResolvePathCore(path, currentDirectory, currentDirectoryError, isCancelled);

    /// <summary>Performs the shared shortcut path normalization.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="currentDirectory">The captured base directory.</param>
    /// <param name="currentDirectoryError">A captured process-directory failure.</param>
    /// <param name="isCancelled">An optional cancellation check.</param>
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolvePathCore(string? path, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError, Func<bool>? isCancelled)
    {
        if (isCancelled?.Invoke() == true)
        {
            return null;
        }

        path = path is null ? null : FolderDialogNameSyntax.InitialName(path);
        UnixFileSystemPath.Validate(path);
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var absolute = Path.IsPathFullyQualified(path);
        if (!absolute && currentDirectoryError is not null)
        {
            return null;
        }

        var anchored = !absolute && currentDirectory is not null ? Path.Combine(currentDirectory, path) : path;
        return OperatingSystem.IsWindows()
            ? ResolveWindowsPath(path, anchored, absolute)
            : ResolveUnixPath(path, anchored, absolute, isCancelled);
    }

    /// <summary>Retains the existing Windows custom-place normalization behavior.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="anchored">The path anchored to its captured base.</param>
    /// <param name="absolute">Whether the supplied path is absolute.</param>
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolveWindowsPath(string path, string anchored, bool absolute)
    {
        if (!Directory.Exists(anchored))
        {
            return null;
        }

        return absolute ? path : Path.GetFullPath(anchored);
    }

    /// <summary>Resolves Unix parent components while preserving equivalent absolute spelling.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="anchored">The path anchored to its captured base.</param>
    /// <param name="absolute">Whether the supplied path is absolute.</param>
    /// <param name="isCancelled">An optional cancellation check.</param>
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolveUnixPath(string path, string anchored, bool absolute, Func<bool>? isCancelled)
    {
        var resolved = isCancelled is null
            ? UnixFileSystemPath.ResolveDirectoryHint(anchored)
            : UnixFileSystemPath.ResolveDirectoryHintCancellable(anchored, isCancelled);
        return resolved is not null && absolute && string.Equals(resolved, Path.GetFullPath(path), StringComparison.Ordinal) ? path : resolved;
    }

    /// <summary>Looks up a known folder without checking its existence.</summary>
    /// <param name="folder">The requested special folder.</param>
    /// <returns>The configured folder path.</returns>
    private static string GetKnownFolder(Environment.SpecialFolder folder) =>
        Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
}
