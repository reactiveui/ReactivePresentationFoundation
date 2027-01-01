// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Maps known-folder shortcut descriptors through the platform's configured special folders.</summary>
internal static partial class GtkKnownFolders
{
    /// <summary>GLib's desktop user-directory identifier.</summary>
    private const int XdgDesktop = 0;

    /// <summary>GLib's documents user-directory identifier.</summary>
    private const int XdgDocuments = 1;

    /// <summary>GLib's Downloads user-directory identifier.</summary>
    private const int XdgDownloads = 2;

    /// <summary>GLib's music user-directory identifier.</summary>
    private const int XdgMusic = 3;

    /// <summary>GLib's pictures user-directory identifier.</summary>
    private const int XdgPictures = 4;

    /// <summary>GLib's templates user-directory identifier.</summary>
    private const int XdgTemplates = 6;

    /// <summary>GLib's videos user-directory identifier.</summary>
    private const int XdgVideos = 7;

    /// <summary>The Windows Downloads known-folder identifier.</summary>
    private static readonly Guid Downloads = new("374DE290-123F-4565-9164-39C4925E467B");

    /// <summary>The corresponding managed special folders.</summary>
    private static readonly Dictionary<Guid, Environment.SpecialFolder> Folders = new()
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

    /// <summary>Resolves a shortcut without inventing paths for unavailable platform folders.</summary>
    /// <param name="place">The shortcut descriptor.</param>
    /// <returns>The configured path or the descriptor's literal path.</returns>
    internal static string? Resolve(FileDialogCustomPlace place) => Resolve(place.KnownFolder, place.Path);

    /// <summary>Resolves an immutable shortcut snapshot without accessing the dialog model.</summary>
    /// <param name="knownFolder">The captured known-folder identifier.</param>
    /// <param name="path">The captured literal path.</param>
    /// <returns>The configured path or the captured literal path.</returns>
    internal static string? Resolve(Guid knownFolder, string? path) => ResolveCancellable(knownFolder, path, null);

    /// <summary>Stops between platform lookups when the owning chooser has closed.</summary>
    /// <param name="knownFolder">The captured known-folder identifier.</param>
    /// <param name="path">The captured literal path.</param>
    /// <param name="isCancelled">Reports whether the worker should stop.</param>
    /// <returns>The configured path, or null if the lookup was cancelled.</returns>
    internal static string? ResolveCancellable(Guid knownFolder, string? path, Func<bool>? isCancelled) => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
        ? ResolveWithLookups(knownFolder, path, new(GetFolder, static () => null, IsCancelled: isCancelled))
        : ResolveWithLookups(knownFolder, path, new(GetFolder, GetDownloads, GetHome, GetXdgDirectory, GetXdgEnvironment, isCancelled));

    /// <summary>Resolves known folders using a supplied platform-directory lookup.</summary>
    /// <param name="knownFolder">The captured known-folder identifier.</param>
    /// <param name="path">The captured literal path.</param>
    /// <param name="getFolder">The platform special-folder lookup.</param>
    /// <param name="getDownloads">An optional XDG Downloads lookup.</param>
    /// <param name="getHome">An optional XDG home-directory lookup.</param>
    /// <param name="getXdgDirectory">An optional XDG user-directory lookup.</param>
    /// <param name="getXdgEnvironment">An optional XDG environment-override lookup.</param>
    /// <returns>The configured path or the captured literal path.</returns>
    internal static string? ResolveCore(
        Guid knownFolder,
        string? path,
        Func<Environment.SpecialFolder, string> getFolder,
        Func<string?>? getDownloads = null,
        Func<string?>? getHome = null,
        Func<int, (bool Configured, string? Path)>? getXdgDirectory = null,
        Func<int, (bool IsAbsolute, string? Path)>? getXdgEnvironment = null) =>
        ResolveWithLookups(knownFolder, path, new(getFolder, getDownloads, getHome, getXdgDirectory, getXdgEnvironment));

