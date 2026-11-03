// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform;

/// <summary>Applies a lexical folder-dialog root without treating it as a filesystem security boundary.</summary>
internal sealed class FolderDialogRoot
{
    /// <summary>Initializes a new instance of the <see cref="FolderDialogRoot"/> class.</summary>
    /// <param name="root">The existing root directory.</param>
    internal FolderDialogRoot(string root) => Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));

    /// <summary>Gets the normalized root path.</summary>
    internal string Root { get; }

    /// <summary>Checks whether a path is lexically at or below the root.</summary>
    /// <param name="path">The path to compare.</param>
    /// <returns>Whether the path is within the root's lexical namespace.</returns>
    internal bool Contains(string path)
    {
        var relative = Path.GetRelativePath(Root, path);
        return relative != ".." && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }

    /// <summary>Checks every selected path before it is offered for acceptance.</summary>
    /// <param name="names">The native selection.</param>
    /// <returns>Whether the selection is nonempty and entirely within the root.</returns>
    internal bool AllowsAll(string[] names)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (names.Length == 0)
        {
            return false;
        }

        foreach (var name in names)
        {
            if (!Contains(name))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Chooses the first existing directory hint under the root.</summary>
    /// <param name="directories">Candidate directories in priority order.</param>
    /// <returns>The normalized directory, or the root if no candidate qualifies.</returns>
    internal string ChooseInitial(params string[] directories)
    {
        ArgumentNullException.ThrowIfNull(directories);
        foreach (var directory in directories)
        {
            if (Directory.Exists(directory) && Contains(directory))
            {
                return Path.GetFullPath(directory);
            }
        }

        return Root;
    }
}
