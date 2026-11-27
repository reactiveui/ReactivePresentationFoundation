// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>Shows the progress of the taskbar item of a window on the launcher entry of the application, which GNOME Dash to Dock, KDE Plasma and Unity display.</summary>
/// <param name="publisher">Sends the properties to the launcher.</param>
internal sealed class LinuxTaskbarBackend(LauncherEntryPublisher publisher) : ITaskbarItemBackend
{
    /// <inheritdoc/>
    public ITaskbarItemSession? Open(Window window) => publisher.IsAvailable ? new LinuxTaskbarSession(publisher) : null;
}
