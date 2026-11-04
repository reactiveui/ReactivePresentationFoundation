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
    {
        GtkFileSystemPath.Validate(text);
        if (!FolderDialogNameSyntax.TryParseQuotedNames(text, out var names))
        {
            var path = ResolvePath(text, currentFolder);
            return path is null ? [] : [path];
        }

        var count = multiselect ? names.Length : 1;
        var paths = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            GtkFileSystemPath.Validate(names[index]);
            var path = ResolvePath(names[index], currentFolder);
            if (path is null)
            {
                return [];
            }

            paths.Add(path);
        }

        return paths;
    }

    /// <summary>Resolves one name when its base is known.</summary>
    /// <param name="name">The entered name.</param>
    /// <param name="currentFolder">The chooser's current folder.</param>
    /// <returns>The path, or null for a relative name with no base.</returns>
    private static string? ResolvePath(string name, string? currentFolder)
    {
        if (Path.IsPathFullyQualified(name))
        {
            return Path.GetFullPath(name);
        }

        return string.IsNullOrEmpty(currentFolder) ? null : Path.GetFullPath(name, currentFolder);
    }
}
