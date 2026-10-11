// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Connects the taskbar item and the jump list to the dock of macOS.</summary>
internal static class MacShellIntegration
{
    /// <summary>Installs the dock backends unless the host already installed its own. They touch AppKit only when a window applies its taskbar item or a jump list is applied.</summary>
    internal static void Install()
    {
        PresentationRuntime.TaskbarItemBackend ??= new MacTaskbarBackend();
        PresentationRuntime.JumpListBackend ??= new MacJumpListBackend();
        _ = MacApplicationDelegate.Attach();
    }
}
