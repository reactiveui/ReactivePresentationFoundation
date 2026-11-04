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
    /// <summary>Maps WPF known-folder identifiers to the platform's configured special folders.</summary>
    private static readonly Dictionary<Guid, Environment.SpecialFolder> KnownFolders = new()
    {
        [FileDialogCustomPlaces.RoamingApplicationData.KnownFolder] = Environment.SpecialFolder.ApplicationData,
        [FileDialogCustomPlaces.LocalApplicationData.KnownFolder] = Environment.SpecialFolder.LocalApplicationData,
        [FileDialogCustomPlaces.Cookies.KnownFolder] = Environment.SpecialFolder.Cookies,
        [FileDialogCustomPlaces.Favorites.KnownFolder] = Environment.SpecialFolder.Favorites,
        [FileDialogCustomPlaces.Programs.KnownFolder] = Environment.SpecialFolder.Programs,
        [FileDialogCustomPlaces.Music.KnownFolder] = Environment.SpecialFolder.MyMusic,
        [FileDialogCustomPlaces.Pictures.KnownFolder] = Environment.SpecialFolder.MyPictures,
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
        var path = KnownFolders.TryGetValue(place.KnownFolder, out var folder)
            ? Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify)
            : place.Path;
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
            var path = KnownFolders.TryGetValue(place.KnownFolder, out var folder)
                ? Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify)
                : place.Path;
            var resolved = ResolvePath(path, null, null);
            if (resolved is not null)
            {
                paths.Add(resolved);
            }
        }

        return [.. paths];
    }

    /// <summary>Anchors a relative hint without erasing Unix parent traversal.</summary>
    /// <param name="path">The supplied hint.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <returns>The resolved existing directory, or null.</returns>
    internal static string? ResolveHint(string? path, string currentDirectory) =>
        UnixFileSystemPath.ResolveDirectoryHint(string.IsNullOrEmpty(path) || Path.IsPathFullyQualified(path) ? path : Path.Combine(currentDirectory, path));

    /// <summary>Maps a menu selection to a place, excluding the menu's title item.</summary>
    /// <param name="paths">The resolved places in menu order.</param>
    /// <param name="menuIndex">The native menu index, including the title at zero.</param>
    /// <returns>The selected path, or null for the title or an invalid index.</returns>
    internal static string? Select(string[] paths, nint menuIndex) =>
        menuIndex > 0 && menuIndex <= paths.Length ? paths[(int)(menuIndex - 1)] : null;

    /// <summary>Resolves a custom place without redirecting Unix parent traversal across links.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="currentDirectory">The captured base directory, or null for the current process directory.</param>
    /// <param name="currentDirectoryError">A captured failure to obtain the process directory.</param>
    /// <returns>The existing directory for the native menu, or null.</returns>
    private static string? ResolvePath(string? path, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError)
    {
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
            : ResolveUnixPath(path, anchored, absolute);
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
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolveUnixPath(string path, string anchored, bool absolute)
    {
        var resolved = UnixFileSystemPath.ResolveDirectoryHint(anchored);
        return resolved is not null && absolute && string.Equals(resolved, Path.GetFullPath(path), StringComparison.Ordinal) ? path : resolved;
    }
}
