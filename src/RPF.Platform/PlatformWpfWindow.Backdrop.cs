// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the backdrop and the dark title bar of the framework window to the native window.</summary>
public sealed partial class PlatformWpfWindow : IWindowBackdropHost
{
    /// <inheritdoc />
    bool IWindowBackdropHost.IsBackdropSupported(WindowBackdropKind kind) =>
        kind == WindowBackdropKind.None || (_backend is INativeWindowBackdropBackend backend && backend.IsBackdropSupported(kind));

    /// <inheritdoc />
    bool IWindowBackdropHost.SetBackdrop(WindowBackdropKind kind)
    {
        VerifyAccess();
        if (!HasNativeWindow || _backend is not INativeWindowBackdropBackend backend || !backend.SetBackdrop(_handle, kind))
        {
            return false;
        }

        _presentationInvalidation.Invalidate();
        return true;
    }

    /// <inheritdoc />
    bool IWindowBackdropHost.SetImmersiveDarkMode(bool useDarkMode)
    {
        VerifyAccess();
        return HasNativeWindow && _backend is INativeWindowBackdropBackend backend && backend.SetImmersiveDarkMode(_handle, useDarkMode);
    }
}
