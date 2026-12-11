// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Resolves filesystem-backed shortcuts for native folder dialogs.</summary>
internal static class FolderDialogPlaces
{
    /// <summary>The Shell's invalid-place error message.</summary>
    private const string InvalidPlaceMessage = "Value does not fall within the expected range.";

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
        var path = ResolvePlace(place.KnownFolder, place.Path, GetKnownFolder, MacDownloadsFolder.GetPath, out var deferredComponentStart);
        return deferredComponentStart >= 0
            ? ResolveRootedDriveParents(path!, deferredComponentStart, currentDirectory, currentDirectoryError)
            : ResolvePath(path, currentDirectory, currentDirectoryError);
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
            var path = ResolvePlace(place.KnownFolder, place.Path, GetKnownFolder, MacDownloadsFolder.GetPath, out var deferredComponentStart);
            var resolved = deferredComponentStart >= 0
                ? ResolveRootedDriveParents(path!, deferredComponentStart, null, null)
                : ResolvePath(path, null, null);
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
        var path = ResolvePlace(place.KnownFolder, place.Path, getKnownFolder ?? GetKnownFolder, getDownloads ?? MacDownloadsFolder.GetPath, out var deferredComponentStart);
        if (isCancelled())
        {
            return null;
        }

        var resolver = resolvePath ?? ResolvePathCancellable;
        return deferredComponentStart >= 0
            ? ResolveRootedDriveParentsCancellable(path!, deferredComponentStart, currentDirectory, currentDirectoryError, isCancelled, resolvePath)
            : resolver(path, currentDirectory, currentDirectoryError, isCancelled);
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

    /// <summary>Checks each literal parent before rejecting a later invalid drive component.</summary>
    /// <param name="path">The rooted-drive spelling.</param>
    /// <param name="componentStart">The beginning of the invalid component.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">A deferred process-directory failure.</param>
    /// <returns>Null if a parent is unavailable.</returns>
    private static string? ResolveRootedDriveParents(string path, int componentStart, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError)
    {
        const int driveRootLength = 3;
        for (var index = driveRootLength; index < componentStart; index++)
        {
            if (path[index] == '\\' && !RootedDriveParentExists(path, index, currentDirectory, currentDirectoryError, null))
            {
                return null;
            }
        }

        throw new ArgumentException(InvalidPlaceMessage);
    }

    /// <summary>Checks each literal parent while observing cancellation.</summary>
    /// <param name="path">The rooted-drive spelling.</param>
    /// <param name="componentStart">The beginning of the invalid component.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">A deferred process-directory failure.</param>
    /// <param name="isCancelled">Whether the operation was discarded.</param>
    /// <param name="resolver">The filesystem resolver.</param>
    /// <returns>Null if a parent is unavailable or the operation was discarded.</returns>
    private static string? ResolveRootedDriveParentsCancellable(
        string path,
        int componentStart,
        string? currentDirectory,
        ExceptionDispatchInfo? currentDirectoryError,
        Func<bool> isCancelled,
        Func<string?, string?, ExceptionDispatchInfo?, Func<bool>, string?>? resolver)
    {
        const int driveRootLength = 3;
        for (var index = driveRootLength; index < componentStart; index++)
        {
            if (path[index] != '\\')
            {
                continue;
            }

            if (isCancelled()
                || (resolver is null
                    ? !RootedDriveParentExists(path, index, currentDirectory, currentDirectoryError, isCancelled)
                    : resolver(path[..index], currentDirectory, currentDirectoryError, isCancelled) is null)
                || isCancelled())
            {
                return null;
            }
        }

        if (isCancelled())
        {
            return null;
        }

        throw new ArgumentException(InvalidPlaceMessage);
    }

