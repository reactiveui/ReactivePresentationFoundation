// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Applies filesystem link handling to folder selections from native dialogs.</summary>
internal static class FolderDialogSelection
{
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
            var exists = Directory.Exists(name);
            if (isCancelled())
            {
                throw new OperationCanceledException();
            }

            if (exists)
            {
                names[index] = UnixFileSystemPath.ResolveDirectoryLinkCancellable(name, isCancelled);
            }
        }
    }
}
