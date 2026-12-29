// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <summary>Resolves GTK folder-name entries against the chooser's current folder.</summary>
internal static class GtkFolderEntryResolver
{
    /// <summary>Resolves an entry without substituting the process working directory.</summary>
    /// <param name="text">The entered text.</param>
    /// <param name="currentFolder">The chooser's current folder, if available.</param>
    /// <param name="multiselect">Whether multiple entries are accepted.</param>
    /// <returns>The resolved paths, or an empty list if a relative name has no base.</returns>
    internal static List<string> Resolve(string text, string? currentFolder, bool multiselect)
        => ResolveCore(text, currentFolder, multiselect, static () => false, UnixFileSystemPath.ResolveEntryCancellable);

    /// <summary>Resolves an entry while observing cancellation between filesystem lookups.</summary>
    /// <param name="text">The entered text.</param>
    /// <param name="currentFolder">The chooser folder.</param>
    /// <param name="multiselect">Whether multiple names are accepted.</param>
    /// <param name="isCancelled">Reports whether the operation has ended.</param>
    /// <returns>The resolved paths.</returns>
    internal static List<string> ResolveCancellable(string text, string? currentFolder, bool multiselect, Func<bool> isCancelled) =>
        ResolveCore(text, currentFolder, multiselect, isCancelled, UnixFileSystemPath.ResolveEntryCancellable);

    /// <summary>Resolves names using an injectable path operation.</summary>
    /// <param name="text">The entered text.</param>
    /// <param name="currentFolder">The chooser folder.</param>
    /// <param name="multiselect">Whether multiple names are accepted.</param>
    /// <param name="isCancelled">Reports whether the operation has ended.</param>
    /// <param name="resolve">The filesystem-aware path operation.</param>
    /// <returns>The resolved paths.</returns>
    internal static List<string> ResolveCore(string text, string? currentFolder, bool multiselect, Func<bool> isCancelled, Func<string, string?, Func<bool>, string?> resolve)
    {
        GtkFileSystemPath.Validate(text);
        if (!FolderDialogNameSyntax.TryParseQuotedNames(text, out var names))
        {
            ThrowIfCancelled(isCancelled);
            text = FolderDialogNameSyntax.ExpandEnvironmentVariablesCancellable(text, isCancelled);
            var path = resolve(text, currentFolder, isCancelled);
            ThrowIfCancelled(isCancelled);
            return path is null ? [] : [ResolvePattern(text, path, isCancelled)];
        }

        var count = multiselect ? names.Length : 1;
        var paths = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            GtkFileSystemPath.Validate(names[index]);
            ThrowIfCancelled(isCancelled);
            var name = FolderDialogNameSyntax.ExpandEnvironmentVariablesCancellable(names[index], isCancelled);
            var path = resolve(name, currentFolder, isCancelled);
            ThrowIfCancelled(isCancelled);
            if (path is null)
            {
                return [];
            }

            paths.Add(ResolvePattern(name, path, isCancelled));
        }

        return paths;
    }

    /// <summary>Matches Shell selection of the parent of an absolute pattern while preserving literal Linux names.</summary>
    /// <param name="name">The expanded entry before relative paths are made absolute.</param>
    /// <param name="path">The resolved path for filesystem lookup.</param>
    /// <param name="isCancelled">The pending acceptance cancellation check.</param>
    /// <returns>The path to validate as a directory before raising FolderOk.</returns>
    private static string ResolvePattern(string name, string path, Func<bool> isCancelled)
    {
        if (!OperatingSystem.IsLinux() || !Path.IsPathFullyQualified(name) || Path.GetFileName(name.AsSpan()).IndexOfAny('*', '?') < 0)
        {
            return path;
        }

        var missing = GtkFolderIdentity.IsMissingEntry(path);
        ThrowIfCancelled(isCancelled);
        return missing ? Path.GetDirectoryName(path) ?? path : path;
    }

    /// <summary>Stops an abandoned selection at a path lookup boundary.</summary>
    /// <param name="isCancelled">The owning operation's cancellation check.</param>
    private static void ThrowIfCancelled(Func<bool> isCancelled)
    {
        if (!isCancelled())
        {
            return;
        }

        throw new OperationCanceledException();
    }
}
