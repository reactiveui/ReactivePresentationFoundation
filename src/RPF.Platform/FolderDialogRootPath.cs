// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Maps a chooser directory to lexical paths in a supplemental folder tree.</summary>
internal static class FolderDialogRootPath
{
    /// <summary>Gets the root-to-folder chain without restricting chooser navigation.</summary>
    /// <param name="root">The absolute tree root.</param>
    /// <param name="folder">The chooser's current directory.</param>
    /// <returns>The chain including the root, or an empty array outside the root.</returns>
    internal static string[] GetChain(string root, string? folder)
    {
        if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder))
        {
            return [];
        }

        UnixFileSystemPath.Validate(folder);
        var relative = Path.GetRelativePath(root, folder);
        if (Path.IsPathFullyQualified(relative) || relative == ".." || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            return [];
        }

        if (relative == ".")
        {
            return [root];
        }

        var pieces = relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        var chain = new string[pieces.Length + 1];
        chain[0] = root;
        for (var index = 0; index < pieces.Length; index++)
        {
            chain[index + 1] = Path.Combine(chain[index], pieces[index]);
        }

        return chain;
    }
}
