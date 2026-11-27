// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Windows.Shell;

/// <summary>Connects the taskbar item and the jump list to the Windows taskbar.</summary>
internal static class WindowsShellIntegration
{
    /// <summary>Installs the taskbar integration unless the host already installed its own.</summary>
    internal static void Install()
    {
        PresentationRuntime.TaskbarItemBackend ??= new WindowsTaskbarBackend();
        PresentationRuntime.JumpListBackend ??= new WindowsJumpListBackend();
    }
}
