// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Shows the child windows of an HwndHost over Win32 windows.</summary>
internal sealed partial class WindowsNativeWindowBackend : INativeChildWindowBackend
{
    /// <summary>Places the child windows of every window; created on first use.</summary>
    private WindowsChildWindows? _childWindows;

    /// <summary>Gets the child window manager.</summary>
    private WindowsChildWindows Children => _childWindows ??= new(new Win32ChildApi());

    /// <inheritdoc />
    public bool SupportsChildWindows(ulong handle) => GetWindowHandle(handle) != IntPtr.Zero;

    /// <inheritdoc />
    public nint GetChildParentHandle(ulong handle) => GetWindowHandle(handle);

    /// <inheritdoc />
    public NativeChildAttachResult AttachChild(ulong handle, nint child, HwndSourceHook? messageHook) =>
        GetWindowHandle(handle) is var parent && parent != IntPtr.Zero ? Children.Attach(parent, child, messageHook) : NativeChildAttachResult.NotAWindow;

    /// <inheritdoc />
    public void DetachChild(ulong handle, nint child) => Children.Detach(child);

    /// <inheritdoc />
    public bool IsChild(ulong handle, nint child) => Children.IsChild(child);

    /// <inheritdoc />
    public bool TryGetChildSize(ulong handle, nint child, out int width, out int height) => Children.TryGetSize(child, out width, out height);

    /// <inheritdoc />
    public void SetChildBounds(ulong handle, nint child, int x, int y, int width, int height) => Children.SetBounds(child, x, y, width, height);

    /// <inheritdoc />
    public void SetChildClip(ulong handle, nint child, int x, int y, int width, int height) => Children.SetClip(child, x, y, width, height);

    /// <inheritdoc />
    public void ClearChildClip(ulong handle, nint child) => Children.ClearClip(child);

    /// <inheritdoc />
    public void SetChildVisible(ulong handle, nint child, bool visible) => Children.SetVisible(child, visible);

    /// <inheritdoc />
    public void SetChildEnabled(ulong handle, nint child, bool enabled) => Children.SetEnabled(child, enabled);

    /// <inheritdoc />
    public bool FocusChild(ulong handle, nint child) => Children.Focus(child);

    /// <inheritdoc />
    public bool ChildHasFocus(ulong handle, nint child) => Children.HasFocus(child);
}
