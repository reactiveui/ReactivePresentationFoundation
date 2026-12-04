// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the native child windows of the framework to the native window.</summary>
public sealed partial class PlatformWpfWindow : INativeChildWindowHost
{
    /// <inheritdoc />
    bool INativeChildWindowHost.SupportsNativeChildWindows => Children() is { } backend && backend.SupportsChildWindows(_handle);

    /// <inheritdoc />
    IntPtr INativeChildWindowHost.ChildParentHandle => Children() is { } backend ? backend.GetChildParentHandle(_handle) : IntPtr.Zero;

    /// <inheritdoc />
    NativeChildAttachResult INativeChildWindowHost.AttachChildWindow(IntPtr child, HwndSourceHook? messageHook) =>
        Children() is { } backend ? backend.AttachChild(_handle, child, messageHook) : NativeChildAttachResult.NotAWindow;

    /// <inheritdoc />
    void INativeChildWindowHost.DetachChildWindow(IntPtr child) => Children()?.DetachChild(_handle, child);

    /// <inheritdoc />
    bool INativeChildWindowHost.IsChildWindow(IntPtr child) => Children() is { } backend && backend.IsChild(_handle, child);

    /// <inheritdoc />
    bool INativeChildWindowHost.TryGetChildSize(IntPtr child, out int width, out int height)
    {
        width = 0;
        height = 0;
        return Children() is { } backend && backend.TryGetChildSize(_handle, child, out width, out height);
    }

    /// <inheritdoc />
    void INativeChildWindowHost.SetChildBounds(IntPtr child, int x, int y, int width, int height) =>
        Children()?.SetChildBounds(_handle, child, x, y, width, height);

    /// <inheritdoc />
    void INativeChildWindowHost.SetChildClip(IntPtr child, int x, int y, int width, int height) =>
        Children()?.SetChildClip(_handle, child, x, y, width, height);

    /// <inheritdoc />
    void INativeChildWindowHost.ClearChildClip(IntPtr child) => Children()?.ClearChildClip(_handle, child);

    /// <inheritdoc />
    void INativeChildWindowHost.SetChildVisible(IntPtr child, bool visible) => Children()?.SetChildVisible(_handle, child, visible);

    /// <inheritdoc />
    void INativeChildWindowHost.SetChildEnabled(IntPtr child, bool enabled) => Children()?.SetChildEnabled(_handle, child, enabled);

    /// <inheritdoc />
    bool INativeChildWindowHost.FocusChild(IntPtr child) => Children() is { } backend && backend.FocusChild(_handle, child);

    /// <inheritdoc />
    bool INativeChildWindowHost.ChildHasFocus(IntPtr child) => Children() is { } backend && backend.ChildHasFocus(_handle, child);

    /// <summary>Gets the backend that carries child windows, when the window is open and the backend supports them.</summary>
    /// <returns>The backend, or null.</returns>
    private INativeChildWindowBackend? Children()
    {
        VerifyAccess();
        return IsOpen && _handle != 0 ? _backend as INativeChildWindowBackend : null;
    }
}
