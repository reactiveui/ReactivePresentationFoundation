// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>Connects the taskbar item and the jump list to the launcher of the Linux desktop.</summary>
internal static class LinuxShellIntegration
{
    /// <summary>Installs the launcher integration unless the host already installed its own.</summary>
    internal static void Install()
    {
        var processName = Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "rpf";
        PresentationRuntime.SessionEndingBackend ??= LinuxSessionEndingBackend.CreateDefault(
            LauncherDesktopId.Resolve(Environment.GetEnvironmentVariable, Environment.ProcessPath) ?? processName,
            processName);
        if (PresentationRuntime.TaskbarItemBackend is not null && PresentationRuntime.JumpListBackend is not null)
        {
            return;
        }

        var desktopId = LauncherDesktopId.Resolve(Environment.GetEnvironmentVariable, Environment.ProcessPath);
        var publisher = new LauncherEntryPublisher(desktopId, OwnedBus.ConnectSessionAsync);
        PresentationRuntime.TaskbarItemBackend ??= new LinuxTaskbarBackend(publisher);
        PresentationRuntime.JumpListBackend ??= new LinuxJumpListBackend(
            publisher,
            JumpItemLauncher.Start,
            new(
                RecentlyUsedXbel.DefaultPath(Environment.GetEnvironmentVariable, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
                Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? "rpf",
                Environment.ProcessPath ?? "rpf",
                TimeProvider.System));
    }
}
