// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Installs the presentation services over the managed Cocoa backend.</summary>
public static class MacWpfBootstrap
{
    /// <summary>Installs text, image, clipboard and window services that use AppKit directly.</summary>
    public static void Initialize()
    {
        var backend = new MacNativeWindowBackend();
        PlatformWpfBootstrap.Initialize(backend);
        PresentationRuntime.FolderDialogService = new MacFolderDialogService(backend);
        PresentationRuntime.MessageBoxService = new MacMessageBoxService(backend);
        RPF.Presentation.NativeCursorHandles.Reader = new MacCursorHandleReader();
        PresentationRuntime.PrintDialogService = new MacPrintDialogService();
        MacShellIntegration.Install();
        PresentationRuntime.SpellCheckBackendFactory ??= new MacSpellCheckBackendFactory();
    }
}
