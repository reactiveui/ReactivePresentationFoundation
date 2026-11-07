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
        => ReadCancellable(folder, showHidden, static () => false, out children, out hasLinks);

    /// <summary>Reads a snapshot while allowing abandoned enumeration to stop between filesystem operations.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="isCancelled">Whether the owning snapshot has been abandoned.</param>
    /// <param name="children">The sorted child paths.</param>
    /// <param name="hasLinks">Whether link-specific monitoring is requested.</param>
    /// <returns>Whether enumeration succeeded, including a folder removed during the read.</returns>
    internal static bool ReadCancellable(string folder, bool showHidden, Func<bool> isCancelled, out string[] children, out bool hasLinks)
    {
        ArgumentNullException.ThrowIfNull(isCancelled);
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return UnixFolderDialogRootEntries.ReadCore(folder, showHidden, out children, out hasLinks, (true, null, null, null, null, isCancelled, null));
        }

        hasLinks = false;
        try
        {
            ThrowIfCancelled(isCancelled);
            var paths = new List<string>();
            foreach (var path in Directory.EnumerateDirectories(folder, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                ThrowIfCancelled(isCancelled);
                if (showHidden || !Path.GetFileName(path).StartsWith('.'))
                {
                    paths.Add(path);
                }
            }

            ThrowIfCancelled(isCancelled);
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

    /// <summary>Stops abandoned work before the next filesystem operation.</summary>
    /// <param name="isCancelled">Whether the owning snapshot has ended.</param>
    private static void ThrowIfCancelled(Func<bool> isCancelled)
    {
        if (!isCancelled())
        {
            return;
        }

        throw new OperationCanceledException();
    }
}
