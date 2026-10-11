// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the window state of the framework to the native window.</summary>
public sealed partial class PlatformWpfWindow : IWindowStateHost
{
    /// <inheritdoc />
    WindowState IWindowStateHost.NativeWindowState
    {
        get
        {
            VerifyAccess();
            return CanPump && _backend is INativeWindowStateBackend backend ? backend.GetWindowState(_handle) : WindowState.Normal;
        }
    }

    /// <inheritdoc />
    void IWindowStateHost.SetNativeWindowState(WindowState state)
    {
        VerifyAccess();
        if (!CanPump || _backend is not INativeWindowStateBackend backend)
        {
            return;
        }

        backend.SetWindowState(_handle, state);
        _presentationInvalidation.Invalidate();
    }

    /// <inheritdoc />
    bool IWindowStateHost.BeginNativeMove()
    {
        VerifyAccess();
        return CanPump && _backend is INativeWindowStateBackend backend && backend.BeginMove(_handle);
    }
}
