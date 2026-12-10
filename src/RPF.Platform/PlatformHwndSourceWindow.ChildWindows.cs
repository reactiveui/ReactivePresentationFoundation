// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Lets an <see cref="HwndHost"/> inside the content of a source host a native child window in the window of the source.</summary>
internal sealed partial class PlatformHwndSourceWindow : INativeChildWindowHost
{
    /// <inheritdoc/>
    bool INativeChildWindowHost.SupportsNativeChildWindows => Children() is { } backend && backend.SupportsChildWindows(_identity);

    /// <inheritdoc/>
    IntPtr INativeChildWindowHost.ChildParentHandle => Children() is { } backend ? backend.GetChildParentHandle(_identity) : IntPtr.Zero;

    /// <inheritdoc/>
    NativeChildAttachResult INativeChildWindowHost.AttachChildWindow(IntPtr child, HwndSourceHook? messageHook) =>
        Children() is { } backend ? backend.AttachChild(_identity, child, messageHook) : NativeChildAttachResult.NotAWindow;

    /// <inheritdoc/>
    void INativeChildWindowHost.DetachChildWindow(IntPtr child) => Children()?.DetachChild(_identity, child);

    /// <inheritdoc/>
    bool INativeChildWindowHost.IsChildWindow(IntPtr child) => Children() is { } backend && backend.IsChild(_identity, child);

    /// <inheritdoc/>
    bool INativeChildWindowHost.TryGetChildSize(IntPtr child, out int width, out int height)
    {
        width = 0;
        height = 0;
        return Children() is { } backend && backend.TryGetChildSize(_identity, child, out width, out height);
    }

    /// <inheritdoc/>
    void INativeChildWindowHost.SetChildBounds(IntPtr child, int x, int y, int width, int height) =>
        Children()?.SetChildBounds(_identity, child, x, y, width, height);

    /// <inheritdoc/>
    void INativeChildWindowHost.SetChildClip(IntPtr child, int x, int y, int width, int height) =>
        Children()?.SetChildClip(_identity, child, x, y, width, height);

    /// <inheritdoc/>
    void INativeChildWindowHost.ClearChildClip(IntPtr child) => Children()?.ClearChildClip(_identity, child);

    /// <inheritdoc/>
    void INativeChildWindowHost.SetChildVisible(IntPtr child, bool visible) => Children()?.SetChildVisible(_identity, child, visible);

    /// <inheritdoc/>
    void INativeChildWindowHost.SetChildEnabled(IntPtr child, bool enabled) => Children()?.SetChildEnabled(_identity, child, enabled);

    /// <inheritdoc/>
    bool INativeChildWindowHost.FocusChild(IntPtr child) => Children() is { } backend && backend.FocusChild(_identity, child);

    /// <inheritdoc/>
    bool INativeChildWindowHost.ChildHasFocus(IntPtr child) => Children() is { } backend && backend.ChildHasFocus(_identity, child);

    /// <summary>Gets the child window services of the backend for the window of this source.</summary>
    /// <returns>The services, or null when the window is gone or the backend has none.</returns>
    private INativeChildWindowBackend? Children() => _disposed || _identity == 0 ? null : _backend as INativeChildWindowBackend;
}