    /// <summary>Checks cancellation between native queries and managed fallbacks.</summary>
    /// <param name="knownFolder">The Windows shortcut identifier.</param>
    /// <param name="path">The original literal path.</param>
    /// <param name="lookups">The platform lookups for this request.</param>
    /// <returns>The resolved path, or null after cancellation.</returns>
    internal static string? ResolveWithLookups(Guid knownFolder, string? path, in Lookups lookups)
    {
        if (lookups.Cancelled)
        {
            return null;
        }

        if (knownFolder == Downloads)
        {
            var downloads = (lookups.Downloads ?? GetDownloads)();
            return ResolveXdgDirectory(downloads, in lookups);
        }

        if (!Folders.TryGetValue(knownFolder, out var folder))
        {
            return path;
        }

        if (TryResolveProfile(knownFolder, folder, lookups.Home, out var profilePath))
        {
            return lookups.Cancelled ? null : profilePath;
        }

        return TryResolveXdg(folder, in lookups, out var xdgPath)
            ? xdgPath
            : ResolveManagedFallback(knownFolder, folder, in lookups);
    }

    /// <summary>Decodes a borrowed GLib path only if it is valid UTF-8.</summary>
    /// <param name="path">The borrowed NUL-terminated native path.</param>
    /// <returns>The decoded path, or null if it is absent or invalid.</returns>
    internal static string? ReadUtf8(nint path) =>
        path == 0 || NativeMethods.ValidateUtf8(path, -1, 0) == 0 ? null : Marshal.PtrToStringUTF8(path);

    /// <summary>Reads an absolute XDG environment override without replacing invalid bytes.</summary>
    /// <param name="value">The borrowed NUL-terminated native value.</param>
    /// <returns>Whether the override is absolute and its valid UTF-8 path, if any.</returns>
    internal static (bool IsAbsolute, string? Path) ReadXdgEnvironmentValue(nint value) =>
        value == 0 || Marshal.ReadByte(value) != (byte)'/' ? (false, null) : (true, ReadUtf8(value));