    /// <summary>Checks one literal Unix parent without first copying its relative prefix.</summary>
    /// <param name="path">The validated rooted-drive spelling.</param>
    /// <param name="length">The length of the prefix to check.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="currentDirectoryError">A deferred process-directory failure.</param>
    /// <param name="isCancelled">An optional cancellation check.</param>
    /// <returns>Whether the prefix resolves to an existing directory.</returns>
    private static bool RootedDriveParentExists(string path, int length, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError, Func<bool>? isCancelled)
    {
        if (OperatingSystem.IsWindows() || currentDirectory is null)
        {
            return ResolvePathCore(path[..length], currentDirectory, currentDirectoryError, isCancelled) is not null;
        }

        if (isCancelled?.Invoke() == true || currentDirectoryError is not null)
        {
            return false;
        }

        var anchored = Path.Join(currentDirectory.AsSpan(), path.AsSpan(0, length));
        return (isCancelled is null
            ? UnixFileSystemPath.ResolveDirectoryHint(anchored)
            : UnixFileSystemPath.ResolveDirectoryHintCancellable(anchored, isCancelled)) is not null;
    }

    /// <summary>Resolves a known-folder identifier or retains a literal path.</summary>
    /// <param name="knownFolder">The known-folder identifier.</param>
    /// <param name="path">The literal path.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <param name="getDownloads">The platform Downloads lookup.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1.</param>
    /// <returns>The configured path or null.</returns>
    private static string? ResolvePlace(Guid knownFolder, string? path, Func<Environment.SpecialFolder, string> getKnownFolder, Func<string?> getDownloads, out int deferredComponentStart)
    {
        deferredComponentStart = -1;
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

        return ResolveLiteralPlace(path, getKnownFolder, out deferredComponentStart);
    }

    /// <summary>Applies Shell desktop-relative parsing to simple custom-place names.</summary>
    /// <param name="path">The supplied literal path.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1.</param>
    /// <returns>The literal path or a desktop-anchored name.</returns>
    private static string? ResolveLiteralPlace(string? path, Func<Environment.SpecialFolder, string> getKnownFolder, out int deferredComponentStart)
    {
        deferredComponentStart = -1;
        path = path is null ? null : FolderDialogNameSyntax.InitialName(path);
        if (string.IsNullOrEmpty(path) || Path.IsPathFullyQualified(path))
        {
            return path;
        }

        return IsRepresentable(path) ? ResolveRelativeLiteralPlace(path, getKnownFolder, out deferredComponentStart) : null;
    }

    /// <summary>Resolves the observed relative literal forms.</summary>
    /// <param name="path">The nonempty representable relative path.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <param name="deferredComponentStart">The later invalid component, or -1.</param>
    /// <returns>The literal path or a desktop-anchored name.</returns>
    private static string? ResolveRelativeLiteralPlace(string path, Func<Environment.SpecialFolder, string> getKnownFolder, out int deferredComponentStart)
    {
        deferredComponentStart = -1;
        if (IsExplicitRelativeComponent(path))
        {
            throw new ArgumentException("A custom place cannot begin with an explicit current or parent directory component.", nameof(path));
        }

        if (path.Contains(':'))
        {
            if (FolderDialogNameSyntax.IsRejectedShellColonPlace(path, out deferredComponentStart))
            {
                throw new ArgumentException(InvalidPlaceMessage);
            }

            return path;
        }

        if (IsObservedTrailingPlace(path))
        {
            return ResolveObservedTrailingPlace(path, getKnownFolder);
        }

        if (IsObservedNestedPlace(path))
        {
            return ResolveSimpleNestedPlace(path, getKnownFolder);
        }

        if (IsUnobservedRelativePlace(path))
        {
            return path;
        }

        var desktop = getKnownFolder(Environment.SpecialFolder.DesktopDirectory);
        return Path.IsPathFullyQualified(desktop) ? Path.Combine(desktop, path) : null;
    }

    /// <summary>Identifies explicit current- and parent-directory custom-place syntax.</summary>
    /// <param name="path">The relative custom place.</param>
    /// <returns>Whether Shell rejects the tested leading component.</returns>
    private static bool IsExplicitRelativeComponent(string path) => path is ".."
        || path.StartsWith("./", StringComparison.Ordinal) || path.StartsWith(".\\", StringComparison.Ordinal)
        || path.StartsWith("../", StringComparison.Ordinal) || path.StartsWith("..\\", StringComparison.Ordinal);

    /// <summary>Identifies relative forms outside the observed Shell grammar.</summary>
    /// <param name="path">The supplied relative place, already checked for a colon.</param>
    /// <returns>Whether the previous literal fallback applies.</returns>
    private static bool IsUnobservedRelativePlace(string path) =>
        path.Contains('/') || path.Contains('\\') || path is "." or "..";

