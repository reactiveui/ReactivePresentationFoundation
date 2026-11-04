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
    {
        ArgumentNullException.ThrowIfNull(names);
        if (!dereferenceLinks)
        {
            return;
        }

        for (var index = 0; index < names.Length; index++)
        {
            var name = names[index];
            UnixFileSystemPath.Validate(name);
            if (Directory.Exists(name))
            {
                names[index] = Directory.ResolveLinkTarget(name, returnFinalTarget: true)?.FullName ?? name;
            }
        }
    }
}
