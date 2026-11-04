// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform;

/// <summary>Reads one folder-tree snapshot without touching native UI objects.</summary>
internal static class FolderDialogRootEntries
{
    /// <summary>Enumerates immediate directories for a background snapshot.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether dot-prefixed entries are included.</param>
    /// <param name="children">The sorted child paths.</param>
    /// <param name="hasLinks">Whether link-specific monitoring is requested.</param>
    /// <returns>Whether enumeration succeeded, including a folder removed during the read.</returns>
    internal static bool Read(string folder, bool showHidden, out string[] children, out bool hasLinks)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return UnixFolderDialogRootEntries.Read(folder, showHidden, out children, out hasLinks);
        }

        hasLinks = false;
        try
        {
            var paths = new List<string>();
            foreach (var path in Directory.EnumerateDirectories(folder, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                if (showHidden || !Path.GetFileName(path).StartsWith('.'))
                {
                    paths.Add(path);
                }
            }

            paths.Sort(StringComparer.Ordinal);
            children = [.. paths];
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            children = [];
            return !File.Exists(folder);
        }
        catch (IOException)
        {
            children = [];
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            children = [];
            return false;
        }
    }
}