    /// <summary>Resolves the tested trailing separator forms.</summary>
    /// <param name="path">The observed relative custom place.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <returns>The Desktop path, or null for an unresolved place.</returns>
    private static string? ResolveObservedTrailingPlace(string path, Func<Environment.SpecialFolder, string> getKnownFolder)
    {
        var slash = path.IndexOf('/');
        var backslash = path.IndexOf('\\');
        if (slash >= 0 && (backslash < 0 || slash < backslash))
        {
            throw new ArgumentException("A nested custom place must use a Shell directory separator.", nameof(path));
        }

        if (path.EndsWith('/') || !HasOrdinaryTrailingComponents(path))
        {
            return null;
        }

        var desktop = getKnownFolder(Environment.SpecialFolder.DesktopDirectory);
        return Path.IsPathFullyQualified(desktop)
            ? ResolveTrailingDesktopPlace(desktop, path)
            : null;
    }

    /// <summary>Combines a trailing place using the native separator rules.</summary>
    /// <param name="desktop">The fully qualified Desktop directory.</param>
    /// <param name="path">The validated relative path with its final separator.</param>
    /// <returns>The combined path.</returns>
    private static string ResolveTrailingDesktopPlace(string desktop, string path) =>
        Path.DirectorySeparatorChar == '\\'
            ? Path.Join(desktop.AsSpan(), path.AsSpan(0, path.Length - 1))
            : JoinDesktopPlace(desktop, path, trimTrailingSeparator: true);

    /// <summary>Combines an observed relative place with Desktop in one output string.</summary>
    /// <param name="desktop">The fully qualified Desktop directory.</param>
    /// <param name="path">The validated relative path.</param>
    /// <param name="trimTrailingSeparator">Whether to omit its final separator.</param>
    /// <returns>The combined path.</returns>
    private static string JoinDesktopPlace(string desktop, string path, bool trimTrailingSeparator)
    {
        var separatorNeeded = !Path.EndsInDirectorySeparator(desktop);
        var pathLength = path.Length - (trimTrailingSeparator ? 1 : 0);
        return string.Create(desktop.Length + pathLength + (separatorNeeded ? 1 : 0), (desktop, path, pathLength, separatorNeeded), static (destination, state) =>
        {
            state.desktop.AsSpan().CopyTo(destination);
            var offset = state.desktop.Length;
            if (state.separatorNeeded)
            {
                destination[offset] = Path.DirectorySeparatorChar;
                offset++;
            }

            for (var i = 0; i < state.pathLength; i++)
            {
                var character = state.path[i];
                destination[offset + i] = character == '\\' ? Path.DirectorySeparatorChar : character;
            }
        });
    }

    /// <summary>Identifies trailing forms beginning with an ordinary Shell component.</summary>
    /// <param name="path">The relative custom-place path, already checked for a colon.</param>
    /// <returns>Whether this is one of the observed trailing forms.</returns>
    private static bool IsObservedTrailingPlace(string path)
    {
        if (!path.EndsWith('/') && !path.EndsWith('\\'))
        {
            return false;
        }

        var firstSeparator = path.AsSpan().IndexOfAny('/', '\\');
        if (firstSeparator <= 0)
        {
            return false;
        }

        var first = path.AsSpan(0, firstSeparator);
        return !first.SequenceEqual(".") && !first.SequenceEqual("..");
    }

    /// <summary>Checks whether all components before the final separator are ordinary names.</summary>
    /// <param name="path">The trailing custom-place path.</param>
    /// <returns>Whether all preceding components are ordinary.</returns>
    private static bool HasOrdinaryTrailingComponents(string path)
    {
        var remaining = path.AsSpan(0, path.Length - 1);
        while (true)
        {
            var separator = remaining.IndexOf('\\');
            var component = separator < 0 ? remaining : remaining[..separator];
            if (component.IsEmpty || component.SequenceEqual(".") || component.SequenceEqual("..") || component.IndexOfAny('/', ':') >= 0)
            {
                return false;
            }

            if (separator < 0)
            {
                return true;
            }

            remaining = remaining[(separator + 1)..];
        }
    }

