// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Installs the presentation services over the managed Win32 backend.</summary>
public static class WindowsWpfBootstrap
{
    /// <summary>Installs text, image, clipboard and window services that use Win32 directly.</summary>
    public static void Initialize()
    {
        PlatformWpfBootstrap.Initialize(new WindowsNativeWindowBackend());
        RPF.Platform.Windows.Shell.WindowsShellIntegration.Install();
        WindowsInternetSettings.Install();
        PresentationRuntime.SpellCheckBackendFactory ??= new RPF.Platform.Windows.Spelling.WindowsSpellCheckBackendFactory();
        WindowsActiveXProvider.Install();
        WindowsAutomation.Install();
    }
}
