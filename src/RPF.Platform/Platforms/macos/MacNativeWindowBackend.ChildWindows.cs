// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using AppKit;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Shows the NSView children of an HwndHost inside the content view of a Cocoa window.</summary>
internal sealed partial class MacNativeWindowBackend : INativeChildWindowBackend
{
    /// <summary>Places the child views of every window.</summary>
    private readonly MacChildViews _childViews = new();

    /// <inheritdoc />
    public bool SupportsChildWindows(ulong handle) => ContentView(handle) is not null;

    /// <inheritdoc />
    public nint GetChildParentHandle(ulong handle) => ContentView(handle)?.Handle ?? 0;

    /// <inheritdoc />
    public NativeChildAttachResult AttachChild(ulong handle, nint child, HwndSourceHook? messageHook) =>
        ContentView(handle) is { } parent ? _childViews.Attach(parent, child) : NativeChildAttachResult.NotAWindow;

    /// <inheritdoc />
    public void DetachChild(ulong handle, nint child) => _childViews.Detach(child);

    /// <inheritdoc />
    public bool IsChild(ulong handle, nint child) => _childViews.IsChild(child);

    /// <inheritdoc />
    public bool TryGetChildSize(ulong handle, nint child, out int width, out int height)
    {
        width = 0;
        height = 0;
        return _windows.TryGetValue(handle, out var window) && _childViews.TryGetSize(child, window.Scale, out width, out height);
    }

    /// <inheritdoc />
    public void SetChildBounds(ulong handle, nint child, int x, int y, int width, int height)
    {
        if (_windows.TryGetValue(handle, out var window) && window.ChildParentView is { } parent)
        {
            _childViews.SetBounds(child, parent, window.Scale, x, y, width, height);
        }
    }

    /// <inheritdoc />
    public void SetChildClip(ulong handle, nint child, int x, int y, int width, int height)
    {
        if (_windows.TryGetValue(handle, out var window))
        {
            _childViews.SetClip(child, window.Scale, x, y, width, height);
        }
    }

    /// <inheritdoc />
    public void ClearChildClip(ulong handle, nint child) => _childViews.ClearClip(child);

    /// <inheritdoc />
    public void SetChildVisible(ulong handle, nint child, bool visible) => _childViews.SetVisible(child, visible);

    /// <inheritdoc />
    public void SetChildEnabled(ulong handle, nint child, bool enabled) => _childViews.SetEnabled(child, enabled);

    /// <inheritdoc />
    public bool FocusChild(ulong handle, nint child) => _childViews.Focus(child);

    /// <inheritdoc />
    public bool ChildHasFocus(ulong handle, nint child) => _childViews.HasFocus(child);

    /// <summary>Gets the content view of an open window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>The view, or null.</returns>
    private NSView? ContentView(ulong handle) => _windows.TryGetValue(handle, out var window) && window.IsOpen ? window.ChildParentView : null;
}