    /// <summary>Applies the tested Shell separator and parent rules to a nested place.</summary>
    /// <param name="path">The classified relative nested path.</param>
    /// <param name="getKnownFolder">The platform special-folder lookup.</param>
    /// <returns>The desktop-anchored path, or null when the desktop is unavailable.</returns>
    private static string? ResolveSimpleNestedPlace(string path, Func<Environment.SpecialFolder, string> getKnownFolder)
    {
        var slash = path.IndexOf('/');
        var backslash = path.IndexOf('\\');
        if (slash >= 0 && (backslash < 0 || slash < backslash))
        {
            throw new ArgumentException("A nested custom place must use a Shell directory separator.", nameof(path));
        }

        if (!IsSimpleNestedPlace(path))
        {
            return null;
        }

        var desktop = getKnownFolder(Environment.SpecialFolder.DesktopDirectory);
        return Path.IsPathFullyQualified(desktop)
            ? ResolveNestedDesktopPlace(desktop, path)
            : null;
    }

    /// <summary>Combines a nested place using the native separator rules.</summary>
    /// <param name="desktop">The fully qualified Desktop directory.</param>
    /// <param name="path">The validated relative path.</param>
    /// <returns>The combined path.</returns>
    private static string ResolveNestedDesktopPlace(string desktop, string path) =>
        Path.DirectorySeparatorChar == '\\'
            ? Path.Combine(desktop, path)
            : JoinDesktopPlace(desktop, path, trimTrailingSeparator: false);

    /// <summary>Limits Shell separator rules to the observed relative grammar.</summary>
    /// <param name="path">The relative custom-place path, already checked for a colon.</param>
    /// <returns>Whether the path begins with an ordinary component and has no trailing separator.</returns>
    private static bool IsObservedNestedPlace(string path)
    {
        if (path.EndsWith('/') || path.EndsWith('\\'))
        {
            return false;
        }

        var firstSeparator = path.AsSpan().IndexOfAny('/', '\\');
        if (firstSeparator <= 0)
        {
            return false;
        }

        var first = path.AsSpan(0, firstSeparator);
        return !first.SequenceEqual(".") && !first.SequenceEqual("..");
    }

    /// <summary>Identifies nested Shell paths containing only ordinary components.</summary>
    /// <param name="path">The relative custom-place path.</param>
    /// <returns>Whether a nested path contains only ordinary components.</returns>
    private static bool IsSimpleNestedPlace(string path)
    {
        if (path.Contains(':') || (path.Contains('/') && path.Contains('\\')))
        {
            return false;
        }

        var remaining = path.AsSpan();
        var hasSeparator = false;
        while (true)
        {
            var separator = remaining.IndexOfAny('/', '\\');
            var component = separator < 0 ? remaining : remaining[..separator];
            if (component.IsEmpty || component.SequenceEqual(".") || component.SequenceEqual(".."))
            {
                return false;
            }

            if (separator < 0)
            {
                return hasSeparator;
            }

            hasSeparator = true;
            remaining = remaining[(separator + 1)..];
        }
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
        return IsRepresentable(path) && !string.IsNullOrEmpty(path)
            ? ResolveRepresentablePath(path, currentDirectory, currentDirectoryError, isCancelled)
            : null;
    }

    /// <summary>Resolves a validated shortcut against its captured base.</summary>
    /// <param name="path">The validated path.</param>
    /// <param name="currentDirectory">The captured base directory.</param>
    /// <param name="currentDirectoryError">A captured process-directory failure.</param>
    /// <param name="isCancelled">An optional cancellation check.</param>
    /// <returns>The existing directory, or null.</returns>
    private static string? ResolveRepresentablePath(string path, string? currentDirectory, ExceptionDispatchInfo? currentDirectoryError, Func<bool>? isCancelled)
    {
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

    /// <summary>Rejects an optional shortcut that cannot retain its identity as a Unix path.</summary>
    /// <param name="path">The supplied shortcut path.</param>
    /// <returns>Whether the shortcut path can be represented.</returns>
    private static bool IsRepresentable(string? path)
    {
        try
        {
            UnixFileSystemPath.Validate(path);
            return true;
        }
        catch (IOException exception) when (exception.InnerException is EncoderFallbackException)
        {
            // WPF skips an unresolved place and continues to the next descriptor.
            return false;
        }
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
