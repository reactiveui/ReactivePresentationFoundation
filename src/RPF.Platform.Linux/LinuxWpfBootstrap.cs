// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>Installs the presentation services over the window backend of the operating system the app runs on.</summary>
public static class LinuxWpfBootstrap
{
    /// <summary>
    /// Installs text, image, clipboard and window services. Linux uses the managed Wayland backend; Windows and macOS
    /// use the backends built into the platform library.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">No backend exists for this operating system.</exception>
    public static void Initialize()
    {
        if (PlatformBootstrap.TryInitialize())
        {
            return;
        }

        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("No RPF window backend is available for this operating system.");
        }

        var backend = new WaylandNativeWindowBackend();
        WaylandChildSurfaces.Register(backend);
        PlatformWpfBootstrap.Initialize(backend);
        RPF.Presentation.LinuxSystemColors.Initialize();
        LinuxShellIntegration.Install();
    }
}