    /// <summary>Gets a configured special folder without creating it.</summary>
    /// <param name="folder">The special folder.</param>
    /// <returns>The configured path, if available.</returns>
    private static string GetFolder(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

    /// <summary>Resolves a managed fallback while preserving the Contacts convention.</summary>
    /// <param name="knownFolder">The Windows known-folder identifier.</param>
    /// <param name="folder">The requested managed folder.</param>
    /// <param name="lookups">Platform lookups for this request.</param>
    /// <returns>The usable fallback or null.</returns>
    private static string? ResolveManagedFallback(
        Guid knownFolder,
        Environment.SpecialFolder folder,
        in Lookups lookups)
    {
        if (lookups.Cancelled)
        {
            return null;
        }

        var result = lookups.Folder(folder);
        if (lookups.Cancelled || !IsSafeManagedFallback(folder, result, in lookups))
        {
            return null;
        }

        if (knownFolder != FileDialogCustomPlaces.Contacts.KnownFolder)
        {
            return result;
        }

        return Path.IsPathFullyQualified(result) ? Path.Combine(result, "Contacts") : string.Empty;
    }

    /// <summary>Rejects a fallback derived from an unrepresentable native home path.</summary>
    /// <param name="folder">The requested managed folder.</param>
    /// <param name="path">The managed fallback.</param>
    /// <param name="lookups">Platform lookups for this request.</param>
    /// <returns>Whether the fallback can be retained.</returns>
    private static bool IsSafeManagedFallback(
        Environment.SpecialFolder folder,
        string path,
        in Lookups lookups)
    {
        if (lookups.Directory is null || XdgDirectory(folder) is null || lookups.Home is null)
        {
            return true;
        }

        var home = lookups.Home();
        if (home is not null && Path.IsPathFullyQualified(home))
        {
            return !lookups.Cancelled;
        }

        if (lookups.Cancelled)
        {
            return false;
        }

        var managedHome = lookups.Folder(Environment.SpecialFolder.UserProfile);
        return !lookups.Cancelled && IsIndependentPath(path, managedHome);
    }

    /// <summary>Checks whether an absolute fallback is outside the managed home alias.</summary>
    /// <param name="path">The fallback path.</param>
    /// <param name="managedHome">The managed home path, potentially containing replacement characters.</param>
    /// <returns>Whether the fallback is independent of that home path.</returns>
    private static bool IsIndependentPath(string path, string managedHome)
    {
        if (!Path.IsPathFullyQualified(path) || !Path.IsPathFullyQualified(managedHome))
        {
            return false;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            var home = Path.TrimEndingDirectorySeparator(Path.GetFullPath(managedHome));
            var prefix = Path.EndsInDirectorySeparator(home) ? home : home + Path.DirectorySeparatorChar;
            return !string.Equals(fullPath, home, StringComparison.Ordinal) && !fullPath.StartsWith(prefix, StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Resolves profile-backed shortcuts from the validated GLib home path.</summary>
    /// <param name="knownFolder">The Windows known-folder identifier.</param>
    /// <param name="folder">The corresponding managed special folder.</param>
    /// <param name="getHome">The optional GLib home lookup.</param>
    /// <param name="path">The usable profile or Contacts path, if any.</param>
    /// <returns>Whether the shortcut uses the supplied home lookup.</returns>
    private static bool TryResolveProfile(Guid knownFolder, Environment.SpecialFolder folder, Func<string?>? getHome, out string? path)
    {
        path = null;
        if (folder != Environment.SpecialFolder.UserProfile || getHome is null)
        {
            return false;
        }

        var home = getHome();
        if (home is null || !Path.IsPathFullyQualified(home))
        {
            return true;
        }

        path = knownFolder == FileDialogCustomPlaces.Contacts.KnownFolder ? Path.Combine(home, "Contacts") : home;
        return true;
    }

    /// <summary>Omits the XDG convention that disables a directory by assigning the home path.</summary>
    /// <param name="path">The configured user-directory path.</param>
    /// <param name="lookups">Platform lookups for this request.</param>
    /// <returns>The configured path, or null when unusable or disabled.</returns>
    private static string? ResolveXdgDirectory(string? path, in Lookups lookups)
    {
        if (path is null || !Path.IsPathFullyQualified(path))
        {
            return null;
        }

        try
        {
            var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            if (lookups.Cancelled)
            {
                return null;
            }

            var home = lookups.ReadHome();
            return lookups.Cancelled || (home is not null && Path.IsPathFullyQualified(home) &&
                string.Equals(fullPath, Path.TrimEndingDirectorySeparator(Path.GetFullPath(home)), StringComparison.Ordinal))
                ? null
                : path;
        }
        catch (Exception exception) when (exception is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Resolves a configured XDG folder without falling back for invalid values.</summary>
    /// <param name="folder">The managed folder.</param>
    /// <param name="lookups">Platform lookups for this request.</param>
    /// <param name="path">The usable configured path, if any.</param>
    /// <returns>Whether XDG supplied a value.</returns>
    private static bool TryResolveXdg(
        Environment.SpecialFolder folder,
        in Lookups lookups,
        out string? path)
    {
        path = null;
        if (lookups.Directory is null || XdgDirectory(folder) is not { } directory)
        {
            return false;
        }

        var configured = lookups.Directory(directory);
        if (configured.Configured)
        {
            path = ResolveXdgDirectory(configured.Path, in lookups);
            return true;
        }

        if (lookups.Cancelled)
        {
            return true;
        }

        var environment = lookups.EnvironmentOverride?.Invoke(directory) ?? default;
        if (!environment.IsAbsolute)
        {
            return false;
        }

        path = ResolveXdgDirectory(environment.Path, in lookups);
        return true;
    }

    /// <summary>Maps managed special folders to their GLib user-directory identifiers.</summary>
    /// <param name="folder">The managed folder.</param>
    /// <returns>The GLib identifier, or null for a non-XDG folder.</returns>
    private static int? XdgDirectory(Environment.SpecialFolder folder) => folder switch
    {
        Environment.SpecialFolder.DesktopDirectory => XdgDesktop,
        Environment.SpecialFolder.MyDocuments => XdgDocuments,
        Environment.SpecialFolder.MyMusic => XdgMusic,
        Environment.SpecialFolder.MyPictures => XdgPictures,
        Environment.SpecialFolder.Templates => XdgTemplates,
        Environment.SpecialFolder.MyVideos => XdgVideos,
        _ => null,
    };

    /// <summary>Reads a configured GLib user directory without replacing invalid bytes.</summary>
    /// <param name="directory">The GLib user-directory identifier.</param>
    /// <returns>Whether a value exists and its valid UTF-8 path, if any.</returns>
    private static (bool Configured, string? Path) GetXdgDirectory(int directory)
    {
        var path = NativeMethods.GetUserSpecialDirectory(directory);
        return (path != 0, ReadUtf8(path));
    }

    /// <summary>Reads a supported XDG environment override without lossy conversion.</summary>
    /// <param name="directory">The GLib user-directory identifier.</param>
    /// <returns>Whether an absolute override exists and its valid UTF-8 path, if any.</returns>
    private static (bool IsAbsolute, string? Path) GetXdgEnvironment(int directory)
    {
        var name = directory switch
        {
            XdgDesktop => "XDG_DESKTOP_DIR",
            XdgDocuments => "XDG_DOCUMENTS_DIR",
            XdgMusic => "XDG_MUSIC_DIR",
            XdgPictures => "XDG_PICTURES_DIR",
            XdgTemplates => "XDG_TEMPLATES_DIR",
            XdgVideos => "XDG_VIDEOS_DIR",
            _ => null,
        };
        return name is null ? (false, null) : ReadXdgEnvironmentValue(NativeMethods.GetEnvironment(name));
    }

    /// <summary>Reads the configured XDG Downloads directory without creating it.</summary>
    /// <returns>The configured directory, or null.</returns>
    private static string? GetDownloads()
    {
        return ReadUtf8(NativeMethods.GetUserSpecialDirectory(XdgDownloads));
    }

    /// <summary>Reads the GLib home directory used by XDG user-directory expansion.</summary>
    /// <returns>The GLib home path, or null.</returns>
    private static string? GetHome()
    {
        return ReadUtf8(NativeMethods.GetHomeDirectory());
    }

    /// <summary>Combines the lookup callbacks and their shared cancellation state without a captured delegate.</summary>
    /// <param name="Folder">Managed special-folder query.</param>
    /// <param name="Downloads">Downloads query.</param>
    /// <param name="Home">Native home query.</param>
    /// <param name="Directory">XDG user-directory query.</param>
    /// <param name="EnvironmentOverride">XDG environment query.</param>
    /// <param name="IsCancelled">Reports whether the worker should stop.</param>
    internal readonly record struct Lookups(
        Func<Environment.SpecialFolder, string> Folder,
        Func<string?>? Downloads = null,
        Func<string?>? Home = null,
        Func<int, (bool Configured, string? Path)>? Directory = null,
        Func<int, (bool IsAbsolute, string? Path)>? EnvironmentOverride = null,
        Func<bool>? IsCancelled = null)
    {
        /// <summary>Gets whether the request has been cancelled.</summary>
        internal bool Cancelled => IsCancelled?.Invoke() == true;

        /// <summary>Reads the native home if available, otherwise the managed profile.</summary>
        /// <returns>The home directory or null when unavailable.</returns>
        internal string? ReadHome() => Home is { } read ? read() : Folder(Environment.SpecialFolder.UserProfile);
    }

    /// <summary>Native GLib user-directory lookup.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a borrowed GLib user-directory path.</summary>
        /// <param name="directory">The GLib user-directory identifier.</param>
        /// <returns>The borrowed UTF-8 path, or zero when not configured.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_special_dir")]
        internal static partial nint GetUserSpecialDirectory(int directory);

        /// <summary>Gets GLib's borrowed home-directory path.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_home_dir")]
        internal static partial nint GetHomeDirectory();

        /// <summary>Validates a NUL-terminated UTF-8 string.</summary>
        /// <param name="value">The borrowed byte string.</param>
        /// <param name="length">The byte length, or negative one for NUL termination.</param>
        /// <param name="end">An optional error-position output.</param>
        /// <returns>Nonzero when the byte string is valid UTF-8.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_utf8_validate")]
        internal static partial int ValidateUtf8(nint value, nint length, nint end);

        /// <summary>Reads a borrowed native environment value.</summary>
        /// <param name="name">The environment variable name.</param>
        /// <returns>The borrowed value, or zero when absent.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_getenv", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint GetEnvironment(string name);
    }
}
