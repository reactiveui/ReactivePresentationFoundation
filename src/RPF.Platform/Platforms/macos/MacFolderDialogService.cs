// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>Connects folder dialogs to the Cocoa window backend that owns their windows.</summary>
/// <param name="backend">The backend registered with the presentation host.</param>
internal sealed class MacFolderDialogService(MacNativeWindowBackend backend) : ICancellableFolderDialogService
{
    /// <inheritdoc />
    public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => Show(dialog, owner, acceptSelection, CancellationToken.None);

    /// <inheritdoc />
    public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed)
    {
        NSWindow? cocoaOwner = null;
        if (owner is not null)
        {
            if (owner.NativeHost is not PlatformWpfWindow host || backend.GetCocoaWindow(host) is not { } window)
            {
                throw new InvalidOperationException("The folder dialog owner does not belong to the active Cocoa backend.");
            }

            cocoaOwner = window;
        }

        return MacFolderDialog.Show(dialog, cocoaOwner, acceptSelection, ownerClosed);
    }
}
