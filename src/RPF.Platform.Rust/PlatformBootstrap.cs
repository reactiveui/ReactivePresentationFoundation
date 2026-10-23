// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows;

namespace RPF.Platform.Rust;

/// <summary>Installs the presentation services over the window backend this operating system provides.</summary>
public static class PlatformBootstrap
{
    /// <summary>Installs the backend built into this library for the current operating system.</summary>
    /// <returns>
    /// <see langword="true"/> when Windows or macOS services were installed; <see langword="false"/> on Linux and other
    /// systems, whose backends ship in their own libraries because they have no target framework of their own.
    /// </returns>
    /// <exception cref="PlatformNotSupportedException">The app runs on macOS but targets a framework without the Cocoa backend.</exception>
    public static bool TryInitialize() => OperatingSystem.IsWindows() ? InitializeWindows() : InitializeMacOS();

    /// <summary>Installs the Win32 backend.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool InitializeWindows()
    {
        WindowsWpfBootstrap.Initialize();
        return true;
    }

    /// <summary>Installs the Cocoa backend when running on macOS.</summary>
    /// <returns>Whether the Cocoa backend was installed.</returns>
    private static bool InitializeMacOS()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return false;
        }

        InstallCocoa();
        return true;
    }

    /// <summary>Installs the Cocoa services, which exist only in the macOS target framework builds.</summary>
    private static void InstallCocoa()
    {
#if RPF_MACOS_BACKEND
        RPF.Platform.MacOS.MacWpfBootstrap.Initialize();
#else
        throw new PlatformNotSupportedException("The macOS window backend ships in the net10.0-macos and net11.0-macos builds. Target one of those frameworks to run on macOS.");
#endif
    }
}
