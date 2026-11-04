// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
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
            UnixFileSystemPath.Validate(path);
            if (Directory.Exists(path))
            {
                paths.Add(Path.IsPathFullyQualified(path) ? path : Path.GetFullPath(path));
            }
        }

        return [.. paths];
    }

    /// <summary>Maps a menu selection to a place, excluding the menu's title item.</summary>
    /// <param name="paths">The resolved places in menu order.</param>
    /// <param name="menuIndex">The native menu index, including the title at zero.</param>
    /// <returns>The selected path, or null for the title or an invalid index.</returns>
    internal static string? Select(string[] paths, nint menuIndex) =>
        menuIndex > 0 && menuIndex <= paths.Length ? paths[(int)(menuIndex - 1)] : null;
}
