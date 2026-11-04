// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Maps known-folder shortcut descriptors through the platform's configured special folders.</summary>
internal static class GtkKnownFolders
{
    /// <summary>The corresponding managed special folders.</summary>
    private static readonly Dictionary<Guid, Environment.SpecialFolder> Folders = new()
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

    /// <summary>Resolves a shortcut without inventing paths for unavailable platform folders.</summary>
    /// <param name="place">The shortcut descriptor.</param>
    /// <returns>The configured path or the descriptor's literal path.</returns>
    internal static string? Resolve(FileDialogCustomPlace place) => Resolve(place.KnownFolder, place.Path);

    /// <summary>Resolves an immutable shortcut snapshot without accessing the dialog model.</summary>
    /// <param name="knownFolder">The captured known-folder identifier.</param>
    /// <param name="path">The captured literal path.</param>
    /// <returns>The configured path or the captured literal path.</returns>
    internal static string? Resolve(Guid knownFolder, string? path) => Folders.TryGetValue(knownFolder, out var folder)
        ? Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify)
        : path;
}
