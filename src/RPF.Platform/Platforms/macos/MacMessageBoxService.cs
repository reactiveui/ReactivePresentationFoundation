// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Connects message boxes to the Cocoa window backend that owns their windows.</summary>
/// <param name="backend">The backend registered with the presentation host.</param>
internal sealed class MacMessageBoxService(MacNativeWindowBackend backend) : IMessageBoxService
{
    /// <inheritdoc />
    public MessageBoxResult Show(Window? owner, string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        NSWindow? cocoaOwner = null;
        if (owner is not null)
        {
            if (owner.NativeHost is not PlatformWpfWindow host || backend.GetCocoaWindow(host) is not { } window)
            {
                throw new InvalidOperationException("The message box owner does not belong to the active Cocoa backend.");
            }

            cocoaOwner = window;
        }

        // Right alignment and right-to-left reading reach the texts; the desktop options name Windows window stations, and an alert is always on the desktop of the user.
        return MacMessageBox.Show(cocoaOwner, text, caption, button, icon, defaultResult, options);
    }
}
