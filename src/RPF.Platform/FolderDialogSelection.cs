// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Applies filesystem link handling to folder selections from native dialogs.</summary>
internal static class FolderDialogSelection
{
    /// <summary>Checks whether an existing directory can be opened for reading.</summary>
    /// <param name="path">The selected directory.</param>
    /// <returns>Whether it can be opened.</returns>
    internal static bool CanOpenDirectory([NotNullWhen(true)] string? path)
    {
        if (!Directory.Exists(path))
        {
            return false;
        }

        try
        {
            using var entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Resolves selected directory links when the dialog requests their targets.</summary>
    /// <param name="names">The selected paths, updated in place.</param>
    /// <param name="dereferenceLinks">Whether to return final link targets.</param>
    internal static void ResolveLinks(string[] names, bool dereferenceLinks)
        => ResolveLinksCancellable(names, dereferenceLinks, static () => false);

    /// <summary>Resolves selected links while stopping between filesystem calls when abandoned.</summary>
    /// <param name="names">The selected paths, updated in place.</param>
    /// <param name="dereferenceLinks">Whether to return final link targets.</param>
    /// <param name="isCancelled">Whether the operation was abandoned.</param>
    internal static void ResolveLinksCancellable(string[] names, bool dereferenceLinks, Func<bool> isCancelled)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(isCancelled);
        if (!dereferenceLinks)
        {
            return;
        }

        for (var index = 0; index < names.Length; index++)
        {
            if (isCancelled())
            {
                throw new OperationCanceledException();
            }

            var name = names[index];
            UnixFileSystemPath.Validate(name);
            if (Directory.Exists(name))
            {
                names[index] = UnixFileSystemPath.ResolveDirectoryLinkCancellable(name, isCancelled);
            }
        }
    }
}
