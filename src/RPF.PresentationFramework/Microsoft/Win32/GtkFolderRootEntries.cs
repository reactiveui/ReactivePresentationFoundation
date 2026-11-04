// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

/// <summary>Enumerates the immediate navigable folders under a GTK navigation root.</summary>
internal static class GtkFolderRootEntries
{
    /// <summary>Gets the immediate child directories without resolving symbolic links.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <returns>The accessible directory paths. Names that cannot be represented in .NET are skipped.</returns>
    internal static string[] GetChildren(string folder, bool showHidden)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        if (folder.Contains('\0'))
        {
            throw new ArgumentException("The folder path contains a null character.", nameof(folder));
        }

        GtkFileSystemPath.Validate(folder);
        if (OperatingSystem.IsLinux())
        {
            return GetUnixChildren(folder, showHidden);
        }

        var children = new List<string>();
        try
        {
            foreach (var path in Directory.EnumerateDirectories(folder, "*", new EnumerationOptions { AttributesToSkip = 0 }))
            {
                if (showHidden || !Path.GetFileName(path).StartsWith('.'))
                {
                    children.Add(path);
                }
            }
        }
        catch (IOException)
        {
            // A folder can disappear or become inaccessible while it is being listed.
        }
        catch (UnauthorizedAccessException)
        {
            // A folder can become inaccessible while it is being listed.
        }

        children.Sort(StringComparer.Ordinal);
        return [.. children];
    }

    /// <summary>Reads raw Linux names so malformed UTF-8 cannot alias another path.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <returns>The representable child directory paths.</returns>
    private static string[] GetUnixChildren(string folder, bool showHidden)
    {
        var directory = NativeMethods.OpenDirectory(folder, 0, 0);
        if (directory == 0)
        {
            return [];
        }

        var children = new List<string>();
        try
        {
            nint name;
            while ((name = NativeMethods.ReadDirectoryName(directory)) != 0)
            {
                string decoded;
                try
                {
                    decoded = GtkFileSystemPath.Decode(name);
                }
                catch (IOException)
                {
                    continue;
                }

                if (!showHidden && decoded.StartsWith('.'))
                {
                    continue;
                }

                var child = Path.Combine(folder, decoded);
                if (Directory.Exists(child))
                {
                    children.Add(child);
                }
            }
        }
        finally
        {
            NativeMethods.CloseDirectory(directory);
        }

        children.Sort(StringComparer.Ordinal);
        return [.. children];
    }
}
